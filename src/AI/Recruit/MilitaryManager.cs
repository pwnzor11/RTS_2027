// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI.Recruit;

/// <summary>
/// Army control for the Recruit tier. A wave launches when the army reaches the wave's attack threshold (profile threshold
/// plus seeded variation), or (slowly) when a seeded interval of about <see cref="WaveIntervalTicks"/> has passed since the
/// last wave and at least <see cref="MinWave"/> units exist. A wave is a roster: the units that existed at launch (units built
/// later wait at the rally cell for the next wave). The roster first gathers at a staging cell <see cref="StageDistanceCells"/>
/// short of the target so slow infantry and fast tanks arrive together; once most of it is there (or
/// <see cref="StageTimeoutTicks"/> have passed) every idle member attack-moves to the nearest known enemy building, else
/// scouts the places an enemy base can be (the mirror of our start first; fog-honest: the target only changes once we have
/// looked at it). The wave ends when the roster has shrunk to a few units. Defence: if one of our buildings lost health since
/// the last decision, idle units that are not in a wave attack-move to the nearest visible enemy near it. Idle units otherwise
/// gather at the rally cell.
/// </summary>
internal sealed class MilitaryManager
{
    /// <summary>Base ticks between wave launches that are triggered by time rather than army size.</summary>
    public const int WaveIntervalTicks = 3000;
    /// <summary>Smallest army a timed wave will send.</summary>
    public const int MinWave = 8;
    /// <summary>Seeded variation (Recruit only). Each game the AI draws a patience <c>bias</c> of 0..<see cref="MaxBias"/> extra
    /// units that every wave of that game waits for, so two Recruits in one game rarely send equal forces; each wave's army-size
    /// trigger is the profile threshold plus the bias plus up to <see cref="ThresholdJitter"/> - 1 (minus 1), and its timed
    /// trigger comes <see cref="IntervalJitter"/> ticks later at most (plus 200 per bias point).</summary>
    public const int MaxBias = 3, ThresholdJitter = 3, IntervalJitter = 1000;
    /// <summary>Distance (cells) of the staging cell from the target, toward our base.</summary>
    public const int StageDistanceCells = 16;
    /// <summary>Army size at which a side with no scraper left sends everything.</summary>
    public const int DesperateWave = 3;
    /// <summary>Longest a wave waits at the staging cell for stragglers.</summary>
    public const int StageTimeoutTicks = 1800;
    private const int ReissueDistanceCells = 2;
    private const int HomeRadiusCells = 7;
    private const int DefendRadiusCells = 14;
    private const int StageRadiusCells = 5;

    private enum Phase { Gather, Stage, Assault }

    /// <summary>Smallest wave that splits into two prongs.</summary>
    public const int MinProngArmy = 12;
    /// <summary>Cells apart two targets must be to count as separate prongs.</summary>
    public const int ProngSeparationCells = 10;
    /// <summary>Ticks after a called-off wave before the next may start.</summary>
    public const int RetreatCooldownTicks = 600;
    /// <summary>A wave is called off when its health is below (retreat percent + this) percent of its health at launch.</summary>
    public const int GroupRetreatMarginPct = 10;

    private int _threshold;

    /// <summary>M7-10: extra units every army-size trigger waits for (the Expedition has few, dear units and must not trade them freely).</summary>
    public int ThresholdBonus { get; set; }
    private AiRandom? _rng;
    private int _nextThreshold, _nextInterval = WaveIntervalTicks, _bias;
    private readonly Dictionary<ulong, int> _lastHealth = new();
    private readonly HashSet<ulong> _roster = new();
    private readonly List<CellCoord> _scoutRoute = new();
    private int _scoutIdx;
    private Phase _phase = Phase.Gather;
    private int _lastWave, _stageSince, _launchSize;
    private CellCoord _stage, _stageB;
    private readonly HashSet<ulong> _squadB = new();
    private bool _prong, _aheadWave;
    private long _launchHealth;
    private int _cooldownUntil;
    // M4-12: target player (2-4 players), re-chosen every TargetReviewTicks; -1 = none known
    private int _targetPlayer = -1, _targetSince = int.MinValue;
    private int _player;
    private CellCoord _home;
    private readonly List<ViewActor> _targetBuildings = new();
    private readonly int[] _knownCount = new int[16];
    private readonly long[] _knownDist = new long[16];

    /// <summary>M4-12: ticks between re-choosing the enemy player waves go for (design 08 §2: 30 s).</summary>
    public const int TargetReviewTicks = 600;   // (tune)
    /// <summary>M4-12: a wave in Assault that has not destroyed anything for this long is ended (its members then join the next one).</summary>
    public const int StaleAssaultTicks = 2400;   // (tune)

    /// <summary>M4-16: staging distance (cells short of the target) while the army is clearly ahead of the known enemy army.</summary>
    public const int AheadStageCells = 6;   // (tune) M4-16 (was 16 for every wave)
    /// <summary>M4-16: longest an ahead wave waits at its staging cell.</summary>
    public const int AheadStageTimeoutTicks = 600;   // (tune) M4-16 (was 1800)
    /// <summary>M4-16: map width (cells) from which the regroup threshold is shortened.</summary>
    public const int LargeMapCells = 80;   // (tune) M4-16
    /// <summary>M4-16: percent of the next wave's threshold the idle units at home must reach to regroup on a large map.</summary>
    public const int LargeMapRegroupPct = 60;   // (tune) M4-16
    /// <summary>M4-16: ticks between target reviews with 3-4 players (after a kill the next victim is chosen sooner).</summary>
    public const int MultiTargetReviewTicks = 300;   // (tune) M4-16 (was 600)
    /// <summary>M4-16: weight of a known building in the target score with several candidates (distance cells count 4); weakest-first.</summary>
    public const int CountWeight = 3;   // (tune) M4-16 (was 1)

    /// <summary>M5-02: the commander's directive as knob values, set by the AI each decision (<see cref="DirectiveBias.Plain"/> = no directive).</summary>
    public DirectiveBias Bias { get; set; } = DirectiveBias.Plain;

    /// <summary>M8-06 (AI.Attack): every wave goes to this cell until cleared (null = the usual goals). Set by the AI each decision.</summary>
    public CellCoord? HookAttack { get; set; }

    /// <summary>M8-06 (AI.Defend): while true no new wave launches (the army stays home to defend). Set by the AI each decision.</summary>
    public bool HookHold { get; set; }

    private bool _hookForce, _hookWaveActive;
    private CellCoord _hookForceCell, _hookWaveCell;

    /// <summary>M8-06 (AI.Wave): asks for one wave at <paramref name="cell"/>, launched at the next Gather decision with whatever army exists,
    /// ignoring the strength gate, thresholds, timers, cooldown, home guard and holds once. A request made while a wave is out waits for it to end.</summary>
    public void RequestWave(CellCoord cell) { _hookForce = true; _hookForceCell = cell; }

    /// <summary>S73: drops a requested wave that has not launched yet (AI.Clear).</summary>
    public void CancelRequest() => _hookForce = false;

    /// <summary>S73: fewest idle units at home that leave as a second scripted group.</summary>
    public const int FlankMinUnits = 4;   // (tune)
    /// <summary>S73: ticks after which the second group's survivors rejoin the army.</summary>
    public const int FlankTicks = 3600;   // (tune)

    /// <summary>S73: the zone of the next scripted wave while the previous one is still out (set each decision, not saved).</summary>
    public CellCoord? FlankOffer { get; set; }

    private readonly HashSet<ulong> _flank = new();
    private CellCoord _flankCell;
    private int _flankUntil;
    private bool _flankLaunched;

    /// <summary>S73: true once after <see cref="FlankOffer"/> was taken up.</summary>
    public bool TakeFlankLaunched() { bool v = _flankLaunched; _flankLaunched = false; return v; }

    /// <summary>S73: true while a second group is out (decides whether a save carries it).</summary>
    internal bool FlankDirty => _flank.Count > 0;

    /// <summary>S73: takes the second group out of the army list; its survivors rejoin when its time is up.</summary>
    public void DetachFlank(RecruitKnowledge k)
    {
        if (_flank.Count == 0) return;
        if (k.View.Tick >= _flankUntil) { _flank.Clear(); return; }
        var alive = new HashSet<ulong>();
        for (int i = k.Army.Count - 1; i >= 0; i--)
        {
            ViewActor a = k.Army[i];
            if (!_flank.Contains(Key(a))) continue;
            alive.Add(Key(a));
            k.Army.RemoveAt(i);
            k.Detached.Add(a);
        }
        _flank.IntersectWith(alive);
    }

    /// <summary>
    /// S73: a second scripted wave for another zone does not have to wait for the first: enough idle units outside the wave leave as their
    /// own group. Else it stays pending and is served when the wave has ended.
    /// </summary>
    private void Flank(RecruitKnowledge k, ICommandSink sink, bool attacked)
    {
        if (!attacked && FlankOffer is CellCoord cell && _flank.Count == 0 && _hookWaveActive && !_hookForce && _phase != Phase.Gather && cell != _hookWaveCell)
        {
            bool Free(ViewActor a) => a.Idle && !a.Underground && !_roster.Contains(Key(a));
            int free = 0;
            foreach (ViewActor a in k.Army) if (Free(a)) free++;
            if (free >= FlankMinUnits)
            {
                foreach (ViewActor a in k.Army) if (Free(a)) _flank.Add(Key(a));
                _flankCell = cell;
                _flankUntil = k.View.Tick + FlankTicks;
                _flankLaunched = true;
                Waves++;
                DetachFlank(k);
            }
        }
        FlankOffer = null;
        foreach (ViewActor a in k.Detached)
            if (a.Idle && _flank.Contains(Key(a)) && Chebyshev(a.Cell, _flankCell) > ReissueDistanceCells) sink.Issue(CommandKind.AttackMove, a.Id, a.Kind, _flankCell);
    }

    /// <summary>S73: writes the second group.</summary>
    internal void SnapshotFlank(BinaryWriter w)
    {
        AiSnapshot.WriteKeys(w, _flank);
        AiSnapshot.WriteCell(w, _flankCell);
        w.Write(_flankUntil);
    }

    /// <summary>S73: reads what <see cref="SnapshotFlank"/> wrote.</summary>
    internal void RestoreFlank(BinaryReader r)
    {
        AiSnapshot.ReadKeys(r, _flank);
        _flankCell = AiSnapshot.ReadCell(r);
        _flankUntil = r.ReadInt32();
    }

    /// <summary>True when hook memory differs from a fresh manager (decides whether a save carries it).</summary>
    internal bool HookDirty => _hookForce || _hookWaveActive;

    /// <summary>S24 (M5-12): the commander's standing orders (set by the AI each decision; null or empty = none, the manager behaves as before).</summary>
    public IReadOnlyList<CommanderOrder>? Orders { get; set; }

    // S24: per slot, the IssuedTick of the AttackAt order whose wave was already launched (-1 = none). Long-lived: saved with the order block.
    private readonly int[] _attackDone = { -1, -1, -1, -1 };
    private bool _orderHold;

    /// <summary>S24: true when an order memory differs from a fresh manager (decides whether a save carries the order block).</summary>
    internal bool OrdersDirty => _attackDone[0] >= 0 || _attackDone[1] >= 0 || _attackDone[2] >= 0 || _attackDone[3] >= 0;

    /// <summary>S24: the cell of the first standing HoldCell order, or null.</summary>
    internal static CellCoord? HoldCellOf(IReadOnlyList<CommanderOrder>? orders)
    {
        if (orders is null) return null;
        for (int i = 0; i < orders.Count; i++)
            if (orders[i].Kind == CommanderOrderKind.HoldCell && orders[i].Cell.X >= 0) return orders[i].Cell;
        return null;
    }

    /// <summary>
    /// S24 (M5-12): AttackAt: while the order is pending the army only gathers (no timed or threshold waves); once the due tick has come and the own army value
    /// covers Amount, one wave goes to the cell (<see cref="RequestWave"/>) and the slot is done until a new IssuedTick. HoldCell: no waves; idle army
    /// units walk to the cell (the production rally is moved there by the AI) and defend it until the order is cleared.
    /// </summary>
    private void ApplyOrders(RecruitKnowledge k, ICommandSink sink, int n)
    {
        _orderHold = false;
        IReadOnlyList<CommanderOrder>? orders = Orders;
        if (orders is null || orders.Count == 0) return;
        int tick = k.View.Tick;
        for (int slot = 0; slot < orders.Count && slot < _attackDone.Length; slot++)
        {
            CommanderOrder o = orders[slot];
            if (o.Kind == CommanderOrderKind.AttackAt)
            {
                if (_attackDone[slot] == o.IssuedTick || o.Cell.X < 0) continue;
                _orderHold = true;
                if (tick >= o.DueTick && OwnValue >= o.Amount && n >= 1 && _phase == Phase.Gather && !_hookForce)
                {
                    RequestWave(o.Cell);
                    _attackDone[slot] = o.IssuedTick;
                    _orderHold = false;
                }
            }
            else if (o.Kind == CommanderOrderKind.HoldCell && o.Cell.X >= 0)
            {
                _orderHold = DirectiveGuard.HoldBlocksWaves;
                if (_phase != Phase.Gather) continue;
                foreach (ViewActor a in k.Army)
                    if (a.Idle && Chebyshev(a.Cell, o.Cell) > HoldRadiusCells) sink.Issue(CommandKind.AttackMove, a.Id, a.Kind, o.Cell);
            }
            else if (_attackDone[slot] >= 0) _attackDone[slot] = -1;   // the slot now holds something else (or nothing): forget the old launch
        }
    }

    /// <summary>S24: cells from a held cell at which an idle army unit counts as in place.</summary>
    public const int HoldRadiusCells = 5;   // (tune)

    /// <summary>M7-10: while true no new wave launches (the Expedition's withdraw: the army stays at the beachhead).</summary>
    public bool Hold { get; set; }

    /// <summary>M7-10: calls off the wave on the march at once (every member goes to <paramref name="rally"/>) and starts the retreat cooldown. False when no wave was out.</summary>
    public bool AbortWave(RecruitKnowledge k, ICommandSink sink, CellCoord rally)
    {
        if (_phase == Phase.Gather) return false;
        foreach (ViewActor a in k.Army)
            if (_roster.Contains(Key(a))) sink.Issue(CommandKind.Move, a.Id, a.Kind, rally);
        _roster.Clear(); _squadB.Clear();
        _phase = Phase.Gather;
        _prong = false;
        _cooldownUntil = k.View.Tick + RetreatCooldownTicks;
        return true;
    }

    /// <summary>M4-16: set by the AI each decision: our army is clearly bigger than the enemy army seen lately (stage closer, hit production first).</summary>
    public bool Ahead { get; set; }

    /// <summary>M4-16 round 4: credit value of our army and of the biggest enemy army seen lately (set by the AI each decision).</summary>
    public int OwnValue { get; set; }
    public int EnemyValueSeen { get; set; }

    private int _mapWidth, _startCount;
    private int _launchValue, _required;

    // VET-6: rank-aware army values (design 14 section 6a). Peaks of the enemy army value seen at once, short and long window, with the
    // part that came from rank (bonus). While no rank is involved (veterancy off: bonus 0) the values the AI passes in are used unchanged.
    private int _eShortVal, _eShortBonus, _eShortTick = int.MinValue, _eLongVal, _eLongBonus, _eLongTick = int.MinValue;

    /// <summary>
    /// VET-6: adds the veterancy bonus (cost x 250 x rank / 1000 per unit) to <see cref="OwnValue"/>, <see cref="EnemyValueSeen"/> and
    /// <see cref="Ahead"/>. Does nothing while no ranked unit is in view, so rank 0 everywhere changes no decision.
    /// </summary>
    private void ApplyRankValues(RecruitKnowledge k)
    {
        var rules = k.Rules;
        int ownBase = 0, own = 0, enBase = 0, en = 0;
        foreach (ViewActor a in k.Own)
            if (a.IsMobile && !(a.Kind == ActorKind.Vehicle && rules.Vehicles[a.TypeIndex].HarvestCapacity > 0))
            { own += VeterancyValue.Of(rules, a); ownBase += VeterancyValue.Of(rules, a with { Rank = 0 }); }
        foreach (ViewActor e in k.Visible)
            if (e.Relation == Relation.Enemy && e.IsMobile && !(e.Kind == ActorKind.Vehicle && rules.Vehicles[e.TypeIndex].HarvestCapacity > 0))
            { en += VeterancyValue.Of(rules, e); enBase += VeterancyValue.Of(rules, e with { Rank = 0 }); }
        int now = k.View.Tick;
        int enBonus = en - enBase;
        if (en >= _eShortVal || now - _eShortTick > TierPlanner.EnemyValueMemoryTicks) { _eShortVal = en; _eShortBonus = enBonus; _eShortTick = now; }
        if (en >= _eLongVal || now - _eLongTick > TierPlanner.WaveGateMemoryTicks) { _eLongVal = en; _eLongBonus = enBonus; _eLongTick = now; }
        int ownBonus = own - ownBase;
        if (ownBonus == 0 && _eShortBonus == 0 && _eLongBonus == 0) return;
        OwnValue += ownBonus;
        EnemyValueSeen += _eLongBonus;
        // the planner's Ahead used unranked values: with ranks in play, decide it again from the ranked ones
        Ahead = k.Army.Count >= TierPlanner.AheadMinUnits && (long)(ownBase + ownBonus) * 100 >= (long)_eShortVal * (100 + TierPlanner.AheadMarginPct);
    }

    /// <summary>M4-16 round 4: a wave that lost most of its roster raises the army value the next one waits for.</summary>
    private void WaveFailed()
    {
        _required = WaveGate.Escalate(Options.Respond, _required, _launchValue);
        _failedWaves++;   // S15
    }

    /// <summary>S22 mop-up (runtime option <see cref="MilitaryOptions.Mopup"/>, tier 2+ with respond_to_attacks, never in missions): finishes a beaten enemy.
    /// Decisions are in <see cref="MopupPlan"/>; the memory (hold timer, threat timer, fog stamps) lives here and is saved with the manager.</summary>
    public bool MissionBot { get; set; }

    /// <summary>S22: true while the mop-up rules are in force for this AI.</summary>
    internal bool MopupOn => Options.Mopup && !MissionBot;   // s43 (A43-AI-02): MilitaryOptions.From already ties it to respond_to_attacks or tier 2+

    /// <summary>S14/S22: waves launched by the mop-up rule.</summary>
    public int Mopups { get; private set; }

    /// <summary>S22: tick since which the enemy has counted as beaten without a break (-1 = not beaten).</summary>
    private int _beatenSince = -1;

    /// <summary>S73 (M23-07, <c>finish_beaten</c>): a wave is not called home by its losses while the enemy counts as beaten. Directorate v Expedition on Glass Coast drew one
    /// game in six even at 60 000 ticks: the Expedition's 85 % health floor sent 40 waves home at the first shot of the last structure. Set each decision.</summary>
    public bool FinishBeaten { get; set; }
    /// <summary>S22: last tick a threat showed at home (own building hit, or an armed enemy unit near the base).</summary>
    private int _threatTick = int.MinValue / 2;
    /// <summary>S22: per 8-cell block of the map, the last tick (+1) at which any of it was in view (0 = never). Own memory: the view only knows shroud / fog / visible.</summary>
    private int[] _stamp = Array.Empty<int>();
    private int _stampW;
    /// <summary>S22: count of block refreshes (never seen or stale -> in view), and its value at the last progress check.</summary>
    private int _sweepFound, _sweepMark;

    /// <summary>S22: the enemy counts as beaten and the mop-up may sweep for the last buildings.</summary>
    internal bool Sweeping => MopupOn && _beatenSince >= 0;

    /// <summary>s30 <c>mopup_hunt</c> (set once at init from the faction's key, not saved): the mop-up also hunts a relocating base (see <see cref="MopupPlan.HuntHints"/>).</summary>
    public bool MopupHunt { get; set; }

    /// <summary>s30: the hunt is in force (the key is on and the mop-up rules are).</summary>
    private bool Hunting => MopupHunt && MopupOn;

    /// <summary>s30: per block (same grid as <see cref="_stamp"/>), non-zero once an enemy structure of the target player was seen in it. Saved with the hunt block.</summary>
    private byte[] _site = Array.Empty<byte>();
    /// <summary>s30: cell and tick (-1 = never) where a deployable enemy vehicle (packed rig, MCV-like) was last seen; peak value of such vehicles in view in the long window, and its tick. Saved with the hunt block.</summary>
    private CellCoord _huntCell;
    private int _huntTick = -1, _depVal, _depTick = int.MinValue;
    private bool _huntTouched;

    /// <summary>s30: true once the hunt has remembered anything (the AI save then carries the hunt block; other saves are unchanged).</summary>
    internal bool HuntDirty => _huntTouched;

    /// <summary>s30: the enemy army value the mop-up tests use: with the hunt, deployable vehicles (a packed Mother Rig is not an army) are taken out of it.</summary>
    private int EnemyForMopup => Hunting ? Math.Max(0, EnemyValueSeen - _depVal) : EnemyValueSeen;

    private static bool Deployable(RecruitKnowledge k, ViewActor e) =>
        e.Kind == ActorKind.Vehicle && k.Rules.Vehicles[e.TypeIndex] is { } v && (v.UnpacksInto >= 0 || v.DeploysInto >= 0);

    /// <summary>s30: the hints for the sweep (null without the hunt, so the sweep is unchanged).</summary>
    private MopupPlan.HuntHints? HuntHints(int tick) =>
        Hunting ? new MopupPlan.HuntHints(_site, _huntTick >= 0 && tick - _huntTick <= MopupPlan.ChaseTicks ? _huntCell : null) : null;

    private void UpdateMopup(RecruitKnowledge k, ViewActor? attacked, int armyCount)
    {
        if (!MopupOn) { _beatenSince = -1; return; }
        int tick = k.View.Tick;
        // fog memory
        int gw = (k.View.MapWidth + MopupPlan.BlockCells - 1) / MopupPlan.BlockCells, gh = (k.View.MapHeight + MopupPlan.BlockCells - 1) / MopupPlan.BlockCells;
        if (_stamp.Length != gw * gh) { _stamp = new int[gw * gh]; _stampW = gw; }
        bool hunt = Hunting;
        if (hunt && _site.Length != _stamp.Length) _site = new byte[_stamp.Length];
        for (int by = 0; by < gh; by++)
            for (int bx = 0; bx < gw; bx++)
            {
                var c = new CellCoord(bx * MopupPlan.BlockCells + MopupPlan.BlockCells / 2, by * MopupPlan.BlockCells + MopupPlan.BlockCells / 2);
                if (c.X >= k.View.MapWidth || c.Y >= k.View.MapHeight || !k.View.IsVisible(c)) continue;
                int i = by * gw + bx;
                if (MopupPlan.Stale(_stamp[i], tick, hunt)) _sweepFound++;
                _stamp[i] = tick + 1;
            }
        if (hunt)   // s30: where enemy structures stood (a relocating base comes back to them), and the deployable vehicles in view now
        {
            foreach (ViewActor b in _targetBuildings)
            {
                if (b.Cell.X >= k.View.MapWidth || b.Cell.Y >= k.View.MapHeight) continue;
                int bi = b.Cell.Y / MopupPlan.BlockCells * gw + b.Cell.X / MopupPlan.BlockCells;
                if (bi >= 0 && bi < _site.Length && _site[bi] == 0 && !k.Rules.Buildings[b.TypeIndex].Wall && !k.Rules.Buildings[b.TypeIndex].Gate) { _site[bi] = 1; _huntTouched = true; }
            }
            int dep = 0;
            foreach (ViewActor e in k.Visible)
                if (e.Relation == Relation.Enemy && Deployable(k, e)) { dep += VeterancyValue.Of(k.Rules, e); _huntCell = e.Cell; _huntTick = tick; _huntTouched = true; }
            if (dep >= _depVal || tick - _depTick > TierPlanner.WaveGateMemoryTicks) { _depVal = dep; _depTick = tick; }
        }
        // threats at home
        if (attacked is not null) _threatTick = tick;
        else
            foreach (ViewActor e in k.Visible)
                if (e.Relation == Relation.Enemy && e.IsMobile && Chebyshev(e.Cell, _home) <= MopupPlan.HomeThreatCells && !(e.Kind == ActorKind.Vehicle && k.Rules.Vehicles[e.TypeIndex].HarvestCapacity > 0))
                { _threatTick = tick; break; }
        // beaten
        if (tick >= MopupPlan.FromTick && MopupPlan.Beaten(OwnValue, EnemyForMopup, armyCount)) { if (_beatenSince < 0) _beatenSince = tick; }
        else _beatenSince = -1;
    }

    /// <summary>S22: a mop-up wave may leave now (the thresholds and the strength gate do not apply; siege hold, retreat cooldown and scripted holds still do).</summary>
    private bool MopupDue(int tick, int n, int guard) =>
        MopupOn && _beatenSince >= 0 && tick - _beatenSince >= MopupPlan.HoldTicks && tick - _threatTick >= MopupPlan.CalmTicks
        && n >= MopupPlan.MinUnits(EnemyForMopup) + guard && tick - _lastWave >= MopupPlan.GapTicks;   // s23 D-235 (B1): the same minimum as Beaten()

    // ---- s23 D-235 (B2): a wave that stands next to an enemy structure and attacks nothing is told to attack it ----
    private int _idleNearSince = -1;

    /// <summary>s23 D-235 (B2): waves that were given an explicit Attack on a structure after standing idle next to it.</summary>
    public int NearStalls { get; private set; }

    /// <summary>Ticks a wave must stand without a target within <see cref="NearStructureCells"/> of an enemy structure before it is ordered to attack it.</summary>
    public const int NearStallTicks = 1500;   // (tune) s23 D-235

    /// <summary>Cells (Chebyshev, from the wave's centre) within which a known enemy structure counts as "next to the wave".</summary>
    public const int NearStructureCells = 8;   // (tune) s23 D-235

    /// <summary>
    /// s23 D-235 (B2): true while the roster has had no target for <see cref="NearStallTicks"/> within <see cref="NearStructureCells"/> of a known
    /// enemy structure. The sim's AcquireTarget only takes buildings inside weapon range (D-219), so units that stopped a few cells short never fire.
    /// </summary>
    private bool NearStall(RecruitKnowledge k, List<ViewActor> known)
    {
        int tick = k.View.Tick;
        long x = 0, y = 0; int c = 0; bool fighting = false;
        foreach (ViewActor a in k.Army)
        {
            if (!_roster.Contains(Key(a)) || a.Underground) continue;
            if (!a.Target.IsNone) fighting = true;
            x += a.Position.X; y += a.Position.Y; c++;
        }
        bool near = false;
        if (c > 0 && !fighting && !_hookWaveActive)
        {
            near = SiegePlan.NearStructure(k.Rules, known, new CellCoord((int)(x / c / 256), (int)(y / c / 256)), NearStructureCells);
        }
        if (!near) { _idleNearSince = -1; return false; }
        if (_idleNearSince < 0) _idleNearSince = tick;
        return tick - _idleNearSince >= NearStallTicks;
    }

    // ---- S15 siege (Q-64, D-174): decisions in SiegePlan, memory here (saved at the end of Snapshot) ----
    private bool _siegeOn, _siegeWave, _siegeHave;
    private int _siegeNeed, _defRangeCells, _failedWaves;
    private EntityId _siegeId, _siegeIssued;
    private CellCoord _siegeCell;

    /// <summary>S15: waves launched in siege mode (the enemy base was defended).</summary>
    public int SiegeWaves { get; private set; }

    /// <summary>S15: decisions on which a wave was held back to gather a bigger army.</summary>
    public int SiegeHolds { get; private set; }

    /// <summary>S15: true while the wave on the march is a siege wave.</summary>
    public bool SiegeActive => _siegeWave && _phase != Phase.Gather;

    /// <summary>S15: the army value the next wave waits for (0 while the enemy base is not seen as defended).</summary>
    public int SiegeNeed => _siegeOn ? _siegeNeed : 0;

    /// <summary>S15: waits for a bigger army and picks the siege target. Known defences of the target player decide; tier 1 never sieges.</summary>
    private void AssessSiege(RecruitKnowledge k)
    {
        _siegeOn = false; _siegeNeed = 0;
        if (!Options.Respond || !SiegePlan.Enabled(Options.Tier) || _targetPlayer < 0) return;
        int v = SiegePlan.DefenceValue(k.Rules, _targetBuildings, out _defRangeCells);
        // the view shows only the defences the army has been close to: a base that already killed a wave counts as defended whatever is known
        if (v < SiegePlan.MinDefenceValue && !(_failedWaves > 0 && v > 0)) return;
        _siegeOn = true;
        _siegeNeed = SiegePlan.Need(Options.Tier, v);
    }

    /// <summary>S15: the building the siege wave attacks now. Sticks to the current one while it is known and not avoided, unless a vital structure
    /// no defence covers has come into reach and the current one is not vital.</summary>
    private ViewActor? SiegeTarget(RecruitKnowledge k, List<ViewActor> known)
    {
        int tick = k.View.Tick;
        SimRules rules = k.Rules;
        ViewActor? current = null;
        if (_siegeHave)
            foreach (ViewActor b in known)
                if (b.Id == _siegeId && !Avoided(b.Cell, tick)) { current = b; break; }
        long x = 0, y = 0; int c = 0;
        foreach (ViewActor a in k.Army)
            if (_roster.Contains(Key(a))) { x += a.Position.X; y += a.Position.Y; c++; }
        if (c == 0) foreach (ViewActor a in k.Army) { x += a.Position.X; y += a.Position.Y; c++; }
        CellCoord from = c == 0 ? _home : new CellCoord((int)(x / c / 256), (int)(y / c / 256));
        if (current is ViewActor cur && SiegePlan.IsVital(rules.Buildings[cur.TypeIndex])) return cur;
        ViewActor? pick = SiegePlan.PickTarget(rules, known, from, cell => Avoided(cell, tick));
        if (pick is ViewActor p)
        {
            bool better = current is null || (SiegePlan.IsVital(rules.Buildings[p.TypeIndex]) && SiegePlan.Cover(rules, known, p.Cell) == 0);
            if (better) { _siegeHave = true; _siegeId = p.Id; _siegeCell = p.Cell; return p; }
        }
        if (current is ViewActor keep) { _siegeCell = keep.Cell; return keep; }
        _siegeHave = false;
        return null;
    }

    // ---- s41 (M13-45): committed waves (keys wave_reinforce_ticks / wave_search, default off; with both off none of this runs) ----

    /// <summary>s41: the map is searched in an 8 x 8 grid of sectors.</summary>
    public const int SearchGrid = 8;
    /// <summary>s41: longest a searching wave works on one sector before it counts as visited (an unreachable cell).</summary>
    public const int SearchSectorTimeoutTicks = 1500;   // (tune)

    // Long-lived (saved in the wave block): tick of the next call-up (0 = none), bit set of visited sectors, the sector being searched (-1 = none), its cell and start tick.
    private int _callAt, _searchSector = -1, _searchSince;
    private ulong _secVisited;
    private CellCoord _searchCell;

    /// <summary>s41 (tests): wave phase (0 gather, 1 stage, 2 assault) and roster size.</summary>
    internal int PhaseNumber => (int)_phase;
    internal int RosterCount => _roster.Count;

    /// <summary>s41: idle units that joined a wave through the call-up.</summary>
    public int CalledUp { get; private set; }

    /// <summary>s41: sectors the current wave has visited (diagnostics and tests).</summary>
    internal int SectorsVisited => System.Numerics.BitOperations.PopCount(_secVisited);

    /// <summary>s41: the sector cell a searching wave is heading for, or null.</summary>
    internal CellCoord? SearchGoal => _searchSector >= 0 ? _searchCell : null;

    /// <summary>s41: true when the committed-wave memory differs from a fresh manager (decides whether a save carries it).</summary>
    internal bool WaveDirty => _callAt != 0 || _secVisited != 0 || _searchSector >= 0;

    /// <summary>s41 wave_reinforce_ticks: when the call-up is due, idle army units at the rally that are not in the wave (beyond the home guard) join its roster; the
    /// member loop then sends them to the wave's goal. Not while the base is under attack (those units are the defence).</summary>
    private void CallUp(RecruitKnowledge k, int tick, CellCoord rally, int guard)
    {
        if (_phase == Phase.Gather || _callAt == 0 || tick < _callAt || Options.WaveReinforceTicks <= 0) return;
        _callAt = tick + Options.WaveReinforceTicks;
        int kept = 0;
        foreach (ViewActor a in k.Army)
        {
            if (!a.Idle || a.Underground || _roster.Contains(Key(a)) || Chebyshev(a.Cell, rally) > HomeRadiusCells) continue;
            if (kept < guard) { kept++; continue; }
            _roster.Add(Key(a));
            _launchHealth += a.Health;
            _launchSize++;
            CalledUp++;
        }
    }

    private CellCoord? SectorCell(RecruitKnowledge k, int i)
    {
        var view = k.View;
        int sw = (view.MapWidth + SearchGrid - 1) / SearchGrid, sh = (view.MapHeight + SearchGrid - 1) / SearchGrid;
        int x0 = i % SearchGrid * sw, y0 = i / SearchGrid * sh;
        if (x0 >= view.MapWidth || y0 >= view.MapHeight) return null;
        int cx = Math.Min(view.MapWidth - 1, x0 + sw / 2), cy = Math.Min(view.MapHeight - 1, y0 + sh / 2);
        int reach = Math.Max(sw, sh) / 2;
        for (int r = 0; r <= reach; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    int x = cx + dx, y = cy + dy;
                    if (x < 0 || y < 0 || x >= view.MapWidth || y >= view.MapHeight) continue;
                    var c = new CellCoord(x, y);
                    if (view.IsPassable(c, Locomotion.Tracked)) return c;
                }
        return null;
    }

    /// <summary>s41 wave_search: while a wave in assault knows no enemy (no known building of the target, no enemy in view) it heads for the nearest sector it has not
    /// visited (distance from the wave's centre, ties by sector index); a sector counts as visited once its centre has been in view (or after
    /// <see cref="SearchSectorTimeoutTicks"/>). With every sector visited, or an enemy in view, <see cref="_searchSector"/> is -1 and the old rules decide.</summary>
    private void UpdateSearch(RecruitKnowledge k, int tick, List<ViewActor> known)
    {
        if (!Options.WaveSearch || _phase != Phase.Assault || known.Count > 0 || Sweeping || _hookWaveActive || HookAttack is not null) { _searchSector = -1; return; }
        foreach (ViewActor e in k.Visible)
            if (e.Relation == Relation.Enemy) { _searchSector = -1; return; }
        var view = k.View;
        int sw = (view.MapWidth + SearchGrid - 1) / SearchGrid, sh = (view.MapHeight + SearchGrid - 1) / SearchGrid;
        for (int i = 0; i < SearchGrid * SearchGrid; i++)
        {
            if ((_secVisited >> i & 1UL) != 0) continue;
            int cx = Math.Min(view.MapWidth - 1, i % SearchGrid * sw + sw / 2), cy = Math.Min(view.MapHeight - 1, i / SearchGrid * sh + sh / 2);
            if (i % SearchGrid * sw >= view.MapWidth || i / SearchGrid * sh >= view.MapHeight || view.IsVisible(new CellCoord(cx, cy))) _secVisited |= 1UL << i;
        }
        if (_searchSector >= 0)
        {
            if (tick - _searchSince >= SearchSectorTimeoutTicks) _secVisited |= 1UL << _searchSector;
            if ((_secVisited >> _searchSector & 1UL) != 0) { _searchSector = -1; _progressTick = tick; }
        }
        if (_searchSector >= 0) return;
        LeptonCoord? wc = WaveCentre(k);
        var from = wc is LeptonCoord w ? new CellCoord(w.X / 256, w.Y / 256) : _home;
        while (true)
        {
            int best = -1; long bestD = long.MaxValue;
            for (int i = 0; i < SearchGrid * SearchGrid; i++)
            {
                if ((_secVisited >> i & 1UL) != 0) continue;
                long dx = Math.Min(view.MapWidth - 1, i % SearchGrid * sw + sw / 2) - from.X, dy = Math.Min(view.MapHeight - 1, i / SearchGrid * sh + sh / 2) - from.Y, d = dx * dx + dy * dy;
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best < 0) return;   // every sector visited: the old end-of-wave rule applies
            if (SectorCell(k, best) is CellCoord cell)
            {
                _searchSector = best; _searchCell = cell; _searchSince = tick; _progressTick = tick;
                return;
            }
            _secVisited |= 1UL << best;   // nothing passable in it
        }
    }

    /// <summary>s41: writes the committed-wave memory (only called when <see cref="WaveDirty"/>).</summary>
    internal void SnapshotWave(BinaryWriter w)
    {
        w.Write(_callAt); w.Write(_secVisited); w.Write(_searchSector); w.Write(_searchSince); AiSnapshot.WriteCell(w, _searchCell); w.Write(CalledUp);
    }

    /// <summary>s41: reads what <see cref="SnapshotWave"/> wrote.</summary>
    internal void RestoreWave(BinaryReader r)
    {
        _callAt = r.ReadInt32(); _secVisited = r.ReadUInt64(); _searchSector = r.ReadInt32(); _searchSince = r.ReadInt32(); _searchCell = AiSnapshot.ReadCell(r); CalledUp = r.ReadInt32();
    }

    public MilitaryManager(int attackThreshold) => _threshold = Math.Max(1, attackThreshold);

    /// <summary>M3-11 capabilities (from the profile). The default is the original Recruit behaviour: defend, one prong, never retreat.</summary>
    public MilitaryOptions Options { get; set; } = MilitaryOptions.Recruit;

    /// <summary>Waves called off because they had lost too much strength.</summary>
    public int GroupRetreats { get; private set; }

    /// <summary>Waves that went out as two prongs.</summary>
    public int Prongs { get; private set; }

    /// <summary>Faction extras (M3-10): forward staging and tunnel transit for the wave. Null for Authority (behaviour unchanged).</summary>
    public IFactionTactics? Tactics { get; set; }

    /// <summary>Mean position of the wave members alive while a wave is on the march, else null.</summary>
    public LeptonCoord? WaveCentre(RecruitKnowledge k)
    {
        if (_phase == Phase.Gather) return null;
        long x = 0, y = 0;
        int n = 0;
        foreach (ViewActor a in k.Army)
            if (_roster.Contains(Key(a))) { x += a.Position.X; y += a.Position.Y; n++; }
        return n == 0 ? null : new LeptonCoord((int)(x / n), (int)(y / n));
    }

    /// <summary>The cell the army is heading for now (nearest known enemy building, else the scouting route).</summary>
    public CellCoord Goal(RecruitKnowledge k, List<ViewActor> knownEnemyBuildings) =>
        SiegeActive && _phase == Phase.Assault && _siegeHave ? _siegeCell : PickGoal(k, _targetPlayer >= 0 ? _targetBuildings : knownEnemyBuildings);

    /// <summary>Waves launched so far.</summary>
    public int Waves { get; private set; }

    /// <summary>Times the defend rule fired.</summary>
    public int Defences { get; private set; }

    public void Start(AiContext ctx)
    {
        _rng = ctx.Rng;
        _bias = _rng.Next(MaxBias + 1);
        Reroll();
        _player = ctx.Player;
        _home = ctx.StartCell;
        _mapWidth = ctx.MapWidth; _startCount = ctx.StartPositions.Count;
        _scoutRoute.AddRange(StartRoute.For(ctx));   // M4-12: every other start of a 2-4 player map, nearest first, then centre and corners
    }

    /// <summary>Roster members still alive (0 while no wave is on); the roster shrinks with deaths.</summary>
    private int RosterAlive(RecruitKnowledge k)
    {
        if (_phase == Phase.Gather) return 0;
        int alive = 0;
        foreach (ViewActor a in k.Army) if (_roster.Contains(Key(a))) alive++;
        return alive;
    }

    /// <summary>M7-10: draws the next wave trigger again (after <see cref="ThresholdBonus"/> was set). Draws random numbers: call at the same point on a fresh and on a restored AI is not needed, the state is saved.</summary>
    internal void RerollNow() => _nextThreshold += ThresholdBonus;

    /// <summary>S15 lbknob: moves the wave trigger drawn in <see cref="Start"/> by a per-faction threshold override (no random numbers drawn).</summary>
    internal void ShiftFirstTrigger(int delta) => _nextThreshold = Math.Max(2, _nextThreshold + delta);

    private void Reroll()
    {
        _nextThreshold = Math.Max(2, _threshold + ThresholdBonus + _bias + (_rng?.Next(ThresholdJitter) ?? 0) - 1);
        _nextInterval = WaveIntervalTicks + _bias * 200 + (_rng?.Next(IntervalJitter) ?? 0);
    }

    private static ulong Key(ViewActor a) => ((ulong)a.Id.Index << 16) | a.Id.Generation | ((ulong)(int)a.Kind << 48);

    /// <summary>M4-12 (diagnostics): the wave phase (0 gather, 1 stage, 2 assault), the scout-route stop and the last goal picked.</summary>
    private int _dbgPool, _dbgHome, _dbgDet; private string _dbgDetTxt = "";   // s25: pool / home guard / detached counts of the last Think (trace only, not saved)
    public string Debug => $"{(int)_phase}:{_scoutIdx}/{_scoutRoute.Count}@{(_scoutRoute.Count > 0 ? _scoutRoute[Math.Min(_scoutIdx, _scoutRoute.Count - 1)] : default)} goal {_lastGoal} stage {_stage} roster {_roster.Count} pool {_dbgPool} home {_dbgHome} det {_dbgDet} [{_dbgDetTxt}] siege {(SiegeActive ? "wave" : _siegeOn ? "on" : "off")} need {_siegeNeed} waves {SiegeWaves} holds {SiegeHolds} tgt {(_siegeHave ? _siegeCell.ToString() : "-")} mopup {(MopupOn ? "on" : "off")} beaten {_beatenSince} mops {Mopups} nstall {NearStalls} found {_sweepFound} kb {_targetBuildings.Count}{(Hunting ? $" hunt {_huntCell}@{_huntTick} dep {_depVal}" : "")}";

    /// <summary>S67 #58: ticks a side that can buy nothing must stay idle before its last units go out (so a new game or a short money gap never
    /// triggers it). Directorate tier 2 v tier 1 on Glass Coast (seed 8) ended with units idling at home, both sides at 0 income.</summary>
    public const int StrandedTicks = 1800;

    /// <summary>S73: the same for a side that looks able to buy something or to earn, but has done neither for this long: whatever blocks it
    /// (a harvester with nothing left to mine, money the bags cannot spend) will not clear by itself.</summary>
    public const int IdleSideTicks = 6000;

    private int _idleSince = -1, _idleFunds;

    /// <summary>S73: true while the idle count runs (decides whether a save carries it).</summary>
    internal bool IdleDirty => _idleSince >= 0;
    internal void SnapshotIdle(BinaryWriter w) { w.Write(_idleSince); w.Write(_idleFunds); w.Write(_allIn); }
    internal void RestoreIdle(BinaryReader r) { _idleSince = r.ReadInt32(); _idleFunds = r.ReadInt32(); _allIn = r.ReadBoolean(); }

    private int _strandedSince = -1;   // mission AIs only (the S67 rule, unchanged for the campaign); not saved, as before
    private bool _allIn;

    /// <summary>S73: true while something in a queue is still being worked on: an item short of money or on hold does not move by itself.</summary>
    private static bool Producing(RecruitKnowledge k)
    {
        foreach (QueueView q in k.Hud.Queues) if (q.Items.Count > 0 && !q.Items[0].Stalled && !q.Items[0].Held) return true;
        return false;
    }

    /// <summary>S73: price of the cheapest armed unit that can be built now, or <see cref="int.MaxValue"/> (a harvester or an engineer is no help in a last stand).</summary>
    internal static int CheapestFighter(RecruitKnowledge k)
    {
        int best = int.MaxValue;
        foreach ((ProductionCategory cat, int type) in k.Hud.Buildable)
        {
            if (cat == ProductionCategory.Infantry && k.Rules.Infantry[type] is { PrimaryWeapon: >= 0 } man) best = Math.Min(best, man.Cost);
            else if (cat is ProductionCategory.Vehicle or ProductionCategory.Aircraft && k.Rules.Vehicles[type] is { PrimaryWeapon: >= 0, HarvestCapacity: <= 0 } machine) best = Math.Min(best, machine.Cost);
        }
        return best;
    }

    /// <summary>S73: true once the side has been idle (nothing in production, no money coming in) long enough to give up on reinforcements.
    /// Also gets back the money held by half-paid items when that money can buy a fighter.</summary>
    private bool StrandedLong(RecruitKnowledge k, ICommandSink sink, int tick)
    {
        int funds = k.Hud.Cash + k.Hud.Stored;
        bool idle = !Producing(k) && funds <= _idleFunds;
        _idleFunds = funds;
        if (!idle) { _idleSince = -1; return false; }
        if (_idleSince < 0) _idleSince = tick;
        bool noIncome = k.Harvesters.Count == 0 || Broke;
        int fighter = CheapestFighter(k);
        if (noIncome && tick - _idleSince >= StrandedTicks) CancelForFighter(k, sink, funds, fighter);
        else if (tick - _idleSince >= IdleSideTicks) SpendOnFighters(k, sink, funds);
        return tick - _idleSince >= (noIncome && funds < fighter ? StrandedTicks : IdleSideTicks);
    }

    /// <summary>S73: money that has sat unspent all this time (the bags wait for something dearer) buys the dearest armed unit it covers,
    /// one per lane. A side with no income already does this in the production manager.</summary>
    private static void SpendOnFighters(RecruitKnowledge k, ICommandSink sink, int funds)
    {
        foreach (ProductionCategory lane in new[] { ProductionCategory.Vehicle, ProductionCategory.Infantry })
        {
            if (k.Queue(lane).Items.Count > 0) continue;
            int best = -1, bestCost = 0;
            foreach ((ProductionCategory cat, int type) in k.Hud.Buildable)
            {
                if (cat != lane) continue;
                int cost;
                if (cat == ProductionCategory.Infantry)
                {
                    if (k.Rules.Infantry[type].PrimaryWeapon < 0) continue;
                    cost = k.Rules.Infantry[type].Cost;
                }
                else
                {
                    if (k.Rules.Vehicles[type] is not { PrimaryWeapon: >= 0, HarvestCapacity: <= 0 }) continue;
                    cost = k.Rules.Vehicles[type].Cost;
                }
                if (cost <= funds && cost > bestCost) { best = type; bestCost = cost; }
            }
            if (best < 0) continue;
            sink.Build(lane, best);
            funds -= bestCost;
        }
    }

    /// <summary>S73: cancels items stalled for money (their refund comes back) when the refunds and the funds together buy a fighter. Harvesters,
    /// refineries and factories stay: they are how a side earns again.</summary>
    private static void CancelForFighter(RecruitKnowledge k, ICommandSink sink, int funds, int fighter)
    {
        long money = funds;
        List<ProductionCategory>? lanes = null;
        foreach (QueueView q in k.Hud.Queues)
        {
            if (q.Items.Count == 0 || q.Category == ProductionCategory.Upgrade || !ProductionManager.IsMoneyStall(q.Items[0])) continue;
            int type = q.Items[0].TypeIndex, cost;
            if (q.Category == ProductionCategory.Infantry) cost = k.Rules.Infantry[type].Cost;
            else if (q.Category is ProductionCategory.Vehicle or ProductionCategory.Aircraft)
            {
                if (k.Rules.Vehicles[type].HarvestCapacity > 0) continue;
                cost = k.Rules.Vehicles[type].Cost;
            }
            else
            {
                BuildingType bt = k.Rules.Buildings[type];
                if (bt.Refinery || bt.Produces != null) continue;
                cost = bt.Cost;
            }
            money += (long)cost * q.Items[0].ProgressPermille / 1000;
            (lanes ??= new()).Add(q.Category);
        }
        if (lanes is null || money < fighter) return;
        foreach (ProductionCategory cat in lanes) sink.Issue(CommandKind.Cancel, EntityId.None, (ActorKind)(int)cat);   // Arg = category, front item
    }

    /// <summary>S67 #58: true when the side can never add to its army: no harvester, nothing being produced, and funds below the price of
    /// every unit it could build now.</summary>
    internal static bool Stranded(RecruitKnowledge k)
    {
        if (k.Harvesters.Count > 0) return false;
        foreach (QueueView q in k.Hud.Queues) if (q.Items.Count > 0) return false;
        int funds = k.Hud.Cash + k.Hud.Stored;
        foreach ((ProductionCategory cat, int type) in k.Hud.Buildable)
        {
            int cost = cat switch
            {
                ProductionCategory.Infantry => k.Rules.Infantry[type].Cost,
                ProductionCategory.Vehicle => k.Rules.Vehicles[type].Cost,
                _ => int.MaxValue,
            };
            if (cost <= funds) return false;
        }
        return true;
    }

    private bool MissionStrandedLong(RecruitKnowledge k, int tick)
    {
        if (!Stranded(k)) { _strandedSince = -1; return false; }
        if (_strandedSince < 0) _strandedSince = tick;
        return tick - _strandedSince >= StrandedTicks;
    }

    /// <summary>M4-12: set by the AI while its income has stalled (map mined out): waves go out at <see cref="DesperateWave"/> units.</summary>
    public bool Broke { get; set; }

    /// <summary>M4-12: the enemy player waves go for (-1 while no enemy building is known).</summary>
    public int TargetPlayer => _targetPlayer;

    /// <summary>M4-12: fresh units that triggered a regroup (a new wave while the old one was still on the attack).</summary>
    public int Reinforcements { get; private set; }

    /// <summary>M4-12: waves ended because they stalled (nothing destroyed for <see cref="StaleAssaultTicks"/>).</summary>
    public int StaleWaves { get; private set; }

    private int _progressTick, _progressScore = int.MaxValue;

    /// <summary>
    /// M4-12: keeps <see cref="_targetBuildings"/> = the known buildings of the enemy player waves go for. The player is re-chosen
    /// every <see cref="TargetReviewTicks"/> (or when nothing of it is known any more): the nearest one to our start (distance to its
    /// nearest known building), with a player that has fewer known buildings counted nearer (weakest first when distances are close).
    /// Ties go to the lower slot. Fog-honest: only known (live or ghost) buildings count.
    /// </summary>
    private void ChooseTarget(RecruitKnowledge k, List<ViewActor> known)
    {
        int tick = k.View.Tick;
        Array.Clear(_knownCount);
        Array.Fill(_knownDist, long.MaxValue);
        foreach (ViewActor b in known)
        {
            if (b.Owner >= _knownCount.Length) continue;
            BuildingType bt = k.Rules.Buildings[b.TypeIndex];
            if (bt.Wall || bt.Gate) continue;
            _knownCount[b.Owner]++;
            long d = Chebyshev(b.Cell, _home);
            if (d < _knownDist[b.Owner]) _knownDist[b.Owner] = d;
        }
        // M5-02: the commander's target, when it is another player and the view knows a building of it; else the AI chooses
        int forced = Bias.TargetPlayer;
        if (forced < 0 || forced >= _knownCount.Length || forced == _player || _knownCount[forced] == 0) forced = -1;
        bool keep = _targetPlayer >= 0 && _knownCount[_targetPlayer] > 0 && tick - _targetSince < (_startCount > 2 && Options.Respond ? MultiTargetReviewTicks : TargetReviewTicks);
        if (forced >= 0)
        {
            if (forced != _targetPlayer) { _progressScore = int.MaxValue; _targetPlayer = forced; _targetSince = tick; }
        }
        else if (!keep)
        {
            int best = -1, candidates = 0;
            long bestScore = long.MaxValue;
            for (int p = 0; p < _knownCount.Length; p++) if (p != _player && _knownCount[p] > 0) candidates++;
            for (int p = 0; p < _knownCount.Length; p++)
            {
                if (p == _player || _knownCount[p] == 0) continue;
                // distance first (cells x 4); fewer known buildings = weaker; with several candidates a seeded 0..7 jitter so equidistant
                // neighbours are not always resolved by slot order (no number is drawn with one candidate: 2-player games are unchanged)
                long score = _knownDist[p] * 4 + Math.Min(_knownCount[p], 20) * (candidates > 1 && Options.Respond ? CountWeight : 1) + (candidates > 1 ? _rng?.Next(8) ?? 0 : 0);
                if (score < bestScore) { bestScore = score; best = p; }
            }
            if (best != _targetPlayer) _progressScore = int.MaxValue;
            _targetPlayer = best;
            _targetSince = tick;
        }
        _targetBuildings.Clear();
        foreach (ViewActor b in known)
            if (_targetPlayer < 0 || b.Owner == _targetPlayer) _targetBuildings.Add(b);
    }

    public void Think(RecruitKnowledge k, ICommandSink sink, CellCoord rally, List<ViewActor> allKnownEnemyBuildings)
    {
        int tick = k.View.Tick;
        ApplyRankValues(k);   // VET-6
        ChooseTarget(k, allKnownEnemyBuildings);
        List<ViewActor> knownEnemyBuildings = _targetBuildings;
        AssessSiege(k);   // S15
        // S73: a side that will never get another unit sends everything, home guard and special parties too, as one wave
        bool wasAllIn = _allIn;
        _allIn = !MissionBot && StrandedLong(k, sink, tick);
        if (_allIn)
        {
            k.Army.AddRange(k.Home); k.Home.Clear();
            k.Army.AddRange(k.Detached); k.Detached.Clear();
            if (!wasAllIn) { _phase = Phase.Gather; _roster.Clear(); _squadB.Clear(); _cooldownUntil = 0; }
        }
        ViewActor? attacked = FindAttacked(k);
        int n = k.Army.Count;
        _dbgPool = n; _dbgHome = k.Home.Count; _dbgDet = k.Detached.Count; _dbgDetTxt = string.Join(",", k.Detached.Select(d => d.Kind == ActorKind.Vehicle ? k.Rules.Vehicles[d.TypeIndex].Id.Replace("exp_", "") + ":" + (d.Health * 100 / Math.Max(1, d.MaxHealth)) : "inf:" + (d.Health * 100 / Math.Max(1, d.MaxHealth))));   // s25 trace only
        UpdateMopup(k, attacked, n);   // S22

        int alive = RosterAlive(k);
        ApplyOrders(k, sink, n);   // S24

        // M4-12: a harvester only counts as attacked with a visible enemy near it (radiation also lowers its health)
        if (attacked is ViewActor hv && hv.Kind != ActorKind.Building && NearestEnemyTo(k, hv) is null) attacked = null;
        if (attacked is ViewActor victim)
        {
            CellCoord spot = NearestEnemyTo(k, victim) ?? victim.Cell;
            Defences++;
            foreach (ViewActor a in k.Army)
                if (a.Idle && Chebyshev(a.Cell, spot) > ReissueDistanceCells && !(_phase != Phase.Gather && _roster.Contains(Key(a))))
                    sink.Issue(CommandKind.AttackMove, a.Id, a.Kind, spot);
            if (Options.Respond)   // M3-11: the improved response also calls the home guard (tier 1 keeps the original rule)
            foreach (ViewActor a in k.Home)
                if (a.Idle && Chebyshev(a.Cell, spot) > ReissueDistanceCells)
                    sink.Issue(CommandKind.AttackMove, a.Id, a.Kind, spot);
            if (_phase == Phase.Gather) return;
        }

        int retreatPct = Bias.RetreatPct(Options.RetreatPct);   // M5-02
        if (!_allIn && _phase != Phase.Gather && retreatPct > 0 && _launchHealth > 0 && CallOff(k, sink, rally, retreatPct))
        {
            alive = 0;
            n = k.Army.Count;
        }

        if (!_allIn && _phase == Phase.Assault && Options.PredictedRetreat && _launchHealth > 0 && PredictedLoss(k, sink, rally))
        {
            alive = 0;
            n = k.Army.Count;
        }

        if (_phase == Phase.Gather) _hookWaveActive = false;   // M8-06: a scripted wave's goal lasts only for that wave
        if (_phase == Phase.Gather && WaveDirty) { _callAt = 0; _secVisited = 0; _searchSector = -1; }   // s41: the memory lasts only for that wave
        if (_phase == Phase.Gather)
        {
            // with no scraper left there is no income to rebuild with: whatever is left goes out as soon as there are a few units
            bool desperate = (k.Harvesters.Count == 0 || Broke) && (n >= DesperateWave || (MissionBot && n >= 1 && MissionStrandedLong(k, tick))) || (_allIn && n >= 1);   // M4-12: also when income has stalled; S67 #58 / S73: and a side that will get nothing more sends what it has
            int guard = _hookForce ? 0 : Bias.HomeGuard;   // M5-02 (M8-06: a scripted wave takes everything): units that stay home (the wave waits for them too)
            // S15: against a defended base the escalated requirement of the last lost wave (200 percent of its value, up to 12 000, measured: 4 000 ticks of idling
            // at home against an enemy with no army) is replaced by the siege requirement: the defence value, a little more after each lost wave
            int needNow = _siegeOn ? (int)Math.Min(SiegePlan.NeedCap, (long)_siegeNeed * (100 + SiegePlan.GrowthPct * Math.Min(_failedWaves, SiegePlan.MaxFailureSteps)) / 100) : EnemyValueSeen == 0 && _targetPlayer >= 0 ? 0 : _required;   // S15: no enemy army seen for the whole long window and no defence worth a siege: nothing to wait for
            bool strong = WaveGate.Strong(Options.Respond, OwnValue, EnemyValueSeen, needNow, n, tick, _lastWave, Options.AttackRatioPct);   // M4-16 r4: no wave into a clearly bigger army
            bool hookWave = _hookForce && n >= 1;   // M8-06: AI.Wave, once
            bool mop = !hookWave && !Hold && !HookHold && !_orderHold && tick >= _cooldownUntil && MopupDue(tick, n, guard);   // S22: the enemy is beaten: go and finish it
            if (hookWave) { _hookForce = false; _hookWaveActive = true; _hookWaveCell = _hookForceCell; desperate = true; }
            // S15: the enemy base is defended: gather an army worth a share of its defences first (not when broke, scripted, or after a long wait)
            bool siegeHold = _siegeOn && !desperate && (OwnValue < _siegeNeed || n < SiegePlan.MinUnits(Options.Tier, _failedWaves)) && n < SiegePlan.CapUnits && tick - _lastWave < SiegePlan.WaitTicks;
            if (siegeHold && n >= Bias.Wave(_nextThreshold, 2) + guard) SiegeHolds++;
            if (hookWave || tick >= _cooldownUntil && !Hold && !HookHold && !_orderHold && !siegeHold && (strong || desperate || mop) && (n >= Bias.Wave(_nextThreshold, 2) + guard
                || (n >= Bias.Wave(MinWave, 2) + guard && tick - _lastWave >= Bias.Wave(_nextInterval, 600)) || desperate || mop))
            {
                _roster.Clear(); _squadB.Clear();
                long hp = 0;
                int idx = 0;
                CellCoord first = PickGoal(k, knownEnemyBuildings);
                bool mopWave = mop && !desperate;   // S22
                if (mopWave) Mopups++;
                _siegeWave = (_siegeOn || mopWave) && !hookWave;   // S15 (S22: a mop-up wave picks its targets the same way: outside-in, uncovered vital structures first)
                if (_siegeWave) { if (_siegeOn) SiegeWaves++; _siegeHave = false; _siegeIssued = default; }
                CellCoord? second = Options.TwoPronged && n >= MinProngArmy && !_siegeWave ? SecondGoal(k, knownEnemyBuildings, first) : null;
                _prong = second is not null;
                int take = desperate ? n : Math.Max(1, n - (mopWave ? Math.Max(guard, MopupPlan.KeepHome) : guard)), seen = 0;
                foreach (ViewActor a in k.Army)
                {
                    if (seen++ >= take) break;
                    _roster.Add(Key(a));
                    hp += a.Health;
                    if (_prong && InSquadB(a, ref idx)) _squadB.Add(Key(a));
                }
                if (_prong) Prongs++;
                _launchHealth = hp;
                _launchSize = take;
                _launchValue = OwnValue;
                _lastWave = tick;
                _stageSince = tick;
                _callAt = Options.WaveReinforceTicks > 0 ? tick + Options.WaveReinforceTicks : 0; _secVisited = 0; _searchSector = -1;   // s41
                Waves++;
                Reroll();
                CellCoord launchGoal = PickGoal(k, knownEnemyBuildings);
                if (_siegeWave && SiegeTarget(k, knownEnemyBuildings) is ViewActor firstTarget) launchGoal = firstTarget.Cell;   // S15: stage short of the first siege target
                _aheadWave = Options.Respond && (Ahead || (EnemyValueSeen == 0 && _targetPlayer >= 0));   // S15: no enemy army seen lately: stage close, a siege wave included
                _stage = Tactics?.ForwardStage(k, launchGoal) ?? StageCell(k, launchGoal, _aheadWave ? AheadStageCells : _siegeWave ? Math.Max(StageDistanceCells, _defRangeCells + 5) : StageDistanceCells);
                if (Tactics != null) _stage = Tactics.SafeCell(k, _stage);
                _stage = AshCells.OffField(k.View, _stage);   // S19 M13-12: the wave does not gather on an ash field
                _stageB = _stage;
                if (_prong && Options.MultiFront && second is CellCoord flank)
                {
                    _stageB = StageCell(k, flank, _aheadWave ? AheadStageCells : StageDistanceCells);   // the second prong approaches from its own side and the two assault together
                    if (Tactics != null) _stageB = Tactics.SafeCell(k, _stageB);
                    _stageB = AshCells.OffField(k.View, _stageB);   // S19 M13-12
                }
                _phase = Phase.Stage;
                alive = take;
                _progressScore = int.MaxValue; _progressTick = tick;
            }
        }
        else if (alive < (_allIn ? 1 : Math.Max(2, _launchSize / 4)))   // S73: a last wave of one unit is still a wave
        {
            WaveFailed();
            _phase = Phase.Gather;
            _roster.Clear();
        }
        else if (_phase == Phase.Assault && (Options.Respond || !_hookWaveActive) && Stalled(k, knownEnemyBuildings))   // S15: also for tier 1 (a wave of hurt units on an unkillable target never ended)
        {
            // M4-12: the wave has destroyed nothing for a long time (a target it cannot kill, a wall, free repairs): end it; every
            // survivor is counted again for the next wave, which goes out at once when the army is big enough
            StaleWaves++;
            _required = 0;
            _phase = Phase.Gather;
            _roster.Clear(); _squadB.Clear();
            _prong = false;
            _lastWave = tick - _nextInterval;   // the timed trigger is due at once
        }
        else if (Options.Respond && _phase == Phase.Assault && Regroup(k))
        {
            // M4-12: enough fresh units wait at home for a full wave: end this one so the next launches with survivors and fresh units
            _phase = Phase.Gather;
            _roster.Clear(); _squadB.Clear();
            _prong = false;
        }

        if (_phase == Phase.Stage)
        {
            int there = 0, thereB = 0, aliveB = 0;
            foreach (ViewActor a in k.Army)
            {
                ulong key = Key(a);
                if (!_roster.Contains(key)) continue;
                bool b = _squadB.Contains(key);
                if (b) aliveB++;
                if (Chebyshev(a.Cell, b ? _stageB : _stage) > StageRadiusCells) continue;
                if (b) thereB++; else there++;
            }
            int aliveA = alive - aliveB;
            int readyPct = _siegeWave ? SiegePlan.ReadyPct : 70;   // S15
            bool ready = there * 100 >= aliveA * readyPct && thereB * 100 >= aliveB * readyPct;
            if (!_prong) ready = (there + thereB) * 100 >= alive * readyPct;
            if (ready || tick - _stageSince >= (_aheadWave ? AheadStageTimeoutTicks : StageTimeoutTicks)) _phase = Phase.Assault;
        }

        Flank(k, sink, attacked is not null);   // S73 (before the call-up, which would take the same units)
        if (Options.WaveReinforceTicks > 0 && attacked is null) CallUp(k, tick, rally, _hookForce ? 0 : Bias.HomeGuard);   // s41
        if (Options.Respond) Unstick(k, sink);
        // S15: a siege wave attacks one building at a time, outside-in; long-range units shoot it from where the defences cannot reach back
        bool nearStall = _phase == Phase.Assault && Options.Respond && NearStall(k, knownEnemyBuildings);   // s23 D-235 (B2)
        if (_phase != Phase.Assault) _idleNearSince = -1;
        if (nearStall && !_siegeWave) { _siegeWave = true; _siegeHave = false; _siegeIssued = default; }   // the siege code picks the nearest structure
        ViewActor? siegeTarget = _siegeWave && _phase == Phase.Assault ? SiegeTarget(k, knownEnemyBuildings) : null;
        if (nearStall && siegeTarget is ViewActor nst && !nst.Ghost)
        {
            NearStalls++;
            foreach (ViewActor a in k.Army)
                if (!a.Underground && _roster.Contains(Key(a)) && a.Target != nst.Id) sink.Issue(CommandKind.Attack, a.Id, a.Kind, default, nst.Ref);
            _idleNearSince = -1;   // the units now carry a target; a failed order is tried again after another full wait
        }
        UpdateSearch(k, tick, knownEnemyBuildings);   // s41
        CellCoord goal = _phase == Phase.Assault ? (siegeTarget is ViewActor stg ? stg.Cell : PickGoal(k, knownEnemyBuildings)) : default;
        if (siegeTarget is not null) _lastGoal = goal;
        bool retarget = siegeTarget is ViewActor stn && stn.Id != _siegeIssued;
        bool holdLine = false;
        CellCoord line = goal;
        if (siegeTarget is ViewActor sgt)
        {
            if (retarget) _siegeIssued = sgt.Id;
            holdLine = SiegeHoldLine(k, sgt, out line);
        }
        CellCoord goalB = goal;
        if (_prong && _phase == Phase.Assault) goalB = SecondGoal(k, knownEnemyBuildings, goal) ?? goal;
        // VET-6: below the defence response, an assaulting wave concentrates on a visible rank-3 enemy
        // s44 (A-02): with the focus_fire flag (any faction) a wave unit also attacks the weakest visible enemy unit inside its own gun range
        bool rank3 = AnyRank3(k);
        if (_phase == Phase.Assault && attacked is null && (rank3 || Options.FocusFire))
            foreach (ViewActor a in k.Army)
            {
                if (a.Underground || !_roster.Contains(Key(a))) continue;
                ViewActor? f = rank3 ? PickFocus(k.Visible, a.Cell, k.Rules) : null;
                if (f is null && Options.FocusFire) f = PickWeakestInRange(k.Visible, k.Rules, a, k.View.WeaponRange(a.Kind, a.TypeIndex));
                if (f is ViewActor ft && a.Target != ft.Id)
                    sink.Issue(CommandKind.Attack, a.Id, a.Kind, default, ft.Ref);
            }
        List<CellCoord>? parties = _phase == Phase.Assault && siegeTarget is null && knownEnemyBuildings.Count == 0 && Sweeping && !_prong && !_hookWaveActive && HookAttack is null
            ? SweepParties(k, tick, RosterAlive(k)) : null;   // S22: a big wave splits up to look in several places at once
        int memberIdx = 0;
        foreach (ViewActor a in k.Army)
        {
            bool memberNow = _phase != Phase.Gather && _roster.Contains(Key(a));
            int partyIdx = memberNow ? memberIdx++ : 0;
            if (!a.Idle && !(retarget && memberNow && !a.Underground)) continue;
            bool member = memberNow;
            bool prongB = member && _squadB.Contains(Key(a));
            if (member && _phase == Phase.Stage)
            {
                CellCoord stage = prongB ? _stageB : _stage;
                if (Tactics != null && Tactics.TryEnter(k, sink, a, stage)) continue;
                if (Chebyshev(a.Cell, stage) > ReissueDistanceCells) sink.Issue(CommandKind.AttackMove, a.Id, a.Kind, stage);
            }
            else if (member && siegeTarget is ViewActor st)
            {
                bool art = Options.Artillery && SiegePlan.IsArtillery(k.Rules, a);
                if (art && !st.Ghost)
                {
                    if (a.Idle || a.Target != st.Id) sink.Issue(CommandKind.Attack, a.Id, a.Kind, default, st.Ref);
                }
                else
                {
                    CellCoord to = holdLine ? line : st.Cell;
                    if (Chebyshev(a.Cell, to) > ReissueDistanceCells) sink.Issue(CommandKind.AttackMove, a.Id, a.Kind, to);
                }
            }
            else if (member)
            {
                CellCoord target = prongB ? goalB : goal;
                if (parties is { Count: > 1 }) target = parties[partyIdx % parties.Count];   // S22
                if (Chebyshev(a.Cell, target) > ReissueDistanceCells) sink.Issue(CommandKind.AttackMove, a.Id, a.Kind, target);
            }
            else if (Chebyshev(a.Cell, rally) > HomeRadiusCells)
                sink.Issue(CommandKind.Move, a.Id, a.Kind, rally);
        }
    }

    /// <summary>S15: with enough artillery in the wave and a target the artillery outranges, the direct-fire units hold a line at the artillery's firing
    /// distance (between the guns and the target) instead of charging into the defences. <paramref name="line"/> is that cell.</summary>
    private bool SiegeHoldLine(RecruitKnowledge k, ViewActor target, out CellCoord line)
    {
        line = target.Cell;
        if (!Options.Artillery) return false;
        int art = 0, minRange = int.MaxValue;
        foreach (ViewActor a in k.Army)
        {
            if (!_roster.Contains(Key(a)) || !SiegePlan.IsArtillery(k.Rules, a)) continue;
            art++;
            minRange = Math.Min(minRange, SiegePlan.UnitRange(k.Rules, a));
        }
        if (art < SiegePlan.MinArtillery) return false;
        int artCells = minRange / 256;
        BuildingType bt = k.Rules.Buildings[target.TypeIndex];
        if (SiegePlan.RangeCells(k.Rules, bt) + 1 >= artCells) return false;   // the target reaches the guns too: everyone goes in
        line = StageCell(k, target.Cell, Math.Max(SiegePlan.RangeCells(k.Rules, bt) + 2, artCells - 3));
        return true;
    }

    /// <summary>
    /// M4-12 (finishing games): true when the idle units at home that are not in the wave reach the next wave's threshold. In M3 a wave
    /// that kept a few survivors alive at the enemy base never ended, so every later unit waited at the rally for the rest of the game.
    /// Ending the wave instead of trickling reinforcements in keeps the army massed (a trickle was fed to the defence piecemeal).
    /// </summary>
    private bool Regroup(RecruitKnowledge k)
    {
        int waiting = 0;
        foreach (ViewActor a in k.Army)
            if (a.Idle && !_roster.Contains(Key(a)) && !a.Underground) waiting++;
        int threshold = Bias.Wave(_nextThreshold, 2);   // M5-02
        int need = (_mapWidth >= LargeMapCells ? Math.Max(2, threshold * LargeMapRegroupPct / 100) : threshold) + Bias.HomeGuard;   // M4-16
        if (waiting < need) return false;
        if (_siegeWave && waiting < RosterAlive(k)) return false;   // S15: a siege wave is only called back for a reinforcement at least as big as itself
        Reinforcements += waiting;
        return true;
    }

    /// <summary>M4-12: true when the known buildings of the target have not lost health between two decisions for
    /// <see cref="StaleAssaultTicks"/> (a target the wave cannot reach or cannot hurt). The goal it was attacking is then avoided for
    /// <see cref="AvoidTicks"/>.</summary>
    private bool Stalled(RecruitKnowledge k, List<ViewActor> known)
    {
        if (known.Count == 0 && _searchSector >= 0) return false;   // s41: a searching wave is making progress (every sector times out, so this ends)
        if (known.Count == 0 && Sweeping)
        {
            // S22: a sweep has nothing to destroy; it makes progress while blocks of the map come into view again
            if (_sweepFound != _sweepMark) { _sweepMark = _sweepFound; _progressTick = k.View.Tick; return false; }
            if (k.View.Tick - _progressTick < StaleAssaultTicks) return false;
            _avoid.Add((_lastGoal, k.View.Tick + AvoidTicks));
            return true;
        }
        long score = 0;
        foreach (ViewActor b in known) score += b.Health + 1;
        int tick = k.View.Tick;
        int sc = (int)Math.Min(score, int.MaxValue);
        // S15: progress is a new LOW of the target health (damage and the owner's repair alternate, and every dip used to count as progress,
        // so a wave of hurt infantry in front of a repaired structure never counted as stalled: measured, 70 idle units at home for 12 000 ticks)
        bool progress = sc < _progressScore;
        if (progress) _progressScore = sc;
        if (progress) { _progressTick = tick; return false; }
        if (tick - _progressTick < StaleAssaultTicks) return false;
        _avoid.Add((_lastGoal, tick + AvoidTicks));
        return true;
    }

    /// <summary>M5-02: cells from the commander's attack point at which the army counts as arrived.</summary>
    public const int FocusArrivedCells = 6;

    /// <summary>M4-12: how long a goal a stalled wave could not hurt is skipped.</summary>
    public const int AvoidTicks = 6000;   // (tune)
    private readonly List<(CellCoord Cell, int Until)> _avoid = new();
    private CellCoord _lastGoal;

    private bool Avoided(CellCoord c, int tick)
    {
        for (int i = _avoid.Count - 1; i >= 0; i--)
        {
            if (_avoid[i].Until <= tick) { _avoid.RemoveAt(i); continue; }
            if (_avoid[i].Cell == c) return true;
        }
        return false;
    }

    /// <summary>M4-12: ticks a busy army unit may stand on one cell with no enemy in view near it before it is stopped.</summary>
    public const int StuckTicks = 400;   // (tune)
    private const int StuckEnemyCells = 8;
    private readonly Dictionary<ulong, (CellCoord Cell, int Since, int Times)> _still = new();
    private readonly List<ulong> _stillDead = new();

    /// <summary>M4-12: units unstuck by the watchdog.</summary>
    public int Unstuck { get; private set; }

    /// <summary>
    /// M4-12 (finishing games): an attack-move whose destination cell can never be reached (the footprint of one of our own buildings, a
    /// cell walled off by our own base) never ends, so the unit is never idle again and no manager re-orders it; whole waves froze like
    /// that. A busy unit that has not changed cell for <see cref="StuckTicks"/> with no visible enemy near it is stopped (it becomes idle
    /// and is ordered afresh next decision); a unit stuck twice in a row is first moved to a seeded nearby cell.
    /// </summary>
    private void Unstick(RecruitKnowledge k, ICommandSink sink)
    {
        int tick = k.View.Tick;
        _stillDead.Clear();
        foreach (ulong key in _still.Keys) _stillDead.Add(key);   // order irrelevant: only used to drop dead keys
        foreach (ViewActor a in k.Army)
        {
            ulong key = Key(a);
            _stillDead.Remove(key);
            if (a.Idle || a.Underground || a.Mission is MissionKind.EnterTunnel or MissionKind.Capture or MissionKind.Deploy
                || a.Kind == ActorKind.Vehicle && k.Rules.Vehicles[a.TypeIndex].Locomotion == Locomotion.Air)
            { _still.Remove(key); continue; }
            if (!_still.TryGetValue(key, out var st) || st.Cell != a.Cell) { _still[key] = (a.Cell, tick, st.Cell == a.Cell ? st.Times : 0); continue; }
            if (tick - st.Since < StuckTicks || EnemyNear(k, a.Cell)) continue;
            Unstuck++;
            if (st.Times >= 1 && _rng is not null)
            {
                var c = new CellCoord(Math.Clamp(a.Cell.X + _rng.Next(7) - 3, 1, k.View.MapWidth - 2), Math.Clamp(a.Cell.Y + _rng.Next(7) - 3, 1, k.View.MapHeight - 2));
                sink.Issue(CommandKind.Move, a.Id, a.Kind, c);
            }
            else sink.Issue(CommandKind.Stop, a.Id, a.Kind);
            _still[key] = (a.Cell, tick, st.Times + 1);
        }
        foreach (ulong key in _stillDead) _still.Remove(key);
    }

    private static bool EnemyNear(RecruitKnowledge k, CellCoord c)
    {
        foreach (ViewActor e in k.Visible)
            if (e.Relation == Relation.Enemy && Chebyshev(e.Cell, c) <= StuckEnemyCells) return true;
        return false;
    }

    /// <summary>M4-16 s12 (flag predicted_retreat): compares the credit value of the wave members near its centre with the visible enemy units and armed
    /// structures near it; when the fight is clearly lost the wave walks home (same effects as <see cref="CallOff"/>). True when it did.</summary>
    private bool PredictedLoss(RecruitKnowledge k, ICommandSink sink, CellCoord rally)
    {
        LeptonCoord? c = WaveCentre(k);
        if (c is not LeptonCoord centre) return false;
        var cc = new CellCoord(centre.X / 256, centre.Y / 256);
        SimRules rules = k.Rules;
        int own = 0, enemy = 0;
        foreach (ViewActor a in k.Army)
            if (_roster.Contains(Key(a)) && Chebyshev(a.Cell, cc) <= WaveGate.LocalRadiusCells) own += VeterancyValue.Of(rules, a);
        foreach (ViewActor e in k.Visible)
        {
            if (e.Relation != Relation.Enemy || Chebyshev(e.Cell, cc) > WaveGate.LocalRadiusCells + 2) continue;
            if (e.IsMobile) { if (!(e.Kind == ActorKind.Vehicle && rules.Vehicles[e.TypeIndex].HarvestCapacity > 0)) enemy += VeterancyValue.Of(rules, e); }
            else if (e.Kind == ActorKind.Building && rules.Buildings[e.TypeIndex].PrimaryWeapon >= 0) enemy += rules.Buildings[e.TypeIndex].Cost;
        }
        if (!WaveGate.Losing(own, enemy, Options.RetreatRatioPct)) return false;
        if (Committed(k)) return false;   // s29
        foreach (ViewActor a in k.Army)
            if (_roster.Contains(Key(a))) sink.Issue(CommandKind.Move, a.Id, a.Kind, rally);
        _roster.Clear(); _squadB.Clear();
        WaveFailed();
        _phase = Phase.Gather;
        _prong = false;
        _cooldownUntil = k.View.Tick + RetreatCooldownTicks;
        GroupRetreats++;
        return true;
    }

    /// <summary>s29 (<c>siege_commit_ratio</c> in [faction.&lt;id&gt;], percent, 0 = off, set at init): a wave is never called off while our army value is at least
    /// this percent of the biggest enemy army seen lately plus the known defences of the target (s29 trace: Expedition waves worth 3-18x the Directorate's
    /// army walked home at 50 percent health, every ~1200 ticks, 8 times, and never killed a structure). Config, not state: not saved.</summary>
    public int CommitRatioPct { get; set; }

    /// <summary>s29: true when the wave must press on whatever its health (see <see cref="CommitRatioPct"/>). Integer maths.</summary>
    private bool Committed(RecruitKnowledge k)
    {
        if (CommitRatioPct <= 0) return false;
        long enemy = (long)EnemyValueSeen + SiegePlan.DefenceValue(k.Rules, _targetBuildings, out _);
        return (long)OwnValue * 100 >= enemy * CommitRatioPct;
    }

    /// <summary>Calls the wave off when its health fell below the retreat line: every roster member walks home. True when it did.</summary>
    private bool CallOff(RecruitKnowledge k, ICommandSink sink, CellCoord rally, int retreatPct)
    {
        long now = 0;
        foreach (ViewActor a in k.Army) if (_roster.Contains(Key(a))) now += a.Health;
        if (now * 100 >= _launchHealth * (retreatPct + GroupRetreatMarginPct)) return false;
        if (FinishBeaten && Sweeping) return false;   // S73: nothing left to be afraid of (PredictedLoss still counts the enemy's guns)
        if (Committed(k)) return false;   // s29
        foreach (ViewActor a in k.Army)
            if (_roster.Contains(Key(a))) sink.Issue(CommandKind.Move, a.Id, a.Kind, rally);
        _roster.Clear(); _squadB.Clear();
        WaveFailed();
        _phase = Phase.Gather;
        _prong = false;
        _cooldownUntil = k.View.Tick + RetreatCooldownTicks;
        GroupRetreats++;
        return true;
    }

    /// <summary>The known enemy building nearest the army that is at least <see cref="ProngSeparationCells"/> from <paramref name="first"/>, or null.</summary>
    private CellCoord? SecondGoal(RecruitKnowledge k, List<ViewActor> buildings, CellCoord first)
    {
        long cx = 0, cy = 0;
        foreach (ViewActor a in k.Army) { cx += a.Position.X; cy += a.Position.Y; }
        var centre = k.Army.Count == 0 ? default : new LeptonCoord((int)(cx / k.Army.Count), (int)(cy / k.Army.Count));
        long best = long.MaxValue;
        CellCoord? found = null;
        foreach (ViewActor b in buildings)
        {
            if (Chebyshev(b.Cell, first) < ProngSeparationCells) continue;
            long dx = b.Position.X - centre.X, dy = b.Position.Y - centre.Y, d = dx * dx + dy * dy;
            if (d >= best) continue;
            best = d; found = b.Cell;
        }
        return found;
    }

    /// <summary>A passable cell <see cref="StageDistanceCells"/> short of <paramref name="goal"/> on the line toward our rally.</summary>
    private CellCoord StageCell(RecruitKnowledge k, CellCoord goal, int distance)
    {
        var view = k.View;
        int hx = k.Yard.X, hy = k.Yard.Y;
        long dx = hx - goal.X, dy = hy - goal.Y;
        long len = Math.Max(1, (long)Rts.Sim.Numerics.LeptonMath.ISqrt((ulong)(dx * dx + dy * dy)));
        for (int d = distance; d >= 0; d -= 2)
        {
            int x = (int)Math.Clamp(goal.X + dx * d / len, 1, view.MapWidth - 2), y = (int)Math.Clamp(goal.Y + dy * d / len, 1, view.MapHeight - 2);
            var c = new CellCoord(x, y);
            if (view.IsPassable(c, Locomotion.Tracked)) return c;
        }
        return goal;
    }

    private CellCoord PickGoal(RecruitKnowledge k, List<ViewActor> buildings)
    {
        long cx = 0, cy = 0;
        foreach (ViewActor a in k.Army) { cx += a.Position.X; cy += a.Position.Y; }
        var centre = k.Army.Count == 0 ? default : new LeptonCoord((int)(cx / k.Army.Count), (int)(cy / k.Army.Count));
        // M8-06: scripted wave goal, then AI.Attack: both beat the commander and the usual goals, and (unlike a directive) do not lapse on arrival
        if (_hookWaveActive) { _lastGoal = _hookWaveCell; return _hookWaveCell; }
        if (HookAttack is CellCoord ha) { _lastGoal = ha; return ha; }
        // M5-02: the commander's attack point comes first until the army stands near it (or a wave there stalled), then the usual goals
        if (Bias.HasAttackCell && k.Army.Count > 0 && !Avoided(Bias.AttackCell, k.View.Tick)
            && Chebyshev(new CellCoord(centre.X / 256, centre.Y / 256), Bias.AttackCell) > FocusArrivedCells)
        { _lastGoal = Bias.AttackCell; return Bias.AttackCell; }
        long best = long.MaxValue;
        CellCoord goal = default;
        bool found = false;
        int tick = k.View.Tick;
        bool priority = Options.Respond && Ahead;
        for (int pass = priority ? -1 : 0; pass < 2 && !found; pass++)
            foreach (ViewActor b in buildings)
            {
                if (pass == -1)   // M4-16: while winning, production and income structures first (the enemy cannot rebuild an army without them)
                {
                    BuildingType bt = k.Rules.Buildings[b.TypeIndex];
                    if (bt.Produces == null && !bt.Refinery) continue;
                }
                if (pass <= 0 && _avoid.Count > 0 && Avoided(b.Cell, tick)) continue;   // M4-12: skip goals a stalled wave could not hurt
                long dx = b.Position.X - centre.X, dy = b.Position.Y - centre.Y, d = dx * dx + dy * dy;
                if (d >= best) continue;
                best = d; goal = b.Cell; found = true;
            }
        if (found) { _lastGoal = goal; return goal; }
        // S22 mop-up: the enemy is beaten and no structure is known (a stray tunnel hatch keeps a player alive): sweep the map, never-seen blocks first, then blocks not in view for a long time
        if (Sweeping && Hunting && _huntTick >= 0 && tick - _huntTick <= MopupPlan.ChaseTicks && Chebyshev(new CellCoord(centre.X / 256, centre.Y / 256), _huntCell) > 3)   // s30: a deployable enemy vehicle was just seen: go where it was
        { _lastGoal = _huntCell; return _huntCell; }
        if (Sweeping && SweepGoal(k, centre, tick) is CellCoord sweep) { _lastGoal = sweep; return sweep; }
        if (_searchSector >= 0 && _phase == Phase.Assault) { _lastGoal = _searchCell; return _searchCell; }   // s41 wave_search
        // nothing known: look at the route stops in turn; a stop that is in view and shows no building is crossed off
        while (_scoutIdx < _scoutRoute.Count - 1 && k.View.IsVisible(_scoutRoute[_scoutIdx])) _scoutIdx++;
        if (_scoutIdx >= _scoutRoute.Count - 1 && k.View.IsVisible(_scoutRoute[^1])) _scoutIdx = 0;
        return _scoutRoute[_scoutIdx];
    }

    /// <summary>S22: goals for the sweep parties of a big wave (empty when the wave sweeps as one group).</summary>
    private List<CellCoord> SweepParties(RecruitKnowledge k, int tick, int alive)
    {
        var view = k.View;
        long cx = 0, cy = 0; int c = 0;
        foreach (ViewActor a in k.Army)
            if (_roster.Contains(Key(a))) { cx += a.Position.X; cy += a.Position.Y; c++; }
        if (c == 0) return new List<CellCoord>();
        var from = new CellCoord((int)(cx / c / 256), (int)(cy / c / 256));
        int parties = MopupPlan.Parties(alive, Hunting);
        if (parties < 2) return new List<CellCoord>();
        return MopupPlan.PickSweeps(k.Rules, _stamp, _stampW, view.MapWidth, view.MapHeight, tick, from, _targetBuildings,
            cell => view.IsPassable(cell, Locomotion.Tracked), cell => _avoid.Count > 0 && Avoided(cell, tick), parties, HuntHints(tick));
    }

    /// <summary>S22 mop-up: the next block of the sweep (see <see cref="MopupPlan.PickSweep"/>), skipping goals a stalled wave could not reach. Null when the whole map is fresh.</summary>
    private CellCoord? SweepGoal(RecruitKnowledge k, LeptonCoord centre, int tick)
    {
        var view = k.View;
        return MopupPlan.PickSweep(k.Rules, _stamp, _stampW, view.MapWidth, view.MapHeight, tick, new CellCoord(centre.X / 256, centre.Y / 256),
            _targetBuildings, c => view.IsPassable(c, Locomotion.Tracked), c => _avoid.Count > 0 && Avoided(c, tick), HuntHints(tick));
    }

    /// <summary>The own building (in slot order) whose health fell since the previous decision, if any; with the Respond option
    /// (M4-12) also a harvester that is being shot (losing the only harvester was the most common way games froze).</summary>
    private ViewActor? FindAttacked(RecruitKnowledge k)
    {
        ViewActor? hit = null;
        foreach (ViewActor b in k.Buildings)
        {
            ulong key = ((ulong)b.Id.Index << 16) | b.Id.Generation;
            if (hit is null && _lastHealth.TryGetValue(key, out int prev) && b.Health < prev) hit = b;
            _lastHealth[key] = b.Health;
        }
        if (!Options.Respond) return hit;
        foreach (ViewActor h in k.Harvesters)
        {
            ulong key = RecruitKnowledge.KeyOf(h) | (1UL << 62);   // buildings use (index, generation) with no kind bits: keep apart
            if (hit is null && !h.Underground && _lastHealth.TryGetValue(key, out int prev) && h.Health < prev) hit = h;
            _lastHealth[key] = h.Health;
        }
        return hit;
    }

    /// <summary>VET-6: the second prong takes every other unit, but a unit of rank <see cref="RankedTogether"/> or more always stays in prong A.
    /// <paramref name="idx"/> only advances for the other units, so without ranks the split is the same alternation as before.</summary>
    internal static bool InSquadB(ViewActor a, ref int idx) => a.Rank < RankedTogether && (idx++ & 1) == 1;

    internal static CellCoord? NearestEnemyTo(RecruitKnowledge k, ViewActor victim)
    {
        long best = (long)DefendRadiusCells * DefendRadiusCells;
        CellCoord? found = null;
        bool foundR3 = false;   // VET-6: a visible rank-3 enemy in range beats any nearer lower-rank one (the defence itself stays first)
        foreach (ViewActor e in k.Visible)
        {
            if (e.Relation != Relation.Enemy) continue;
            long dx = e.Cell.X - victim.Cell.X, dy = e.Cell.Y - victim.Cell.Y, d = dx * dx + dy * dy;
            if (d > (long)DefendRadiusCells * DefendRadiusCells) continue;
            bool r3 = e.Rank >= VeterancyValue.MaxRank;
            if (foundR3 && !r3) continue;
            if (r3 && !foundR3) { best = d; found = e.Cell; foundR3 = true; continue; }
            if (d > best) continue;
            if (found is not null && d == best) continue;
            best = d; found = e.Cell;
        }
        return found;
    }

    /// <summary>VET-6: units of this rank or higher are never split across squads (prongs, raiding party).</summary>
    public const int RankedTogether = 2;

    /// <summary>VET-6 focus fire: cells (Chebyshev radius) within which an assaulting unit is told to shoot a visible rank-3 enemy.</summary>
    public const int FocusRank3Cells = 10;   // (tune)

    /// <summary>
    /// VET-6: the visible enemy rank-3 ground unit nearest to <paramref name="from"/> within <see cref="FocusRank3Cells"/>, or null. Equal
    /// distance keeps the first in list order. Rank 0-2 units are never returned (they stay with the normal attack-move targeting).
    /// </summary>
    internal static ViewActor? PickFocus(IReadOnlyList<ViewActor> visible, CellCoord from, Rts.Sim.Rules.SimRules rules)
    {
        long best = long.MaxValue;
        ViewActor? pick = null;
        foreach (ViewActor e in visible)
        {
            if (e.Relation != Relation.Enemy || !e.IsMobile || e.Rank < VeterancyValue.MaxRank || e.Ghost) continue;
            if (e.Kind == ActorKind.Vehicle && rules.Vehicles[e.TypeIndex].Locomotion == Locomotion.Air) continue;
            if (Chebyshev(e.Cell, from) > FocusRank3Cells) continue;
            long dx = e.Cell.X - from.X, dy = e.Cell.Y - from.Y, d = dx * dx + dy * dy;
            if (d >= best) continue;
            best = d; pick = e;
        }
        return pick;
    }

    /// <summary>s44 (A-02) focus_fire: the lowest-health visible enemy mobile unit (not aircraft) that <paramref name="a"/>'s gun already reaches; ties go to the lower slot.</summary>
    internal static ViewActor? PickWeakestInRange(IReadOnlyList<ViewActor> visible, Rts.Sim.Rules.SimRules rules, ViewActor a, int range)
    {
        if (range <= 0) return null;
        long reach2 = (long)range * range;
        ViewActor? pick = null;
        foreach (ViewActor e in visible)
        {
            if (e.Relation != Relation.Enemy || !e.IsMobile || e.Ghost) continue;
            if (e.Kind == ActorKind.Vehicle && rules.Vehicles[e.TypeIndex].Locomotion == Locomotion.Air) continue;
            long dx = e.Position.X - a.Position.X, dy = e.Position.Y - a.Position.Y;
            if (dx * dx + dy * dy > reach2) continue;
            if (pick is ViewActor p && (e.Health > p.Health || (e.Health == p.Health && e.Id.Index >= p.Id.Index))) continue;
            pick = e;
        }
        return pick;
    }

    private bool AnyRank3(RecruitKnowledge k)
    {
        foreach (ViewActor e in k.Visible) if (e.Relation == Relation.Enemy && e.Rank >= VeterancyValue.MaxRank) return true;
        return false;
    }

    private static int Chebyshev(CellCoord a, CellCoord b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
    // ---- M3-21: AI save/restore. Appended at the end of the class; the format is private to the matching Restore. ----

    /// <summary>M3-21: writes the wave state: phase, target player, roster and squads, staging cells, thresholds, route position, avoid list,
    /// stuck watchdog and the counters. The scout route and the home cell are rebuilt by Start from the saved start cell.</summary>
    internal void Snapshot(BinaryWriter w)
    {
        w.Write(_nextThreshold); w.Write(_nextInterval); w.Write(_bias);
        AiSnapshot.WriteMap(w, _lastHealth, (bw, v) => bw.Write(v));
        AiSnapshot.WriteKeys(w, _roster);
        w.Write(_scoutIdx); w.Write((byte)_phase);
        w.Write(_lastWave); w.Write(_stageSince); w.Write(_launchSize);
        AiSnapshot.WriteCell(w, _stage); AiSnapshot.WriteCell(w, _stageB);
        AiSnapshot.WriteKeys(w, _squadB);
        w.Write(_prong); w.Write(_launchHealth); w.Write(_cooldownUntil);
        w.Write(_targetPlayer); w.Write(_targetSince);
        w.Write(_progressTick); w.Write(_progressScore);
        w.Write(_avoid.Count);
        foreach (var a in _avoid) { AiSnapshot.WriteCell(w, a.Cell); w.Write(a.Until); }
        AiSnapshot.WriteCell(w, _lastGoal);
        AiSnapshot.WriteMap(w, _still, (bw, v) => { AiSnapshot.WriteCell(bw, v.Cell); bw.Write(v.Since); bw.Write(v.Times); });
        w.Write(GroupRetreats); w.Write(Prongs); w.Write(Waves); w.Write(Defences); w.Write(Reinforcements); w.Write(StaleWaves); w.Write(Unstuck);
        w.Write(_aheadWave);   // M4-16
        w.Write(_launchValue); w.Write(_required);   // M4-16 r4
        w.Write(_eShortVal); w.Write(_eShortBonus); w.Write(_eShortTick); w.Write(_eLongVal); w.Write(_eLongBonus); w.Write(_eLongTick);   // VET-6
        w.Write(Mopups);   // S14
        w.Write(_beatenSince); w.Write(_threatTick); w.Write(_sweepFound); w.Write(_sweepMark); w.Write(_stampW); w.Write(_stamp.Length);   // S22
        foreach (int v in _stamp) w.Write(v);
        w.Write(_siegeWave); w.Write(_siegeHave); w.Write(_failedWaves); w.Write(SiegeWaves); w.Write(SiegeHolds);   // S15
        AiSnapshot.WriteId(w, _siegeId); AiSnapshot.WriteId(w, _siegeIssued); AiSnapshot.WriteCell(w, _siegeCell);
        w.Write(_idleNearSince); w.Write(NearStalls);   // s23 D-235 (layout 7 and later)
    }

    /// <summary>s30: writes the hunt memory (only called when <see cref="HuntDirty"/>, so saves of games without <c>mopup_hunt</c> are unchanged).</summary>
    internal void SnapshotHunt(BinaryWriter w)
    {
        w.Write(_site.Length); w.Write(_site);
        AiSnapshot.WriteCell(w, _huntCell); w.Write(_huntTick); w.Write(_depVal); w.Write(_depTick);
    }

    /// <summary>s30: reads what <see cref="SnapshotHunt"/> wrote.</summary>
    internal void RestoreHunt(BinaryReader r)
    {
        int n = AiSnapshot.Count(r);
        _site = r.ReadBytes(n);
        _huntCell = AiSnapshot.ReadCell(r); _huntTick = r.ReadInt32(); _depVal = r.ReadInt32(); _depTick = r.ReadInt32();
        _huntTouched = true;
    }

    /// <summary>S24: writes the launched-order memory (only called when <see cref="OrdersDirty"/>).</summary>
    internal void SnapshotOrders(BinaryWriter w) { foreach (int v in _attackDone) w.Write(v); }

    /// <summary>S24: reads what <see cref="SnapshotOrders"/> wrote.</summary>
    internal void RestoreOrders(BinaryReader r) { for (int i = 0; i < _attackDone.Length; i++) _attackDone[i] = r.ReadInt32(); }

    /// <summary>M8-06: writes the scripted-wave memory (only called when <see cref="HookDirty"/>).</summary>
    internal void SnapshotHooks(BinaryWriter w)
    {
        w.Write(_hookForce); w.Write(_hookWaveActive);
        AiSnapshot.WriteCell(w, _hookForceCell); AiSnapshot.WriteCell(w, _hookWaveCell);
    }

    /// <summary>M8-06: reads what <see cref="SnapshotHooks"/> wrote.</summary>
    internal void RestoreHooks(BinaryReader r)
    {
        _hookForce = r.ReadBoolean(); _hookWaveActive = r.ReadBoolean();
        _hookForceCell = AiSnapshot.ReadCell(r); _hookWaveCell = AiSnapshot.ReadCell(r);
    }

    /// <summary>M8-06: switches to another tier's profile (AI.SetTier): the wave threshold used for the NEXT reroll and the option flags change;
    /// the drawn <c>_nextThreshold</c>, phase, roster, gate state and timers are kept.</summary>
    internal void Retune(DifficultyProfile p, bool keepRetreatFloor, int floor)
    {
        _threshold = Math.Max(1, p.AttackThreshold);
        var o = MilitaryOptions.From(p);
        Options = keepRetreatFloor ? o with { RetreatPct = Math.Max(o.RetreatPct, floor) } : o;
    }

    /// <summary>M3-21: reads what <see cref="Snapshot"/> wrote. Call after Start.</summary>
    internal void Restore(BinaryReader r, bool mopup = true, bool endgame = true)
    {
        _nextThreshold = r.ReadInt32(); _nextInterval = r.ReadInt32(); _bias = r.ReadInt32();
        AiSnapshot.ReadMap(r, _lastHealth, br => br.ReadInt32());
        AiSnapshot.ReadKeys(r, _roster);
        _scoutIdx = r.ReadInt32(); _phase = (Phase)r.ReadByte();
        _lastWave = r.ReadInt32(); _stageSince = r.ReadInt32(); _launchSize = r.ReadInt32();
        _stage = AiSnapshot.ReadCell(r); _stageB = AiSnapshot.ReadCell(r);
        AiSnapshot.ReadKeys(r, _squadB);
        _prong = r.ReadBoolean(); _launchHealth = r.ReadInt64(); _cooldownUntil = r.ReadInt32();
        _targetPlayer = r.ReadInt32(); _targetSince = r.ReadInt32();
        _progressTick = r.ReadInt32(); _progressScore = r.ReadInt32();
        int n = AiSnapshot.Count(r);
        _avoid.Clear();
        for (int i = 0; i < n; i++) _avoid.Add((AiSnapshot.ReadCell(r), r.ReadInt32()));
        _lastGoal = AiSnapshot.ReadCell(r);
        AiSnapshot.ReadMap(r, _still, br => (AiSnapshot.ReadCell(br), br.ReadInt32(), br.ReadInt32()));
        GroupRetreats = r.ReadInt32(); Prongs = r.ReadInt32(); Waves = r.ReadInt32(); Defences = r.ReadInt32(); Reinforcements = r.ReadInt32();
        StaleWaves = r.ReadInt32(); Unstuck = r.ReadInt32();
        _aheadWave = r.ReadBoolean();   // M4-16
        _launchValue = r.ReadInt32(); _required = r.ReadInt32();   // M4-16 r4
        _eShortVal = r.ReadInt32(); _eShortBonus = r.ReadInt32(); _eShortTick = r.ReadInt32(); _eLongVal = r.ReadInt32(); _eLongBonus = r.ReadInt32(); _eLongTick = r.ReadInt32();   // VET-6
        Mopups = r.ReadInt32();   // S14
        if (mopup)   // S22 (saves of layout 5 and later)
        {
            _beatenSince = r.ReadInt32(); _threatTick = r.ReadInt32(); _sweepFound = r.ReadInt32(); _sweepMark = r.ReadInt32(); _stampW = r.ReadInt32();
            _stamp = new int[AiSnapshot.Count(r)];
            for (int i = 0; i < _stamp.Length; i++) _stamp[i] = r.ReadInt32();
        }
        _siegeWave = r.ReadBoolean(); _siegeHave = r.ReadBoolean(); _failedWaves = r.ReadInt32(); SiegeWaves = r.ReadInt32(); SiegeHolds = r.ReadInt32();   // S15
        _siegeId = AiSnapshot.ReadId(r); _siegeIssued = AiSnapshot.ReadId(r); _siegeCell = AiSnapshot.ReadCell(r);
        if (endgame) { _idleNearSince = r.ReadInt32(); NearStalls = r.ReadInt32(); }   // s23 D-235
        if (_scoutRoute.Count > 0) _scoutIdx = Math.Clamp(_scoutIdx, 0, _scoutRoute.Count - 1);
    }
}
