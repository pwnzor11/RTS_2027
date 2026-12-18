// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Data;
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.Llm;

/// <summary>
/// M5-05: one LLM commander (one per LLM slot). A directive source for <see cref="AiDriver"/> and the chat channel of the panel.
/// All timing is in ticks (20 per second): the first decision is requested at the first poll at or after tick 600, then one every 600
/// ticks, never more than one request in flight. The network call runs on the thread pool; only its result crosses threads (under a lock).
/// A reply older than the stale window (600 ticks, or the configured call timeout if that is longer) is dropped. Failure, a missing provider or the call cap switch the commander offline: the slot plays its
/// plain tier and one system chat line says so. Typed player chat goes into the next prompt and never changes the directive by itself.
/// S67 #67 (why the wall clock here is safe): the wall clock decides only WHEN a reply is seen: <see cref="Poll"/> hands a finished reply to the
/// game thread at whatever tick the poll happens to run. Nothing in the sim reads it. The reply leaves here as an ordinary
/// <see cref="CommandKind.Directive"/> command (and plan / order commands) that <see cref="AiDriver"/> stamps with
/// <c>tick + command delay</c> of that poll and puts into the same command stream as every other command, so it is recorded in a replay and, in a
/// LAN game, collected on the host only and scheduled through the lockstep turn scheduler for every peer. A recorded game therefore replays
/// exactly; what is not repeatable from the seed alone is a LIVE game against a model, because the model answers differently and at
/// different moments (by design; the commander layer is outside the deterministic sim, and the ticks it picks are in the recording).
/// </summary>
public sealed class Commander : IDirectiveSource, ICommanderChannel, IDisposable
{
    /// <summary>Ticks between decisions (30 s of game time, D-103); also the age after which a reply is stale.</summary>
    public const int CadenceTicks = 600;

    /// <summary>Longest kept player chat text.</summary>
    public const int MaxHearChars = 200;

    /// <summary>Most player chat lines kept for the next prompt.</summary>
    public const int MaxHeard = 3;

    private readonly IChatProvider? _provider;
    private readonly CommanderPersona _persona;
    private readonly string _faction;
    private readonly int _callCap;
    private readonly bool _chatOn;
    private readonly int _staleTicks;
    private readonly CommanderChatLog _chat;
    private readonly SummaryHistory _history = new();
    private readonly CounterHold _counter = new();   // S47 (M16-A-08): counter-building window
    private readonly CancellationTokenSource _cts = new();
    private readonly object _gate = new();
    private readonly List<string> _heard = new();
    private readonly List<OrderDraft> _orders = new();   // S24 (M5-12): game thread only, taken by TakeOrders
    private readonly OpenerCatalog _openerCatalog;       // S56 A-09
    private readonly Faction _openerFaction;
    private readonly IReadOnlyList<OpenerDef> _openers;  // this faction's list; empty = never ask for a plan
    private readonly OpenerPicks _picks = new();
    private PlanOffer _requestOffer;                     // the offer the request in flight carried
    private CommanderReply? _pendingPlan;                // a plan reply waiting for TakePlanCommand
    private PlanOffer _pendingOffer;
    private PlanDraft? _currentPlan;                     // the last plan command sent

    // game thread only
    private int _nextCallTick;
    private int _requestTick;
    private int _calls;
    private bool _capNoticePosted;
    private bool _offlineNoticePosted;
    private bool _startNoticeChecked;
    private bool _disposed;

    // guarded by _gate
    private bool _inFlight;
    private ChatResult? _done;
    private volatile bool _online;

    /// <summary>Creates the commander of slot <paramref name="player"/>.</summary>
    /// <param name="player">The sim slot.</param>
    /// <param name="provider">The chat backend, or null = offline from the start.</param>
    /// <param name="persona">Voice and display name.</param>
    /// <param name="faction">The faction's name for the prompt.</param>
    /// <param name="callCap">Most calls per game; 0 = no cap.</param>
    /// <param name="chatOn">Whether the commander's say-lines go to the chat.</param>
    /// <param name="chat">The shared chat log.</param>
    /// <param name="timeoutSeconds">The provider's configured call timeout (A43-NETLLM-04): a reply that arrives inside it is never stale; 0 = none known.</param>
    public Commander(byte player, IChatProvider? provider, CommanderPersona persona, string faction, int callCap, bool chatOn, CommanderChatLog chat,
        int timeoutSeconds = 0, OpenerCatalog? openers = null)
    {
        ArgumentNullException.ThrowIfNull(persona);
        ArgumentNullException.ThrowIfNull(chat);
        Player = player;
        _provider = provider;
        _persona = persona;
        _faction = faction ?? "";
        _callCap = Math.Max(0, callCap);
        _chatOn = chatOn;
        _staleTicks = Math.Max(CadenceTicks, (int)Math.Min(int.MaxValue, Math.Max(0, timeoutSeconds) * 20L));   // 20 ticks per second
        _chat = chat;
        _online = provider is not null;
        _openerCatalog = openers ?? OpenerCatalog.Empty;
        bool known = Enum.TryParse(_faction, true, out Faction f);
        _openerFaction = known ? f : Faction.Neutral;
        _openers = known ? _openerCatalog.For(f) : Array.Empty<OpenerDef>();
        _nextCallTick = _openers.Count > 0 ? 0 : CadenceTicks;   // S56 A-09: with openers the first call (the plan) is at tick 0
    }

    /// <inheritdoc />
    public byte Player { get; }

    /// <inheritdoc />
    public string Speaker => _persona.DisplayName;

    /// <inheritdoc />
    public bool Online => _online;

    /// <summary>Calls started so far (for the cap and tests).</summary>
    public int CallsMade => _calls;

    /// <summary>The request in flight or the last one started; tests await it. Null before the first call.</summary>
    internal Task? LastCall { get; private set; }

    /// <inheritdoc />
    public void Hear(int tick, string text)
    {
        string t = (text ?? "").Trim().ReplaceLineEndings(" ");
        if (t.Length == 0) return;
        if (t.Length > MaxHearChars) t = t[..MaxHearChars];
        lock (_gate)
        {
            _heard.Add(t);
            while (_heard.Count > MaxHeard) _heard.RemoveAt(0);
        }
        _chat.Add(new CommanderLine(tick, Player, "You", t, FromPlayer: true));
    }

    /// <inheritdoc />
    public bool Poll(PlayerView view, out int packedArg, out CellCoord focusCell)
    {
        packedArg = 0;
        focusCell = Directive.NoCell;
        int tick = view.Tick;
        if (_disposed) return false;

        if (!_startNoticeChecked)
        {
            _startNoticeChecked = true;
            if (_provider is null) PostOffline(tick);
        }

        bool issued = false;
        ChatResult? result = null;
        lock (_gate) { result = _done; _done = null; }
        if (result is not null) issued = Handle(result, view, out packedArg, out focusCell);

        if (!issued && _history.Directives.Count > 0 && _counter.Expire(_history.Directives[^1].Draft, tick) is { } back)
            issued = Issue(back, tick, out packedArg, out focusCell);   // S47: the counter window ended; production goes back to auto

        if (_provider is not null && tick >= _nextCallTick) TryStart(view);
        return issued;
    }

    private bool Handle(ChatResult result, PlayerView view, out int packedArg, out CellCoord focusCell)
    {
        packedArg = 0;
        focusCell = Directive.NoCell;
        int tick = view.Tick;
        if (!result.Ok)
        {
            _online = false;
            PostOffline(tick);
            return false;
        }
        _online = true;
        _offlineNoticePosted = false;
        if (tick - _requestTick > _staleTicks) return false;   // stale

        CommanderReply reply = ReplyParser.Parse(result.Text);
        if (reply.Say is { } say && _chatOn)
            _chat.Add(new CommanderLine(tick, Player, Speaker, say));
        _orders.AddRange(reply.OrderList);
        if (reply.Plan is not null && _requestOffer != PlanOffer.None && _pendingPlan is null)
        {
            _pendingPlan = reply;   // S56 A-09: checked against the catalog and sent by TakePlanCommand
            _pendingOffer = _requestOffer;
            _planTick = tick;
        }
        if (reply.Directive is not { } d) return false;

        return Issue(_counter.Apply(d, tick), tick, out packedArg, out focusCell);
    }

    private bool Issue(DirectiveDraft d, int tick, out int packedArg, out CellCoord focusCell)
    {
        _history.RecordDirective(d, tick);
        packedArg = DirectiveCodec.PackStrong(DirectiveCodec.Pack(d.Posture, d.Focus, d.TargetPlayer, d.Mix, d.Expand), d.StrongMix);
        focusCell = d.FocusX < 0 || d.FocusY < 0 ? Directive.NoCell : new CellCoord(d.FocusX, d.FocusY);
        return true;
    }

    /// <summary>S24 (M5-12): the standing orders parsed since the last call, oldest first, then cleared. Game thread only. The caller
    /// turns them into commands with <see cref="DirectiveCommands.AddOrderCommands"/> (the driver emits only the directive).</summary>
    public IReadOnlyList<OrderDraft> TakeOrders()
    {
        OrderDraft[] taken = _orders.ToArray();
        _orders.Clear();
        return taken;
    }

    private int _planTick;

    /// <summary>S56 A-09: the plan the last reply chose, as a <see cref="CommandKind.BuildPlan"/> command, once. Game thread only. Appends the
    /// command and returns true only for an opener the faction has, at most <see cref="BuildPlanCodec.MaxPicks"/> times a game; then posts the chat line
    /// (<see cref="PlanText"/>) when chat is on. A re-pick that repeats the current plan sends nothing.</summary>
    public bool TakePlanCommand(int execTick, byte player, ref ushort sequence, List<Command> outCommands)
    {
        if (_pendingPlan is not { } reply) return false;
        PlanOffer offer = _pendingOffer;
        _pendingPlan = null;
        if (_picks.Sent >= BuildPlanCodec.MaxPicks) return false;
        if (offer == PlanOffer.Repick && reply.Plan == _currentPlan) return false;
        if (!reply.AddPlanCommand(_openerCatalog, _openerFaction, outCommands, execTick, player, ref sequence)) return false;
        _picks.Record();
        _currentPlan = reply.Plan;
        if (_chatOn)
        {
            string title = _openers[DirectiveCommands.OpenerIndex(_openerCatalog, _openerFaction, reply.Plan!.Value.OpenerId)].Title;
            _chat.Add(new CommanderLine(_planTick, Player, Speaker,
                offer == PlanOffer.Repick ? PlanText.Switches(Speaker, title) : PlanText.Opens(Speaker, title), System: true));
        }
        return true;
    }

    private void TryStart(PlayerView view)
    {
        lock (_gate) { if (_inFlight) return; }
        if (_callCap > 0 && _calls >= _callCap)
        {
            _online = false;
            if (!_capNoticePosted)
            {
                _capNoticePosted = true;
                _chat.Add(new CommanderLine(view.Tick, Player, Speaker, Speaker + CapText, System: true));
            }
            return;
        }

        _history.Observe(view);
        string chat;
        lock (_gate)
        {
            chat = string.Join(" / ", _heard);
            _heard.Clear();
        }
        string summary = BattlefieldSummary.Build(view, _history, chat.Length == 0 ? null : chat);
        PlanOffer offer = _picks.Next(view.Tick, _history, _openers.Count > 0);   // S56 A-09: a spent offer is not repeated
        string? curId = _currentPlan?.OpenerId, curTempo = _currentPlan?.Tempo.ToString().ToLowerInvariant();
        var request = new ChatRequest(CommanderPrompt.System(_persona, _faction, _openers, offer, curId, curTempo),
            new[] { new ChatMessage(ChatRole.User, CommanderPrompt.User(summary, offer)) }, CommanderPrompt.MaxTokens);
        _requestOffer = offer;

        _calls++;
        _requestTick = view.Tick;
        _nextCallTick = view.Tick + CadenceTicks;
        lock (_gate) _inFlight = true;
        IChatProvider provider = _provider!;
        CancellationToken ct = _cts.Token;
        LastCall = Task.Run(async () =>
        {
            ChatResult r;
            try { r = await provider.CompleteAsync(request, ct).ConfigureAwait(false); }
            catch (OperationCanceledException) { lock (_gate) _inFlight = false; return; }
            catch (Exception) { r = new ChatResult(false, "", "request failed", 0, 0); }
            lock (_gate) { _done = r; _inFlight = false; }
        });
    }

    private void PostOffline(int tick)
    {
        if (_offlineNoticePosted) return;
        _offlineNoticePosted = true;
        _chat.Add(new CommanderLine(tick, Player, Speaker, Speaker + OfflineText, System: true));
    }

    /// <summary>Chat notice appended to the speaker's name when the commander cannot call the model.</summary>
    public const string OfflineText = " is offline — playing the standard AI.";

    /// <summary>Chat notice appended to the speaker's name when the call cap is reached.</summary>
    public const string CapText = " has reached the call limit — playing the standard AI.";

    /// <summary>Cancels an in-flight call.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _cts.Cancel();
        _cts.Dispose();
    }
}
