// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using AI.Tests.M4;
using Rts.AI;
using Rts.Data;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;
using Xunit;

namespace AI.Tests.S56;

/// <summary>S56 A-09 (design 23): the tiered AI uses a build plan; no plan leaves every state part as it was.</summary>
public class S56BuildPlanAiTests
{
    private sealed class Rig
    {
        public readonly Simulation Sim;
        public readonly RecruitAi Ai;
        public readonly AiDriver Driver;
        public readonly List<Command> Pending = new();
        public readonly List<string> Placed = new();   // building ids player 0 placed, in order
        private ushort _seq = 50000;

        public Rig(DifficultyProfile profile, Faction faction = Faction.Authority, ulong seed = 3)
        {
            MapData map = M4AiTests.QuadMap(48, seed);
            Sim = new Simulation(new SimSetup(seed, map, 3, TestWorld.Rules.Sim, TestWorld.Rules.RulesHash)
            { Factions = [faction, Faction.Authority, Faction.Authority], AllowDebug = true });
            SkirmishStart.Apply(Sim);
            Driver = new AiDriver(seed);
            Ai = new RecruitAi(profile);
            Driver.Add(0, Ai, profile);
            Driver.Add(1, new IdleAi(), profile);
            Driver.Add(2, new IdleAi(), profile);
            Run(3);
        }

        public void Plan(int opener, BuildTempo tempo) => Pending.Add(BuildPlanCodec.ToCommand(Sim.Tick, 0, _seq++, opener, tempo));

        public void Run(int ticks)
        {
            for (int t = 0; t < ticks; t++)
            {
                int before = Pending.Count;
                Driver.Collect(Sim, Pending);
                for (int i = before; i < Pending.Count; i++)
                    if (Pending[i].Kind == CommandKind.Place && Pending[i].Player == 0) Placed.Add(TestWorld.Rules.Sim.Buildings[Pending[i].Arg].Id);
                Sim.Step(Pending);
                Pending.RemoveAll(c => c.ExecTick < Sim.Tick);
            }
        }

        public int Built(string id)
        {
            int type = SimRules.IndexOf(TestWorld.Rules.Sim.Buildings, id, b => b.Id), n = 0;
            for (int i = 1; i < Sim.Buildings.Capacity; i++)
                if (Sim.Buildings.Slots.IsIndexAlive(i) && Sim.Buildings.Player[i] == 0 && Sim.Buildings.TypeIndex[i] == type) n++;
            return n;
        }
    }

    private static DifficultyProfile Tier3 => TestWorld.LoadedTiers[2];

    /// <summary>Tier 3 with a FIXED copy of the five s56 Authority openers (S57: the mechanism tests no longer read the shipped files, which the
    /// balance screens retune). Authority order: fast_expand 0, turtle_economy 1, two_factory_rush 2, tech_to_air 3, early_superweapon 4.</summary>
    private const string S56AuthorityOpeners = """
[tempo]
slow_permille = 1250
fast_permille = 800

[[opener]]
id = "fast_expand"
faction = "authority"
title = "a fast expansion"
summary = "Build a second refinery early, then barracks and factory. Strong economy, weak early army."
repertoire = ["auth_power", "auth_refinery", "auth_refinery", "auth_barracks", "auth_power", "auth_factory", "auth_silo"]
expansion_tick_permille = 500
infantry_share = 400
vehicle_share = 600
air_share = 0

[[opener]]
id = "turtle_economy"
faction = "authority"
title = "a defended economy"
summary = "Two refineries behind Blockhouses and Turrets. Slow to attack, hard to dislodge."
repertoire = ["auth_power", "auth_refinery", "auth_silo", "auth_refinery", "auth_barracks", "auth_power", "auth_blockhouse", "auth_turret", "auth_factory"]
expansion_tick_permille = 700
infantry_share = 450
vehicle_share = 550
air_share = 0

[[opener]]
id = "two_factory_rush"
faction = "authority"
title = "a two-factory rush"
summary = "Two factories as soon as the refinery stands. Many tanks early, thin economy."
repertoire = ["auth_power", "auth_refinery", "auth_factory", "auth_power", "auth_factory", "auth_barracks", "auth_turret"]
expansion_tick_permille = 1500
infantry_share = 150
vehicle_share = 850
air_share = 0

[[opener]]
id = "tech_to_air"
faction = "authority"
title = "a quick climb to air power"
summary = "Reach the Engineering Bay and an Airfield early. Aircraft join a small ground army."
repertoire = ["auth_power", "auth_refinery", "auth_barracks", "auth_factory", "auth_power", "auth_engineering", "auth_airfield", "auth_flak"]
expansion_tick_permille = 1000
infantry_share = 250
vehicle_share = 450
air_share = 300

[[opener]]
id = "early_superweapon"
faction = "authority"
title = "an early superweapon"
summary = "Climb the tech line to the Atomic Battery. Light army until it fires."
repertoire = ["auth_power", "auth_refinery", "auth_factory", "auth_barracks", "auth_engineering", "auth_signals_hq", "auth_atomic_battery", "auth_power"]
expansion_tick_permille = 800
infantry_share = 300
vehicle_share = 700
air_share = 0
""";

    private static readonly Lazy<DifficultyProfile> Tier3AllLazy = new(() =>
    {
        string difficulty = DifficultyLoader.PathBesideRules(TestWorld.RulesDir);
        string dir = Path.Combine(Path.GetTempPath(), "s56-openers-all-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        File.Copy(difficulty, Path.Combine(dir, Path.GetFileName(difficulty)));
        File.WriteAllText(Path.Combine(dir, OpenerCatalog.FileName), S56AuthorityOpeners);
        try { return DifficultyLoader.Load(Path.Combine(dir, Path.GetFileName(difficulty)))[2]; }   // the loader attaches the catalog beside the file to every tier and faction table
        finally { Directory.Delete(dir, true); }
    });

    private static DifficultyProfile Tier3All => Tier3AllLazy.Value;

    [Fact]
    public void NoPlan_EveryPartIsIdentical_WithAndWithoutTheCatalog()
    {
        Assert.NotEmpty(Tier3.Openers.All);
        var with = new Rig(Tier3);
        var without = new Rig(Tier3 with { Openers = OpenerCatalog.Empty });
        with.Run(3000); without.Run(3000);
        var a = with.Sim.ComputeSubHashes().Where(p => p.Part != "build_plan").ToArray();
        var b = without.Sim.ComputeSubHashes().Where(p => p.Part != "build_plan").ToArray();
        Assert.Equal(b, a);
        Assert.NotEmpty(with.Placed);
        Assert.Equal(without.Placed, with.Placed);
    }

    [Fact]
    public void Plan_AtTickZero_AiFollowsTheOpener()
    {
        OpenerDef rush = Tier3All.Openers.For(Faction.Authority).First(o => o.Id == "two_factory_rush");
        int index = Tier3All.Openers.For(Faction.Authority).ToList().IndexOf(rush);
        var rig = new Rig(Tier3All);
        rig.Plan(index, BuildTempo.Normal);
        rig.Run(9000);
        Assert.Equal(new BuildPlan((byte)index, BuildTempo.Normal, 3, 1), rig.Sim.ViewFor(0).BuildPlan);
        // power plants are inserted by the power rule, so compare the rest
        var placed = rig.Placed.Where(id => id != "auth_power").Take(3).ToArray();
        Assert.Equal(new[] { "auth_refinery", "auth_factory", "auth_factory" }, placed);
        Assert.Equal("auth_factory", rig.Ai.BuildOrder.Where(id => id != "auth_power").Skip(1).First());
    }

    [Fact]
    public void Plan_ChangesTheOutcome_VersusNoPlan()
    {
        var plain = new Rig(Tier3All);
        var planned = new Rig(Tier3All);
        planned.Plan(2, BuildTempo.Normal);
        plain.Run(4000); planned.Run(4000);
        Assert.NotEqual(plain.Placed, planned.Placed);
    }

    [Fact]
    public void RePick_ReplacesOnlyTheUnbuiltTail()
    {
        var rig = new Rig(Tier3All);
        rig.Plan(2, BuildTempo.Normal);   // two_factory_rush
        rig.Run(7197);                    // tick 7200
        Assert.Equal(7200, rig.Sim.Tick);
        string[] before = rig.Ai.BuildOrder.ToArray();
        // the built prefix: steps whose n-th copy stands now
        var seen = new Dictionary<string, int>();
        int kept = 0;
        foreach (string id in before)
        {
            seen[id] = seen.GetValueOrDefault(id) + 1;
            if (rig.Built(id) < seen[id]) break;
            kept++;
        }
        Assert.True(kept >= 2, "some steps are built by minute 6");
        rig.Plan(0, BuildTempo.Fast);     // fast_expand
        rig.Run(200);
        string[] after = rig.Ai.BuildOrder.ToArray();
        Assert.Equal(before.Take(kept), after.Take(kept));
        Assert.Equal(2, rig.Sim.ViewFor(0).BuildPlan.Picks);
        Assert.NotEqual(before, after);
        // the new tail comes from the new opener: it lists the second refinery that two_factory_rush does not
        Assert.True(after.Count(id => id == "auth_refinery") >= 2);
    }

    [Fact]
    public void UnknownOpenerIndex_IsIgnored()
    {
        var a = new Rig(Tier3);
        var b = new Rig(Tier3);
        b.Plan(200, BuildTempo.Normal);
        a.Run(2000); b.Run(2000);
        Assert.Equal(a.Placed, b.Placed);
        Assert.Equal(a.Ai.BuildOrder, b.Ai.BuildOrder);
    }

    [Fact]
    public void AiState_WithAPlan_SurvivesSaveAndResume()
    {
        var rig = new Rig(Tier3);
        rig.Plan(1, BuildTempo.Slow);
        rig.Run(1500);
        byte[]? blob = rig.Driver.CaptureState(0);
        Assert.NotNull(blob);
        var fresh = new RecruitAi(Tier3);
        var driver = new AiDriver(rig.Sim.Setup.Seed);
        driver.Add(0, fresh, Tier3);
        driver.Add(1, new IdleAi(), Tier3);
        driver.Add(2, new IdleAi(), Tier3);
        driver.RestoreState(0, blob!);
        string[] expected = rig.Ai.BuildOrder.ToArray();
        driver.Collect(rig.Sim, new List<Command>());   // the restore is applied when the driver starts the AI
        Assert.Equal(expected, fresh.BuildOrder.Take(expected.Length));
    }
}
