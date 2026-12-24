// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.IO.Hashing;
using System.Text;
using MoonSharp.Interpreter;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Scripting;

/// <summary>
/// Runs one mission's Lua script inside the simulation tick (D-015, D-061, architecture §10). Plugs into the Sim through
/// <see cref="SimSetup.Extensions"/>; the Sim never sees MoonSharp. One host serves one Simulation.
/// <para>
/// Lifecycle: the script file is loaded in <see cref="OnSetup"/> (it may only define functions; API calls there are errors). On the first
/// tick of a new game the global <c>OnInit()</c> runs once and registers triggers, objectives and actors. Triggers store the global
/// <em>name</em> of their callback, so a loaded game finds them again; all other script data lives in the global <c>state</c> table.
/// Everything mutable (triggers, tags, objectives, messages, tech sets, script RNG, the <c>state</c> table) is in the "mission" state part,
/// which is saved and hashed. Errors in callbacks are collected in <see cref="Errors"/>; they are deterministic and never stop the sim.
/// </para>
/// </summary>
public sealed partial class MissionHost : ISimExtension, IScriptOnlyPlayers
{
    // ASSUMED (M3-12): one script callback (or the main chunk) may run at most this many Lua instructions; past that it is a script error.
    /// <summary>Lua instructions one script callback may run before it is stopped with an error (M3-12).</summary>
    public const int CallbackInstructionLimit = 200_000;
    private const int MaxMessages = 32;
    private const int MaxErrors = 50;
    /// <summary>
    /// Part format written when any M8-02 field (timers, hidden objectives, trigger extras, AI hook flags) is non-default. A game that
    /// uses none of them still writes <see cref="BaseFormatVersion"/> with the exact bytes of M3-M7, so schema-1 missions keep their
    /// hashes. Both versions are read. New fields are appended to the version-2 tail only.
    /// </summary>
    private const int FormatVersion = 2;
    private const int BaseFormatVersion = 1;
    /// <summary>M8-03: version 2 plus the difficulty tier after the AI hook flags. Written only when the tier is not the default.</summary>
    private const int TierFormatVersion = 3;
    /// <summary>M8-04: version 3 plus the queued reinforcement arrivals. Written only while an arrival is queued.</summary>
    private const int ArrivalsFormatVersion = 4;
    /// <summary>M11-05: version 4 plus the objective targets. Written only while some objective has a target.</summary>
    private const int TargetsFormatVersion = 5;
    /// <summary>S54 C-03 (D-359): version 5 plus the campaign choices (sorted won mission ids). Written only when some choice is set.</summary>
    private const int ChoicesFormatVersion = 6;
    /// <summary>S67 (D-419): version 6 plus the actors the script released from the "script's own" rule (see <see cref="IsHeld"/>). Written only once something was released.</summary>
    private const int ReleasedFormatVersion = 7;
    /// <summary>S67 PT-72: version 7 plus the dialogue queue and the cursor that says which line is on screen. Written only while the queue or the cursor is in use.</summary>
    private const int DialogueFormatVersion = 8;
    /// <summary>S73: adds the per-player AI wave list; written only when a list holds more than the latest wave (which the hooks already save).</summary>
    private const int WaveListFormatVersion = 9;

    private readonly string _source;
    private readonly Script _script;
    private readonly MissionStatePart _part;
    private readonly InstructionBudget _budget = new(CallbackInstructionLimit);
    private Simulation? _sim;
    private int _callbackDepth;
    private int _callbacksThisTick;

    // ---- the "mission" state part (everything below is written by WriteState) ----
    private bool _initDone;

    /// <summary>S65 (D-403): true once OnInit has run (the first Step of a new game; always true after a load).</summary>
    public bool Initialised => _initDone;
    private bool _halted;
    private MissionOutcome _outcome;
    private ulong _rng;
    private int _counter;
    private int _messageSeq;
    private readonly List<KeyValuePair<string, ActorRef>> _tags = new();
    // S67 (D-419): an actor the script placed or tagged is "held" (the built-in AI never sells it or orders it) until the script releases it.
    // _released is the saved part (sorted keys); _held is derived from _tags minus _released and rebuilt on load.
    private readonly HashSet<ulong> _held = new();
    private readonly List<ulong> _released = new();
    private readonly List<TriggerRecord> _triggers = new();
    private readonly List<MissionObjective> _objectives = new();
    private readonly List<MissionMessage> _messages = new();
    private readonly bool[] _restricted;
    private readonly SortedSet<string>[] _granted;
    // M8-02 additions (the version-2 tail of the part).
    private readonly List<MissionTimer> _timers = new();
    private readonly AiHookState[] _aiHooks;
    private readonly List<AiWaveCall>[] _aiWaves;   // S73: the latest AI.Wave calls per player, oldest first
    private readonly int[] _waveBurstTick, _waveBurst;   // S73: calls made this tick (only used inside one tick, so not saved)
    // M8-03 addition (version-3 tail): difficulty tier 1..5 for Mission.Difficulty().
    private int _difficulty = DefaultDifficulty;
    // S54 C-03 (D-359) addition (version-6 tail): the won mission id of every decided campaign choice slot, sorted ordinal, for Mission.Chose(id).
    private string[] _choices = Array.Empty<string>();

    // Outputs for the game layer: not state, not hashed, not saved (plan 3.7).
    // PT-72: the queue and the line cursor are saved (version-8 tail); the text is resolved from the locale file on load.
    private readonly List<MissionDialogue> _dialogue = new();
    private readonly DialogueCursor _cursor = new();
    private MissionCameraHint _cameraHint = default;

    // Diagnostics, not state.
    private readonly List<string> _errors = new();
    private readonly List<string> _printLog = new();

    /// <summary>Creates the host. The script source is compiled lazily in <see cref="OnSetup"/>.</summary>
    /// <param name="def">The parsed mission.toml.</param>
    /// <param name="luaSource">The text of mission.lua.</param>
    public MissionHost(MissionDef def, string luaSource)
    {
        ArgumentNullException.ThrowIfNull(def);
        ArgumentNullException.ThrowIfNull(luaSource);
        Def = def;
        _source = luaSource;
        SourceHash = HashSource(luaSource);
        _part = new MissionStatePart(this);
        int n = def.Players.Count;
        _restricted = new bool[n];
        _granted = new SortedSet<string>[n];
        _aiHooks = new AiHookState[n];
        _aiWaves = new List<AiWaveCall>[n];
        for (int p = 0; p < n; p++) _aiWaves[p] = new List<AiWaveCall>();
        _waveBurstTick = new int[n]; _waveBurst = new int[n];
        Array.Fill(_aiHooks, AiHookState.None);
        for (int p = 0; p < n; p++)
        {
            _granted[p] = new SortedSet<string>(StringComparer.Ordinal);
            if (def.Players[p].Tech is { } tech)
            {
                _restricted[p] = true;
                foreach (string id in tech) _granted[p].Add(id);
            }
        }

        _script = Sandbox.Create(this, _printLog);
        _script.AttachDebugger(_budget);
    }

    /// <summary>The mission definition.</summary>
    public MissionDef Def { get; }

    /// <summary>
    /// PT-90: false when <paramref name="building"/> carries the tag of a mission actor declared with <c>sell = false</c> (its sale is refused).
    /// Any other building, or a building with no tag, may be sold. Reads the tags the script state keeps, so a loaded game keeps the rule.
    /// </summary>
    public bool SellAllowed(EntityId building)
    {
        for (int k = 0; k < _tags.Count; k++)
        {
            if (_tags[k].Value.Id != building) continue;
            foreach (MissionActor a in Def.Actors) if (a.Tag == _tags[k].Key && !a.Sellable) return false;
            return true;
        }
        return true;
    }

    /// <summary>xxHash64 of the script source, stored in the state part: a save made with another script refuses to load.</summary>
    public ulong SourceHash { get; }

    /// <inheritdoc />
    public string Name => "mission:" + Def.Id;

    /// <inheritdoc />
    public ISimStatePart State => _part;

    /// <summary>Objectives in the order the script added them.</summary>
    public IReadOnlyList<MissionObjective> Objectives => _objectives;

    /// <summary>The most recent Media.Message lines (oldest first, at most 32).</summary>
    public IReadOnlyList<MissionMessage> Messages => _messages;

    /// <summary>Visible countdown timers (M8-03), in creation order.</summary>
    public IReadOnlyList<MissionTimer> Timers => _timers;

    /// <summary>Dialogue lines queued by the script, oldest first (M8-05; saved since S67 PT-72).</summary>
    public IReadOnlyList<MissionDialogue> Dialogue => _dialogue;

    /// <summary>The dialogue line on screen, or null. Decided once per tick by the host (S67 PT-72), so a loaded game resumes it.</summary>
    public MissionDialogue? CurrentDialogue => DialogueCursor.CurrentOf(_dialogue, _cursor.ShownSeq);

    /// <summary>The latest camera hint (output, M8-05); <see cref="MissionCameraHint.Seq"/> 0 = none.</summary>
    public MissionCameraHint CameraHint => _cameraHint;

    /// <summary>What the script asked the built-in AI of this player to do (D-051: read by the AI on its next decision, never written by it).</summary>
    /// <inheritdoc />
    public bool IsScriptOnly(byte player) => player < Def.Players.Count && Def.Players[player].Role == "neutral";

    /// <summary>S67 (D-419): the key of an actor in the held set.</summary>
    internal static ulong HeldKey(ActorKind kind, EntityId id) => ((ulong)(byte)kind << 32) | ((ulong)id.Index << 16) | id.Generation;

    /// <summary>S67 (D-419): true while the script owns the actor: it was placed by mission.toml, Actor.Create, Actor.CreateGroup or Reinforce (or tagged),
    /// and <c>AI.Release</c> has not handed it over. The built-in AI never sells a held building and never orders a held unit. Read-only; saved through
    /// the tags and the released list.</summary>
    public bool IsHeld(ActorKind kind, EntityId id) => _held.Count > 0 && _held.Contains(HeldKey(kind, id));

    private void RebuildHeld()
    {
        _held.Clear();
        foreach (var t in _tags) _held.Add(HeldKey(t.Value.Kind, t.Value.Id));
        foreach (ulong k in _released) _held.Remove(k);
    }

    /// <summary>Hands the actor behind <paramref name="tag"/> to the AI. False when the tag is unknown or already released.</summary>
    private bool ReleaseTag(string tag)
    {
        if (!TryTag(tag, out ActorRef r)) return false;
        ulong key = HeldKey(r.Kind, r.Id);
        if (!_held.Remove(key)) return false;
        int at = _released.BinarySearch(key);
        if (at < 0) _released.Insert(~at, key);
        return true;
    }

    public AiHookState AiHookOf(int player) => player >= 0 && player < _aiHooks.Length ? _aiHooks[player] : AiHookState.None;

    /// <summary>S73: the latest AI.Wave calls of one player since the last AI.Clear, oldest first.</summary>
    public IReadOnlyList<AiWaveCall> AiWavesOf(int player) => player >= 0 && player < _aiWaves.Length ? _aiWaves[player] : Array.Empty<AiWaveCall>();

    /// <summary>Display text for an objective or timer label: the locale text when the label is a key in the mission's locale, else the label
    /// itself (s12). Display only; the hashed state keeps the label as written.</summary>
    public string Label(string text) => Def.Locale.Contains(text) ? Def.Locale.Resolve(text) : text;

    /// <summary>The objectives the HUD should list (hidden ones left out).</summary>
    public IEnumerable<MissionObjective> VisibleObjectives => _objectives.Where(static o => !o.Hidden);

    /// <summary>
    /// S67 W3 (#45): the objectives the HUD lists, as they read once the mission is over. While the mission runs this is
    /// <see cref="VisibleObjectives"/>. After <c>Mission.Lose</c> every objective still Active shows Failed (nothing was finished); after
    /// <c>Mission.Win</c> every optional (non-primary) objective still Active shows Failed (a missed bonus). Display only: the stored
    /// statuses, saves and hashes are unchanged, and the defeat text still names only what the script itself failed.
    /// </summary>
    public IEnumerable<MissionObjective> VisibleObjectivesClosed =>
        VisibleObjectives.Select(o => o.Status == ObjectiveStatus.Active && _outcome != MissionOutcome.None
            && (_outcome == MissionOutcome.Lost || !o.Primary) ? o with { Status = ObjectiveStatus.Failed } : o);

    /// <summary>Whether the script has called Mission.Win or Mission.Lose.</summary>
    public MissionOutcome Outcome => _outcome;

    /// <summary>Script errors so far (tick and message). Empty means the script ran cleanly.</summary>
    public IReadOnlyList<string> Errors => _errors;

    /// <summary>Lines the script printed with print() (debug aid, not state).</summary>
    public IReadOnlyList<string> PrintLog => _printLog;

    /// <summary>True after a fatal script problem (the state table could not be saved); callbacks no longer run.</summary>
    public bool Halted => _halted;

    /// <summary>Number of live triggers (for tests and tools).</summary>
    public int TriggerCount => _triggers.Count;

    /// <summary>
    /// Places the mission's pre-placed actors (mission.toml <c>[[actors]]</c>) and sets starting cash. Call once on a new game, after
    /// constructing the Simulation and before its first Step; the placements go into the sim's setup log. Not for a loaded game.
    /// </summary>
    public void PlaceInitialActors(Simulation sim)
    {
        ArgumentNullException.ThrowIfNull(sim);
        foreach (MissionPlayer p in Def.Players)
            if (!sim.Players.IsNeutral((byte)p.Slot)) sim.Players.Cash[p.Slot] = p.Cash;
        foreach (MissionActor a in Def.Actors)
            SpawnActor(sim, a.Type, a.Player, a.Cell, a.Tag.Length > 0 ? a.Tag : null);
    }

    /// <inheritdoc />
    public void OnSetup(Simulation sim)
    {
        _sim = sim;
        _rng = sim.Setup.Seed ^ 0xD1B54A32D192ED03UL;
        sim.UnlockFilter = IsTypeAllowed;
        _callbackDepth = 0;   // the main chunk runs with the API locked
        _budget.Reset();
        try { _script.DoString(_source, null, Def.Id + "/" + Def.ScriptFile); }
        catch (InterpreterException e) { throw new InvalidOperationException("mission script failed to load: " + (e.DecoratedMessage ?? e.Message), e); }
    }

    /// <inheritdoc />
    public void OnTick(Simulation sim)
    {
        if (_halted) return;
        _sim = sim;
        _callbacksThisTick = 0;
        int tick = sim.Tick;

        if (!_initDone)
        {
            _initDone = true;
            DynValue init = _script.Globals.Get("OnInit");
            if (init.Type == DataType.Function) Invoke("OnInit", init);
        }

        RunArrivals(sim);   // M8-04: queued Reinforce.Delayed / Reinforce.Transport work
        _cursor.Advance(_dialogue, tick);   // S67 PT-72: which queued line is on screen
        TrackActorTargets(sim);   // M11-30: tag targets remember the last cell their actor was seen on

        int count = _triggers.Count;   // triggers added by callbacks start next tick
        for (int i = 0; i < count && !_halted; i++)
        {
            TriggerRecord t = _triggers[i];
            if (t.Done) continue;
            if (t.Kind == TriggerKind.SuperweaponFired) { FireSuperweaponShots(t, sim); continue; }   // S45 C-05: repeating, once per shot
            if (!ShouldFire(t, sim, tick)) continue;
            if (t.Kind == TriggerKind.Every) t.Next = tick + Math.Max(1, t.A);
            else t.Done = true;
            Invoke(t.Fn, _script.Globals.Get(t.Fn));
        }

        _triggers.RemoveAll(static t => t.Done);
        RunTimers(tick);   // M8-03
        if (_callbacksThisTick > 0 && !_halted) ValidateState();
    }

    private bool ShouldFire(TriggerRecord t, Simulation sim, int tick)
    {
        switch (t.Kind)
        {
            case TriggerKind.After:
            case TriggerKind.Every:
                return tick >= t.Next;
            case TriggerKind.Enter:
                return Def.ZoneNamed(t.Name) is { } z && AnyMobileInZone(sim, (byte)t.A, z);
            case TriggerKind.Destroyed:
                return !(TryTag(t.Name, out ActorRef r) && IsStanding(sim, r));
            case TriggerKind.AllDestroyed:
                return CountAlive(sim, (byte)t.A, -1, null) == 0;
            default:
                return ShouldFireArea(t, sim);   // M8-03: Leave, Hold, Seen, Idle
        }
    }

    /// <summary>
    /// M8-17: an actor that is resolvable and still has health. The sim removes a dead actor (and may end the game) in RunCleanup, AFTER
    /// the trigger phase of the tick it died on; counting health 0 as gone lets OnDestroyed fire on that same tick, like OnAllDestroyed.
    /// S18 MIS-03: <c>Actor.Alive</c>, <c>Actor.Cell</c> and the objective marker (<see cref="TryObjectiveCell"/>) use the same rule, so inside a
    /// dying actor's own OnDestroyed callback it already reads as gone.
    /// </summary>
    private static bool IsStanding(Simulation sim, ActorRef r)
    {
        if (!sim.TryResolve(r)) return false;
        int i = r.Id.Index;
        return r.Kind switch
        {
            ActorKind.Vehicle => sim.Units.Health[i] > 0,
            ActorKind.Infantry => sim.Infantry.Health[i] > 0,
            ActorKind.Building => sim.Buildings.Health[i] > 0,
            _ => true,
        };
    }

    /// <summary>S45 C-05: calls the trigger's function once for each superweapon shot of its player accepted by the sim this tick, in command order.</summary>
    private void FireSuperweaponShots(TriggerRecord t, Simulation sim)
    {
        IReadOnlyList<SuperweaponShot> shots = sim.SuperweaponShots;
        for (int n = 0; n < shots.Count && !_halted; n++)
        {
            SuperweaponShot shot = shots[n];
            if (shot.Player != t.A) continue;
            string tag = "";
            for (int k = 0; k < _tags.Count; k++) if (_tags[k].Value == shot.Building) { tag = _tags[k].Key; break; }
            Invoke(t.Fn, _script.Globals.Get(t.Fn), DynValue.NewNumber(shot.Player), DynValue.NewString(tag), CellTable(shot.Cell));
        }
    }

    private void Invoke(string name, DynValue fn, params DynValue[] args)
    {
        _callbackDepth++;
        _callbacksThisTick++;
        _budget.Reset();
        try
        {
            if (fn.Type != DataType.Function) throw new ScriptRuntimeException("callback '" + name + "' is not a global function");
            _script.Call(fn, args);
        }
        catch (InterpreterException e) { AddError(name + ": " + (e.DecoratedMessage ?? e.Message)); }
        catch (Exception e) when (e is not OutOfMemoryException) { AddError(name + ": " + e.Message); }
        finally { _callbackDepth--; }
    }

    private void AddError(string text)
    {
        if (_errors.Count < MaxErrors) _errors.Add("tick " + (_sim?.Tick ?? 0) + ": " + text);
    }

    private void ValidateState()
    {
        try
        {
            using var sink = new BinaryWriter(Stream.Null, Encoding.UTF8, leaveOpen: true);
            if (_script.Globals.Get("state").Type == DataType.Table) LuaStateCodec.Write(sink, _script.Globals.Get("state").Table, strict: true);
            else throw new ScriptRuntimeException("'state' must stay a table");
        }
        catch (InterpreterException e)
        {
            AddError((e.DecoratedMessage ?? e.Message) + " (script halted)");
            _halted = true;
        }
    }

    private static ulong HashSource(string s) => XxHash64.HashToUInt64(Encoding.UTF8.GetBytes(s));

    /// <summary>Next value of the script's own generator (SplitMix64, Random.Next); not the sim RNG.</summary>
    private ulong NextRandom()
    {
        _rng += 0x9E3779B97F4A7C15UL;
        ulong z = _rng;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    // ---- unlock gate (Simulation.UnlockFilter) ----

    private bool IsTypeAllowed(byte player, ProductionCategory category, int typeIndex)
    {
        if (player >= _restricted.Length || !_restricted[player]) return true;
        SimRules rules = _sim!.Setup.Rules;
        string? id = category switch   // S18 MIS-04: aircraft are vehicle entries (M4-04), so Aircraft reads the vehicle list too
        {
            ProductionCategory.Infantry => typeIndex >= 0 && typeIndex < (rules.Infantry?.Count ?? 0) ? rules.Infantry![typeIndex].Id : null,
            ProductionCategory.Vehicle or ProductionCategory.Aircraft => typeIndex >= 0 && typeIndex < rules.Vehicles.Count ? rules.Vehicles[typeIndex].Id : null,
            ProductionCategory.Structure or ProductionCategory.Defence =>
                typeIndex >= 0 && typeIndex < (rules.Buildings?.Count ?? 0) ? rules.Buildings![typeIndex].Id : null,
            ProductionCategory.Upgrade => typeIndex >= 0 && typeIndex < rules.Upgrades.Count ? rules.Upgrades[typeIndex].Id : null,   // Q-94
            _ => null,
        };
        return id != null && _granted[player].Contains(id);
    }

    // ---- state part ----

    internal void WriteState(BinaryWriter w)
    {
        // Each version appends to the one before, and each is written only when its state is in use, so older layouts keep their bytes.
        bool v9 = HasWaveList();                                // S73 AI wave list
        bool v8 = v9 || _dialogue.Count > 0 || _cursor.NextSeq > 0 || _dialogueSeq > 0;   // S67 PT-72 dialogue queue
        bool v7 = v8 || _released.Count > 0;                    // S67 D-419 released actors
        bool v6 = v7 || _choices.Length > 0;                    // S54 C-03 campaign choices
        bool v5 = v6 || HasObjectiveTarget();                   // M11-05 objective targets
        bool v4 = v5 || _arrivals.Count > 0;                    // M8-04 arrivals
        bool v3 = v4 || _difficulty != DefaultDifficulty;       // M8-03 difficulty tier
        bool v2 = v3 || HasVersion2State();
        w.Write(v9 ? WaveListFormatVersion : v8 ? DialogueFormatVersion : v7 ? ReleasedFormatVersion : v6 ? ChoicesFormatVersion : v5 ? TargetsFormatVersion : v4 ? ArrivalsFormatVersion : v3 ? TierFormatVersion : v2 ? FormatVersion : BaseFormatVersion);
        w.Write(SourceHash);
        w.Write(_initDone); w.Write(_halted); w.Write((byte)_outcome);
        w.Write(_rng); w.Write(_counter); w.Write(_messageSeq);

        w.Write(_tags.Count);
        foreach (var tag in _tags) { w.Write(tag.Key); w.Write((byte)tag.Value.Kind); w.Write(tag.Value.Id.Index); w.Write(tag.Value.Id.Generation); }

        w.Write(_triggers.Count);
        foreach (TriggerRecord t in _triggers) { w.Write((byte)t.Kind); w.Write(t.A); w.Write(t.Name); w.Write(t.Fn); w.Write(t.Next); w.Write(t.Done); }

        w.Write(_objectives.Count);
        foreach (MissionObjective o in _objectives) { w.Write(o.Id); w.Write(o.Text); w.Write(o.Primary); w.Write((byte)o.Status); }

        w.Write(_messages.Count);
        foreach (MissionMessage m in _messages) { w.Write(m.Seq); w.Write(m.Tick); w.Write(m.Text); }

        w.Write(_restricted.Length);
        for (int p = 0; p < _restricted.Length; p++)
        {
            w.Write(_restricted[p]);
            w.Write(_granted[p].Count);
            foreach (string id in _granted[p]) w.Write(id);
        }

        DynValue state = _script.Globals.Get("state");
        LuaStateCodec.Write(w, state.Type == DataType.Table ? state.Table : new Table(_script), strict: false);

        if (!v2) return;
        // ---- version 2 tail (M8-02); append only ----
        w.Write(_timers.Count);
        foreach (MissionTimer t in _timers) { w.Write(t.Id); w.Write(t.Text); w.Write(t.EndTick); w.Write(t.Fn); w.Write(t.Paused); }
        foreach (MissionObjective o in _objectives) w.Write(o.Hidden);          // count known from the objectives above
        foreach (TriggerRecord t in _triggers) { w.Write(t.B); w.Write(t.Counter); }   // count known from the triggers above
        foreach (AiHookState h in _aiHooks) { w.Write(h.AttackZone); w.Write(h.DefendZone); w.Write(h.Tier); w.Write(h.WaveSeq); w.Write(h.WaveId); w.Write(h.WaveZone); }
        if (v3) w.Write(_difficulty);   // ---- version 3 tail (M8-03) ----
        if (v4) WriteArrivals(w);       // ---- version 4 tail (M8-04) ----
        if (v5) foreach (MissionObjective o in _objectives) { w.Write((byte)o.Target.Kind); w.Write(o.Target.Name ?? ""); w.Write(o.Target.X); w.Write(o.Target.Y); }   // ---- version 5 tail (M11-05) ----
        if (v6) { w.Write(_choices.Length); foreach (string c in _choices) w.Write(c); }   // ---- version 6 tail (S54 C-03) ----
        if (v7) { w.Write(_released.Count); foreach (ulong k in _released) w.Write(k); }   // ---- version 7 tail (S67 D-419) ----
        if (v8)   // ---- version 8 tail (S67 PT-72): the queue, its numbering and the line on screen ----
        {
            w.Write(_dialogueSeq); w.Write(_cursor.NextSeq); w.Write(_cursor.ShownSeq); w.Write(_cursor.Until);
            w.Write(_dialogue.Count);
            foreach (MissionDialogue d in _dialogue) { w.Write(d.Seq); w.Write(d.Tick); w.Write(d.Speaker); w.Write(d.Portrait); w.Write(d.Key); w.Write(d.Voice); }
        }
        if (v9)   // ---- version 9 tail (S73) ----
            foreach (List<AiWaveCall> waves in _aiWaves)
            {
                w.Write(waves.Count);
                foreach (AiWaveCall c in waves) { w.Write(c.Seq); w.Write(c.Id); w.Write(c.Zone); }
            }
    }

    private bool HasWaveList()
    {
        foreach (List<AiWaveCall> waves in _aiWaves) if (waves.Count > 1) return true;
        return false;
    }

    private bool HasObjectiveTarget()
    {
        foreach (MissionObjective o in _objectives) if (o.Target.IsSet) return true;
        return false;
    }

    private bool HasVersion2State()
    {
        if (_timers.Count > 0) return true;
        foreach (MissionObjective o in _objectives) if (o.Hidden) return true;
        foreach (TriggerRecord t in _triggers) if (t.B != 0 || t.Counter != 0) return true;
        foreach (AiHookState h in _aiHooks) if (h != AiHookState.None) return true;
        return false;
    }

    internal void ReadState(BinaryReader r)
    {
        int version = r.ReadInt32();
        if (version is not (BaseFormatVersion or FormatVersion or TierFormatVersion or ArrivalsFormatVersion or TargetsFormatVersion or ChoicesFormatVersion or ReleasedFormatVersion or DialogueFormatVersion or WaveListFormatVersion)) throw new InvalidDataException("mission state: unsupported version");
        if (r.ReadUInt64() != SourceHash) throw new InvalidDataException("mission state: the save was made with a different mission script");
        _initDone = r.ReadBoolean(); _halted = r.ReadBoolean(); _outcome = (MissionOutcome)r.ReadByte();
        _rng = r.ReadUInt64(); _counter = r.ReadInt32(); _messageSeq = r.ReadInt32();

        _tags.Clear();
        for (int n = r.ReadInt32(), i = 0; i < n; i++)
        {
            string key = r.ReadString();
            var kind = (ActorKind)r.ReadByte();
            _tags.Add(new(key, new ActorRef(kind, new EntityId(r.ReadUInt16(), r.ReadUInt16()))));
        }

        _triggers.Clear();
        for (int n = r.ReadInt32(), i = 0; i < n; i++)
            _triggers.Add(new TriggerRecord { Kind = (TriggerKind)r.ReadByte(), A = r.ReadInt32(), Name = r.ReadString(), Fn = r.ReadString(), Next = r.ReadInt32(), Done = r.ReadBoolean() });

        _objectives.Clear();
        for (int n = r.ReadInt32(), i = 0; i < n; i++)
            _objectives.Add(new MissionObjective(r.ReadString(), r.ReadString(), r.ReadBoolean(), (ObjectiveStatus)r.ReadByte()));

        _messages.Clear();
        for (int n = r.ReadInt32(), i = 0; i < n; i++) _messages.Add(new MissionMessage(r.ReadInt32(), r.ReadInt32(), r.ReadString()));

        if (r.ReadInt32() != _restricted.Length) throw new InvalidDataException("mission state: player count mismatch");
        for (int p = 0; p < _restricted.Length; p++)
        {
            _restricted[p] = r.ReadBoolean();
            _granted[p].Clear();
            for (int n = r.ReadInt32(), i = 0; i < n; i++) _granted[p].Add(r.ReadString());
        }

        _script.Globals.Set("state", DynValue.NewTable(LuaStateCodec.Read(r, _script)));

        _timers.Clear();
        _arrivals.Clear();
        Array.Fill(_aiHooks, AiHookState.None);
        foreach (List<AiWaveCall> waves in _aiWaves) waves.Clear();
        _difficulty = DefaultDifficulty;
        _choices = Array.Empty<string>();
        _released.Clear();
        _dialogue.Clear();
        _dialogueSeq = 0;
        _cursor.Restore(0, 0, 0);
        RebuildHeld();
        if (version < FormatVersion) return;
        for (int n = r.ReadInt32(), i = 0; i < n; i++) _timers.Add(new MissionTimer(r.ReadString(), r.ReadString(), r.ReadInt32(), r.ReadString(), r.ReadBoolean()));
        for (int i = 0; i < _objectives.Count; i++) _objectives[i] = _objectives[i] with { Hidden = r.ReadBoolean() };
        foreach (TriggerRecord t in _triggers) { t.B = r.ReadInt32(); t.Counter = r.ReadInt32(); }
        for (int p = 0; p < _aiHooks.Length; p++) _aiHooks[p] = new AiHookState(r.ReadString(), r.ReadString(), r.ReadInt32(), r.ReadInt32(), r.ReadString(), r.ReadString());
        for (int p = 0; p < _aiHooks.Length; p++)   // S73: without the version 9 tail the list is at most the latest wave
            if (_aiHooks[p] is { WaveSeq: > 0, WaveZone.Length: > 0 } h) _aiWaves[p].Add(new AiWaveCall(h.WaveSeq, h.WaveId, h.WaveZone));
        if (version >= TierFormatVersion) _difficulty = r.ReadInt32();
        if (version >= ArrivalsFormatVersion) ReadArrivals(r);   // M8-04
        if (version >= TargetsFormatVersion)
            for (int i = 0; i < _objectives.Count; i++)
                _objectives[i] = _objectives[i] with { Target = new ObjectiveTarget((ObjectiveTargetKind)r.ReadByte(), r.ReadString(), r.ReadInt32(), r.ReadInt32()) };   // M11-05
        if (version >= ChoicesFormatVersion)
        {
            var list = new string[r.ReadInt32()];
            for (int i = 0; i < list.Length; i++) list[i] = r.ReadString();
            _choices = list;   // S54 C-03
        }
        if (version >= ReleasedFormatVersion)
        {
            for (int n = r.ReadInt32(), i = 0; i < n; i++) _released.Add(r.ReadUInt64());
            RebuildHeld();   // S67 D-419
        }
        if (version >= DialogueFormatVersion)
        {
            _dialogueSeq = r.ReadInt32();
            int next = r.ReadInt32(), shown = r.ReadInt32(), until = r.ReadInt32();
            _dialogue.Clear();
            for (int n = r.ReadInt32(), i = 0; i < n; i++)
            {
                int seq = r.ReadInt32(), tick = r.ReadInt32();
                string speaker = r.ReadString(), portrait = r.ReadString(), key = r.ReadString(), voice = r.ReadString();
                _dialogue.Add(new MissionDialogue(seq, tick, speaker, portrait, key, Def.Locale.Resolve(key), voice));   // PT-72: text from the locale file
            }
            _cursor.Restore(next, shown, until);
        }
        if (version >= WaveListFormatVersion)   // S73
            foreach (List<AiWaveCall> waves in _aiWaves)
            {
                waves.Clear();
                for (int n = r.ReadInt32(), i = 0; i < n; i++) waves.Add(new AiWaveCall(r.ReadInt32(), r.ReadString(), r.ReadString()));
            }
    }
}
