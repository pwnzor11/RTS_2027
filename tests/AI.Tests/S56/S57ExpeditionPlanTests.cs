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

/// <summary>S57 A-09: a plan whose spending shares the other lane cannot use must not starve the over-share lane (the Expedition lost 80-100 % with any plan:
/// its vehicle lane waited for an infantry lane that was busy or held, with the vehicle price still reserved).</summary>
public class S57ExpeditionPlanTests
{
    private static DifficultyProfile WithOpener(string shares)
    {
        string difficulty = DifficultyLoader.PathBesideRules(TestWorld.RulesDir);
        string dir = Path.Combine(Path.GetTempPath(), "s57-expplan-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        File.Copy(difficulty, Path.Combine(dir, Path.GetFileName(difficulty)));
        File.WriteAllText(Path.Combine(dir, OpenerCatalog.FileName),
            "[tempo]\nslow_permille = 1000\nfast_permille = 1000\n\n[[opener]]\nid = \"infantry_only\"\nfaction = \"authority\"\ntitle = \"x\"\nsummary = \"x\"\n"
            + "repertoire = [\"auth_power\", \"auth_refinery\", \"auth_barracks\", \"auth_factory\"]\nexpansion_tick_permille = 1000\n" + shares + "\nair_share = 0\n");
        try { return DifficultyLoader.Load(Path.Combine(dir, Path.GetFileName(difficulty)))[2]; }
        finally { Directory.Delete(dir, true); }
    }

    private static int VehiclesAt(DifficultyProfile profile, bool plan, int ticks)
    {
        MapData map = M4AiTests.QuadMap(48, 3);
        var sim = new Simulation(new SimSetup(3, map, 3, TestWorld.Rules.Sim, TestWorld.Rules.RulesHash)
        { Factions = [Faction.Authority, Faction.Authority, Faction.Authority], AllowDebug = true });
        SkirmishStart.Apply(sim);
        var driver = new AiDriver(3);
        driver.Add(0, new RecruitAi(profile), profile);
        driver.Add(1, new IdleAi(), profile);
        driver.Add(2, new IdleAi(), profile);
        var pending = new List<Command>();
        ushort seq = 50000;
        if (plan) pending.Add(BuildPlanCodec.ToCommand(sim.Tick, 0, seq++, 0, BuildTempo.Normal));
        int built = 0;
        for (int t = 0; t < ticks; t++)
        {
            int before = pending.Count;
            driver.Collect(sim, pending);
            for (int i = before; i < pending.Count; i++)
                if (pending[i].Kind == CommandKind.Build && pending[i].Player == 0 && (ProductionCategory)pending[i].Arg == ProductionCategory.Vehicle) built++;
            sim.Step(pending);
            pending.RemoveAll(c => c.ExecTick < sim.Tick);
        }
        return built;
    }

    [Fact]
    public void AllInfantryShare_DoesNotStarveTheVehicleLane()
    {
        DifficultyProfile p = WithOpener("infantry_share = 1000\nvehicle_share = 0");
        int plain = VehiclesAt(p, false, 6000), planned = VehiclesAt(p, true, 6000);
        Assert.True(plain >= 4, "the no-plan side builds vehicles");
        Assert.True(planned * 2 >= plain, $"vehicles ordered: plan {planned}, no plan {plain}");
    }
}
