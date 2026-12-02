// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Data;
using Rts.Game.Screens;
using Rts.Game.Ui.Llm;
using Rts.Llm;

namespace Rts.Game.Sandbox;

/// <summary>
/// M5: the LLM commanders of one game and their shared chat log. Built for a new skirmish (<see cref="SkirmishGame"/>) and again for a
/// loaded save (M5-10), from the slots whose <see cref="SkirmishSlot.Commander"/> is set. Each commander becomes its slot's directive
/// source on the <see cref="AiDriver"/>. Dispose cancels calls still in flight.
/// </summary>
public sealed class CommanderSet : IDisposable
{
    private readonly List<Commander> _commanders = new();

    /// <summary>The commander chat (commanders write, the chat panel reads).</summary>
    public CommanderChatLog Chat { get; } = new();

    /// <summary>One channel per commander, in slot order (empty when no slot has a commander).</summary>
    public IReadOnlyList<ICommanderChannel> Commanders => _commanders;

    /// <summary>Creates a commander for every slot with <see cref="SkirmishSlot.Commander"/> set that has an AI on <paramref name="driver"/>.
    /// Provider "none" or no stored key gives an offline commander (the slot plays its plain tier and the chat says so once).</summary>
    public static CommanderSet Attach(AiDriver driver, IEnumerable<(byte Player, SkirmishSlot Slot)> slots, Settings app)
    {
        ArgumentNullException.ThrowIfNull(driver);
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(app);
        var set = new CommanderSet();
        LlmConfig cfg = LlmHooks.Defaults.Resolve(app.ProviderKind, app.LlmBaseUrl, app.LlmModel);
        IReadOnlyList<CommanderPersona>? personas = null;
        OpenerCatalog? openers = null;   // S56 A-09: loaded once, on the first commander
        foreach ((byte player, SkirmishSlot slot) in slots)
        {
            if (!slot.Commander || driver.AiOf(player) is null) continue;
            IChatProvider? provider = app.ProviderKind == LlmProviderKind.None ? null : ProviderFactory.Create(cfg, LlmHooks.Keys.Load(app.ProviderKind));   // only this provider's own key (S18 AI-07)
            personas ??= PersonaCatalog.Load(Path.Combine(AppContext.BaseDirectory, "data", "llm", "personas.toml"));
            string faction = slot.Faction.ToString();
            var commander = new Commander(player, provider, PersonaCatalog.Pick(personas, faction, player), faction, app.LlmCallCap,
                app.LlmChatOn, set.Chat, cfg.TimeoutSeconds, openers ??= LoadOpeners());
            driver.SetDirectiveSource(player, commander);
            driver.SetOrderSource(player, new CommanderOrders(commander));   // S24 (M5-12): its standing orders go out with the directive
            set._commanders.Add(commander);
        }
        return set;
    }

    /// <summary>S56 A-09: data/ai/openers.toml beside the game. A missing or broken file gives no openers: the commander then never asks for a plan
    /// (the tier plays as today); the skirmish still starts.</summary>
    private static OpenerCatalog LoadOpeners()
    {
        try { return OpenerCatalog.Load(Path.Combine(AppContext.BaseDirectory, "data", "ai")); }
        catch (Exception e) when (e is RulesException or IOException) { return OpenerCatalog.Empty; }
    }

    /// <summary>S24 (M5-12): turns a commander's parsed orders into order commands for the <see cref="AiDriver"/>.
    /// S56 A-09: also the commander's build-plan command, when it picked one.</summary>
    private sealed class CommanderOrders : IOrderSource
    {
        private readonly Commander _commander;
        public CommanderOrders(Commander commander) => _commander = commander;

        public void TakeOrderCommands(int execTick, byte player, ref ushort sequence, List<Rts.Sim.Core.Command> outCommands)
        {
            IReadOnlyList<OrderDraft> orders = _commander.TakeOrders();
            if (orders.Count > 0) new CommanderReply(null, null, orders).AddOrderCommands(outCommands, execTick, player, ref sequence);
            _commander.TakePlanCommand(execTick, player, ref sequence, outCommands);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (Commander c in _commanders) c.Dispose();
    }
}
