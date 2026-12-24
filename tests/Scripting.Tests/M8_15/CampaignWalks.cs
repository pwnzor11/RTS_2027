// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Missions;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.M8_15;

/// <summary>What one bot walk of a mission produced (M8-15).</summary>
/// <param name="Mission">Mission id.</param>
/// <param name="Tier">Difficulty tier the walk ran at.</param>
/// <param name="Won">The mission outcome is Won and every primary objective is completed.</param>
/// <param name="Tick">Sim tick at which the walk ended (the win tick when Won).</param>
/// <param name="PlayerLosses">Units and structures the human lost.</param>
/// <param name="EnemyLosses">Units and structures the enemies lost.</param>
/// <param name="Failure">Why a step of the walk gave up, or null.</param>
/// <param name="Errors">Script errors.</param>
/// <param name="LocaleWarnings">Number of locale warnings of the mission.</param>
/// <param name="Hash">Final state hash.</param>
/// <param name="Diagnostics">One-line state dump.</param>
/// <param name="Outcome">The script's outcome at the end (None / Won / Lost).</param>
/// <param name="Objectives">Every objective with its status at the end, "id=Status; ...".</param>
internal sealed record WalkResult(string Mission, int Tier, bool Won, int Tick, int PlayerLosses, int EnemyLosses, string? Failure,
    IReadOnlyList<string> Errors, int LocaleWarnings, ulong Hash, string Diagnostics, string Outcome = "", string Objectives = "");

/// <summary>A step of a campaign walk could not be driven (the walk stops; the result records why).</summary>
internal sealed class WalkFailure : Exception
{
    public WalkFailure(string message) : base(message) { }
}

/// <summary>
/// M8-15: the winning bot walk of every campaign mission as one reusable method. A walk only talks to the world through the
/// <see cref="MissionBot"/> (never a cached simulation), so a test can save and load the game under it
/// (<see cref="MissionBot.BeforeTick"/> + <see cref="MissionBot.Rebind"/>). The steps are the ones of the per-mission test files.
/// </summary>
internal static partial class CampaignWalks
{
    /// <summary>The four campaigns in campaign order (data/campaigns/*.toml).</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Campaigns = new Dictionary<string, string[]>
    {
        ["authority"] = new[] { "auth_01", "auth_05", "auth_06", "auth_02", "auth_07", "auth_08", "auth_09", "auth_03", "auth_10", "auth_11", "auth_12", "auth_04" },
        ["directorate"] = new[] { "dir_01", "dir_05", "dir_06", "dir_02", "dir_07", "dir_08", "dir_09", "dir_03", "dir_10", "dir_11", "dir_12", "dir_04" },
        ["left_behind"] = new[] { "lb_01", "lb_05", "lb_06", "lb_02", "lb_07", "lb_08", "lb_09", "lb_03", "lb_10", "lb_11", "lb_12", "lb_04" },
        ["expedition"] = new[] { "exp_01", "exp_05", "exp_06", "exp_02", "exp_07", "exp_08", "exp_09", "exp_03", "exp_10", "exp_11", "exp_12", "exp_04" },
    };

    /// <summary>Every mission id, campaign by campaign (S47: the 16 built ones plus the pilot auth_07; S48: plus the C-12 wave-1 missions).</summary>
    public static IEnumerable<string> AllMissions => Campaigns.Values.SelectMany(x => x);

    /// <summary>xunit data: one row per mission id.</summary>
    public static IEnumerable<object[]> AllMissionRows => AllMissions.Select(x => new object[] { x });

    /// <summary>The design tick limit of a mission: the bot must win before this absolute tick (the limit its own test file asserts).</summary>
    public static int TickLimit(string id) => id switch
    {
        "auth_01" => 14000,
        "auth_04" => 16000,
        "auth_05" => 9000,   // S48: the 9600-tick "name read out" timer is the hard limit; a clean walk is done in about a third of it
        "auth_06" => 15000,   // S48: the grain-train timer ends the mission at tick 15000, so a winning walk must be done before it
        "auth_09" => 4800,   // S49: four readings in about 1900 ticks at tier 3; the "light fails" timer ends the mission at 4800
        "auth_07" => 8000,   // S47 pilot: found by about tick 2000, hunted from found + 600, so a clean run is home well before this
        "dir_05" => 7000,   // S48: three plants in about 3000 ticks and the walk home; the dawn timer is 5400
        "lb_05" => 20000,   // S48 C-12: both holds are down by about tick 9000 at tier 3; the Gathering leaves at 21600
        "lb_08" => 11000,   // S49 C-12: all four rigs and both late rigs are off the Flat by about tick 4000; the main column closes it at 12000
        "lb_06" => 8000,   // S48: the crews arrive at tick 5400; a clean walk banks the ash well before
        "exp_05" => 4800,    // S48: the launch leaves at tick 4800 (the tide timer), so a win is earlier than this
        "dir_01" or "exp_01" or "lb_01" => 20000,
        "dir_12" => 9600,   // S49: the dawn clock (tier 1) ends the mission at tick 9600 unless a hatch stands; a clean walk is sealed well before
        "dir_06" => 20000,   // S48: build, hold the pad against the survey column (tick 6000), then clear the camp
        "lb_10" => 16000,   // S49 C-12: the cores are cut loose at tick 10800; both hatches are down well before 14000 at tier 3
        "lb_09" => 5000,   // S49: the crawlers are on the air at tick 4200; a clean raid runs them down well before
        "exp_10" => 7200,    // S49: the launch leaves at tick 7200 (the launch timer), so a win is earlier than this
        "exp_07" => 9000,   // S49: a clean escort walk is home by about tick 3100 at tier 1; the squall timer is 6600-9000
        "dir_08" => 9600,   // S49: the order clock is 7200-9600 ticks by tier; a clean walk is at the far hatch in about a third of it
        "exp_09" => 5400,    // S49: the weather window closes at tick 5400, so a win is earlier than this
        "exp_08" => 9600,    // S49: the hover cells run dry at tick 9600 (tier 1) down to 7200 (tier 5), so a winning walk is done earlier
        "dir_07" => 20000,   // S49: the winch stops at tick 3000, then the core goes down the road past the cut-off column
        "lb_07" => 3600,   // S49 C-12: the trucks reach the west line about tick 2300; a winning walk burns them all before that and lets the carrier go
        "auth_08b" => 17000,   // S53 C-03: the breakout clock is 13000 and the starve clock 3600 once the last head is sealed, so a win is before 16600
        "auth_08" => 15000,   // S49: the 16000-tick shift-change timer ends the mission, so a winning walk must be done before it
        "auth_10" => 16000,   // S49: the salvage-barge timer ends the mission at tick 16000, so a winning walk must be done before it
        "auth_11" => 11000,   // S49: the western vault is armed at tick 10200 (the last timer), so a win is earlier than this
        "dir_09" => 20000,   // S49: scout the belt, hold the crossing 600 ticks, take the relays; the coast alarm is at tick 10800
        "lb_12" => 15000,   // S49 C-12: the Drift is charged at tick 4800 and the eyes are down by about 8500 at tier 3; the relief wave is at 16000
        "lb_11" => 14000,   // S49 C-12: the pen falls by about tick 4000 and the beacon by about 9000 at tier 3; the flight lifts the taken at 14400
        "auth_12" => 14000,   // S49: the ash front (the visible timer) ends the mission at tick 14000, so a winning walk must be done before it
        "exp_12" => 12000,   // S49: guns silenced by about tick 2500, beach by 4000, the hold is 2400-3800 ticks after the beachhead stands
        "dir_11" => 13000,   // S49 wave B: the carrier group arrives at tick 13000 (the "fleet" timer), so a win is earlier than this
        "exp_11" => 8400,   // S49: the tankers sail at tick 7200 and reach the open sea well within 600 ticks; the mission ends at the win
        "dir_10" => 20000,   // S49: the caravan strike leaves at tick 5400; the band is broken and the speakers recovered after it
        "auth_11b" => Auth11bLimit,   // S53 C-03 wave: set in CampaignWalks.S53Auth11b.cs
        "dir_08b" => Dir08bLimit,   // S53 C-03 wave: set in CampaignWalks.S53Dir08b.cs
        "dir_11b" => Dir11bLimit,   // S53 C-03 wave: set in CampaignWalks.S53Dir11b.cs
        "lb_08b" => Lb08bLimit,   // S53 C-03 wave: set in CampaignWalks.S53Lb08b.cs
        "lb_11b" => Lb11bLimit,   // S53 C-03 wave: set in CampaignWalks.S53Lb11b.cs
        "exp_08b" => Exp08bLimit,   // S53 C-03 wave: set in CampaignWalks.S53Exp08b.cs
        "exp_11b" => Exp11bLimit,   // S53 C-03 wave: set in CampaignWalks.S53Exp11b.cs
        _ => 30000,
    };

    /// <summary>
    /// D-420: the mission's computer player for session <paramref name="m"/> exactly as the game builds it (<see cref="MissionAi"/>: one AI
    /// per "ai" slot, the profile of <paramref name="tier"/>, the mission's seed, the script hooks). Null when the mission has no AI slot.
    /// </summary>
    public static AiDriver? NewAi(MissionSession m, int tier, string? dataDir = null)
    {
        string rulesDir = Path.Combine(dataDir ?? TestData.DataDir, "rules");
        return MissionAi.CreateWithHooks(m, rulesDir, tier, AiRegistry.RecruitId);
    }

    /// <summary>D-420: a fresh session of the mission walked at the tier with the computer player attached, as the game runs it.</summary>
    public static WalkResult PlayWithAi(string missionId, int tier, string? dataDir = null)
    {
        MissionSession m = MissionSession.Create(dataDir ?? TestData.DataDir, missionId);
        return Play(missionId, tier, m, null, NewAi(m, tier, dataDir));
    }

    /// <summary>
    /// Plays <paramref name="missionId"/> at <paramref name="tier"/> on the fresh session <paramref name="m"/> with the mission's winning
    /// bot walk. <paramref name="beforeTick"/> is installed as <see cref="MissionBot.BeforeTick"/>. Never throws for a walk that cannot be
    /// driven: the reason is in <see cref="WalkResult.Failure"/>. <paramref name="ai"/> is the mission's computer player (D-420, see
    /// <see cref="NewAi"/>); null runs the walk with no computer player.
    /// </summary>
    public static WalkResult Play(string missionId, int tier, MissionSession m, Action<MissionBot>? beforeTick = null, AiDriver? ai = null)
    {
        m.Host.SetDifficulty(tier);
        var bot = new MissionBot(m) { BeforeTick = beforeTick, Ai = ai };
        string? failure = null;
        try
        {
            switch (missionId)
            {
                case "auth_01": Auth01(bot); break;
                case "auth_02": Auth02(bot); break;
                case "auth_03": Auth03(bot); break;
                case "auth_05": Auth05(bot); break;
                case "auth_06": Auth06(bot); break;
                case "auth_07": Auth07(bot); break;
                case "auth_09": Auth09(bot); break;
                case "auth_04": Auth04(bot); break;
                case "dir_01": Dir01(bot); break;
                case "dir_05": Dir05(bot); break;
                case "dir_06": Dir06(bot); break;
                case "dir_02": Dir02(bot); break;
                case "dir_03": Dir03(bot); break;
                case "dir_12": Dir12(bot); break;
                case "dir_04": Dir04(bot); break;
                case "lb_05": Lb05(bot); break;
                case "lb_01": Lb01(bot); break;
                case "lb_06": Lb06(bot); break;
                case "lb_08": Lb08(bot); break;
                case "lb_02": Lb02(bot); break;
                case "lb_03": Lb03(bot); break;
                case "lb_04": Lb04(bot); break;
                case "exp_01": Exp01(bot); break;
                case "exp_05": Exp05(bot); break;
                case "exp_06": Exp06(bot); break;
                case "exp_02": Exp02(bot); break;
                case "exp_03": Exp03(bot); break;
                case "exp_04": Exp04(bot); break;
                case "lb_10": Lb10(bot); break;
                case "lb_09": Lb09(bot); break;
                case "exp_10": Exp10(bot); break;
                case "exp_07": Exp07(bot); break;
                case "dir_08": Dir08(bot); break;
                case "exp_09": Exp09(bot); break;
                case "exp_08": Exp08(bot); break;
                case "dir_07": Dir07(bot); break;
                case "lb_07": Lb07(bot); break;
                case "auth_08": Auth08(bot); break;
                case "auth_08b": Auth08b(bot); break;
                case "auth_11b": Auth11b(bot); break;
                case "dir_08b": Dir08b(bot); break;
                case "dir_11b": Dir11b(bot); break;
                case "lb_08b": Lb08b(bot); break;
                case "lb_11b": Lb11b(bot); break;
                case "exp_08b": Exp08b(bot); break;
                case "exp_11b": Exp11b(bot); break;
                case "auth_10": Auth10(bot); break;
                case "auth_11": Auth11(bot); break;
                case "dir_09": Dir09(bot); break;
                case "lb_12": Lb12(bot); break;
                case "lb_11": Lb11(bot); break;
                case "auth_12": Auth12(bot); break;
                case "exp_12": Exp12(bot); break;
                case "dir_11": Dir11(bot); break;
                case "exp_11": Exp11(bot); break;
                case "dir_10": Dir10(bot); break;
                default: throw new ArgumentException("no walk for " + missionId, nameof(missionId));
            }
        }
        catch (WalkFailure f) { failure = f.Message; }

        Simulation s = bot.Sim;
        MissionHost host = bot.Host;
        bool primaryDone = host.Objectives.Where(o => o.Primary).All(o => o.Status == ObjectiveStatus.Completed);
        bool won = host.Outcome == MissionOutcome.Won && primaryDone && s.WinningTeam == 0;
        int enemyLosses = 0;
        for (byte p = 1; p < s.Players.Count; p++)
            if (s.RelationOf(0, p) == Relation.Enemy)
            {
                PlayerStats st = s.StatsOf(p);
                enemyLosses += st.UnitsLost + st.StructuresLost;
            }
        PlayerStats me = s.StatsOf(0);
        return new WalkResult(missionId, tier, won, s.Tick, me.UnitsLost + me.StructuresLost, enemyLosses, failure, host.Errors.ToArray(),
            m.Def.Locale.Warnings.Count, s.ComputeStateHash(), bot.Diagnostics(), host.Outcome.ToString(),
            string.Join("; ", host.Objectives.Select(o => o.Id + "=" + o.Status)));
    }

    private static void Need(bool ok, MissionBot bot, string what)
    {
        if (!ok) throw new WalkFailure(what + ": " + bot.Diagnostics());
    }

    // ---------------------------------------------------------------- Authority

    private static void Auth01(MissionBot bot)
    {
        var site = new CellCoord(56, 6);
        bot.OrderEveryone(CommandKind.AttackMove, site);
        int queuedPower = -1, queuedRefinery = -1;
        for (int guard = 0; guard < 14000 && !bot.Sim.GameOver; guard++)
        {
            Simulation sim = bot.Sim;
            bool build = bot.Host.Objectives.Any(o => o.Id == "refinery");
            if (build && queuedPower < 0) { bot.Train("auth_power"); queuedPower = sim.Tick; continue; }
            if (build && sim.Tick % 20 == 0 && queuedPower >= 0 && OwnBuildings(sim) < 2) { bot.TryPlace("auth_power", new CellCoord(27, 25)); continue; }
            if (build && OwnBuildings(sim) >= 2 && queuedRefinery < 0) { bot.Train("auth_refinery"); queuedRefinery = sim.Tick; continue; }
            if (build && queuedRefinery >= 0 && sim.Tick % 20 == 0) { bot.TryPlace("auth_refinery", new CellCoord(23, 29)); continue; }
            if (guard % 100 == 0 && !build) { bot.OrderEveryone(CommandKind.AttackMove, site); continue; }
            bot.Idle();
        }
    }

    private static int OwnBuildings(Simulation sim)
    {
        int n = 0;
        for (int i = 1; i < sim.Buildings.Capacity; i++)
            if (sim.Buildings.Slots.IsIndexAlive(i) && sim.Buildings.Player[i] == 0) n++;
        return n;
    }

    private static void Auth02(MissionBot bot)
    {
        const int limit = 30000;
        var turretSpots = new CellCoord[]
        {
            new(37, 17), new(37, 20), new(36, 18), new(36, 20), new(37, 18), new(37, 19), new(36, 19), new(36, 15), new(37, 16),
        };
        Need(bot.BuildAndPlace("auth_turret", turretSpots, 600), bot, "first turret");
        Need(bot.BuildAndPlace("auth_turret", turretSpots, 600), bot, "second turret");
        for (int i = 0; i < 6; i++) bot.Train("auth_rifleman");
        bot.Train("auth_tank");
        bot.Train("auth_tank");
        for (int t = 0; t < limit && !bot.Sim.GameOver; t += 100)
        {
            bot.OrderAll(CommandKind.AttackMove, new CellCoord(39, 18));
            if (t % 600 == 0) bot.Train("auth_rifleman");
            bot.Idle(99);
        }
    }

    private static void Auth03(MissionBot bot)
    {
        const int limit = 30000;
        var turretSpots = new CellCoord[] { new(19, 13), new(19, 15), new(18, 17), new(18, 11), new(19, 17), new(19, 12), new(18, 18) };

        // a strike force and two Turrets first, then the convoy is every unit that exists; later units stay home for the raids.
        for (int i = 0; i < 4; i++) bot.Train("auth_tank");
        for (int i = 0; i < 5; i++) bot.Train("auth_rifleman");
        Need(bot.BuildAndPlace("auth_turret", turretSpots, 900), bot, "first turret");
        Need(bot.BuildAndPlace("auth_turret", turretSpots, 900), bot, "second turret");
        Need(bot.RunUntil(() => bot.Count("auth_tank") >= 6 && bot.Count("auth_rifleman") >= 8, 4200, 10), bot, "strike force");

        Simulation s = bot.Sim;
        var carriers = new List<EntityId>();
        var escort = new List<(EntityId Id, ActorKind Kind)>();
        int carrierType = SimRules.IndexOf(s.Setup.Rules.Vehicles, "auth_carrier", v => v.Id);
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0)
            {
                if (s.Units.TypeIndex[i] == carrierType) carriers.Add(s.Units.Slots.IdOf(i));
                else escort.Add((s.Units.Slots.IdOf(i), ActorKind.Vehicle));
            }
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) escort.Add((s.Infantry.Slots.IdOf(i), ActorKind.Infantry));

        bool assault = false;
        int assaultAt = 0;
        bool sweep = false; // after the first push, advance onto the rear of the picket (units only acquire targets inside their own weapon range)
        void March()
        {
            foreach (EntityId c in carriers)
                if (bot.Sim.Units.Slots.IsAlive(c)) bot.Send(CommandKind.AttackMove, c, assault ? new CellCoord(56, 82) : new CellCoord(52, 74), (int)ActorKind.Vehicle);
            foreach ((EntityId id, ActorKind kind) in escort)
            {
                bool alive = kind == ActorKind.Vehicle ? bot.Sim.Units.Slots.IsAlive(id) : bot.Sim.Infantry.Slots.IsAlive(id);
                if (alive) bot.Send(CommandKind.AttackMove, id, assault ? (sweep ? new CellCoord(67, 83) : new CellCoord(64, 81)) : new CellCoord(52, 76), (int)kind);
            }
        }

        // march to a staging point north of the beach, regroup, then assault the picket together.
        March();
        for (int i = 0; i < 6; i++) bot.Train("auth_rifleman");
        bot.Train("auth_tank");
        bot.Train("auth_tank");
        int marched = bot.Sim.Tick;
        for (int t = 0; t < limit && !bot.Sim.GameOver; t += 100)
        {
            if (!assault && bot.Sim.Tick - marched > 1400) { assault = true; assaultAt = bot.Sim.Tick; }
            if (assault && !sweep && bot.Sim.Tick - assaultAt > 900) sweep = true;
            if (t % 300 == 0) March();
            if (t % 900 == 0) bot.Train("auth_rifleman");
            bot.Idle(99);
        }
    }

    /// <summary>
    /// S48 (auth_05 "Hatch Country"): the column attack-moves from hatch to hatch (west to east), then onto the loudspeaker pole; the hidden
    /// logbook is a short detour at the end only if time allows (not part of the win).
    /// </summary>
    private static void Auth05(MissionBot bot)
    {
        const int limit = 9000;
        var targets = new[] { new CellCoord(22, 14), new CellCoord(33, 17), new CellCoord(43, 13), new CellCoord(40, 10) };
        int stage = 0;
        bot.OrderAll(CommandKind.AttackMove, targets[0]);
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 20)
        {
            while (stage < targets.Length && !EnemyBuildingAt(bot.Sim, targets[stage], 1)) stage++;
            if (stage >= targets.Length) { bot.Idle(20); continue; }
            if (t % 100 == 0) bot.OrderAll(CommandKind.AttackMove, targets[stage]);
            bot.Idle(20);
        }
    }

    /// <summary>
    /// S48 (auth_06 "The Mill Town"): raise a power plant, the factory and a ration hall, two Turrets at the yard, then six tanks and riflemen;
    /// two scrapers go to the pitchblende spur; the strike force takes the vents and hatches one after the other (west to east, the hatch beside
    /// the grain elevator last) while later production stays home for the raids.
    /// </summary>
    private static void Auth06(MissionBot bot)
    {
        const int limit = 14000;
        var spots = new List<CellCoord>();
        for (int y = 48; y <= 61; y += 1)
            for (int x = 2; x <= 14; x += 1) spots.Add(new CellCoord(x, y));
        var turretSpots = new CellCoord[] { new(14, 55), new(14, 58), new(10, 49), new(16, 56), new(12, 47), new(5, 47) };
        Need(bot.BuildAndPlace("auth_power", spots, 1500), bot, "second power plant");
        Need(bot.BuildAndPlace("auth_factory", spots, 3000), bot, "factory");
        Need(bot.BuildAndPlace("auth_ration_hall", spots, 1500), bot, "ration hall");
        Need(bot.BuildAndPlace("auth_turret", turretSpots, 1500), bot, "first turret");
        Need(bot.BuildAndPlace("auth_turret", turretSpots, 1500), bot, "second turret");
        for (int i = 0; i < 4; i++) bot.Train("auth_tank");
        for (int i = 0; i < 6; i++) bot.Train("auth_rifleman");
        Need(bot.RunUntil(() => bot.Count("auth_tank") >= 4 && bot.Count("auth_rifleman") >= 10, bot.Sim.Tick + 7000, 10), bot, "strike force");

        // two scrapers go to the spur and stay (a Move order leaves them idle there)
        Simulation s = bot.Sim;
        int sent = 0;
        for (int i = 1; i < s.Units.Capacity && sent < 2; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Setup.Rules.Vehicles[s.Units.TypeIndex[i]].HarvestCapacity > 0)
            {
                bot.Send(CommandKind.Move, s.Units.Slots.IdOf(i), new CellCoord(12 + sent, 25), (int)ActorKind.Vehicle);
                sent++;
            }

        var strike = new List<(EntityId Id, ActorKind Kind)>();
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Setup.Rules.Vehicles[s.Units.TypeIndex[i]].HarvestCapacity == 0)
                strike.Add((s.Units.Slots.IdOf(i), ActorKind.Vehicle));
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) strike.Add((s.Infantry.Slots.IdOf(i), ActorKind.Infantry));

        var targets = new CellCoord[] { new(22, 26), new(24, 19), new(31, 25), new(38, 22), new(40, 27), new(46, 22) };
        bool Standing(CellCoord c)
        {
            Simulation s = bot.Sim;   // not a cached reference: the save/load test rebinds the bot to a loaded simulation
            for (int i = 1; i < s.Buildings.Capacity; i++)
                if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1 && s.Buildings.Cell[i].Equals(c) && s.Buildings.Health[i] > 0) return true;
            return false;
        }
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 100)
        {
            CellCoord goal = targets[^1];
            foreach (CellCoord c in targets)
                if (Standing(c)) { goal = c; break; }
            foreach ((EntityId id, ActorKind kind) in strike)
            {
                bool alive = kind == ActorKind.Vehicle ? bot.Sim.Units.Slots.IsAlive(id) : bot.Sim.Infantry.Slots.IsAlive(id);
                if (alive) bot.Send(CommandKind.AttackMove, id, goal, (int)kind);
            }
            if (t % 600 == 0) { bot.Train("auth_tank"); bot.Train("auth_rifleman"); }
            bot.Idle(99);
        }
    }

    /// <summary>
    /// S49 (auth_09 "Fenn's Map"): the whole party attack-moves from marker to marker (Fenn is in it, so she stands in each marker for her reading);
    /// the next marker is ordered once the previous reading is done.
    /// </summary>
    private static void Auth09(MissionBot bot)
    {
        const int limit = 8000;
        var markers = new[] { new CellCoord(29, 74), new CellCoord(47, 68), new CellCoord(60, 80), new CellCoord(74, 62) };
        int stage = 0;
        bot.OrderAll(CommandKind.AttackMove, markers[0]);
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 20)
        {
            while (stage < markers.Length && bot.Host.Objectives.Single(o => o.Id == "m" + (stage + 1)).Status == ObjectiveStatus.Completed)
            {
                stage++;
                if (stage < markers.Length) bot.OrderAll(CommandKind.AttackMove, markers[stage]);
            }
            if (stage < markers.Length && t % 100 == 0) bot.OrderAll(CommandKind.AttackMove, markers[stage]);
            bot.Idle(20);
        }
    }

    /// <summary>
    /// S47 pilot (auth_07 "The Defector"): the column takes the long south-west road (past the culvert, which pays the hidden bonus)
    /// to the spoil heaps, Dray boards the sealed carrier, and the carrier drives home the same way, away from the bridge picket.
    /// </summary>
    private static void Auth07(MissionBot bot)
    {
        const int limit = 8000;
        var going = new[] { new CellCoord(18, 44), new CellCoord(22, 46), new CellCoord(41, 31) };
        var back = new[] { new CellCoord(18, 44), new CellCoord(8, 8) };
        int leg = 0;
        bool returning = false;
        bot.OrderAll(CommandKind.AttackMove, going[0]);
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 20)
        {
            Simulation s = bot.Sim;
            int carrierType = SimRules.IndexOf(s.Setup.Rules.Vehicles, "auth_carrier", v => v.Id);
            int engineerType = SimRules.IndexOf(s.Setup.Rules.Infantry, "auth_engineer", v => v.Id);
            EntityId carrier = default, dray = default;
            for (int i = 1; i < s.Units.Capacity; i++)
                if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == carrierType) carrier = s.Units.Slots.IdOf(i);
            for (int i = 1; i < s.Infantry.Capacity; i++)
                if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0 && s.Infantry.TypeIndex[i] == engineerType) dray = s.Infantry.Slots.IdOf(i);
            if (carrier.IsNone) throw new WalkFailure("the carrier is gone: " + bot.Diagnostics());
            CellCoord at = s.Units.Position[carrier.Index].ToCell();
            bool Near(CellCoord c) => Math.Max(Math.Abs(at.X - c.X), Math.Abs(at.Y - c.Y)) <= 4;

            if (dray.IsNone)
            {
                if (leg < going.Length - 1 && Near(going[leg])) { leg++; bot.OrderAll(CommandKind.AttackMove, going[leg]); }
                else if (t % 200 == 0) bot.OrderAll(CommandKind.AttackMove, going[leg]);
            }
            else if (!returning)
            {
                if (s.PassengersIn(carrier) > 0) { returning = true; leg = 0; bot.OrderAll(CommandKind.AttackMove, back[0]); }
                else if (t % 40 == 0)
                {   // drive the carrier up to him (boarding is instant within one cell), then tell him to get in
                    CellCoord d = s.Infantry.Position[dray.Index].ToCell();
                    if (Math.Max(Math.Abs(at.X - d.X), Math.Abs(at.Y - d.Y)) > 1) bot.Send(CommandKind.Move, carrier, d, (int)ActorKind.Vehicle);
                    else bot.Step(new[] { new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Enter, dray, carrier, default, (int)ActorKind.Infantry | ((int)ActorKind.Vehicle << 8)) });
                }
            }
            else if (leg < back.Length - 1 && Near(back[leg])) { leg++; bot.OrderAll(CommandKind.AttackMove, back[leg]); }
            else if (t % 200 == 0) bot.OrderAll(CommandKind.AttackMove, back[leg]);
            bot.Idle(20);
        }
    }

    private static void Auth04(MissionBot bot)
    {
        const int limit = 16000;
        var turretSpots = new CellCoord[] { new(52, 12), new(52, 14), new(48, 17), new(44, 18), new(52, 16), new(53, 10), new(46, 17) };

        for (int i = 0; i < 5; i++) bot.Train("auth_tank");
        for (int i = 0; i < 6; i++) bot.Train("auth_rifleman");
        Need(bot.BuildAndPlace("auth_turret", turretSpots, 900), bot, "first turret");
        Need(bot.BuildAndPlace("auth_turret", turretSpots, 900), bot, "second turret");
        Need(bot.RunUntil(() => bot.Count("auth_tank") >= 8 && bot.Count("auth_rifleman") >= 12, 3000, 10), bot, "assault group");

        Simulation s = bot.Sim;
        var group = new List<(EntityId Id, ActorKind Kind)>();
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0) group.Add((s.Units.Slots.IdOf(i), ActorKind.Vehicle));
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) group.Add((s.Infantry.Slots.IdOf(i), ActorKind.Infantry));

        int stage = 0;
        void March()
        {
            CellCoord target = stage == 0 ? new CellCoord(47, 64) : stage == 1 ? new CellCoord(47, 78) : new CellCoord(47, 86);
            // S67: a player sends the newly trained units after the army too (the group list is refreshed on every march order).
            var seen = new HashSet<EntityId>(group.ConvertAll(g => g.Id));
            Simulation live = bot.Sim;   // not a captured Simulation: a mid-walk load rebinds the bot to a new one
            for (int i = 1; i < live.Units.Capacity; i++)
                if (live.Units.Slots.IsIndexAlive(i) && live.Units.Player[i] == 0 && seen.Add(live.Units.Slots.IdOf(i))) group.Add((live.Units.Slots.IdOf(i), ActorKind.Vehicle));
            for (int i = 1; i < live.Infantry.Capacity; i++)
                if (live.Infantry.Slots.IsIndexAlive(i) && live.Infantry.Player[i] == 0 && seen.Add(live.Infantry.Slots.IdOf(i))) group.Add((live.Infantry.Slots.IdOf(i), ActorKind.Infantry));
            foreach ((EntityId id, ActorKind kind) in group)
            {
                bool alive = kind == ActorKind.Vehicle ? bot.Sim.Units.Slots.IsAlive(id) : bot.Sim.Infantry.Slots.IsAlive(id);
                if (alive) bot.Send(CommandKind.AttackMove, id, target, (int)kind);
            }
        }

        // cross to a staging point on the south bank, regroup, push to the outer line, then the device.
        March();
        for (int i = 0; i < 6; i++) bot.Train("auth_rifleman");
        bot.Train("auth_tank");
        int marched = bot.Sim.Tick;
        for (int t = 0; t < limit && !bot.Sim.GameOver; t += 100)
        {
            int since = bot.Sim.Tick - marched;
            stage = since > 2600 ? 2 : since > 1500 ? 1 : 0;
            if (t % 200 == 0) March();
            if (t % 900 == 0) bot.Train("auth_rifleman");
            bot.Idle(99);
        }
    }

    // ---------------------------------------------------------------- Directorate

    /// <summary>
    /// S48 (dir_05 "Night Shift"): the shift walks to each Authority power plant in turn (attack-move, then an Attack order on the plant),
    /// and once all three are dark it walks home to the hatch zone.
    /// </summary>
    private static void Dir05(MissionBot bot)
    {
        const int limit = 7000;
        var plants = new[] { new CellCoord(24, 12), new CellCoord(36, 4), new CellCoord(44, 10) };
        var home = new CellCoord(15, 21);
        int leg = 0;
        bool homeward = false;
        bot.OrderAll(CommandKind.AttackMove, new CellCoord(plants[0].X + 2, plants[0].Y + 3));
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 20)
        {
            Simulation s = bot.Sim;
            int powerType = SimRules.IndexOf(s.Setup.Rules.Buildings, "auth_power", b => b.Id);
            EntityId target = default;
            while (leg < plants.Length && target.IsNone)
            {
                for (int i = 1; i < s.Buildings.Capacity; i++)
                    if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1 && s.Buildings.TypeIndex[i] == powerType && s.Buildings.Cell[i].Equals(plants[leg]))
                        target = s.Buildings.Slots.IdOf(i);
                if (target.IsNone) leg++;
            }
            if (leg >= plants.Length)
            {
                if (!homeward) { homeward = true; bot.OrderAll(CommandKind.Move, home); }
                else if (t % 200 == 0) bot.OrderAll(CommandKind.Move, home);
            }
            else if (t % 60 == 0)
            {   // fight whatever stands within 9 cells of the shift first (attack-move onto it), otherwise every soldier attacks the plant
                int sx = 0, sy = 0, n = 0;
                for (int i = 1; i < s.Infantry.Capacity; i++)
                    if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) { CellCoord c = s.Infantry.Position[i].ToCell(); sx += c.X; sy += c.Y; n++; }
                var foe = new CellCoord(-1, -1);
                int best = 9;
                if (n > 0)
                {
                    for (int i = 1; i < s.Infantry.Capacity; i++)
                        if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 1)
                        {
                            CellCoord c = s.Infantry.Position[i].ToCell();
                            int d = Math.Max(Math.Abs(c.X - sx / n), Math.Abs(c.Y - sy / n));
                            if (d < best) { best = d; foe = c; }
                        }
                    for (int i = 1; i < s.Units.Capacity; i++)
                        if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 1)
                        {
                            CellCoord c = s.Units.Position[i].ToCell();
                            int d = Math.Max(Math.Abs(c.X - sx / n), Math.Abs(c.Y - sy / n));
                            if (d < best) { best = d; foe = c; }
                        }
                }
                if (foe.X >= 0) bot.OrderAll(CommandKind.AttackMove, foe);
                else
                {
                    var cmds = new List<Command>();
                    for (int i = 1; i < s.Infantry.Capacity; i++)
                        if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0)
                            cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Attack, s.Infantry.Slots.IdOf(i), target, default, (int)ActorKind.Infantry | ((int)ActorKind.Building << 8)));
                    bot.Step(cmds);
                }
            }
            bot.Idle(20);
        }
    }

    private static void Dir01(MissionBot bot)
    {
        var site = new CellCoord(30, 25);
        var vents = new[] { new CellCoord(27, 24), new CellCoord(27, 26), new CellCoord(23, 29), new CellCoord(20, 25) };
        Need(bot.BuildAndPlace("dir_reactor_vent", vents), bot, "reactor vent");
        var hatchSpots = new List<CellCoord>();
        for (int y = 23; y <= 27; y++) for (int x = 26; x <= 31; x++) hatchSpots.Add(new CellCoord(x, y));
        Need(bot.BuildAndPlace("dir_hatch", hatchSpots), bot, "hatch");
        Need(bot.RunUntilObjective("hatch", 1000), bot, "hatch objective");

        var muster = new[] { new CellCoord(20, 29), new CellCoord(27, 20), new CellCoord(20, 21), new CellCoord(17, 25), new CellCoord(23, 17) };
        Need(bot.BuildAndPlace("dir_muster_hatch", muster), bot, "muster hatch");
        for (int i = 0; i < 14; i++) bot.Train("dir_conscript");
        for (int i = 0; i < 4; i++) bot.Train("dir_ashthrower");
        var pill = new[] { new CellCoord(30, 23), new CellCoord(30, 27), new CellCoord(28, 22), new CellCoord(28, 28) };
        bot.BuildAndPlace("dir_pillbox", pill, 1500);

        for (int guard = 0; guard < 20000 && !bot.Sim.GameOver; guard++)
        {
            if (guard % 100 == 0) bot.OrderAll(CommandKind.AttackMove, site);
            bot.Idle();
        }
    }

    /// <summary>
    /// S48 (dir_06 "The Assembly Bore"): raise the smelter vent, then the bore, cistern and bunk gallery on the pad, queue conscripts and ashthrowers
    /// (and rocket trucks once the bore stands), and send the shift at the survey camp in groups.
    /// </summary>
    private static void Dir06(MissionBot bot)
    {
        var camp = new CellCoord(41, 27);
        var pad = new List<CellCoord>();
        for (int y = 24; y <= 30; y++) for (int x = 19; x <= 30; x++) pad.Add(new CellCoord(x, y));
        Need(bot.BuildAndPlace("dir_smelter_vent", pad, 2500), bot, "smelter vent");
        Need(bot.RunUntilObjective("smelter", bot.Sim.Tick + 200), bot, "smelter objective");
        // defenders first: the north patrol lands at tick 1800 and the rail gang at 3600
        for (int i = 0; i < 6; i++) bot.Train("dir_conscript");
        for (int i = 0; i < 3; i++) bot.Train("dir_sapper");
        bot.BuildAndPlace("dir_bunk_gallery", pad, 1500);
        bot.BuildAndPlace("dir_assembly_bore", pad, 2500);
        bot.BuildAndPlace("dir_cistern", pad, 1500);
        var hold = new CellCoord(26, 27);
        for (int guard = 0; guard < 20000 && !bot.Sim.GameOver; guard++)
        {
            if (guard % 200 == 0 && bot.Cash > 300)
            {   // the queues hold only a few items: keep topping them up
                for (int i = 0; i < 3; i++) bot.Train("dir_conscript");
                bot.Train("dir_ashthrower");
                if (guard % 400 == 0) bot.Train("dir_sapper");   // sappers are what cracks the searchlights
                if (guard % 400 == 200 && bot.Count("dir_assembly_bore") > 0) bot.Train("dir_rocket_truck");
            }
            // hold the pad until the patrol, the rail gang and the survey column (tick 6000) are beaten, then take the camp
            if (guard % 100 == 0) bot.OrderAll(CommandKind.AttackMove, guard >= 7000 ? camp : hold);
            bot.Idle();
            if (bot.Host.Outcome == MissionOutcome.Won) break;
        }
    }

    private static void DirRaid(MissionBot bot, CellCoord[] stage, CellCoord[] target)
    {
        for (int guard = 0; guard < 30000 && !bot.Sim.GameOver; guard++)
        {
            if (guard % 200 == 0 && bot.Cash > 800)
            {   // the queue holds only a few items: keep topping it up
                for (int i = 0; i < 3; i++) bot.Train("dir_conscript");
                for (int i = 0; i < 2; i++) bot.Train("dir_conscript");
                if (guard % 1000 == 0) bot.Train("dir_sapper");
            }
            if (guard >= 1500 && guard % 100 == 0)
            {
                int leg = ((guard - 1500) / 2400) % stage.Length, into = (guard - 1500) % 2400;
                if (into == 0) bot.OrderAll(CommandKind.AttackMove, stage[leg]);
                else if (into == 1000) bot.OrderAll(CommandKind.AttackMove, target[leg]);
                else if (into > 1000 && into % 400 == 0) bot.OrderAll(CommandKind.AttackMove, target[leg]);
            }
            bot.Idle();
            if (bot.Host.Outcome == MissionOutcome.Won) break;
        }
    }

    private static void Dir02(MissionBot bot) => DirRaid(bot,
        new[] { new CellCoord(35, 21), new CellCoord(48, 36), new CellCoord(15, 33), new CellCoord(28, 40) },
        new[] { new CellCoord(38, 12), new CellCoord(55, 31), new CellCoord(9, 36), new CellCoord(29, 49) });

    private static void Dir03(MissionBot bot) => DirRaid(bot,
        new[] { new CellCoord(30, 40), new CellCoord(55, 30), new CellCoord(52, 44), new CellCoord(36, 44) },
        new[] { new CellCoord(44, 49), new CellCoord(66, 25), new CellCoord(58, 52), new CellCoord(44, 49) });

    /// <summary>
    /// S49 dir_12 "Order Seven": the escort walks over the causeway (the Bores follow by burrowing to the south end), fights its way to the head site, and the first Bore breaks through
    /// into a hatch there; everyone then holds the head site until the line is sealed.
    /// </summary>
    private static void Dir12(MissionBot bot)
    {
        const int limit = 9600;
        var landing = new CellCoord(54, 55);
        var site = new CellCoord(60, 60);
        var hatchCell = new CellCoord(60, 59);
        int bore = SimRules.IndexOf(bot.Sim.Setup.Rules.Vehicles, "dir_bore", v => v.Id);
        bool deployed = false;
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 20)
        {
            Simulation s = bot.Sim;
            var cmds = new List<Command>();
            bool crossed = bot.Done("cross");
            if (t % 60 == 0)
            {
                for (int i = 1; i < s.Units.Capacity; i++)
                {
                    if (!s.Units.Slots.IsIndexAlive(i) || s.Units.Player[i] != 0) continue;
                    EntityId id = s.Units.Slots.IdOf(i);
                    if (s.Units.TypeIndex[i] == bore)
                    {
                        if (crossed && !deployed) { cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Deploy, id, default, hatchCell, 0)); deployed = true; }
                        else if (!crossed) cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Move, id, default, landing, (int)ActorKind.Vehicle));
                    }
                    else cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.AttackMove, id, default, crossed ? site : landing, (int)ActorKind.Vehicle));
                }
                for (int i = 1; i < s.Infantry.Capacity; i++)
                    if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0)
                        cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.AttackMove, s.Infantry.Slots.IdOf(i), default, crossed ? site : landing, (int)ActorKind.Infantry));
            }
            if (cmds.Count > 0) bot.Step(cmds);
            bot.Idle(20);
        }
    }

    private static void Dir04(MissionBot bot)
    {
        var head = new CellCoord(60, 57);
        var ridge = new CellCoord(60, 65);
        int sunrise = SimRules.IndexOf(bot.Sim.Setup.Rules.Buildings, "dir_sunrise", x => x.Id);
        for (int guard = 0; guard < 30000 && !bot.Sim.GameOver; guard++)
        {
            if (guard % 200 == 0 && bot.Cash > 800)
                for (int i = 0; i < 5; i++) bot.Train("dir_conscript");
            if (guard % 100 == 0 && guard >= 600) bot.OrderAll(CommandKind.AttackMove, head);
            if (guard >= 3100 && guard % 50 == 0)
            {
                Simulation s = bot.Sim;
                EntityId device = default;
                for (int i = 1; i < s.Buildings.Capacity && device == default; i++)
                    if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 0 && s.Buildings.TypeIndex[i] == sunrise)
                        device = s.Buildings.Slots.IdOf(i);
                if (device != default) bot.Send(CommandKind.Special, device, ridge, 0);
            }
            bot.Idle();
            if (bot.Host.Outcome == MissionOutcome.Won) break;
        }
    }

    // ---------------------------------------------------------------- Left Behind

    private static void Lb01(MissionBot bot)
    {
        const int limit = 20000;
        // 1. the packed Mother Rig parks on the ash; the player unpacks it on clear ground.
        var site = new CellCoord(30, 22);
        Need(bot.RunUntil(() => PackedRig(bot.Sim) is not null, 1500, 5), bot, "packed rig");
        bot.RunUntil(() => bot.Sim.Tick >= 600, 700, 5);
        bot.Send(CommandKind.Pack, PackedRig(bot.Sim)!.Value, site, 0);
        Need(bot.RunUntil(() => bot.Count("lb_mother_rig") >= 1, 3000, 5), bot, "unpacked");   // S67 W3 (#29): "deploy" now waits for the camp (power + Muster Rig)

        // 2. a camp: power, a Muster Rig, then hands.
        var ring = new[] { new CellCoord(34, 22), new CellCoord(26, 26), new CellCoord(30, 26), new CellCoord(34, 26), new CellCoord(38, 22), new CellCoord(30, 29), new CellCoord(34, 29) };
        Need(bot.BuildAndPlace("lb_dynamo_rig", ring), bot, "dynamo rig");
        Need(bot.BuildAndPlace("lb_muster_rig", ring), bot, "muster rig");
        Need(bot.RunUntilObjective("deploy", bot.Sim.Tick + 600), bot, "deploy");
        for (int i = 0; i < 4; i++) bot.Train("lb_hook_runner");
        for (int i = 0; i < 8; i++) bot.Train("lb_scavenger");

        // 3. take position on the road before the convoy leaves the depot, then chase until the scrapers and the relief are down.
        bot.RunUntil(() => bot.Sim.Tick >= 2300, 2300, 10);
        bot.OrderAll(CommandKind.AttackMove, new CellCoord(34, 16));
        Need(bot.RunUntil(() => bot.Host.Timers.Count == 0, 4500, 10), bot, "relief timer");
        var crossing = new CellCoord(34, 16);
        for (int t = 0; t < limit && !bot.Sim.GameOver; t += 100)
        {
            // S67 (D-419): the convoy's slot is neutral, so nobody auto-fires on it: the player gives direct attack orders on the nearest convoy unit
            AttackNearestOf(bot, 1, crossing);
            bot.Idle(99);
        }
    }

    /// <summary>S67: every armed unit and soldier of the bot's player gets a direct Attack order on the unit of <paramref name="enemy"/> nearest to
    /// <paramref name="from"/> (a neutral slot is never fired on by itself); with no such unit they attack-move to <paramref name="from"/>. Runs one tick.</summary>
    private static void AttackNearestOf(MissionBot bot, byte enemy, CellCoord from)
    {
        Simulation s = bot.Sim;
        EntityId target = default; ActorKind tk = ActorKind.Vehicle; CellCoord tc = from; long best = long.MaxValue;
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == enemy && s.Units.Health[i] > 0)
            {
                CellCoord c = s.Units.Position[i].ToCell();
                long d = (long)(c.X - from.X) * (c.X - from.X) + (long)(c.Y - from.Y) * (c.Y - from.Y);
                if (d < best) { best = d; target = s.Units.Slots.IdOf(i); tk = ActorKind.Vehicle; tc = c; }
            }
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == enemy && s.Infantry.Health[i] > 0)
            {
                CellCoord c = s.Infantry.Position[i].ToCell();
                long d = (long)(c.X - from.X) * (c.X - from.X) + (long)(c.Y - from.Y) * (c.Y - from.Y);
                if (d < best) { best = d; target = s.Infantry.Slots.IdOf(i); tk = ActorKind.Infantry; tc = c; }
            }
        if (target.IsNone) { bot.OrderAll(CommandKind.AttackMove, from); return; }
        var cmds = new List<Command>();
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Setup.Rules.Vehicles[s.Units.TypeIndex[i]].PrimaryWeapon >= 0)
                cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Attack, s.Units.Slots.IdOf(i), target, tc, (int)ActorKind.Vehicle | ((int)tk << 8)));
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0)
                cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Attack, s.Infantry.Slots.IdOf(i), target, tc, (int)ActorKind.Infantry | ((int)tk << 8)));
        bot.Step(cmds);
    }

    /// <summary>
    /// S48 C-12 (lb_05 "Under One Banner"): the whole column breaks the hold on the north-west road, comes home to meet the well's answer,
    /// then marches down the west road on the well. It never uses the Tinker, so the hidden Mother Rig bonus is not collected.
    /// </summary>
    private static void Lb05(MissionBot bot)
    {
        bot.Idle(5);
        var home = new CellCoord(9, 10);
        var outpost = new CellCoord(18, 23);
        var well = new CellCoord(11, 43);

        // 1. the hold on the road: attack-move at it until its Dynamo Rig and Muster Rig are down.
        for (int t = 0; t < 9000 && !bot.Sim.GameOver && !bot.Done("outpost"); t += 100)
        {
            bot.OrderAll(CommandKind.AttackMove, outpost);
            bot.Idle(99);
        }
        Need(bot.Done("outpost"), bot, "the hold on the road");

        // 2. back to the camp: the well's answer comes up the west road and from its army.
        for (int t = 0; t < 6000 && !bot.Sim.GameOver && !AnswerBroken(bot); t += 100)
        {
            bot.OrderAll(CommandKind.AttackMove, NearestFoe(bot.Sim, home, p => p == 1, 22) ?? home);   // only what has come up the road, not the well's own guards
            bot.Idle(99);
        }
        Need(AnswerBroken(bot), bot, "the well's answer");

        // 3. down the west road on the well.
        for (int t = 0; t < 12000 && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 100)
        {
            bot.OrderAll(CommandKind.AttackMove, well);
            bot.Idle(99);
        }
    }

    /// <summary>
    /// S49 C-12 (lb_08 "Kettle Flat"): every rig is ordered to pack at once, each packed rig (the two late ones too) drives to the east-edge zone,
    /// and the rest of the war band attack-moves to the ford and holds it. It never visits the old Kettle's yard, so the hidden bonus is not collected.
    /// </summary>
    private static void Lb08(MissionBot bot)
    {
        const int limit = 11000;
        bot.Idle(5);
        Simulation s0 = bot.Sim;
        var rigs = new[] { "lb_mother_rig", "lb_dynamo_rig", "lb_muster_rig", "lb_still_rig" }.Select(id => SimRules.IndexOf(s0.Setup.Rules.Buildings, id, b => b.Id)).ToArray();
        for (int i = 1; i < s0.Buildings.Capacity; i++)
            if (s0.Buildings.Slots.IsIndexAlive(i) && s0.Buildings.Player[i] == 0 && Array.IndexOf(rigs, s0.Buildings.TypeIndex[i]) >= 0)
                bot.Send(CommandKind.Pack, s0.Buildings.Slots.IdOf(i), default, 0);
        var ford = new CellCoord(18, 45);
        var edge = new CellCoord(61, 42);
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 100)
        {
            Simulation s = bot.Sim;
            int packed = SimRules.IndexOf(s.Setup.Rules.Vehicles, "lb_mother_rig_packed", v => v.Id);
            var cmds = new List<Command>();
            for (int i = 1; i < s.Units.Capacity; i++)
            {
                if (!s.Units.Slots.IsIndexAlive(i) || s.Units.Player[i] != 0) continue;
                bool rig = s.Units.TypeIndex[i] == packed;
                cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), rig ? CommandKind.Move : CommandKind.AttackMove, s.Units.Slots.IdOf(i), default, rig ? edge : ford, (int)ActorKind.Vehicle));
            }
            for (int i = 1; i < s.Infantry.Capacity; i++)
                if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0)
                    cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.AttackMove, s.Infantry.Slots.IdOf(i), default, ford, (int)ActorKind.Infantry));
            bot.Step(cmds);
            bot.Idle(99);
        }
    }

    private static bool AnswerBroken(MissionBot bot) => bot.Host.Messages.Any(x => x.Text.Contains("The answer is broken", StringComparison.Ordinal));

    private static EntityId? PackedRig(Simulation s)
    {
        int type = SimRules.IndexOf(s.Setup.Rules.Vehicles, "lb_mother_rig_packed", v => v.Id);
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == type) return s.Units.Slots.IdOf(i);
        return null;
    }

    /// <summary>
    /// S48 lb_06 "Salvage Rights": the war band attack-moves east along the train lane (shooting the cars open) while the haulers are sent to
    /// the nearest live wreck whenever they are idle (S49: and wait by the train until the first wreck, since only salvage counts); the walk ends when the script banks 1000 ash and wins.
    /// </summary>
    private static void Lb06(MissionBot bot)
    {
        const int limit = 8000;
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 20)
        {
            Simulation s = bot.Sim;
            // the band shoots the nearest car still standing (attack-move to its cell), then goes back to guard the Yard against the scouts
            if (t % 60 == 0)
            {
                CellCoord? car = null;
                int best = int.MaxValue;
                for (int i = 1; i < s.Units.Capacity; i++)
                {
                    if (!s.Units.Slots.IsIndexAlive(i) || s.Units.Player[i] != 1) continue;
                    string id = s.Setup.Rules.Vehicles[s.Units.TypeIndex[i]].Id;
                    if (id != "auth_scraper" && id != "auth_carrier") continue;
                    CellCoord c = s.Units.Position[i].ToCell();
                    if (c.X < best) { best = c.X; car = c; }
                }
                bot.OrderAll(CommandKind.AttackMove, car ?? NearestEnemyUnit(s, new CellCoord(47, 26), 1) ?? new CellCoord(47, 26));   // S49: the band waits east of the Yard dock, not on its lanes; S67 (D-419): the cars stay on the rails now, so once they are down the band goes for the scouts
            }
            if (t % 40 == 0)
            {
                int haulerType = SimRules.IndexOf(s.Setup.Rules.Vehicles, "lb_hauler", v => v.Id);
                for (int i = 1; i < s.Units.Capacity; i++)
                {
                    if (!s.Units.Slots.IsIndexAlive(i) || s.Units.Player[i] != 0 || s.Units.TypeIndex[i] != haulerType) continue;
                    MissionKind k = s.Units.Mission[i];
                    if (k == MissionKind.Salvage || k == MissionKind.Return) continue;
                    CellCoord from = s.Units.Position[i].ToCell();
                    int best = 0; long bestD = long.MaxValue;
                    for (int w = 1; w < s.Salvage.TicksLeft.Length; w++)
                    {
                        if (s.Salvage.TicksLeft[w] <= 0 || s.Salvage.Value[w] <= 0) continue;
                        long dx = s.Salvage.CellX[w] - from.X, dy = s.Salvage.CellY[w] - from.Y;
                        if (dx * dx + dy * dy < bestD) { bestD = dx * dx + dy * dy; best = w; }
                    }
                    if (best != 0) bot.Send(CommandKind.Harvest, s.Units.Slots.IdOf(i), new CellCoord(s.Salvage.CellX[best], s.Salvage.CellY[best]), (int)ActorKind.Vehicle);
                    else if (k != MissionKind.Move) bot.Send(CommandKind.Move, s.Units.Slots.IdOf(i), new CellCoord(47, 34), (int)ActorKind.Vehicle);   // S49: wait by the train (an idle hauler would drive off to the pit; ash does not count)
                }
            }
            bot.Idle(20);
        }
    }

    /// <summary>
    /// S48 exp_05 "The South Coast": the soldiers march onto the sandbar and clear the scavengers (the Survey Hover waits on the beach, it is unarmed);
    /// once the wreck is clear the hover takes the log and runs south into the open sea.
    /// </summary>
    private static void Exp05(MissionBot bot)
    {
        const int limit = 4800;
        var wreck = new CellCoord(33, 49);
        var sea = new CellCoord(30, 61);
        Simulation s0 = bot.Sim;
        int hoverType = SimRules.IndexOf(s0.Setup.Rules.Vehicles, "exp_survey_hover", v => v.Id);
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 20)
        {
            Simulation s = bot.Sim;
            var cmds = new List<Command>();
            bool cleared = bot.Host.Dialogue.Any(d => d.Key == "e5.radio.cleared");
            if (t % 100 == 0)
                for (int i = 1; i < s.Infantry.Capacity; i++)
                    if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0)
                        cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.AttackMove, s.Infantry.Slots.IdOf(i), default, wreck, (int)ActorKind.Infantry));
            if (cleared && t % 40 == 0)
                for (int i = 1; i < s.Units.Capacity; i++)
                    if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == hoverType)
                        cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Move, s.Units.Slots.IdOf(i), default, bot.Done("log") ? sea : wreck, (int)ActorKind.Vehicle));
            if (cmds.Count > 0) bot.Step(cmds);
            bot.Idle(20);
        }
    }

    /// <summary>
    /// S48 exp_06 "Dredge Rights": deploy the flagship, raise power and the Dredge Works on the beach ash (the script then grants the Hover Yard and sends two Glide Tanks),
    /// a Hover Yard for the second Skimmer, a billet and a seawall, then marines beside Roque's Glide Tank prototypes; the army holds the beach until tick 4500
    /// and then marches on the coast battery.
    /// </summary>
    private static void Exp06(MissionBot bot)
    {
        const int limit = 30000;
        int ship = SimRules.IndexOf(bot.Sim.Setup.Rules.Vehicles, "exp_command_ship", v => v.Id);
        EntityId flagship = default;
        for (int i = 1; i < bot.Sim.Units.Capacity; i++)
            if (bot.Sim.Units.Slots.IsIndexAlive(i) && bot.Sim.Units.Player[i] == 0 && bot.Sim.Units.TypeIndex[i] == ship) { flagship = bot.Sim.Units.Slots.IdOf(i); break; }
        Need(flagship != default, bot, "command ship");
        bot.Send(CommandKind.Deploy, flagship, new CellCoord(16, 48), 0);
        Need(bot.RunUntilObjective("landing", 600), bot, "landing");
        CellCoord depot = ExpeditionMissionTestKit.BuildingCell(bot.Sim, "exp_landing_depot");

        CellCoord[] spots = ExpeditionMissionTestKit.Spots(bot.Sim, depot, 3, 10, c => c.Y <= 46 && c.X <= 28);
        CellCoord[] shore = ExpeditionMissionTestKit.Spots(bot.Sim, new CellCoord(16, 46), 0, 6, c => c.Y >= 43);
        Need(bot.BuildAndPlace("exp_pile_house", spots), bot, "pile house");
        Need(bot.BuildAndPlace("exp_pile_house", spots), bot, "second pile house");   // the dredge, the yard, the farms and the billet draw more than one gives
        Need(bot.BuildAndPlace("exp_dredge_works", shore), bot, "dredge works");
        bot.Idle(60);   // the script grants the Hover Yard on its next poll
        Need(bot.BuildAndPlace("exp_hover_yard", spots), bot, "hover yard");
        bot.Train("exp_skimmer");
        Need(bot.RunUntilObjective("dredge", 3000), bot, "dredge objective");
        // The Dredge Works holds only 800: Tank Farms keep the Skimmers working.
        Need(bot.BuildAndPlace("exp_tank_farm", spots), bot, "tank farm");
        Need(bot.BuildAndPlace("exp_tank_farm", spots), bot, "second tank farm");
        bot.Train("exp_skimmer");
        Need(bot.BuildAndPlace("exp_billet", spots), bot, "billet");
        Need(bot.BuildAndPlace("exp_pillbox", spots), bot, "pillbox");
        var hold = new CellCoord(22, 42);
        var target = new CellCoord(38, 44);
        bool pushed = false;
        for (int guard = 0; bot.Sim.Tick < limit && !bot.Sim.GameOver; guard++)
        {
            if (guard % 40 == 0) bot.Train("exp_marine");   // the Glide Tank needs the Plotting Room (a reward): Roque's four prototypes arrive by sea instead
            if (guard % 100 == 0)
            {
                if (bot.Count("exp_glide_tank") >= 4 && bot.Sim.Tick >= 4500) pushed = true;
                ExpeditionMissionTestKit.OrderLand(bot.Sim, CommandKind.AttackMove, pushed ? target : hold);
            }
            else bot.Idle();
        }
    }

    /// <summary>Nearest soldier or vehicle (Manhattan) of the players for which <paramref name="accept"/> holds; within <paramref name="reach"/> cells.</summary>
    private static CellCoord? NearestFoe(Simulation s, CellCoord from, Func<byte, bool> accept, int reach = int.MaxValue - 1)
    {
        CellCoord? best = null;
        int bestD = reach + 1;
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && accept(s.Units.Player[i])) Consider(s.Units.Position[i].ToCell());
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && accept(s.Infantry.Player[i])) Consider(s.Infantry.Position[i].ToCell());
        return best;

        void Consider(CellCoord c)
        {
            int d = Math.Abs(c.X - from.X) + Math.Abs(c.Y - from.Y);
            if (d < bestD) { bestD = d; best = c; }
        }
    }

    private static CellCoord? NearestEnemyUnit(Simulation s, CellCoord from, byte player, int reach = int.MaxValue - 1) =>
        NearestFoe(s, from, p => p == player, reach);

    private static void Lb02(MissionBot bot)
    {
        // 1. a Garage Rig, then slingers (they are what breaks turrets).
        var ring = new[] { new CellCoord(32, 17), new CellCoord(36, 17), new CellCoord(28, 17), new CellCoord(40, 17), new CellCoord(28, 25), new CellCoord(28, 21) };
        Need(bot.BuildAndPlace("lb_garage_rig", ring), bot, "garage rig");
        Need(bot.BuildAndPlace("lb_lookout", ring.Select(c => new CellCoord(c.X + 3, c.Y)).Concat(ring).ToArray()), bot, "lookout");
        for (int i = 0; i < 3; i++) bot.Train("lb_slinger");
        bot.RunUntil(() => bot.Sim.Tick >= 3600, 3600, 10);
        Need(bot.Done("gate"), bot, "gate");
        Need(bot.Count("lb_slinger") >= 12, bot, "slingers");

        // 2. post 1 (north road); its fall calls the reprisal column to the camp, so come home and beat it.
        Need(HoldUntil(bot, new CellCoord(41, 19), () => PowerDown(bot) >= 1, 3000), bot, "post 1 power");
        Need(HoldUntil(bot, new CellCoord(38, 13), () => PostsDown(bot) >= 1, 3000), bot, "post 1");
        Need(HoldUntil(bot, new CellCoord(35, 20), () => bot.Done("hold"), 6000), bot, "hold the camp");

        // 3. posts 2 and 3.
        Need(HoldUntil(bot, new CellCoord(18, 29), () => PowerDown(bot) >= 2, 5000), bot, "post 2 power");
        Need(HoldUntil(bot, new CellCoord(10, 32), () => PostsDown(bot) >= 2, 4000), bot, "post 2");
        Need(HoldUntil(bot, new CellCoord(21, 32), () => PowerDown(bot) >= 3, 5000), bot, "post 3 power");
        Need(HoldUntil(bot, new CellCoord(12, 41), () => PostsDown(bot) >= 3 || bot.Sim.GameOver, 8000), bot, "post 3");
        bot.RunUntil(() => bot.Host.Outcome != MissionOutcome.None, 30000, 10);
    }

    private static bool HoldUntil(MissionBot bot, CellCoord cell, Func<bool> done, int budget)
    {
        int end = bot.Sim.Tick + budget;
        while (bot.Sim.Tick < end && !bot.Sim.GameOver)
        {
            if (done()) return true;
            bot.OrderAll(CommandKind.AttackMove, cell);
            bot.Idle(99);
        }
        return done();
    }

    private static int PowerDown(MissionBot bot) => bot.Host.Messages.Count(x => x.Text.Contains("Power Plant", StringComparison.Ordinal));

    private static int PostsDown(MissionBot bot) => bot.Host.Messages.Count(x => x.Text.Contains("road post is down"));

    private static void Lb03(MissionBot bot)
    {
        string[] strike = { "lb_harpoon_wagon", "lb_slinger", "lb_drifter_brute" };
        string[] home = { "lb_scavenger", "lb_hook_runner", "lb_buggy", "lb_tinker" };
        bot.Idle(5);

        // 1. two more wagons from the Garage Rig while the strike team forms up.
        bot.Train("lb_harpoon_wagon");
        bot.Train("lb_harpoon_wagon");
        bot.RunUntil(() => bot.Sim.Tick >= 1500, 1500, 10);

        // 2. the strike team takes the vent from range; the rest guard the camp.
        EntityId? vent = FindEnemyBuilding(bot.Sim, "dir_reactor_vent");
        Need(vent is not null, bot, "vent exists");
        for (int t = 0; t < 4000 && !bot.Sim.GameOver && !bot.Done("vent"); t += 100)
        {
            OrderTypes(bot, new[] { "lb_slinger", "lb_drifter_brute" }, CommandKind.AttackMove, new CellCoord(54, 40));
            OrderTypes(bot, home, CommandKind.AttackMove, new CellCoord(30, 22));
            OrderAttack(bot, new[] { "lb_harpoon_wagon" }, vent!.Value);
            bot.Idle(99);
        }
        Need(bot.Done("vent"), bot, "vent");
        EntityId? mast = FindEnemyBuilding(bot.Sim, "dir_mast");
        for (int t = 0; t < 3000 && !bot.Sim.GameOver && mast is not null && bot.Host.Objectives.Any(o => o.Id == "mast" && o.Status != ObjectiveStatus.Completed); t += 100)
        {
            OrderTypes(bot, strike, CommandKind.AttackMove, new CellCoord(65, 40));
            bot.Idle(99);
        }
        Need(bot.Host.Objectives.Any(o => o.Id == "mast" && o.Status == ObjectiveStatus.Completed), bot, "mast");

        // 3. close the hatches, with the strike team on attack-move and the home guard at the camp.
        var hatches = new[] { new CellCoord(57, 37), new CellCoord(63, 36), new CellCoord(60, 43) };
        for (int t = 0; t < 12000 && !bot.Sim.GameOver && !bot.Done("hatches"); t += 100)
        {
            CellCoord target = hatches.FirstOrDefault(h => EnemyBuildingAt(bot.Sim, h, 2));
            if (target.X == 0) target = new CellCoord(60, 40);
            OrderTypes(bot, strike, CommandKind.AttackMove, target);
            OrderTypes(bot, home, CommandKind.AttackMove, new CellCoord(30, 22));
            bot.Idle(99);
        }
        Need(bot.Done("hatches"), bot, "hatches");

        // 4. everyone home to finish the column.
        for (int t = 0; t < 12000 && !bot.Sim.GameOver; t += 100)
        {
            bot.OrderAll(CommandKind.AttackMove, NearestFoe(bot.Sim, new CellCoord(30, 22), p => p != 0 && p < 3) ?? new CellCoord(30, 22));
            bot.Idle(99);
        }
    }

    private static void Lb04(MissionBot bot)
    {
        bot.Idle(5);

        // 1. hold the camp until the counter-landing is broken.
        var camp = new CellCoord(47, 24);
        for (int t = 0; t < 9000 && !bot.Sim.GameOver && !bot.Done("counter"); t += 100)
        {
            bot.OrderAll(CommandKind.AttackMove, NearestFoe(bot.Sim, camp, p => p == 1, 30) ?? camp);
            bot.Idle(99);
        }
        Need(bot.Done("counter"), bot, "counter-landing");

        // 2. swing round to the east flank, out of the batteries' reach, and take the pile houses from range.
        for (int t = 0; t < 2400 && !bot.Sim.GameOver; t += 100)
        {
            bot.OrderAll(CommandKind.Move, new CellCoord(72, 70));
            bot.Idle(99);
        }
        for (int t = 0; t < 5000 && !bot.Sim.GameOver && !bot.Done("power"); t += 100)
        {
            EntityId? pile = FindEnemyBuilding(bot.Sim, "exp_pile_house");
            if (pile is null) break;
            OrderAttack(bot, new[] { "lb_rolling_fort", "lb_harpoon_wagon", "lb_organ" }, pile.Value);
            OrderTypes(bot, new[] { "lb_slinger", "lb_drifter_brute", "lb_scavenger", "lb_hook_runner", "lb_veilwalker", "lb_tinker", "lb_buggy" }, CommandKind.AttackMove, new CellCoord(70, 76));
            bot.Idle(99);
        }
        Need(bot.Done("power"), bot, "power");

        // 3. dark batteries are walls: break the depot.
        var depot = new CellCoord(47, 82);
        for (int t = 0; t < 12000 && !bot.Sim.GameOver; t += 100)
        {
            bot.OrderAll(CommandKind.AttackMove, depot);
            bot.Idle(99);
        }
    }

    private static EntityId? FindEnemyBuilding(Simulation s, string typeId)
    {
        int type = SimRules.IndexOf(s.Setup.Rules.Buildings, typeId, b => b.Id);
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.TypeIndex[i] == type && s.Buildings.Player[i] != 0) return s.Buildings.Slots.IdOf(i);
        return null;
    }

    private static bool EnemyBuildingAt(Simulation s, CellCoord cell, int player)
    {
        for (int i = 1; i < s.Buildings.Capacity; i++)
            if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == player && s.Buildings.Cell[i].X == cell.X && s.Buildings.Cell[i].Y == cell.Y) return true;
        return false;
    }

    // One tick with an order for every own unit or soldier of the listed types.
    private static void OrderTypes(MissionBot bot, string[] typeIds, CommandKind kind, CellCoord cell)
    {
        Simulation s = bot.Sim;
        var rules = s.Setup.Rules;
        var cmds = new List<Command>();
        foreach (string id in typeIds)
        {
            int v = SimRules.IndexOf(rules.Vehicles, id, x => x.Id);
            if (v >= 0)
                for (int i = 1; i < s.Units.Capacity; i++)
                    if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == v)
                        cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), kind, s.Units.Slots.IdOf(i), default, cell, (int)ActorKind.Vehicle));
            int f = SimRules.IndexOf(rules.Infantry, id, x => x.Id);
            if (f >= 0)
                for (int i = 1; i < s.Infantry.Capacity; i++)
                    if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0 && s.Infantry.TypeIndex[i] == f)
                        cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), kind, s.Infantry.Slots.IdOf(i), default, cell, (int)ActorKind.Infantry));
        }
        bot.Step(cmds);
    }

    // One tick with an Attack order on a building for every own unit of the listed vehicle types.
    private static void OrderAttack(MissionBot bot, string[] typeIds, EntityId target)
    {
        Simulation s = bot.Sim;
        var cmds = new List<Command>();
        foreach (string id in typeIds)
        {
            int v = SimRules.IndexOf(s.Setup.Rules.Vehicles, id, x => x.Id);
            for (int i = 1; i < s.Units.Capacity; i++)
                if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == v)
                    cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Attack, s.Units.Slots.IdOf(i), target, default, (int)ActorKind.Vehicle | ((int)ActorKind.Building << 8)));
        }
        bot.Step(cmds);
    }

    // ---------------------------------------------------------------- Expedition

    private static void Exp01(MissionBot bot)
    {
        const int limit = 20000;
        // 1. Deploy the Command Ship into the Landing Depot.
        int ship = SimRules.IndexOf(bot.Sim.Setup.Rules.Vehicles, "exp_command_ship", v => v.Id);
        EntityId flagship = default;
        for (int i = 1; i < bot.Sim.Units.Capacity; i++)
            if (bot.Sim.Units.Slots.IsIndexAlive(i) && bot.Sim.Units.Player[i] == 0 && bot.Sim.Units.TypeIndex[i] == ship) { flagship = bot.Sim.Units.Slots.IdOf(i); break; }
        Need(flagship != default, bot, "command ship");
        bot.Send(CommandKind.Deploy, flagship, new CellCoord(86, 82), 0);
        Need(bot.RunUntilObjective("landing", 600), bot, "landing");
        CellCoord depot = ExpeditionMissionTestKit.BuildingCell(bot.Sim, "exp_landing_depot");

        // 2. Power, billet, seawall, each beside the depot; then more marines.
        var spotList = new List<CellCoord>();
        for (int r = 3; r <= 7; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == r && depot.Y + dy >= 0) spotList.Add(new CellCoord(depot.X + dx, depot.Y + dy));
        spotList.Sort((a, b) => a.Y.CompareTo(b.Y));
        CellCoord[] spots = spotList.ToArray();
        Need(bot.BuildAndPlace("exp_pile_house", spots), bot, "pile house");
        Need(bot.BuildAndPlace("exp_billet", spots), bot, "billet");
        Need(bot.BuildAndPlace("exp_pillbox", spots), bot, "pillbox");
        Need(bot.RunUntilObjective("build", limit), bot, "build objective");
        for (int i = 0; i < 4; i++) bot.Train("exp_marine");

        // 3. Hold: marines stand guard at the depot while the waves come.
        var hold = new CellCoord(depot.X + 1, depot.Y - 3);
        for (int guard = 0; bot.Sim.Tick < limit && !bot.Sim.GameOver; guard++)
        {
            if (guard % 50 == 0) bot.OrderAll(CommandKind.AttackMove, ExpeditionMissionTestKit.EnemyNear(bot.Sim, depot, 20) ?? hold);
            else bot.Idle();
        }
    }

    private static void Exp02(MissionBot bot)
    {
        const int limit = 30000;
        CellCoord depot = ExpeditionMissionTestKit.BuildingCell(bot.Sim, "exp_landing_depot");

        // 1. The Anchorage on the shallows of the north shore.
        Need(bot.BuildAndPlace("exp_anchorage", ExpeditionMissionTestKit.DockSpots(bot.Sim, depot, 9)), bot, "anchorage");
        Need(bot.RunUntilObjective("dock", limit), bot, "dock objective");

        // 2. A seawall, four provision stores and a second billet, then Glide Tanks and marines; the army waits on the landing and clears the road once the columns are beaten.
        CellCoord[] spots = ExpeditionMissionTestKit.Spots(bot.Sim, depot, 4, 9, c => c.Y >= 10);
        Need(bot.BuildAndPlace("exp_pillbox", spots), bot, "pillbox");
        for (int i = 0; i < 4; i++) Need(bot.BuildAndPlace("exp_provision_store", spots), bot, "provision store");
        Need(bot.BuildAndPlace("exp_billet", spots), bot, "billet");
        var hold = new CellCoord(20, 14);
        var target = new CellCoord(41, 25);
        bool pushed = false;
        for (int guard = 0; bot.Sim.Tick < limit && !bot.Sim.GameOver; guard++)
        {
            if (guard % 40 == 0) bot.Train(bot.Count("exp_glide_tank") < 8 || bot.Count("exp_marine") >= 14 ? "exp_glide_tank" : "exp_marine");
            if (guard % 100 == 0)
            {
                if (bot.Done("hold") && bot.Count("exp_glide_tank") >= 6) pushed = true;
                ExpeditionMissionTestKit.OrderLand(bot.Sim, CommandKind.AttackMove, pushed ? target : hold);
            }
            else bot.Idle();
        }
    }

    private static void Exp03(MissionBot bot)
    {
        const int limit = 30000;
        CellCoord depot = ExpeditionMissionTestKit.BuildingCell(bot.Sim, "exp_landing_depot");
        var hold = new CellCoord(21, 44);
        bool BuildD(string id, CellCoord[] sp) => ExpeditionMissionTestKit.BuildDefending(bot, id, sp, depot, hold);
        CellCoord[] spots = ExpeditionMissionTestKit.Spots(bot.Sim, depot, 4, 10, c => c.X >= 14 && c.Y >= 36 && c.Y <= 55);

        for (int i = 0; i < 3; i++) { bot.Train("exp_glide_tank"); bot.Train("exp_marine"); }
        // Power first: the SAM Mounts and the Flight Deck go dark on a short grid.
        Need(BuildD("exp_pile_house", spots), bot, "exp_pile_house");
        Need(BuildD("exp_pile_house", spots), bot, "exp_pile_house");
        Need(BuildD("exp_sam", spots), bot, "exp_sam");
        Need(BuildD("exp_flight_deck", spots), bot, "exp_flight_deck");
        Need(BuildD("exp_sam", spots), bot, "exp_sam");
        Need(BuildD("exp_sam", spots), bot, "exp_sam");
        for (int i = 0; i < 3; i++) Need(BuildD("exp_provision_store", spots), bot, "exp_provision_store");
        Need(BuildD("exp_pillbox", spots), bot, "exp_pillbox");
        Need(BuildD("exp_billet", spots), bot, "exp_billet");

        for (int guard = 0; bot.Sim.Tick < limit && !bot.Sim.GameOver; guard++)
        {
            if (guard % 40 == 0) bot.Train(bot.Count("exp_glide_tank") < 8 || bot.Count("exp_marine") >= 14 ? "exp_glide_tank" : "exp_marine");
            if (guard % 60 == 0) ExpeditionMissionTestKit.OrderLand(bot.Sim, CommandKind.AttackMove, ExpeditionMissionTestKit.EnemyNear(bot.Sim, depot, 20) ?? hold);
            else bot.Idle();
        }
    }

    private static void Exp04(MissionBot bot)
    {
        const int limit = 30000;
        CellCoord depot = ExpeditionMissionTestKit.BuildingCell(bot.Sim, "exp_landing_depot");
        var hold = new CellCoord(46, 76);
        var target = new CellCoord(46, 19);
        bool BuildD(string id, CellCoord[] sp) => ExpeditionMissionTestKit.BuildDefending(bot, id, sp, depot, hold);
        CellCoord[] spots = ExpeditionMissionTestKit.Spots(bot.Sim, depot, 4, 10, c => c.Y >= 72 && c.Y <= 90 && (c.X <= 49 || c.X >= 60));
        CellCoord[] ash = ExpeditionMissionTestKit.Spots(bot.Sim, depot, 4, 12, c => c.X >= 51 && c.X <= 55 && c.Y >= 79 && c.Y <= 85);

        for (int i = 0; i < 3; i++) { bot.Train("exp_glide_tank"); bot.Train("exp_marine"); }
        Need(BuildD("exp_dredge_works", ash), bot, "dredge");
        Need(BuildD("exp_pile_house", spots), bot, "pile");
        for (int i = 0; i < 4; i++) Need(BuildD("exp_provision_store", spots), bot, "store");
        Need(BuildD("exp_pillbox", spots), bot, "pillbox");
        Need(BuildD("exp_billet", spots), bot, "billet");
        Need(bot.Done("fuel"), bot, "fuel");

        bool pushed = false;
        int clearTicks = 0;
        for (int guard = 0; bot.Sim.Tick < limit && !bot.Sim.GameOver; guard++)
        {
            if (guard % 60 == 0) bot.Sim.Shipments.LastArrivalTick[0] = bot.Sim.Tick;   // M-10: stands in for the convoy that keeps the stores stocked (no Anchorage here)
            if (guard % 40 == 0) bot.Train(bot.Count("exp_glide_tank") < 12 || bot.Count("exp_marine") >= 12 ? "exp_glide_tank" : "exp_marine");
            if (guard % 60 == 0)
            {
                if (!pushed && bot.Done("hold") && bot.Count("exp_glide_tank") >= 10) pushed = true;
                CellCoord? near = ExpeditionMissionTestKit.EnemyNear(bot.Sim, depot, 20);
                // S67: once the redoubt's field army is down the force goes on to the Shaft and then the Device (an attack-move stops where nothing is in range).
                bool fieldClear = pushed && ExpeditionMissionTestKit.EnemyNear(bot.Sim, new CellCoord(48, 14), 16) is null;
                if (fieldClear) clearTicks += 60; else clearTicks = 0;
                CellCoord pushTarget = clearTicks > 1500 ? new CellCoord(50, 11) : clearTicks > 600 ? new CellCoord(45, 14) : target;
                ExpeditionMissionTestKit.OrderLand(bot.Sim, CommandKind.AttackMove, pushed ? pushTarget : near ?? hold);
            }
            else bot.Idle();
        }
    }

    /// <summary>
    /// S49 C-12 (lb_10 "The Platform"): the whole force defends the camp against whatever comes within 16 cells of it and, when the field is
    /// quiet and a bore has surfaced, attack-moves on the north hatch and then the west hatch. It never uses the Tinker or the signal hut, so the
    /// hidden ledger is not collected.
    /// </summary>
    private static void Lb10(MissionBot bot)
    {
        bot.Idle(5);
        var camp = new CellCoord(55, 53);
        var north = new CellCoord(53, 40);
        var west = new CellCoord(36, 45);
        for (int t = 0; t < 15000 && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 100)
        {
            CellCoord? foe = NearestFoe(bot.Sim, camp, p => p == 1, 16);
            CellCoord target = foe ?? camp;
            if (foe is null && bot.Sim.Tick >= 3200 && !bot.Done("north")) target = north;
            else if (foe is null && bot.Sim.Tick >= 5000 && !bot.Done("west")) target = west;
            bot.OrderAll(CommandKind.AttackMove, target);
            bot.Idle(99);
        }
    }

    /// <summary>
    /// S49 lb_09 "Strangers with Loudspeakers": the Tinker walks to the broken crawler (the hidden retune) while the raid party attack-moves onto
    /// the nearest Directorate unit still standing (escort first, then crawlers) until the script sees the last crawler down and wins.
    /// </summary>
    private static void Lb09(MissionBot bot)
    {
        const int limit = 5000;
        bool tinkerSent = false;
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 20)
        {
            Simulation s = bot.Sim;
            if (t % 60 == 0)
            {
                CellCoord? target = null;
                long best = long.MaxValue;
                for (int i = 1; i < s.Units.Capacity; i++)
                {
                    if (!s.Units.Slots.IsIndexAlive(i) || s.Units.Health[i] <= 0 || s.Units.Player[i] != 1) continue;
                    CellCoord c = s.Units.Position[i].ToCell();
                    long d = (long)(c.X - 30) * (c.X - 30) + (long)(c.Y - 40) * (c.Y - 40);
                    if (d < best) { best = d; target = c; }
                }
                for (int i = 1; i < s.Infantry.Capacity; i++)
                {
                    if (!s.Infantry.Slots.IsIndexAlive(i) || s.Infantry.Health[i] <= 0 || s.Infantry.Player[i] != 1) continue;
                    CellCoord c = s.Infantry.Position[i].ToCell();
                    long d = (long)(c.X - 30) * (c.X - 30) + (long)(c.Y - 40) * (c.Y - 40);
                    if (d < best) { best = d; target = c; }
                }
                if (target is { } tc) bot.OrderAll(CommandKind.AttackMove, tc);
                tinkerSent = false;
            }
            if (!tinkerSent)
            {
                int tinkerType = SimRules.IndexOf(s.Setup.Rules.Infantry, "lb_tinker", v => v.Id);
                for (int i = 1; i < s.Infantry.Capacity; i++)
                    if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0 && s.Infantry.TypeIndex[i] == tinkerType)
                        bot.Send(CommandKind.Move, s.Infantry.Slots.IdOf(i), new CellCoord(45, 54), (int)ActorKind.Infantry);
                tinkerSent = true;
            }
            bot.Idle(20);
        }
    }

    /// <summary>
    /// S49 exp_10 "The Sealed Depot": the whole party attack-moves to the launch site, the Divers are sent at the hatch wall (an explicit attack) while the
    /// Ironbound fight whatever is near, then everyone holds the hall until the stock is loaded and walks back to the south beach.
    /// </summary>
    private static void Exp10(MissionBot bot)
    {
        const int limit = 7200;
        var site = new CellCoord(66, 68);
        var beach = new CellCoord(45, 83);
        Simulation s0 = bot.Sim;
        int diver = SimRules.IndexOf(s0.Setup.Rules.Infantry, "exp_diver", v => v.Id);
        int wallType = SimRules.IndexOf(s0.Setup.Rules.Buildings, "auth_wall", v => v.Id);
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 20)
        {
            Simulation s = bot.Sim;
            var cmds = new List<Command>();
            bool open = bot.Done("breach");
            bool loaded = bot.Done("stock");
            if (t % 60 == 0)
            {
                // the hatch is the wall plug of the garrison at cell (68, 66)
                EntityId? hatch = null;
                for (int i = 1; i < s.Buildings.Capacity; i++)
                    if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1 && s.Buildings.TypeIndex[i] == wallType && s.Buildings.Cell[i].X == 68 && s.Buildings.Cell[i].Y == 66)
                        hatch = s.Buildings.Slots.IdOf(i);
                for (int i = 1; i < s.Infantry.Capacity; i++)
                {
                    if (!s.Infantry.Slots.IsIndexAlive(i) || s.Infantry.Player[i] != 0) continue;
                    EntityId id = s.Infantry.Slots.IdOf(i);
                    if (loaded) cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Move, id, default, beach, (int)ActorKind.Infantry));
                    else if (!open && hatch is { } h && s.Infantry.TypeIndex[i] == diver && bot.Done("reach"))
                        cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Attack, id, h, default, (int)ActorKind.Infantry | ((int)ActorKind.Building << 8)));
                    else cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.AttackMove, id, default, site, (int)ActorKind.Infantry));
                }
            }
            if (cmds.Count > 0) bot.Step(cmds);
            bot.Idle(20);
        }
    }

    /// <summary>
    /// S49 exp_07 "Convoy Weather": the escorts attack-move up the west lane one leg ahead of the tenders (so the rocket crews and the cape guns are engaged first),
    /// the tenders move leg by leg behind them; a leg is done when the leading tender is within three cells of its waypoint.
    /// </summary>
    private static void Exp07(MissionBot bot)
    {
        const int limit = 30000;
        var legs = new[] { new CellCoord(4, 80), new CellCoord(4, 66), new CellCoord(4, 52), new CellCoord(4, 40), new CellCoord(4, 28), new CellCoord(4, 12) };
        int tender = SimRules.IndexOf(bot.Sim.Setup.Rules.Vehicles, "exp_supply_tender", v => v.Id);
        int leg = 0;
        for (int guard = 0; bot.Sim.Tick < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; guard++)
        {
            if (guard % 5 != 0) { bot.Idle(20); continue; }
            Simulation s = bot.Sim;
            int nearest = int.MaxValue, nearestEscort = int.MaxValue;
            var cmds = new List<Command>();
            for (int i = 1; i < s.Units.Capacity; i++)
            {
                if (!s.Units.Slots.IsIndexAlive(i) || s.Units.Player[i] != 0 || s.Units.Health[i] <= 0) continue;
                bool isTender = s.Units.TypeIndex[i] == tender;
                CellCoord c = s.Units.Position[i].ToCell();
                int d = Math.Max(Math.Abs(c.X - legs[leg].X), Math.Abs(c.Y - legs[leg].Y));
                if (isTender) nearest = Math.Min(nearest, d); else nearestEscort = Math.Min(nearestEscort, d);
            }
            // S67 (D-422): the convoy needs an escort at each gate, so the warships attack-move to the current leg with the tenders and the convoy only goes on to the next leg
            // once a tender and a warship are both there.
            for (int i = 1; i < s.Units.Capacity; i++)
            {
                if (!s.Units.Slots.IsIndexAlive(i) || s.Units.Player[i] != 0 || s.Units.Health[i] <= 0) continue;
                bool isTender = s.Units.TypeIndex[i] == tender;
                cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), isTender ? CommandKind.Move : CommandKind.AttackMove, s.Units.Slots.IdOf(i), default, legs[leg], (int)ActorKind.Vehicle));
            }
            if (cmds.Count > 0) bot.Step(cmds);
            if (nearest <= 3 && nearestEscort <= 6 && leg < legs.Length - 1) leg++;
        }
    }

    /// <summary>
    /// S49 (dir_08 "A Redistribution of Effort"): the battalion attack-moves along the long way (the yard patrol, the R1 pass, the R4 west side),
    /// clears the informants at their post (the hidden notebook), then walks to the far hatch.
    /// </summary>
    private static void Dir08(MissionBot bot)
    {
        const int limit = 9600;
        var legs = new[] { new CellCoord(70, 76), new CellCoord(56, 68), new CellCoord(40, 69), new CellCoord(31, 77), new CellCoord(36, 88) };
        int leg = 0, postSince = -1;
        bot.OrderAll(CommandKind.AttackMove, legs[0]);
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 20)
        {
            Simulation s = bot.Sim;
            if (t % 60 == 0 && leg < legs.Length)
            {
                int sx = 0, sy = 0, n = 0;
                for (int i = 1; i < s.Infantry.Capacity; i++)
                    if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) { CellCoord c = s.Infantry.Position[i].ToCell(); sx += c.X; sy += c.Y; n++; }
                if (n > 0)
                {
                    int d = Math.Max(Math.Abs(sx / n - legs[leg].X), Math.Abs(sy / n - legs[leg].Y));
                    bool atPost = leg == 3;
                    if (atPost && d <= 3 && postSince < 0) postSince = t;
                    bool informantsLeft = false;
                    for (int i = 1; i < s.Infantry.Capacity; i++)
                        if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 2) informantsLeft = true;
                    if (d <= 4 && (!atPost || !informantsLeft || (postSince >= 0 && t - postSince > 400))) leg++;
                    if (leg < legs.Length) bot.OrderAll(leg == legs.Length - 1 ? CommandKind.Move : CommandKind.AttackMove, legs[leg]);
                }
            }
            bot.Idle(20);
        }
    }

    /// <summary>
    /// S49 exp_09 "Kell's Flight": the gunships and jets attack-move to the dune pocket ahead of the Skyhooks; each Skyhook flies to the nearest stranded pioneer, the pioneers
    /// board (the order walks them to the hook), and a full hook (or the last load) flies back to the strip and unloads.
    /// </summary>
    private static void Exp09(MissionBot bot)
    {
        const int limit = 5400;
        var pocket = new CellCoord(71, 58);
        var strip = new CellCoord(16, 46);
        Simulation s0 = bot.Sim;
        int hookType = SimRules.IndexOf(s0.Setup.Rules.Vehicles, "exp_skyhook", v => v.Id);
        int gunType = SimRules.IndexOf(s0.Setup.Rules.Vehicles, "exp_gunship", v => v.Id);
        int jetType = SimRules.IndexOf(s0.Setup.Rules.Vehicles, "exp_jet", v => v.Id);
        int pioneerType = SimRules.IndexOf(s0.Setup.Rules.Infantry, "exp_pioneer", v => v.Id);
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 20)
        {
            Simulation s = bot.Sim;   // not a cached reference: the save/load test rebinds the bot to a loaded simulation
            var cmds = new List<Command>();
            var free = new List<(EntityId Id, CellCoord Cell)>();   // stranded people on the ground, not yet home
            for (int i = 1; i < s.Infantry.Capacity; i++)
                if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0 && s.Infantry.TypeIndex[i] == pioneerType
                    && s.Tunnels.InfantryLayer[i] == ActorLayer.Surface)
                {
                    CellCoord c = s.Infantry.Position[i].ToCell();
                    if (!(c.X >= 10 && c.X <= 22 && c.Y >= 42 && c.Y <= 50)) free.Add((s.Infantry.Slots.IdOf(i), c));
                }
            int hookNo = -1;
            for (int i = 1; i < s.Units.Capacity; i++)
            {
                if (!s.Units.Slots.IsIndexAlive(i) || s.Units.Player[i] != 0) continue;
                EntityId id = s.Units.Slots.IdOf(i);
                int type = s.Units.TypeIndex[i];
                CellCoord at = s.Units.Position[i].ToCell();
                if (type == hookType) hookNo++;
                if ((type == gunType || type == jetType) && t % 100 == 0)
                    cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.AttackMove, id, default, pocket, (int)ActorKind.Vehicle));
                if (type != hookType) continue;
                int pass = s.PassengersIn(id);
                if (pass >= 6 || (pass > 0 && free.Count == 0))
                {
                    if (Math.Max(Math.Abs(at.X - strip.X), Math.Abs(at.Y - strip.Y)) <= 3) cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Deploy, id, default, default, (int)ActorKind.Vehicle));
                    else if (t % 40 == 0) cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Move, id, default, strip, (int)ActorKind.Vehicle));
                }
                else if (free.Count > 0)
                {
                    (EntityId Id, CellCoord Cell) best = free[hookNo % free.Count];   // each Skyhook has its own pioneer to fly to
                    if (Math.Max(Math.Abs(at.X - best.Cell.X), Math.Abs(at.Y - best.Cell.Y)) <= 2)
                    {
                        int seats = 6 - pass;
                        foreach (var f in free)
                            if (seats > 0 && Math.Max(Math.Abs(at.X - f.Cell.X), Math.Abs(at.Y - f.Cell.Y)) <= 4)
                            {
                                cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Enter, f.Id, id, default, (int)ActorKind.Infantry | ((int)ActorKind.Vehicle << 8)));
                                seats--;
                            }
                    }
                    else if (t % 40 == 0) cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Move, id, default, best.Cell, (int)ActorKind.Vehicle));
                }
            }
            if (cmds.Count > 0) bot.Step(cmds);
            bot.Idle(20);
        }
    }

    /// <summary>
    /// S49 exp_08 "The Hum": no base. The five Glide Tanks and the Survey Hover run the river in attack-move legs (mouth, ford, pond, R2 gap, valley, plateau),
    /// the tanks then fire on the mast from the plateau while the Survey Hover waits at the foot of the pad.
    /// </summary>
    private static void Exp08(MissionBot bot)
    {
        const int limit = 9600;
        CellCoord[] legs = { new(15, 80), new(15, 62), new(15, 50), new(15, 41), new(14, 34), new(14, 26), new(14, 19) };
        string[] tanks = { "exp_glide_tank" };
        string[] scout = { "exp_survey_hover" };
        int leg = 0, lastLeg = 0;
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 100)
        {
            // move on to the next leg when the tanks are close to this one (the scout trails the tanks)
            CellCoord here = AverageCell(bot.Sim, "exp_glide_tank");
            if (leg < legs.Length - 1 && Math.Abs(here.X - legs[leg].X) + Math.Abs(here.Y - legs[leg].Y) <= 6) leg++;
            OrderTypes(bot, tanks, CommandKind.AttackMove, legs[leg]);
            EntityId? mast = FindEnemyBuilding(bot.Sim, "dir_mast");
            if (leg == legs.Length - 1) lastLeg++;
            if (lastLeg > 0 && mast is not null && (lastLeg >= 6 || !EnemyNear(bot.Sim, new CellCoord(14, 18), 4)))   // clear the guard for six rounds, then fire on the mast
                OrderAttack(bot, tanks, mast.Value);
            OrderTypes(bot, scout, CommandKind.Move, lastLeg >= 6 ? new CellCoord(15, 13) : legs[Math.Max(0, leg - 1)]);
            bot.Idle(99);
        }
    }

    private static CellCoord AverageCell(Simulation s, string typeId)
    {
        int v = SimRules.IndexOf(s.Setup.Rules.Vehicles, typeId, x => x.Id);
        int n = 0, sx = 0, sy = 0;
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == v)
            {
                CellCoord c = s.Units.Position[i].ToCell();
                sx += c.X; sy += c.Y; n++;
            }
        return n == 0 ? new CellCoord(0, 0) : new CellCoord(sx / n, sy / n);
    }

    private static bool EnemyNear(Simulation s, CellCoord cell, int reach) => NearestEnemyUnit(s, cell, 1, reach) is not null;

    /// <summary>
    /// S49 (dir_07 "Shaft Seven"): queue conscripts and ashthrowers and hold the shaft head until the winch stops (tick 3000), then escort the two core
    /// moles down the road to the hatch yard (the whole shift moves with them).
    /// </summary>
    private static void Dir07(MissionBot bot)
    {
        var hold = new CellCoord(46, 19);
        var route = new CellCoord(46, 42);
        var yard = new CellCoord(46, 55);
        var pill = new List<CellCoord>();
        for (int y = 20; y <= 23; y++) for (int x = 40; x <= 48; x++) pill.Add(new CellCoord(x, y));
        bot.BuildAndPlace("dir_pillbox", pill, 1500);
        for (int guard = 0; guard < 20000 && !bot.Sim.GameOver; guard++)
        {
            if (guard % 200 == 0 && bot.Cash > 300)
            {   // the queues hold only a few items: keep topping them up
                for (int i = 0; i < 5; i++) bot.Train("dir_conscript");
                for (int i = 0; i < 2; i++) bot.Train("dir_ashthrower");
            }
            if (guard % 100 == 0)
            {
                bool hauling = bot.Done("hold");
                int hauled = hauling ? bot.Sim.Tick - 3000 : 0;
                CellCoord to = !hauling ? hold : hauled < 1600 ? route : yard;
                bot.OrderAll(CommandKind.AttackMove, to);   // the moles are unarmed: an attack-move is a plain move for them
            }
            bot.Idle();
            if (bot.Host.Outcome == MissionOutcome.Won) break;
        }
        if (bot.Host.Outcome == MissionOutcome.None)
        {   // undecided at the limit: say where the core moles are: a stuck mole is the usual reason a walk does not finish
            Simulation s = bot.Sim;
            int mole = SimRules.IndexOf(s.Setup.Rules.Vehicles, "dir_mole", x => x.Id);
            var where = new List<string>();
            for (int i = 1; i < s.Units.Capacity; i++)
                if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == mole)
                    where.Add(s.Units.Position[i].ToCell().X + "," + s.Units.Position[i].ToCell().Y + " hp " + s.Units.Health[i] + " " + s.Units.Mission[i]);
            throw new WalkFailure("dir_07 not won: moles at " + string.Join("; ", where));
        }
    }

    /// <summary>
    /// S49 lb_07 "A Name for the Brigadier": the war band holds the road west of the bridge, then attack-moves at the west-most fuel truck still
    /// standing (the escort in the way is shot on the way); it never touches the envoy carrier, so the hidden bonus is paid when it drives out.
    /// </summary>
    private static void Lb07(MissionBot bot)
    {
        const int limit = 3600;
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 20)
        {
            Simulation s = bot.Sim;
            if (t % 60 == 0)
            {
                CellCoord? target = null;
                int best = int.MaxValue;
                for (int i = 1; i < s.Units.Capacity; i++)
                {
                    if (!s.Units.Slots.IsIndexAlive(i) || s.Units.Player[i] != 1 || s.Units.Health[i] <= 0) continue;
                    if (s.Setup.Rules.Vehicles[s.Units.TypeIndex[i]].Id != "auth_scraper") continue;
                    CellCoord c = s.Units.Position[i].ToCell();
                    if (c.X < best) { best = c.X; target = c; }
                }
                bot.OrderAll(CommandKind.AttackMove, target ?? NearestFoe(s, new CellCoord(28, 18), p => p == 1, 64) ?? new CellCoord(28, 18));
            }
            bot.Idle(20);
        }
    }

    /// <summary>
    /// S49 (auth_08 "Shaft Four"): raise a ration hall and two Turrets, train tanks, marksmen and riflemen, and march the strike force on the three tunnel heads and the hoist one after the other,
    /// the south head first, while later production stays home for the moles.
    /// </summary>
    private static void Auth08(MissionBot bot)
    {
        const int limit = 15000;
        var spots = new List<CellCoord>();
        for (int y = 48; y <= 61; y += 1)
            for (int x = 2; x <= 14; x += 1) spots.Add(new CellCoord(x, y));
        var turretSpots = new CellCoord[] { new(14, 55), new(14, 58), new(10, 49), new(16, 56), new(12, 47), new(5, 47) };
        Need(bot.BuildAndPlace("auth_ration_hall", spots, 1500), bot, "ration hall");
        Need(bot.BuildAndPlace("auth_turret", turretSpots, 1500), bot, "first turret");
        Need(bot.BuildAndPlace("auth_turret", turretSpots, 1500), bot, "second turret");
        for (int i = 0; i < 4; i++) bot.Train("auth_tank");
        for (int i = 0; i < 8; i++) bot.Train("auth_rifleman");
        Need(bot.RunUntil(() => bot.Count("auth_tank") >= 4 && bot.Count("auth_rifleman") >= 9, bot.Sim.Tick + 8000, 10), bot, "strike force");

        Simulation s = bot.Sim;
        var strike = new List<(EntityId Id, ActorKind Kind)>();
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Setup.Rules.Vehicles[s.Units.TypeIndex[i]].HarvestCapacity == 0)
                strike.Add((s.Units.Slots.IdOf(i), ActorKind.Vehicle));
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) strike.Add((s.Infantry.Slots.IdOf(i), ActorKind.Infantry));

        // head c (7,18), head a (6,8), head b (16,12) and the hoist (13,13)
        var targets = new CellCoord[] { new(7, 18), new(6, 8), new(16, 12), new(14, 14) };
        bool Standing(CellCoord c)
        {
            Simulation s = bot.Sim;   // not a cached reference: the save/load test rebinds the bot to a loaded simulation
            for (int i = 1; i < s.Buildings.Capacity; i++)
                if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1 && s.Buildings.Health[i] > 0
                    && Math.Abs(s.Buildings.Cell[i].X - c.X) <= 1 && Math.Abs(s.Buildings.Cell[i].Y - c.Y) <= 1) return true;
            return false;
        }
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 100)
        {
            CellCoord goal = targets[^1];
            foreach (CellCoord c in targets)
                if (Standing(c)) { goal = c; break; }
            foreach ((EntityId id, ActorKind kind) in strike)
            {
                bool alive = kind == ActorKind.Vehicle ? bot.Sim.Units.Slots.IsAlive(id) : bot.Sim.Infantry.Slots.IsAlive(id);
                if (alive) bot.Send(CommandKind.AttackMove, id, goal, (int)kind);
            }
            if (t % 600 == 0) { bot.Train("auth_tank"); bot.Train("auth_rifleman"); }
            bot.Idle(99);
        }
    }

    /// <summary>
    /// S53 (auth_08b "Seal Shaft Four", the C-03 alternative): the same build as auth_08 (ration hall, two Turrets, tanks and riflemen), then the strike force blows the three
    /// heads shut one after the other (south head first) and comes home; later production stays home, and the walk waits out the starve clock for the win.
    /// </summary>
    private static void Auth08b(MissionBot bot)
    {
        const int limit = 17000;
        var spots = new List<CellCoord>();
        for (int y = 48; y <= 61; y += 1)
            for (int x = 2; x <= 14; x += 1) spots.Add(new CellCoord(x, y));
        var turretSpots = new CellCoord[] { new(14, 55), new(14, 58), new(10, 49), new(16, 56), new(12, 47), new(5, 47) };
        Need(bot.BuildAndPlace("auth_ration_hall", spots, 1500), bot, "ration hall");
        Need(bot.BuildAndPlace("auth_turret", turretSpots, 1500), bot, "first turret");
        Need(bot.BuildAndPlace("auth_turret", turretSpots, 1500), bot, "second turret");
        for (int i = 0; i < 4; i++) bot.Train("auth_tank");
        for (int i = 0; i < 8; i++) bot.Train("auth_rifleman");
        Need(bot.RunUntil(() => bot.Count("auth_tank") >= 4 && bot.Count("auth_rifleman") >= 9, bot.Sim.Tick + 8000, 10), bot, "strike force");

        Simulation s = bot.Sim;
        var strike = new List<(EntityId Id, ActorKind Kind)>();
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Setup.Rules.Vehicles[s.Units.TypeIndex[i]].HarvestCapacity == 0)
                strike.Add((s.Units.Slots.IdOf(i), ActorKind.Vehicle));
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) strike.Add((s.Infantry.Slots.IdOf(i), ActorKind.Infantry));

        // head c (7,18), head a (6,8), head b (16,12); when all are shut the force goes home to the yard
        var targets = new CellCoord[] { new(7, 18), new(6, 8), new(16, 12) };
        var home = new CellCoord(11, 56);
        bool Standing(CellCoord c)
        {
            Simulation s = bot.Sim;   // not a cached reference: the save/load test rebinds the bot to a loaded simulation
            for (int i = 1; i < s.Buildings.Capacity; i++)
                if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1 && s.Buildings.Health[i] > 0
                    && Math.Abs(s.Buildings.Cell[i].X - c.X) <= 1 && Math.Abs(s.Buildings.Cell[i].Y - c.Y) <= 1) return true;
            return false;
        }
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 100)
        {
            CellCoord goal = home;
            foreach (CellCoord c in targets)
                if (Standing(c)) { goal = c; break; }
            foreach ((EntityId id, ActorKind kind) in strike)
            {
                bool alive = kind == ActorKind.Vehicle ? bot.Sim.Units.Slots.IsAlive(id) : bot.Sim.Infantry.Slots.IsAlive(id);
                if (alive) bot.Send(CommandKind.AttackMove, id, goal, (int)kind);
            }
            if (t % 600 == 0) { bot.Train("auth_tank"); bot.Train("auth_rifleman"); }
            bot.Idle(99);
        }
    }

    /// <summary>
    /// S49 (auth_10 "Tern Point"): two Turrets at the beach yard, then more tanks, riflemen and two howitzers; the strike force marches east along
    /// the beach road and takes the camps and the platform post one after the other (south siding, platform, east siding, north siding), a jeep
    /// looks into the platform office for the ledger, and later production stays home for the raids.
    /// </summary>
    private static void Auth10(MissionBot bot)
    {
        const int limit = 16000;
        var turretSpots = new CellCoord[] { new(24, 37), new(24, 46), new(10, 38), new(14, 36), new(22, 36), new(9, 41) };
        Need(bot.BuildAndPlace("auth_turret", turretSpots, 1500), bot, "first turret");
        Need(bot.BuildAndPlace("auth_turret", turretSpots, 1500), bot, "second turret");
        for (int i = 0; i < 2; i++) bot.Train("auth_tank");
        for (int i = 0; i < 2; i++) bot.Train("auth_howitzer");
        for (int i = 0; i < 4; i++) bot.Train("auth_rifleman");
        Need(bot.RunUntil(() => bot.Count("auth_tank") >= 6 && bot.Count("auth_rifleman") >= 8, bot.Sim.Tick + 7000, 10), bot, "strike force");

        Simulation s = bot.Sim;
        EntityId jeep = default;
        var strike = new List<(EntityId Id, ActorKind Kind)>();
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Setup.Rules.Vehicles[s.Units.TypeIndex[i]].HarvestCapacity == 0)
            {
                if (s.Setup.Rules.Vehicles[s.Units.TypeIndex[i]].Id == "auth_jeep") jeep = s.Units.Slots.IdOf(i);
                else strike.Add((s.Units.Slots.IdOf(i), ActorKind.Vehicle));
            }
        for (int i = 1; i < s.Infantry.Capacity; i++)
            if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) strike.Add((s.Infantry.Slots.IdOf(i), ActorKind.Infantry));

        var targets = new CellCoord[] { new(52, 44), new(52, 52), new(51, 58), new(59, 41), new(56, 35) };
        bool Standing(CellCoord c)
        {
            Simulation s = bot.Sim;   // not a cached reference: the save/load test rebinds the bot to a loaded simulation
            for (int i = 1; i < s.Buildings.Capacity; i++)
                if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] != 0 && s.Buildings.Cell[i].Equals(c) && s.Buildings.Health[i] > 0) return true;
            return false;
        }
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 100)
        {
            CellCoord goal = targets[^1];
            foreach (CellCoord c in targets)
                if (Standing(c)) { goal = c; break; }
            foreach ((EntityId id, ActorKind kind) in strike)
            {
                bool alive = kind == ActorKind.Vehicle ? bot.Sim.Units.Slots.IsAlive(id) : bot.Sim.Infantry.Slots.IsAlive(id);
                if (alive) bot.Send(CommandKind.AttackMove, id, goal, (int)kind);
            }
            if (!Standing(targets[2]) && bot.Sim.Units.Slots.IsAlive(jeep)) bot.Send(CommandKind.Move, jeep, new CellCoord(48, 57), (int)ActorKind.Vehicle);
            if (t % 600 == 0) { bot.Train("auth_tank"); bot.Train("auth_rifleman"); }
            bot.Idle(99);
        }
    }

    /// <summary>
    /// S49 (auth_11 "The Buried Warheads"): the whole column (the three engineers are in it) attack-moves to the central, then the eastern, then the
    /// western vault; the next vault is ordered once the previous one is disarmed.
    /// </summary>
    private static void Auth11(MissionBot bot)
    {
        const int limit = 11000;
        var vaults = new[] { new CellCoord(47, 28), new CellCoord(79, 30), new CellCoord(14, 30) };
        var ids = new[] { "c", "e", "w" };
        int stage = 0;
        bot.OrderAll(CommandKind.AttackMove, vaults[0]);
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 20)
        {
            while (stage < vaults.Length && bot.Host.Objectives.Single(o => o.Id == ids[stage]).Status == ObjectiveStatus.Completed)
            {
                stage++;
                if (stage < vaults.Length) bot.OrderAll(CommandKind.AttackMove, vaults[stage]);
            }
            if (stage < vaults.Length && t % 100 == 0) bot.OrderAll(CommandKind.AttackMove, vaults[stage]);
            bot.Idle(20);
        }
    }

    /// <summary>
    /// S49 (dir_09 "The Glass Road"): queue conscripts, ashthrowers and sappers, walk the shift over the northern and southern candidates (fused glass), then
    /// stand on the soft ground until the line is across, and take the three coast-watch relays one by one (centre, north, south).
    /// </summary>
    private static void Dir09(MissionBot bot)
    {
        var soft = new CellCoord(30, 37);
        var home = new CellCoord(21, 46);
        var relays = new[] { new CellCoord(40, 38), new CellCoord(36, 24), new CellCoord(36, 50) };
        for (int i = 0; i < 6; i++) bot.Train("dir_conscript");
        for (int guard = 0; guard < 20000 && !bot.Sim.GameOver; guard++)
        {
            if (guard % 200 == 0 && bot.Cash > 300)
            {   // the queues hold only a few items: keep topping them up (cheap conscripts, a few ashthrowers and sappers for the masts)
                for (int i = 0; i < 4; i++) bot.Train("dir_conscript");
                bot.Train("dir_sapper");
                if (guard % 400 == 0) bot.Train("dir_ashthrower");
            }
            if (guard % 100 == 0)
            {
                if (guard < 400) bot.OrderAll(CommandKind.AttackMove, new CellCoord(26, 15));        // fused_n
                else if (guard < 1000) bot.OrderAll(CommandKind.AttackMove, new CellCoord(18, 60));  // fused_s
                else if (guard < 3000) bot.OrderAll(CommandKind.AttackMove, soft);                   // soft ground, hold it until the patrols are beaten
                else if (guard < 10400) bot.OrderAll(CommandKind.AttackMove, relays[((guard - 3000) / 1200) % relays.Length]);
                else if (guard < 12000) bot.OrderAll(CommandKind.AttackMove, home);                  // the alarm column (tick 10800) comes for the shaft
                else bot.OrderAll(CommandKind.AttackMove, relays[((guard - 12000) / 1200) % relays.Length]);
            }
            bot.Idle();
            if (bot.Host.Outcome == MissionOutcome.Won) break;
        }
    }

    /// <summary>
    /// S49 C-12 (lb_12 "The Second Drift"): the force waits in the camp (the patrol, if any, is met there), swings to the east flank out of the batteries'
    /// reach before the Drift is charged, fires the Drift (Special command) at the anchorage the moment it is ready, then attack-moves onto the three eyes
    /// in turn: the Plotting Room, then the Sonar Pickets. It never wastes a shot.
    /// </summary>
    private static void Lb12(MissionBot bot)
    {
        bot.Idle(5);
        var camp = new CellCoord(47, 24);
        var flank = new CellCoord(70, 76);
        var anchor = new CellCoord(49, 87);
        bool fired = false;
        for (int t = 0; t < 14500 && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 100)
        {
            Simulation s = bot.Sim;
            CellCoord? foe = s.Tick < 3000 || fired ? null : NearestFoe(s, camp, p => p == 1, 18);
            if (!fired && s.Tick >= 1500 && foe is null) bot.OrderAll(CommandKind.Move, flank);
            else if (!fired) bot.OrderAll(CommandKind.AttackMove, foe ?? camp);
            if (!fired && s.Tick >= 4800)
            {
                int drift = SimRules.IndexOf(s.Setup.Rules.Buildings, "lb_second_drift", b => b.Id);
                for (int i = 1; i < s.Buildings.Capacity && !fired; i++)
                    if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 0 && s.Buildings.TypeIndex[i] == drift
                        && s.CanFireSuperweapon(0, s.Buildings.Slots.IdOf(i), anchor))
                    {
                        bot.Send(CommandKind.Special, s.Buildings.Slots.IdOf(i), anchor, 0);
                        fired = true;
                    }
            }
            if (fired)
            {
                CellCoord? eye = null;
                foreach (string id in new[] { "exp_plotting_room", "exp_picket" })
                {
                    EntityId? b = FindEnemyBuilding(s, id);
                    if (b is { } e) { eye = s.Buildings.Cell[e.Index]; break; }
                }
                bot.OrderAll(CommandKind.AttackMove, eye ?? new CellCoord(49, 82));
            }
            bot.Idle(99);
        }
    }

    /// <summary>S67 W3 (#32): the player sends every soldier of ours still standing in the rectangle (the freed wait there) to <paramref name="home"/>.</summary>
    private static void SendFreedHome(MissionBot bot, CellCoord lo, CellCoord hi, CellCoord home)
    {
        Simulation s = bot.Sim;
        for (int i = 1; i < s.Infantry.Capacity; i++)
        {
            if (!s.Infantry.Slots.IsIndexAlive(i) || s.Infantry.Player[i] != 0 || s.Infantry.Health[i] <= 0) continue;
            CellCoord c = s.Infantry.Position[i].ToCell();
            if (c.X >= lo.X && c.X <= hi.X && c.Y >= lo.Y && c.Y <= hi.Y)
                bot.Send(CommandKind.Move, s.Infantry.Slots.IdOf(i), home, (int)ActorKind.Infantry);
        }
    }

    /// <summary>
    /// S49 C-12 (lb_11 "The Ones Who Flew"): the strike force (everything but the scavengers, who are the camp's) attack-moves on the pen until it is held,
    /// then on the beacon base, and comes home to the camp when gunships are over it; once the pen is held the player sends the freed home (S67 W3: they wait in the pen). It never builds rotors,
    /// kites or flak nets and never collects the hidden "all six home" bonus on purpose.
    /// </summary>
    private static void Lb11(MissionBot bot)
    {
        bot.Idle(5);
        var pen = new CellCoord(52, 13);
        var beacon = new CellCoord(63, 15);
        string[] strike = { "lb_rolling_fort", "lb_harpoon_wagon", "lb_drifter_brute", "lb_slinger", "lb_hook_runner", "lb_buggy", "lb_tinker" };
        for (int t = 0; t < 13500 && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 100)
        {
            CellCoord target = bot.Done("pen") ? beacon : pen;
            OrderTypes(bot, strike, CommandKind.AttackMove, target);
            if (bot.Done("pen")) SendFreedHome(bot, new CellCoord(43, 11), new CellCoord(56, 16), new CellCoord(29, 18));   // S67 W3 (#32): the freed wait until sent (S73: gathered west of the pen)
            bot.Idle(99);
        }
    }

    /// <summary>
    /// S49 (auth_12 "The Ford"): raise an airfield and two interceptors (the air fight), train a second tank troop, then the whole force
    /// attack-moves along the nest line from the first nest still standing, and once the line is down crosses the ford to the far bank.
    /// </summary>
    private static void Auth12(MissionBot bot)
    {
        const int limit = 12000;
        var spots = new List<CellCoord>();
        for (int y = 8; y <= 22; y += 1)
            for (int x = 38; x <= 56; x += 1) spots.Add(new CellCoord(x, y));
        Need(bot.BuildAndPlace("auth_airfield", spots, 2500), bot, "airfield");
        // aircraft have their own queue (MissionBot.Train would send a vehicle order the factory cannot build)
        int fighter = SimRules.IndexOf(bot.Sim.Setup.Rules.Vehicles, "auth_interceptor", x => x.Id);
        for (int i = 0; i < 2; i++) bot.Send(CommandKind.Build, default, default, (int)ProductionCategory.Aircraft, fighter);
        for (int i = 0; i < 2; i++) bot.Train("auth_tank");
        Need(bot.RunUntil(() => bot.Count("auth_interceptor") >= 2, bot.Sim.Tick + 5000, 10), bot, "interceptors");

        var targets = new CellCoord[] { new(40, 36), new(45, 37), new(48, 33), new(53, 37), new(58, 36), new(63, 37) };
        bool Standing(CellCoord c)
        {
            Simulation s = bot.Sim;   // not a cached reference: the save/load test rebinds the bot to a loaded simulation
            for (int i = 1; i < s.Buildings.Capacity; i++)
                if (s.Buildings.Slots.IsIndexAlive(i) && s.Buildings.Player[i] == 1 && s.Buildings.Cell[i].Equals(c) && s.Buildings.Health[i] > 0) return true;
            return false;
        }
        for (int t = 0; t < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; t += 100)
        {
            Simulation s = bot.Sim;
            CellCoord goal = new CellCoord(52, 56);   // the far bank once the line is down
            foreach (CellCoord c in targets)
                if (Standing(c)) { goal = c; break; }
            for (int i = 1; i < s.Units.Capacity; i++)
                if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Setup.Rules.Vehicles[s.Units.TypeIndex[i]].Locomotion != Locomotion.Air)
                    bot.Send(CommandKind.AttackMove, s.Units.Slots.IdOf(i), goal, (int)ActorKind.Vehicle);
            for (int i = 1; i < s.Infantry.Capacity; i++)
                if (s.Infantry.Slots.IsIndexAlive(i) && s.Infantry.Player[i] == 0) bot.Send(CommandKind.AttackMove, s.Infantry.Slots.IdOf(i), goal, (int)ActorKind.Infantry);
            if (t % 800 == 0) { bot.Train("auth_tank"); bot.Train("auth_rifleman"); }
            bot.Idle(99);
        }
    }

    private static void UnloadCraft(MissionBot bot)
    {
        Simulation s = bot.Sim;
        int craft = SimRules.IndexOf(s.Setup.Rules.Vehicles, "exp_landing_craft", v => v.Id);
        var cmds = new List<Command>();
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == craft)
                cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.Deploy, s.Units.Slots.IdOf(i), default, s.Units.Position[i].ToCell(), 0));
        if (cmds.Count > 0) bot.Step(cmds);
    }

    /// <summary>
    /// S49 exp_12 "The River Mouth": the cruisers close on the edge of deep water (their own sight spots the ridge) and the destroyers stay behind them, both attack-moving until the cliff guns are silent;
    /// the landing craft unload on their own (the script); the army clears the beach, the flagship moves in and deploys, a Pile House and a Billet go up (the army keeps answering
    /// the columns), then the army holds the beachhead.
    /// </summary>
    private static void Exp12(MissionBot bot)
    {
        const int limit = 20000;
        bot.Idle(2);   // S54 C-03: the second destroyer is created by OnInit (tick 1), so let it run before the fleet is ordered
        int cruiser = SimRules.IndexOf(bot.Sim.Setup.Rules.Vehicles, "exp_cruiser", v => v.Id);
        int destroyer = SimRules.IndexOf(bot.Sim.Setup.Rules.Vehicles, "exp_destroyer", v => v.Id);
        int ship = SimRules.IndexOf(bot.Sim.Setup.Rules.Vehicles, "exp_command_ship", v => v.Id);
        var cruiserSpots = new[] { new CellCoord(43, 91), new CellCoord(48, 91) };
        var destroyerSpots = new[] { new CellCoord(45, 93), new CellCoord(51, 93) };
        int c = 0, d = 0;
        var cmds = new List<Command>();
        Simulation s = bot.Sim;
        for (int i = 1; i < s.Units.Capacity; i++)
        {
            if (!s.Units.Slots.IsIndexAlive(i) || s.Units.Player[i] != 0) continue;
            int t = s.Units.TypeIndex[i];
            if (t == cruiser) cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.AttackMove, s.Units.Slots.IdOf(i), default, cruiserSpots[c++ % 2], (int)ActorKind.Vehicle));
            else if (t == destroyer) cmds.Add(new Command(s.Tick, 0, bot.NextSeq(), CommandKind.AttackMove, s.Units.Slots.IdOf(i), default, destroyerSpots[d++ % 2], (int)ActorKind.Vehicle));
        }

        bot.Step(cmds);
        Need(bot.RunUntilObjective("guns", 6000), bot, "guns");
        var pillboxes = new[] { new CellCoord(42, 85), new CellCoord(47, 85), new CellCoord(52, 85), new CellCoord(56, 85) };
        // The beach: the landing craft unload on their own; the army attack-moves onto the strand until it is clear.
        for (int t = 0; t < 4000 && !bot.Done("garrison") && !bot.Sim.GameOver; t++)
        {
            if (t % 60 == 0) ExpeditionMissionTestKit.OrderLand(bot.Sim, CommandKind.AttackMove, ExpeditionMissionTestKit.EnemyNear(bot.Sim, new CellCoord(48, 85), 12) ?? pillboxes[(t / 60) % 4]);   // no soldier left: sweep the four pillbox cells
            if (t % 120 == 30) UnloadCraft(bot);   // a craft that could not beach on its own cell unloads where it lies
            bot.Idle();
        }

        Need(bot.Done("garrison"), bot, "garrison");
        EntityId flagship = default;
        for (int i = 1; i < s.Units.Capacity; i++)
            if (s.Units.Slots.IsIndexAlive(i) && s.Units.Player[i] == 0 && s.Units.TypeIndex[i] == ship) flagship = s.Units.Slots.IdOf(i);
        Need(flagship != default, bot, "command ship");
        ExpeditionMissionTestKit.OrderLand(bot.Sim, CommandKind.Move, new CellCoord(52, 80));   // the army clears the depot's footprint
        bot.Send(CommandKind.Move, flagship, new CellCoord(49, 89), 0);
        bot.RunUntil(() => { CellCoord p = bot.Sim.Units.Position[flagship.Index].ToCell(); return Math.Abs(p.X - 49) <= 1 && Math.Abs(p.Y - 89) <= 1; }, bot.Sim.Tick + 1500, 10);
        bot.Idle(60);
        for (int tryNo = 0; tryNo < 20 && bot.Count("exp_landing_depot") == 0; tryNo++)
        {
            bot.Send(CommandKind.Deploy, flagship, new CellCoord(49, 89), 0);
            bot.Idle(20);
        }

        Need(bot.Count("exp_landing_depot") >= 1, bot, "depot");
        CellCoord depot = ExpeditionMissionTestKit.BuildingCell(bot.Sim, "exp_landing_depot");
        CellCoord[] spots = ExpeditionMissionTestKit.Spots(bot.Sim, depot, 3, 9, p => p.Y <= 86 && p.Y >= 76);
        var hold = new CellCoord(48, 80);
        Need(ExpeditionMissionTestKit.BuildDefending(bot, "exp_pile_house", spots, depot, hold), bot, "pile house");
        Need(ExpeditionMissionTestKit.BuildDefending(bot, "exp_billet", spots, depot, hold), bot, "billet");
        for (int guard = 0; bot.Sim.Tick < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; guard++)
        {
            if (guard % 40 == 0) bot.Train("exp_marine");
            if (guard % 60 == 0) ExpeditionMissionTestKit.OrderLand(bot.Sim, CommandKind.AttackMove, ExpeditionMissionTestKit.EnemyNear(bot.Sim, depot, 14) ?? hold);
            else bot.Idle();
        }
    }

    /// <summary>
    /// S49 wave B (dir_11 "Fuel for the Fleet"): queue conscripts, ashthrowers and sappers (rocket trucks from the bore, if built), hold the plain while the first
    /// boat lands, then attack-move the whole shift at the beachhead (the dredge works, the depot, the billet and the hover yard).
    /// </summary>
    private static void Dir11(MissionBot bot)
    {
        var hold = new CellCoord(52, 68);   // S67: east of the muster hatch (a hold on its exit blocks new units), short of the beachhead outposts
        var targets = new[] { new CellCoord(47, 80), new CellCoord(42, 79), new CellCoord(42, 86), new CellCoord(55, 83) };   // depot, billet, hover yard, dredge works
        // S67: the shaft's supply (20) caps the shift at about 20 bodies, so a player raises bunk galleries (+10 each) first
        var pad = new List<CellCoord>();
        for (int y = 61; y <= 69; y++) for (int x = 34; x <= 40; x++) pad.Add(new CellCoord(x, y));
        for (int i = 0; i < 3; i++) bot.BuildAndPlace("dir_bunk_gallery", pad, 1500);
        for (int guard = 0; guard < 13000 && !bot.Sim.GameOver; guard++)
        {
            if (guard % 200 == 0 && bot.Cash > 300)
            {   // the queues hold only a few items: keep topping them up
                for (int i = 0; i < 4; i++) bot.Train("dir_ashthrower");   // S67: flame units first; the conscripts alone cannot stop the glide tanks
                for (int i = 0; i < 3; i++) bot.Train("dir_conscript");
                if (guard % 400 == 0) bot.Train("dir_sapper");
            }
            // gather first, then push on the beachhead in turns: depot, yard, works
            if (guard % 100 == 0)
                bot.OrderAll(CommandKind.AttackMove, guard < 3600 ? hold : targets[((guard - 3600) / 600) % targets.Length]);
            bot.Idle();
            if (bot.Host.Outcome == MissionOutcome.Won) break;
        }
    }

    /// <summary>
    /// S49 exp_11 "The Recall": raise power and SAM Mounts along the shore beside the anchorage, a Flight Deck and a few jets; the tankers load, sail on the timer
    /// and the walk waits for the win (the marines hold the beach).
    /// </summary>
    private static void Exp11(MissionBot bot)
    {
        const int limit = 8400;
        CellCoord depot = ExpeditionMissionTestKit.BuildingCell(bot.Sim, "exp_landing_depot");
        CellCoord[] spots = ExpeditionMissionTestKit.Spots(bot.Sim, depot, 2, 9, c => c.X >= 74 && c.X <= 85 && c.Y >= 74 && c.Y <= 85);
        bot.Train("exp_flight_deck");   // a different queue from the defences: it finishes while the SAM Mounts go up and is placed in the loop below
        for (int k = 1; k <= 6; k++)
            Need(bot.BuildAndPlace("exp_sam", spots, 2000), bot, "SAM mount " + k);
        for (int guard = 0; bot.Sim.Tick < limit && !bot.Sim.GameOver && bot.Host.Outcome == MissionOutcome.None; guard++)
        {
            if (guard % 60 == 0 && bot.Count("exp_jet") < 4) bot.Train("exp_jet");
            if (guard % 3 == 0 && bot.Count("exp_flight_deck") == 0) foreach (CellCoord c in spots) if (bot.TryPlace("exp_flight_deck", c)) break;
            bot.Idle(20);
        }
    }

    /// <summary>
    /// S49 (dir_10 "Strangers on the Dunes"): train a garrison, hold the shift until the caravan strike (tick 5400) and the pickets are beaten,
    /// attack-move on the railhead siding, then walk the shift over the three speaker sites in the station yard.
    /// </summary>
    private static void Dir10(MissionBot bot)
    {
        var hold = new CellCoord(15, 13);   // by the shaft: the caravan raids go for it
        var sweep = new[] { new CellCoord(78, 30), new CellCoord(74, 31), new CellCoord(84, 31), new CellCoord(80, 34), new CellCoord(78, 29) };
        var sites = new[] { new CellCoord(78, 24), new CellCoord(82, 24), new CellCoord(81, 27) };
        int campDone = -1;
        var yard = new List<CellCoord>();
        for (int y = 9; y <= 16; y++) for (int x = 13; x <= 20; x++) yard.Add(new CellCoord(x, y));
        for (int i = 0; i < 4; i++) bot.BuildAndPlace("dir_pillbox", yard, 1500);   // the caravan raids come for the shaft while the shift is away
        for (int guard = 0; guard < 20000 && !bot.Sim.GameOver; guard++)
        {
            if (guard % 200 == 0 && bot.Cash > 300)
            {   // the queues hold only a few items: keep topping them up
                for (int i = 0; i < 5; i++) bot.Train("dir_conscript");
                if (guard % 400 == 0) bot.Train("dir_sapper");
            }
            if (campDone < 0 && bot.Done("camp")) campDone = guard;
            if (guard % 100 == 0)
            {
                if (campDone >= 0) bot.OrderAll(CommandKind.Move, sites[Math.Min(sites.Length - 1, (guard - campDone) / 400)]);
                else bot.OrderAll(CommandKind.AttackMove, guard >= 8500 ? sweep[(guard - 8500) / 500 % sweep.Length] : hold);
            }
            bot.Idle();
            if (bot.Host.Outcome == MissionOutcome.Won) break;
        }
    }
}
