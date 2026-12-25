// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.AI.Recruit;
using Rts.AI.Recruit.Support;
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace Rts.AI;

/// <summary>
/// "recruit": the tier 1 economy skirmish AI. Honest (sees only its <see cref="PlayerView"/>), slow and simple:
/// a fixed structure build order, a seeded unit mix, one harvester that is never replaced, no repair, and slow attack
/// waves (see the manager classes in Rts.AI.Recruit). Deterministic: no state from outside the view, decisions on the
/// profile's interval.
/// </summary>
public sealed class RecruitAi : IAiPlayer, IAiSnapshotable, IHookableAi
{
    private DifficultyProfile _profile;
    private DifficultyProfile _baseProfile;     // M8-06: the profile the AI was created with; Init builds from it so a restored AI rebuilds identically; S51 D-353: Start may swap in the layout + matchup faction keys
    private int _servedWaveSeq;   // M8-06: last AI.Wave sequence number served (saved)
    private int _offeredSeq;   // S73: the call offered as a second group this decision (not saved: set and used in one decision)
    private readonly RecruitKnowledge _k = new();
    private readonly EconomyManager _economy = new();
    private readonly MilitaryManager _military;
    private readonly List<ViewActor> _knownBuildings = new();
    private AiContext? _ctx;
    // built on the first Think, when the view says which faction this slot plays
    private RecruitFaction? _faction;
    private BuildOrderManager? _build;
    private ProductionManager? _production;
    private IFactionTactics? _tactics;
    // M3-11: tier capabilities, each gated on a profile flag (see data/ai/difficulty.toml)
    private TierPlanner? _planner;
    private readonly Squads _squads = new();
    private readonly RepairManager _repair = new();
    private readonly ScatterManager _scatter = new();
    private readonly RetreatManager _retreat = new();
    private readonly HarassManager _harass = new();
    private readonly RaidManager _raid = new();   // S24 (M5-12): the commander's Raid order
    private readonly ScoutManager _scout = new();
    private readonly UpgradeManager _upgrades = new();
    private readonly SurrenderManager _surrender = new();   // S74 (D-456)
    private readonly SuperweaponManager _superweapons = new();
    // M4-12: garrisons and the no-income rescue
    private readonly GarrisonManager _garrison = new();
    private readonly EconomyRescue _rescue = new();
    private readonly string _id;
    private int _planApplied = -1;   // S56 A-09: IssuedTick of the build plan whose opener was last applied (-1 = none)

    /// <summary>Creates the AI for a tier's profile. The capabilities (repair, harvester replacement, scouting, ...) come from the
    /// profile's flags; a profile with none set is the tier 1 Recruit.</summary>
    public RecruitAi(DifficultyProfile profile) : this(profile, AiRegistry.RecruitId) { }

    /// <summary>Creates the AI under a registry id (the same AI is registered as "recruit" and as "tiered").</summary>
    public RecruitAi(DifficultyProfile profile, string id)
    {
        _profile = _baseProfile = profile;
        _id = id;
        _military = new MilitaryManager(profile.AttackThreshold) { Options = MilitaryOptions.From(profile) };
    }

    /// <inheritdoc />
    public string Id => _id;

    /// <summary>Harvesters built to replace lost ones.</summary>
    public int HarvestersReplaced => _planner?.HarvestersReplaced ?? 0;

    /// <summary>Repair orders given.</summary>
    public int Repairs => _repair.Orders;

    /// <summary>Scatter orders given.</summary>
    public int Scatters => _scatter.Orders;

    /// <summary>Units sent home by the retreat rule.</summary>
    public int Retreats => _retreat.Count;

    /// <summary>Waves called off for losing too much strength.</summary>
    public int GroupRetreats => _military.GroupRetreats;

    /// <summary>Waves launched as two prongs.</summary>
    public int Prongs => _military.Prongs;

    /// <summary>Raiding parties formed.</summary>
    public int RaidParties => _harass.Parties;

    /// <summary>Attack orders given by raiders.</summary>
    public int RaidStrikes => _harass.Strikes;

    /// <summary>S24: raid groups formed for a commander's Raid order.</summary>
    public int OrderRaidGroups => _raid.Groups;

    /// <summary>S24: units in the commander-order raid group now.</summary>
    public int OrderRaidSize => _raid.Size;

    /// <summary>S24: orders given by commander-order raid groups.</summary>
    public int OrderRaidStrikes => _raid.Strikes;

    /// <summary>S24: commander-order raid groups that retreated.</summary>
    public int OrderRaidRetreats => _raid.Retreats;

    /// <summary>Scouts sent.</summary>
    public int Scouts => _scout.Sent;

    /// <summary>Upgrades ordered.</summary>
    public int UpgradesOrdered => _upgrades.Ordered;

    /// <summary>Special (superweapon) commands issued.</summary>
    public int SuperweaponsFired => _superweapons.Fired;

    /// <summary>Aircraft queued.</summary>
    public int AircraftOrdered => _planner?.AircraftOrdered ?? 0;

    /// <summary>Percent of seen enemy units that are heavily armoured (the mix input).</summary>
    public int EnemyHeavyShare => _planner?.HeavyShare ?? 0;

    /// <summary>Structures placed.</summary>
    public int StructuresPlaced => _build?.Placed ?? 0;

    /// <summary>Units queued.</summary>
    public int UnitsQueued => _production?.Queued ?? 0;

    /// <summary>Ready-structure placements that failed before issue (no site found, or the view refused it); M13-06 counts both.</summary>
    public int Unplaceable => _build?.Unplaceable ?? 0;

    /// <summary>M13-06: finished structures cancelled because no site could be found.</summary>
    public int CancelledReady => _build?.Cancelled ?? 0;

    /// <summary>Attack waves launched.</summary>
    public int Waves => _military.Waves;

    /// <summary>M4-12: Enter orders given to fill garrisons.</summary>
    public int GarrisonOrders => _garrison.Orders;

    /// <summary>M4-12: most own soldiers inside garrisons at once.</summary>
    public int PeakGarrisoned => _garrison.PeakOccupants;

    /// <summary>M4-12: structures sold to pay for a harvester after every harvester was lost.</summary>
    public int StructuresSold => _rescue.Sold;

    /// <summary>M4-16: decisions on which tech spending was held because the known enemy army was bigger.</summary>
    public int TechHolds => _build?.TechSkips ?? 0;

    /// <summary>M4-12: the enemy player waves go for (-1 while none is known).</summary>
    public int TargetPlayer => _military.TargetPlayer;

    /// <summary>M4-12 (diagnostics): the wave manager's state in one line.</summary>
    public string MilitaryDebug => _military.Debug;

    /// <summary>S56 A-09 (tests): the structure build order now.</summary>
    internal IReadOnlyList<string> BuildOrder => _build?.Order ?? [];

    /// <summary>s41 (tests): the army manager.</summary>
    internal MilitaryManager Military => _military;

    /// <summary>s41 (tests): the production rally cell (default before the first decision).</summary>
    internal CellCoord RallyCell => _production?.Rally ?? default;

    /// <summary>M4-12: units sent after a wave already on the attack.</summary>
    public int Reinforcements => _military.Reinforcements;

    /// <summary>M4-12: waves ended because they destroyed nothing for a long time.</summary>
    public int StaleWaves => _military.StaleWaves;

    /// <summary>M4-12: highest tech tier the player has reached, and the first tick it reached tier 2 / tier 3 (-1 = never).</summary>
    public int MaxTier { get; private set; } = 1;

    /// <summary>M4-12: first tick at tech tier 2 (-1 = never).</summary>
    public int Tier2Tick { get; private set; } = -1;

    /// <summary>M4-12: first tick at tech tier 3 (-1 = never).</summary>
    public int Tier3Tick { get; private set; } = -1;

    /// <summary>Directorate: Bores ordered to deploy into Hatches (0 for Authority).</summary>
    public int HatchesDug => (_tactics as DirectorateTactics)?.Digs ?? 0;

    /// <summary>Directorate: Enter orders given for network transit (0 for Authority).</summary>
    public int TunnelOrders => (_tactics as DirectorateTactics)?.Transits ?? 0;

    /// <summary>Directorate: Move orders that took infantry off irradiated cells (0 for Authority).</summary>
    public int RadiationMoves => (_tactics as DirectorateTactics)?.RadiationMoves ?? 0;

    /// <summary>M6-10: Left Behind unpack orders (0 for other factions).</summary>
    public int Unpacks => (_tactics as LeftBehindTactics)?.Unpacks ?? 0;

    /// <summary>M6-10: Left Behind raid orders.</summary>
    public int RaidOrders => (_tactics as LeftBehindTactics)?.RaidOrders ?? 0;

    /// <summary>M6-10: Left Behind salvage orders.</summary>
    public int SalvageOrders => (_tactics as LeftBehindTactics)?.SalvageOrders ?? 0;

    /// <summary>M6-10: Left Behind relocations started / finished.</summary>
    public int Relocations => (_tactics as LeftBehindTactics)?.Relocations ?? 0;

    /// <summary>M6-10: Left Behind relocations that finished.</summary>
    public int RelocationsDone => (_tactics as LeftBehindTactics)?.RelocationsDone ?? 0;

    /// <summary>M6-10 (diagnostics): the Left Behind threat reading.</summary>
    public string LeftBehindDebug => (_tactics as LeftBehindTactics)?.Debug ?? "";

    /// <summary>M6-10: Left Behind relocations abandoned on the timeout.</summary>
    public int RelocationsAborted => (_tactics as LeftBehindTactics)?.RelocationsAborted ?? 0;

    /// <summary>s71: siege guns unpacked so far (0 for factions without one).</summary>
    public int SiegeUnpacks => _special?.Unpacks ?? 0;

    /// <summary>M6-10: Second Drift orders.</summary>
    public int StormOrders => (_tactics as LeftBehindTactics)?.StormOrders ?? 0;

    /// <summary>M7-10: Expedition Command Ship Deploy orders (0 for other factions).</summary>
    public int Deploys => (_tactics as ExpeditionTactics)?.Deploys ?? 0;
    /// <summary>M7-10: ship strike targets chosen.</summary>
    public int FleetStrikes => (_tactics as ExpeditionTactics)?.Strikes ?? 0;
    /// <summary>M7-10: orders that sent convoy escorts.</summary>
    public int EscortOrders => (_tactics as ExpeditionTactics)?.EscortOrders ?? 0;
    /// <summary>M7-10: Expedition withdraws started.</summary>
    public int Withdrawals => (_tactics as ExpeditionTactics)?.Withdrawals ?? 0;
    /// <summary>M7-10: ship orders skipped because the goal was not in the ship's sea.</summary>
    public int DroppedShipOrders => (_tactics as ExpeditionTactics)?.Dropped ?? 0;
    /// <summary>M7-10: carrier sorties ordered.</summary>
    public int Sorties => (_tactics as ExpeditionTactics)?.Sorties ?? 0;
    /// <summary>M13-35 (diagnostics): the Expedition landing-site line.</summary>
    public string ExpeditionSite => (_tactics as ExpeditionTactics)?.SiteInfo ?? "";
    public string ExpeditionDebug => (_tactics as ExpeditionTactics)?.Debug ?? "";

    /// <summary>
    /// M8-06 (D-051): the mission script's AI.* flags for this decision, read by the driver outside Step just before Think. Priority over an LLM
    /// directive: AI.Attack replaces the directive's attack cell, AI.Defend replaces its rally cell; everything else of a directive still applies.
    /// AI.SetTier swaps the profile: flags and numbers read from it (repair, upgrades, retreat percent, wave threshold of the next reroll,
    /// decision interval and command delay in the driver, planner/tactics gates read from the profile) follow the new tier; all state carries
    /// over (build order list, supply margin and faction tactics chosen at init from the AI's own profile, drawn wave trigger, roster, timers, squads, scout route, RNG).
    /// </summary>
    public void ApplyHooks(AiHooks hooks, DifficultyProfile profile)
    {
        if (_faction is not null) profile = profile.ForFaction((int)_faction.Faction);   // S15 lbknob: the faction's own version of the tier
        if (!ReferenceEquals(profile, _profile))
        {
            _profile = profile;
            _planner?.SetProfile(profile);
            _military.Retune(profile, _tactics is ExpeditionTactics || FloorPct > 0, FloorPct);   // s30 retreat_floor_pct
        }
        _military.MissionBot = true;   // S22: a mission AI (the driver reads script hooks) never mops up: campaign behaviour unchanged
        _hookAttack = hooks.AttackCell; _hookDefend = hooks.DefendCell;
        _k.Held = hooks.Held;   // S67 (D-419): script-owned actors are never sold or ordered
        ServeWaves(hooks);
    }

    /// <summary>
    /// S67 #69 / S73: every AI.Wave call is one wave to its own zone, in the order called. The next one is requested once the previous wave has
    /// ended; while that wave is still out, a call for another zone is offered to the military as a second group.
    /// </summary>
    private void ServeWaves(AiHooks hooks)
    {
        _military.FlankOffer = null;
        IReadOnlyList<AiWave> waves = hooks.PendingWaves ?? SameZone(hooks);
        if (_servedWaveSeq > 0)
        {
            bool listed = false;
            foreach (AiWave w in waves) listed |= w.Seq == _servedWaveSeq;
            if (!listed) _military.CancelRequest();   // AI.Clear: a wave asked for but not yet launched is off
        }
        foreach (AiWave w in waves)
        {
            if (w.Seq <= _servedWaveSeq) continue;
            if (w.Cell is not CellCoord cell) { _servedWaveSeq = w.Seq; continue; }   // without a usable zone the call is still served
            if (_military.HookDirty) { _military.FlankOffer = cell; _offeredSeq = w.Seq; return; }
            _servedWaveSeq = w.Seq;
            _military.RequestWave(cell);
            return;
        }
        _servedWaveSeq = Math.Max(_servedWaveSeq, hooks.WaveSeq);
    }

    /// <summary>S73: a hook source without a call list (test sources): every unserved call goes to the latest zone.</summary>
    private static List<AiWave> SameZone(AiHooks hooks)
    {
        var list = new List<AiWave>();
        for (int seq = 1; seq <= hooks.WaveSeq; seq++) list.Add(new AiWave(seq, hooks.WaveCell));
        return list;
    }

    private CellCoord? _hookAttack, _hookDefend;
    private SpecialistManager? _special;   // s71 (M22)
    private SupportManager? _support;   // S73 (M23-01)

    /// <summary>S73 (tests, statistics): jobs done by each support role, by its name, in role order.</summary>
    public IEnumerable<(string Role, int Jobs)> SupportJobs() { foreach (ISupportRole r in _support?.Roles ?? Array.Empty<ISupportRole>()) yield return (r.Id, r.Jobs); }

    /// <summary>S74 (measurements): how the side stands by its own reckoning: its army, the enemy army it has seen, structures now and at most, units, wall pieces, surrender.</summary>
    public (int Army, int EnemySeen, int Standing, int Peak, int Units, int Walls, bool GaveUp) Standing() => (_planner?.OwnArmyValue ?? 0, _planner?.EnemyArmyLong ?? 0,
        _surrender.Base.Now, _surrender.Base.Peak, _k.Army.Count, _support?.WallPieces ?? 0, _surrender.Given);

    /// <summary>S73: jobs done by one support role.</summary>
    public int SupportJobs(string role) { foreach (var j in SupportJobs()) if (j.Role == role) return j.Jobs; return 0; }

    /// <summary>M8-06 (diagnostics and tests): the tier of the profile in force (follows AI.SetTier).</summary>
    public int ActiveTier => _profile.Tier;

    /// <summary>S55 (tests): the profile in force, including the layout + biome scoped faction keys taken at <see cref="Start"/>.</summary>
    internal DifficultyProfile ActiveProfile => _profile;

    /// <summary>M8-06: last AI.Wave sequence number served.</summary>
    public int ServedWaveSeq => _servedWaveSeq;

    /// <inheritdoc />
    public void Start(AiContext ctx)
    {
        _ctx = ctx;
        // S51 (D-353): the driver may hand over the layout + matchup version of the faction keys; the rest of the profile stays the one
        // this AI was created with. Same instance (every game without a matching [matchup...] table) = nothing changes.
        if (!ReferenceEquals(ctx.Profile.FactionKeys, _baseProfile.FactionKeys) && ctx.Profile.FactionKeys.Matchups.Count > 0)
        {
            // S55 (M16-A-06): WithFactionKeys also re-keys the [faction.<id>.tier<N>] versions; before, Init's ForFaction returned them on the old keys, so no
            // matchup / biome key (and no build lever) ever reached an Authority, Directorate or Left Behind AI at tier 3.
            bool same = ReferenceEquals(_profile, _baseProfile);
            _baseProfile = _baseProfile.WithFactionKeys(ctx.Profile.FactionKeys);
            _profile = same ? _baseProfile : _profile.WithFactionKeys(ctx.Profile.FactionKeys);
        }
        if (ctx.Profile.RosterOn && !_baseProfile.RosterOn)   // S68 D-434: the driver switches roster_mix on for generator maps
        {
            bool same = ReferenceEquals(_profile, _baseProfile);
            _baseProfile = _baseProfile.WithRoster();
            _profile = same ? _baseProfile : _profile.WithRoster();
        }
        _military.Start(ctx);
        _scout.Start(ctx);
    }

    /// <summary>Creates the faction-dependent managers (once, on the first decision). The seeded generator is consumed in the
    /// same order as before the factions were split, so Authority games are unchanged.</summary>
    private void Init(Faction faction)
    {
        _faction = RecruitFaction.For(faction);
        // S15 lbknob: the faction's own version of the tier ([faction.<id>.tier<N>] in difficulty.toml); the shared profile when none
        DifficultyProfile bp = _baseProfile.ForFaction((int)faction);
        if (!ReferenceEquals(bp, _baseProfile))
        {
            _military.Retune(bp, false, 0);
            _military.ShiftFirstTrigger(bp.AttackThreshold - _baseProfile.AttackThreshold);   // the first trigger was drawn in Start from the shared threshold
        }
        _profile = _profile.ForFaction((int)faction);
        _military.CommitRatioPct = bp.FactionKeys.CommitRatio((int)faction);   // s29 siege_commit_ratio (0 = today's behaviour)
        _military.MopupHunt = bp.FactionKeys.MopupHunt((int)faction);   // s30 mopup_hunt (off = today's behaviour)
        _tactics = _faction.CreateTactics(bp);
        _build = new BuildOrderManager(_faction.OrderFor(bp.BuildRepertoire), _faction.PowerId, _faction.YardId)
        { ReserveInProgress = bp.RespondToAttacks, SupplyMargin = BuildOrderManager.MarginFor(bp) };   // M4-12 (tier 2+); SUP-5 margin by tier
        _planner = new TierPlanner(bp, _faction);
        _build.HoldStep = id => _planner.Behind && _planner.IsTech(id);   // M4-16
        // S16 (Q-67): the Directorate at tiers 2-3 keeps its tech spending (Isotope Works, Rad Mortar) until it has an early army.
        if (faction == Faction.Directorate && TierPlanner.HoldsDirectorateTech(bp.Tier))
        {
            Func<string, bool> prev = _build.HoldStep;
            int holdArmy = TierPlanner.DirectorateTechArmyFor(bp.Tier);
            _build.HoldStep = id => prev(id) || TierPlanner.IsDirectorateEarlyTech(id) && _k.Army.Count + _k.Home.Count + _k.Detached.Count < holdArmy;
        }
        {
            // S59 (D-383): an opener with army_before_late_tech holds its late tech (tier-3 gate, superweapon) until the army stands; research and the tier-2 gate never wait (s59: holding them lost every game)
            Func<string, bool> prev = _build.HoldStep;
            _build.HoldStep = id => prev(id) || _planner.Plan.ArmyBeforeLateTech > 0 && _planner.IsLateTech(id)
                && _k.Army.Count + _k.Home.Count + _k.Detached.Count < _planner.Plan.ArmyBeforeLateTech;
        }
        _production = new ProductionManager(_faction, _tactics, _planner);
        _special = new SpecialistManager(_faction, _planner);   // s71
        _production.Specialists = _special;
        _support = new SupportManager(_faction, _planner, _ctx is null ? Array.Empty<CellCoord>() : StartRoute.For(_ctx, centreSecond: false, draw: false));   // S73
        _production.Support = _support;
        _support.Attach(_build);   // S74: walls and gates
        if (_ctx is not null) _production.StartAt(_ctx.StartCell);   // s32 start-corner bias: never rally to the unset (0,0)
        _production.Start(_ctx!.Rng);
        if (!ReferenceEquals(_profile, bp)) _planner.SetProfile(_profile);   // M8-06: a tier forced before the first decision
        _military.Tactics = _tactics;
        _tactics?.Start(_ctx);
        if (_tactics is LeftBehindTactics lb) lb.Attach(_squads);   // M6-10
        if (_tactics is ExpeditionTactics ex)   // M7-10
        {
            ex.Attach(_squads, _military);
            _build.Placer = ex.PlaceBeacon;
            Func<string, bool> tech = _build.HoldStep!;
            _build.HoldStep = id => tech(id) || ex.NoSite(_k, id);
            _retreat.RepairAll = true;
            _military.ThresholdBonus = ExpeditionTactics.WaveBonus;
            _military.RerollNow();
            _military.Options = _military.Options with { RetreatPct = Math.Max(_military.Options.RetreatPct, FloorPct) };
        }
        else if (FloorPct > 0) _military.Options = _military.Options with { RetreatPct = Math.Max(_military.Options.RetreatPct, FloorPct) };   // s30 retreat_floor_pct
    }

    /// <summary>s30: the retreat floor in force: the faction's <c>retreat_floor_pct</c> when set, else <see cref="ExpeditionTactics.RetreatPct"/> for the
    /// Expedition and 0 (no floor) for the others.</summary>
    private int FloorPct => _faction is { } f && _profile.FactionKeys.RetreatFloor((int)f.Faction) is >= 0 and var v ? v
        : _tactics is ExpeditionTactics ? ExpeditionTactics.RetreatPct : 0;

    /// <summary>The retreat health percent in force (never below <see cref="FloorPct"/>: 40 for the Expedition unless <c>retreat_floor_pct</c> says otherwise).</summary>
    private int RetreatBase => Math.Max(_profile.RetreatHealthPct, FloorPct);

    /// <summary>M4-12: no harvester alive and the funds do not cover a new one: only an attack can still win the game.</summary>
    private bool AllIn()
    {
        if (_rescue.Broke) return true;   // income stalled (map mined out): the garrison joins the last army
        if (_k.Harvesters.Count > 0) return false;
        int harv = SimRules.IndexOf(_k.Rules.Vehicles, _faction!.HarvesterId, v => v.Id);
        return harv < 0 || _k.Hud.Cash + _k.Hud.Stored < _k.Rules.Vehicles[harv].Cost
            || !_k.Buildable(ProductionCategory.Vehicle, harv);
    }

    /// <inheritdoc />
    public void Think(PlayerView view, ICommandSink sink)
    {
        if (_faction is null) Init(view.Faction);
        _support!.Prepare(_k, view.Rules);   // S73
        _k.Refresh(view, _faction!.YardId);
        if (_k.Hud.Defeated) return;
        _surrender.Allowed = view.MaySurrender && _profile.FactionKeys.TuningOf((int)_faction.Faction).Surrender == 1;
        int tier = view.Tier;
        if (tier >= 2 && Tier2Tick < 0) Tier2Tick = view.Tick;
        if (tier >= 3 && Tier3Tick < 0) Tier3Tick = view.Tick;
        if (tier > MaxTier) MaxTier = tier;
        view.CopyKnownEnemyBuildings(_knownBuildings);
        _squads.Apply(_k);
        _raid.Detach(_k);   // S24: a commander-order raid group is not part of the army
        _military.DetachFlank(_k);   // S73: nor is a second scripted group
        _planner!.Observe(_k, _knownBuildings);
        _surrender.Think(_k, sink, _planner);   // S74: judges the armies just counted
        // s36: before the directive (it reads no directive value), so the guard below sees this decision's armies
        // M5-02: the commander's directive, as knob values for this decision (Directive.None gives the values the managers always used)
        DirectiveBias bias = DirectiveBias.For(view.Directive);
        if (_hookAttack is CellCoord hookAttack) bias = bias with { AttackCell = hookAttack };   // M8-06: script hooks beat the directive
        if (_hookDefend is CellCoord hookDefend) bias = bias with { RallyCell = hookDefend };
        IReadOnlyList<CommanderOrder> orders = view.CommanderOrders;   // S24 (M5-12): standing orders; all empty = nothing below changes
        if (_planner.CommandBehind || !_planner.CommandArmyReady) (bias, orders) = DirectiveGuard.WhileBehind(bias, orders);   // s36 (M5-14, D-278)
        if (MilitaryManager.HoldCellOf(orders) is CellCoord holdCell && _hookDefend is null) bias = bias with { RallyCell = holdCell };   // HoldCell: the army rallies there
        _military.Orders = orders;
        EconomyOrders.Apply(orders, _planner!, _build!, _production!);   // S24 (s24-dai2): ExpandTo / TechTo / Reserve
        _military.HookAttack = _hookAttack;
        _military.HookHold = _hookDefend is not null && _hookAttack is null;   // Defend holds waves; an Attack hook (also set) wins
        _military.Bias = bias; _production!.Bias = bias; _planner!.Bias = bias; _upgrades.Bias = bias; _garrison.Bias = bias;
        // S56 A-09 (design 23): the LLM build plan. Unset (or an opener index this faction does not have) = PlanBias.Plain, nothing changes.
        PlanBias plan = PlanBias.Plain;
        BuildPlan bp = view.BuildPlan;
        if (bp.IsSet)
        {
            OpenerCatalog catalog = _profile.Openers;
            IReadOnlyList<OpenerDef> openers = catalog.For(_faction.Faction);
            if (bp.Opener < openers.Count)
            {
                OpenerDef def = openers[bp.Opener];
                plan = PlanBias.For(def, bp.Tempo, catalog);
                if (bp.IssuedTick != _planApplied)
                {
                    _build!.ReplaceTail(_k, def.Repertoire);   // built steps stay; the unbuilt tail becomes the opener
                    if (_planApplied >= 0) Array.Clear(_production!.PlanSpent);   // a re-pick starts the spending shares afresh
                    _planApplied = bp.IssuedTick;
                }
            }
        }
        _planner.Plan = plan; _production.Plan = plan;
        _planner.ExtendBuild(_k, _build!);
        _special!.Observe(_k, _knownBuildings, _military.WaveCentre(_k)?.ToCell());   // s71
        _special.ExtendBuild(_k, _build!);
        _support.Observe(_k, _knownBuildings, _military.WaveCentre(_k)?.ToCell(), _production!.Rally);   // S73
        _support.ExtendBuild(_k, _build!);
        if (_profile.ReplaceHarvesters) _rescue.Think(_k, sink, _faction);   // M4-12: no harvester and no money: sell for one
        _build!.HoldExcept = _rescue.Saving ? _rescue.RefineryType : _rescue.Broke ? (_rescue.LifelineAffordable ? _rescue.LifelineType : -1) : int.MinValue;   // s43 (A43-AI-01): a broke side may still rebuild its refinery / factory
        _production!.Hold = _rescue.Saving || _rescue.LifelineSaving;
        _production.Broke = _rescue.Broke;   // s23 D-235 (A)
        _build.Think(_k, sink);
        _economy.Think(_k, sink);
        if (_profile.Repair) _repair.Think(_k, sink);
        _production.CounterSharePct = bias.Mix == DirectiveCodec.MixAntiArmour ? _planner.ArmorSharePct(ArmorClass.Heavy)
            : bias.Mix == DirectiveCodec.MixAntiInfantry ? _planner.ArmorSharePct(ArmorClass.Unarmored) : -1;   // S58 (D-379)
        _production!.Think(_k, sink, _build.PendingCost);
        bool wholeTree = _support.On;   // S74 (D-458): skirmish and LAN, tiers 2-5
        if (_profile.UseUpgrades) _upgrades.Think(_k, sink, _build.PendingCost, _planner.Behind, wholeTree, _planner.OwnArmyValue);   // M4-16: no research while behind
        if (_tactics is DirectorateTactics digger) digger.WholeTree = wholeTree;
        _support.Think(_k, sink);   // S73: before the army is counted
        // squads: pull units out of the wave pool before the military manager counts and orders it
        _retreat.Think(_k, sink, _squads, _production.Rally, bias.RetreatPct(RetreatBase));
        if (_profile.RespondToAttacks || _support.Garrisons(_k)) _garrison.Think(_k, sink, AllIn());   // M4-12: before the waves count the army
        (_tactics as ExpeditionTactics)?.Early(_k, sink, _production.Rally, _knownBuildings, _planner);   // M7-10: establish, convoy, fleet
        (_tactics as LeftBehindTactics)?.Early(_k, sink, _production.Rally, _knownBuildings, _planner);   // M6-10: unpack, salvage, raids
        if (_profile.ActiveScouting) _scout.Think(_k, sink, _squads);
        if (_profile.Harass && _tactics is not LeftBehindTactics) _harass.Think(_k, sink, _squads, _planner, _knownBuildings, _production.Rally, _profile.ScoutInfoAgeTicks);
        _raid.Think(_k, sink, orders, _knownBuildings, _production.Rally);   // S24: Raid (ExpandTo / TechTo / Reserve: s24-dai2)
        _military.Broke = _rescue.Broke;
        _military.Ahead = _planner.Ahead;   // M4-16
        _military.FinishBeaten = _profile.FactionKeys.TuningOf((int)_faction.Faction).FinishBeaten == 1;   // S73
        _military.OwnValue = _planner.OwnArmyValue; _military.EnemyValueSeen = _planner.EnemyArmyLong;
        _military.Think(_k, sink, _production.Rally, _knownBuildings);
        if (_military.TakeFlankLaunched()) _servedWaveSeq = _offeredSeq;   // S73
        _special.Think(_k, sink, _production.Rally);   // s71
        if (_profile.Scatter) _scatter.Think(_k, sink);
        if (_profile.Superweapons && _tactics is not LeftBehindTactics) _superweapons.Think(_k, sink, _knownBuildings);
        _tactics?.Think(_k, sink, _military.Goal(_k, _knownBuildings), _production.Rally, _military.WaveCentre(_k));
    }

    // ---- M3-21: save / restore (appended; the managers hold their own Snapshot / Restore at the end of their classes) ----

    /// <summary>Layout version of <see cref="SaveState"/>; a blob of another version is not read.</summary>
    private const int StateVersion = 1;
    /// <summary>M8-06: layout with the script-hook memory appended; written only once a hook was served, so other games save as before.</summary>
    private const int HookStateVersion = 2;
    /// <summary>M13-06: BuildOrderManager writes the ready-cancel fields. Versions 1 and 2 (session 18 saves) are still read.</summary>
    private const int CancelStateVersion = 3, CancelHookStateVersion = 4;
    /// <summary>S22: MilitaryManager writes the mop-up memory (hold and threat timers, fog stamps). Versions 1 to 4 are still read (the memory starts empty).</summary>
    private const int MopupStateVersion = 5, MopupHookStateVersion = 6;
    /// <summary>s23 D-235: MilitaryManager writes the near-stall timer. Versions 1 to 6 are still read (the timer starts empty).</summary>
    private const int EndgameStateVersion = 7, EndgameHookStateVersion = 8;

    /// <summary>S24: set on the layout number when the commander-order block follows the other state (written only once an order was acted on, so other saves are unchanged).</summary>
    private const int OrderStateFlag = 0x100;
    /// <summary>s30: set on the layout number when the mop-up hunt memory follows (written only once <c>mopup_hunt</c> remembered something, so other saves are unchanged).</summary>
    private const int HuntStateFlag = 0x200;
    /// <summary>s41 (M13-45): set when the committed-wave memory (call-up timer, searched sectors) follows (written only while it holds something, so other saves are unchanged).</summary>
    private const int WaveStateFlag = 0x400;
    /// <summary>S56 A-09: set when the build-plan block follows (written only once a plan was applied, so other saves are unchanged).</summary>
    private const int PlanStateFlag = 0x800;
    /// <summary>s71 (M22): set when the specialists' memory follows (written only once a ship was seen or a siege gun unpacked, so other saves are unchanged).</summary>
    private const int SpecialStateFlag = 0x1000;
    /// <summary>S73: set when the second scripted group follows (written only while one is out, so other saves are unchanged).</summary>
    private const int FlankStateFlag = 0x2000;
    /// <summary>S73 (M23-03): set when the military's idle count follows (written only while a side has nothing in production and no income).</summary>
    private const int IdleStateFlag = 0x8000;
    /// <summary>S74: set when the surrender memory follows (from the first decision on).</summary>
    private const int SurrenderStateFlag = 0x10000;
    /// <summary>S73 (M23-01): set when the support crews' memory follows (written only while they are on and something was bought, so other saves are unchanged).</summary>
    private const int SupportStateFlag = 0x4000;

    /// <inheritdoc />
    public void SaveState(BinaryWriter w)
    {
        bool thinking = _faction is not null && _build is not null && _production is not null && _planner is not null && _ctx is not null;
        bool hooked = thinking && (_servedWaveSeq != 0 || _military.HookDirty);
        bool ordered = thinking && (_military.OrdersDirty || _raid.Dirty || _build!.ExpandDoneTick >= 0 || _planner!.ExpandStepFor >= 0);
        bool hunted = thinking && _military.HuntDirty;
        bool waved = thinking && _military.WaveDirty;   // s41
        bool planned = thinking && _planApplied >= 0;   // S56
        bool special = thinking && _special is { Dirty: true };   // s71
        bool support = thinking && _support is { Dirty: true };   // S73
        bool idle = thinking && _military.IdleDirty;   // S73
        bool flanked = thinking && _military.FlankDirty;   // S73
        bool gave = thinking && _surrender.Dirty;   // S74
        w.Write((hooked ? EndgameHookStateVersion : EndgameStateVersion) | (ordered ? OrderStateFlag : 0) | (hunted ? HuntStateFlag : 0) | (waved ? WaveStateFlag : 0) | (planned ? PlanStateFlag : 0) | (special ? SpecialStateFlag : 0) | (flanked ? FlankStateFlag : 0) | (support ? SupportStateFlag : 0) | (idle ? IdleStateFlag : 0) | (gave ? SurrenderStateFlag : 0));
        w.Write(_id);
        w.Write(thinking);
        if (!thinking) return;   // never decided anything: a fresh AI is the same AI
        w.Write((byte)_faction!.Faction);
        w.Write(_ctx!.Rng.State);
        w.Write(MaxTier); w.Write(Tier2Tick); w.Write(Tier3Tick);
        _build!.Snapshot(w);
        _planner!.Snapshot(w);
        _production!.Snapshot(w);
        _military.Snapshot(w);
        _squads.Snapshot(w);
        _scout.Snapshot(w);
        _harass.Snapshot(w);
        _upgrades.Snapshot(w);
        _rescue.Snapshot(w);
        _garrison.Snapshot(w);
        _repair.Snapshot(w);
        _scatter.Snapshot(w);
        _retreat.Snapshot(w);
        _superweapons.Snapshot(w);
        w.Write(_tactics is DirectorateTactics);
        if (_tactics is DirectorateTactics d) d.Snapshot(w);
        if (_tactics is LeftBehindTactics lb) lb.Snapshot(w);   // M6-10: only a Left Behind side writes (older blobs are unchanged)
        if (_tactics is ExpeditionTactics ex) ex.Snapshot(w);   // M7-10: likewise only an Expedition side
        if (hooked) { w.Write(_servedWaveSeq); _military.SnapshotHooks(w); }   // M8-06
        if (ordered) { _military.SnapshotOrders(w); _raid.Snapshot(w); w.Write(_build!.ExpandDoneTick); w.Write(_planner!.ExpandStepFor); }   // S24 (s24-dai2: the expand order memory)
        if (hunted) _military.SnapshotHunt(w);   // s30
        if (waved) _military.SnapshotWave(w);   // s41
        if (planned) { w.Write(_planApplied); foreach (long v in _production!.PlanSpent) w.Write(v); }   // S56 A-09
        if (special) _special!.Snapshot(w);   // s71
        if (flanked) _military.SnapshotFlank(w);   // S73
        if (support) _support!.Snapshot(w);   // S73
        if (idle) _military.SnapshotIdle(w);   // S73
        if (gave) _surrender.Snapshot(w);   // S74
    }

    /// <inheritdoc />
    public void LoadState(BinaryReader r)
    {
        if (_ctx is null) throw new InvalidOperationException("LoadState needs Start first.");
        int version = r.ReadInt32();
        bool ordered = (version & OrderStateFlag) != 0;   // S24
        bool hunted = (version & HuntStateFlag) != 0;   // s30
        bool waved = (version & WaveStateFlag) != 0;   // s41
        bool planned = (version & PlanStateFlag) != 0;   // S56
        bool special = (version & SpecialStateFlag) != 0;   // s71
        bool support = (version & SupportStateFlag) != 0;   // S73
        bool idle = (version & IdleStateFlag) != 0;   // S73
        bool flanked = (version & FlankStateFlag) != 0;   // S73
        bool gave = (version & SurrenderStateFlag) != 0;   // S74
        version &= ~(OrderStateFlag | HuntStateFlag | WaveStateFlag | PlanStateFlag | SpecialStateFlag | FlankStateFlag | SupportStateFlag | IdleStateFlag | SurrenderStateFlag);
        if (version is not (StateVersion or HookStateVersion or CancelStateVersion or CancelHookStateVersion or MopupStateVersion or MopupHookStateVersion or EndgameStateVersion or EndgameHookStateVersion)) throw new InvalidDataException("AI state of another layout");
        if (r.ReadString() != _id) throw new InvalidDataException("AI state of another AI");
        if (!r.ReadBoolean()) return;
        Init((Faction)r.ReadByte());   // builds the faction-dependent managers exactly as the first decision does
        _ctx.Rng.State = r.ReadUInt64();
        MaxTier = r.ReadInt32(); Tier2Tick = r.ReadInt32(); Tier3Tick = r.ReadInt32();
        _build!.Restore(r, legacy: version is StateVersion or HookStateVersion);
        _planner!.Restore(r);
        _production!.Restore(r);
        _military.Restore(r, version >= MopupStateVersion, version >= EndgameStateVersion);
        _squads.Restore(r);
        _scout.Restore(r);
        _harass.Restore(r);
        _upgrades.Restore(r);
        _rescue.Restore(r);
        _garrison.Restore(r);
        _repair.Restore(r);
        _scatter.Restore(r);
        _retreat.Restore(r);
        _superweapons.Restore(r);
        if (r.ReadBoolean() && _tactics is DirectorateTactics d) d.Restore(r);
        if (_tactics is LeftBehindTactics lb) lb.Restore(r);
        if (_tactics is ExpeditionTactics ex) ex.Restore(r);
        if (version is HookStateVersion or CancelHookStateVersion or MopupHookStateVersion or EndgameHookStateVersion) { _servedWaveSeq = r.ReadInt32(); _military.RestoreHooks(r); }   // M8-06
        if (ordered) { _military.RestoreOrders(r); _raid.Restore(r); _build.RestoreExpand(r.ReadInt32()); _planner.ExpandStepFor = r.ReadInt32(); }   // S24
        if (hunted) _military.RestoreHunt(r);   // s30
        if (waved) _military.RestoreWave(r);   // s41
        if (planned) { _planApplied = r.ReadInt32(); for (int i = 0; i < _production!.PlanSpent.Length; i++) _production.PlanSpent[i] = r.ReadInt64(); }   // S56 A-09
        if (special) _special!.Restore(r);   // s71
        if (flanked) _military.RestoreFlank(r);   // S73
        if (support) _support!.Restore(r);   // S73
        if (idle) _military.RestoreIdle(r);   // S73
        if (gave) _surrender.Restore(r);   // S74
    }
}
