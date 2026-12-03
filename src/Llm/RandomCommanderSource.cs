// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Data;
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.Llm;

/// <summary>
/// S24 (M5-12): a seeded random stand-in for <see cref="Commander"/>, for the 32-game swap test (model against random). It makes a
/// decision on the same call schedule as the commander (the first at tick 600, then every 600 ticks) and returns the same kinds of
/// values: a directive and up to four orders, already inside the parser's ranges. The sequence depends only on the seed and the
/// decision count, so one seed gives one game. It never calls a network and holds no key. Game thread only.
/// </summary>
public sealed class RandomCommanderSource : IDirectiveSource
{
    /// <summary>S36 (M5-14): which random fields reach the game; the rest are set to the plain values (balanced, army, auto mix, no strong
    /// mix, no expand, no focus cell) and orders of a kind left out are dropped. Every value is still drawn, so the random stream and every
    /// kept field are the same as with <see cref="RandomFields.All"/>: games with different masks are paired seed for seed.</summary>
    public RandomFields Keep { get; init; } = RandomFields.All;

    /// <summary>The stream of <see cref="SimRandom"/> this source draws from (separate from the match's own streams).</summary>
    private const ulong Stream = 0x5A24UL;

    /// <summary>S47 (M16-A-08): the stream the counter-hold draws come from; separate from <see cref="Stream"/> so the main random stream
    /// (and every seed's existing game) is the same with <see cref="Counters"/> on or off.</summary>
    private const ulong CounterStream = 0x5A47UL;

    /// <summary>S56 A-09: the stream the opener picks come from; separate from <see cref="Stream"/> so the directive stream (and every
    /// seed's existing game) is the same with openers on or off.</summary>
    private const ulong OpenerStream = 0x5A56UL;

    /// <summary>S58: the stream the habit rolls come from; separate from <see cref="Stream"/> so the directive stream (and every seed's
    /// existing game) is the same with habits on or off.</summary>
    private const ulong HabitStream = 0x5A58UL;

    private const int MaxOrderAmount = 3000;
    private const int MaxMinute = 10;

    /// <summary>S47 (M16-A-08): the "random directive" control for counter-building: a decision with a counter mix gets a random hold of
    /// 1..10 minutes (a quarter of them do not), through the same <see cref="CounterHold"/> the model's commander uses. Off by default.</summary>
    public bool Counters { get; init; }

    /// <summary>S56 A-09: the "random-opener control": the same menu the model sees (<c>Openers.For(OpenerFaction)</c>), a seeded random pick of
    /// opener and tempo at the first poll and one random re-pick on the commander's rule (<see cref="OpenerPicks"/>: first lost fight or tick
    /// 7200), no model. Null or an empty list for the faction = never picks.</summary>
    public OpenerCatalog? Openers { get; init; }

    /// <summary>S56 A-09: the faction whose openers are picked from.</summary>
    public Faction OpenerFaction { get; init; } = Faction.Authority;

    /// <summary>S56 A-09: with <see cref="Openers"/>, send no directives and no orders at all: the control differs from the model's side only in
    /// the opener. Off = the directives and orders stay as they are (random, <see cref="Keep"/>).</summary>
    public bool OpenersOnly { get; init; }

    /// <summary>S58: Sonnet's habits as a seeded control (`ai commander --habits`). Each habit is applied to a decision with its own chance
    /// (<see cref="HabitPermille"/>, or Sonnet's own rate with <see cref="SonnetRates"/>) after <see cref="Keep"/> has masked the random
    /// fields, so `--random-only none --habits hold` is "the neutral directive plus a hold order at home". None = off.</summary>
    public Habits Habits { get; init; }

    /// <summary>S58: the chance per decision (0..1000) that each habit in <see cref="Habits"/> is applied; 1000 = every decision.</summary>
    public int HabitPermille { get; init; } = 1000;

    /// <summary>S58: apply each habit at the rate Sonnet showed in the s57 no-plan arm (796 decisions) instead of <see cref="HabitPermille"/>:
    /// home cell 720, hold at home 420, strong anti-infantry mix 250, economy focus 360.</summary>
    public bool SonnetRates { get; init; }

    /// <summary>The plan the last <see cref="TakePlanCommand"/> sent (for logs), or null.</summary>
    public PlanDraft? LastPlan { get; private set; }

    private readonly SimRandom _openerRng;
    private readonly OpenerPicks _picks = new();
    private readonly SummaryHistory _history = new();
    private int _nextOpenerTick;
    private PlanDraft? _pendingPlan;
    private int _currentOpener = -1;
    private readonly SimRandom _rng;
    private readonly SimRandom _habitRng;
    private readonly List<ViewActor> _own = new();
    private readonly SimRandom _counterRng;
    private readonly CounterHold _counter = new();
    private DirectiveDraft? _lastSent;
    private readonly int _mapCells;
    private readonly List<OrderDraft> _orders = new();
    private int _nextTick = Commander.CadenceTicks;
    private CommanderReply? _decision;

    /// <summary>Creates the source for <paramref name="seed"/> on a map of <paramref name="mapCells"/> cells per side.</summary>
    public RandomCommanderSource(ulong seed, int mapCells)
    {
        if (mapCells < 1) throw new ArgumentOutOfRangeException(nameof(mapCells));
        _rng = new SimRandom(seed, Stream);
        _counterRng = new SimRandom(seed, CounterStream);
        _openerRng = new SimRandom(seed, OpenerStream);
        _habitRng = new SimRandom(seed, HabitStream);
        _mapCells = mapCells;
    }

    /// <inheritdoc />
    public bool Poll(PlayerView view, out int packedArg, out CellCoord focusCell)
    {
        packedArg = 0;
        focusCell = Directive.NoCell;
        PollOpeners(view);
        if (OpenersOnly && Openers is not null) return false;
        if (view.Tick < _nextTick)
        {
            if (Counters && _counter.Expire(_lastSent, view.Tick) is { } back) return Send(back, out packedArg, out focusCell);   // S47: the hold ended
            return false;
        }
        _nextTick = view.Tick + Commander.CadenceTicks;

        CommanderReply reply = Next();
        if (Habits != Habits.None) reply = ApplyHabits(reply, HomeCell(view));
        _decision = reply;
        _orders.AddRange(reply.OrderList);
        DirectiveDraft d = reply.Directive!.Value;
        if (Counters)
        {
            int roll = _counterRng.Next(4), minutes = 1 + _counterRng.Next(ReplyParser.MaxCounterMinutes);   // always drawn: the stream does not depend on the mix
            if (CounterHold.IsCounter(d.Mix) && roll != 0) d = d with { CounterMinutes = (byte)minutes };
            d = _counter.Apply(d, view.Tick);
        }
        return Send(d, out packedArg, out focusCell);
    }

    /// <summary>S56 A-09: the picks, on the commander's own call schedule (tick 0, then every 600 ticks) and its re-pick rule.</summary>
    private void PollOpeners(PlayerView view)
    {
        if (Openers is null || view.Tick < _nextOpenerTick) return;
        IReadOnlyList<OpenerDef> list = Openers.For(OpenerFaction);
        if (list.Count == 0) return;
        _nextOpenerTick = view.Tick + Commander.CadenceTicks;
        _history.Observe(view);
        PlanOffer offer = _picks.Next(view.Tick, _history, true);
        if (offer == PlanOffer.None) return;
        int index;
        if (offer == PlanOffer.Repick && list.Count > 1 && _currentOpener >= 0)
        {
            index = _openerRng.Next(list.Count - 1);   // a re-pick names a different opener when there is one
            if (index >= _currentOpener) index++;
        }
        else index = _openerRng.Next(list.Count);
        var tempo = (BuildTempo)_openerRng.Next(3);
        _pendingPlan = new PlanDraft(list[index].Id, tempo);
    }

    /// <summary>S56 A-09: the pending pick as a <see cref="CommandKind.BuildPlan"/> command, once (false when none is waiting). Same contract
    /// as <see cref="Commander.TakePlanCommand"/>.</summary>
    public bool TakePlanCommand(int execTick, byte player, ref ushort sequence, List<Command> outCommands)
    {
        if (_pendingPlan is not { } plan || Openers is null) return false;
        _pendingPlan = null;
        var reply = new CommanderReply(null, null, null, plan);
        if (!reply.AddPlanCommand(Openers, OpenerFaction, outCommands, execTick, player, ref sequence)) return false;
        _picks.Record();
        _currentOpener = DirectiveCommands.OpenerIndex(Openers, OpenerFaction, plan.OpenerId);
        LastPlan = plan;
        return true;
    }

    private bool Send(DirectiveDraft d, out int packedArg, out CellCoord focusCell)
    {
        _lastSent = d;
        packedArg = DirectiveCodec.PackStrong(DirectiveCodec.Pack(d.Posture, d.Focus, d.TargetPlayer, d.Mix, d.Expand), d.StrongMix);
        focusCell = d.FocusX < 0 || d.FocusY < 0 ? Directive.NoCell : new CellCoord(d.FocusX, d.FocusY);
        return true;
    }

    /// <summary>The decision made by the last <see cref="Poll"/> that made one, once (null after it is taken).</summary>
    public CommanderReply? TakeDecision()
    {
        CommanderReply? r = _decision;
        _decision = null;
        return r;
    }

    /// <summary>The orders decided since the last call, oldest first, then cleared (same contract as <see cref="Commander.TakeOrders"/>).</summary>
    public IReadOnlyList<OrderDraft> TakeOrders()
    {
        OrderDraft[] taken = _orders.ToArray();
        _orders.Clear();
        return taken;
    }

    /// <summary>Draws one decision: a directive (every field inside its range) and zero to four orders. Advances the random stream.</summary>
    public CommanderReply Next()
    {
        bool hasCell = _rng.Next(2) == 1;
        var directive = new DirectiveDraft(
            Posture: (byte)_rng.Next(DirectiveCodec.PostureAllIn + 1),
            Focus: (byte)_rng.Next(DirectiveCodec.FocusSuperweapon + 1),
            TargetPlayer: DirectiveCodec.AnyTarget,
            Mix: (byte)_rng.Next(DirectiveCodec.MixAntiInfantry + 1),
            Expand: _rng.Next(2) == 1,
            FocusX: hasCell ? (short)_rng.Next(_mapCells) : (short)-1,
            FocusY: hasCell ? (short)_rng.Next(_mapCells) : (short)-1,
            StrongMix: _rng.Next(2) == 1);

        var orders = new List<OrderDraft>();
        int count = _rng.Next(CommanderOrderCodec.Slots + 1);
        for (int i = 0; i < count; i++) orders.Add(RandomOrder());
        if (Keep != RandomFields.All)
        {
            directive = directive with
            {
                Posture = (Keep & RandomFields.Posture) != 0 ? directive.Posture : DirectiveCodec.PostureBalanced,
                Focus = (Keep & RandomFields.Focus) != 0 ? directive.Focus : DirectiveCodec.FocusArmy,
                Mix = (Keep & RandomFields.Mix) != 0 ? directive.Mix : DirectiveCodec.MixAuto,
                StrongMix = (Keep & RandomFields.Strong) != 0 && directive.StrongMix,
                Expand = (Keep & RandomFields.Expand) != 0 && directive.Expand,
                FocusX = (Keep & RandomFields.Cell) != 0 ? directive.FocusX : (short)-1,
                FocusY = (Keep & RandomFields.Cell) != 0 ? directive.FocusY : (short)-1,
            };
            orders.RemoveAll(o => (Keep & RandomFieldsOf.Order(o.Kind)) == 0);
        }
        return new CommanderReply(directive, null, orders);
    }

    /// <summary>S58: the centroid of the player's own buildings (what the summary shows as "YOUR BASE ... (around x,y)"), or the map centre
    /// when it has none.</summary>
    private CellCoord HomeCell(PlayerView view)
    {
        view.CopyOwn(_own);
        long sx = 0, sy = 0;
        int n = 0;
        foreach (ViewActor a in _own)
        {
            if (a.Kind != ActorKind.Building) continue;
            sx += a.Cell.X;
            sy += a.Cell.Y;
            n++;
        }
        return n == 0 ? new CellCoord(_mapCells / 2, _mapCells / 2) : new CellCoord((int)(sx / n), (int)(sy / n));
    }

    /// <summary>S58: applies the habits to one decision. Every habit's roll is drawn on every decision (four draws), so the habit stream
    /// does not depend on which habits are on.</summary>
    public CommanderReply ApplyHabits(CommanderReply reply, CellCoord home)
    {
        int rCell = _habitRng.Next(1000), rHold = _habitRng.Next(1000), rMix = _habitRng.Next(1000), rEco = _habitRng.Next(1000);
        bool On(Habits h, int roll, int sonnet) => (Habits & h) != 0 && roll < (SonnetRates ? sonnet : HabitPermille);
        DirectiveDraft d = reply.Directive!.Value;
        var orders = new List<OrderDraft>(reply.OrderList);
        short hx = (short)home.X, hy = (short)home.Y;
        if (On(Habits.HomeCell, rCell, 720)) d = d with { FocusX = hx, FocusY = hy };
        if (On(Habits.StrongAntiInfantry, rMix, 250)) d = d with { Mix = DirectiveCodec.MixAntiInfantry, StrongMix = true };
        if (On(Habits.Economy, rEco, 360)) d = d with { Focus = DirectiveCodec.FocusEconomy };
        if (On(Habits.HoldHome, rHold, 420))
        {
            orders.RemoveAll(o => o.Slot == HoldSlot);
            orders.Add(new OrderDraft(HoldSlot, CommanderOrderKind.HoldCell, hx, hy, 0, 0));
        }
        return reply with { Directive = d, Orders = orders };
    }

    /// <summary>S58: the order slot the hold-at-home habit uses (Sonnet used slot 1 nearly every time).</summary>
    private const byte HoldSlot = 1;

    private OrderDraft RandomOrder()
    {
        byte slot = (byte)_rng.Next(CommanderOrderCodec.Slots);
        var kind = (CommanderOrderKind)_rng.Next((int)CommanderOrderKind.Reserve + 1);
        bool needsCell = kind is CommanderOrderKind.AttackAt or CommanderOrderKind.HoldCell or CommanderOrderKind.Raid or CommanderOrderKind.ExpandTo;
        short x = -1, y = -1;
        if (needsCell)
        {
            x = (short)_rng.Next(_mapCells);
            y = (short)_rng.Next(_mapCells);
        }
        int amount = kind switch
        {
            CommanderOrderKind.AttackAt => 200 + _rng.Next(MaxOrderAmount),
            CommanderOrderKind.Raid => 1 + _rng.Next(8),
            CommanderOrderKind.TechTo => 2 + _rng.Next(4),
            CommanderOrderKind.Reserve => _rng.Next(1000),
            _ => 0,
        };
        int minute = kind == CommanderOrderKind.AttackAt ? _rng.Next(MaxMinute + 1) : 0;
        return new OrderDraft(slot, kind, x, y, amount, minute);
    }
}

/// <summary>S36 (M5-14): fields of a random decision that <see cref="RandomCommanderSource.Keep"/> lets through (`ai commander --random-only`).</summary>
[Flags]
public enum RandomFields
{
    None = 0,
    Posture = 1, Focus = 2, Mix = 4, Strong = 8, Expand = 16, Cell = 32,
    OrderClear = 64, OrderAttack = 128, OrderHold = 256, OrderRaid = 512, OrderExpand = 1024, OrderTech = 2048, OrderReserve = 4096,
    Directive = Posture | Focus | Mix | Strong | Expand | Cell,
    Orders = OrderClear | OrderAttack | OrderHold | OrderRaid | OrderExpand | OrderTech | OrderReserve,
    All = Directive | Orders,
}

/// <summary>S58: Sonnet's habits that <see cref="RandomCommanderSource.Habits"/> can copy (`ai commander --habits`).</summary>
[Flags]
public enum Habits
{
    None = 0,
    /// <summary>The directive's focus cell at the own base.</summary>
    HomeCell = 1,
    /// <summary>A hold order (slot 1) at the own base: the main army stays home.</summary>
    HoldHome = 2,
    /// <summary>Mix anti-infantry with the strong flag.</summary>
    StrongAntiInfantry = 4,
    /// <summary>Focus economy.</summary>
    Economy = 8,
    /// <summary>All four.</summary>
    All = HomeCell | HoldHome | StrongAntiInfantry | Economy,
}

/// <summary>S58: names of <see cref="Habits"/>.</summary>
public static class HabitsOf
{
    /// <summary>Parses a comma list (homecell, hold, aistrong, economy, all, none); false on an unknown name.</summary>
    public static bool TryParse(string text, out Habits habits)
    {
        habits = Habits.None;
        foreach (string raw in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            Habits h = raw.ToLowerInvariant() switch
            {
                "none" => Habits.None, "homecell" => Habits.HomeCell, "hold" => Habits.HoldHome, "aistrong" => Habits.StrongAntiInfantry,
                "economy" => Habits.Economy, "all" => Habits.All,
                _ => (Habits)(-1),
            };
            if ((int)h == -1) return false;
            habits |= h;
        }
        return true;
    }
}

/// <summary>S36 (M5-14): names and order kinds of <see cref="RandomFields"/>.</summary>
public static class RandomFieldsOf
{
    /// <summary>The flag of an order kind.</summary>
    public static RandomFields Order(CommanderOrderKind kind) => kind switch
    {
        CommanderOrderKind.None => RandomFields.OrderClear,
        CommanderOrderKind.AttackAt => RandomFields.OrderAttack,
        CommanderOrderKind.HoldCell => RandomFields.OrderHold,
        CommanderOrderKind.Raid => RandomFields.OrderRaid,
        CommanderOrderKind.ExpandTo => RandomFields.OrderExpand,
        CommanderOrderKind.TechTo => RandomFields.OrderTech,
        _ => RandomFields.OrderReserve,
    };

    /// <summary>Parses a comma list (posture, focus, mix, strong, expand, cell, directive, orders, clear, attack, hold, raid, expandto, tech,
    /// reserve, all, none); false on an unknown name.</summary>
    public static bool TryParse(string text, out RandomFields fields)
    {
        fields = RandomFields.None;
        foreach (string raw in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            RandomFields f = raw.ToLowerInvariant() switch
            {
                "none" => RandomFields.None, "posture" => RandomFields.Posture, "focus" => RandomFields.Focus, "mix" => RandomFields.Mix,
                "strong" => RandomFields.Strong, "expand" => RandomFields.Expand, "cell" => RandomFields.Cell, "directive" => RandomFields.Directive,
                "orders" => RandomFields.Orders, "clear" => RandomFields.OrderClear, "attack" => RandomFields.OrderAttack, "hold" => RandomFields.OrderHold,
                "raid" => RandomFields.OrderRaid, "expandto" => RandomFields.OrderExpand, "tech" => RandomFields.OrderTech,
                "reserve" => RandomFields.OrderReserve, "all" => RandomFields.All,
                _ => (RandomFields)(-1),
            };
            if ((int)f == -1) return false;
            fields |= f;
        }
        return true;
    }
}
