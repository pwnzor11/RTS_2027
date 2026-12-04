// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using AI.Tests.M4;
using Rts.AI;
using Rts.AI.Recruit;
using Rts.Data;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;
using Xunit;

namespace AI.Tests.S59;

/// <summary>S59 (D-383): an opener's optional <c>army_before_tech</c> holds its tech steps (research, tier gates, air, superweapon) until the AI's
/// army stands. Absent = 0 = no hold, so every shipped opener plays as before.</summary>
public class S59ArmyBeforeTechTests
{
    private static string Opener(string extra) =>
        "[tempo]\nslow_permille = 1000\nfast_permille = 1000\n\n[[opener]]\nid = \"tech_early\"\nfaction = \"authority\"\ntitle = \"x\"\nsummary = \"x\"\n"
        + "repertoire = [\"auth_power\", \"auth_refinery\", \"auth_engineering\", \"auth_barracks\", \"auth_factory\"]\nexpansion_tick_permille = 1000\n"
        + "infantry_share = 500\nvehicle_share = 500\nair_share = 0\n" + extra;

    private static string TempDirWith(string text)
    {
        string dir = Path.Combine(Path.GetTempPath(), "s59-abt-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, OpenerCatalog.FileName), text);
        return dir;
    }

    private static DifficultyProfile Tier3With(string openers)
    {
        string difficulty = DifficultyLoader.PathBesideRules(TestWorld.RulesDir);
        string dir = TempDirWith(openers);
        File.Copy(difficulty, Path.Combine(dir, Path.GetFileName(difficulty)));
        try { return DifficultyLoader.Load(Path.Combine(dir, Path.GetFileName(difficulty)))[2]; }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Key_IsOptional_DefaultsToZero_AndIsCopiedIntoThePlan()
    {
        string a = TempDirWith(Opener("")), b = TempDirWith(Opener("army_before_tech = 15\n"));
        try
        {
            OpenerCatalog none = OpenerCatalog.Load(a), held = OpenerCatalog.Load(b);
            Assert.Equal(0, none.All[0].ArmyBeforeTech);
            Assert.Equal(15, held.All[0].ArmyBeforeTech);
            Assert.Equal(15, PlanBias.For(held.All[0], BuildTempo.Normal, held).ArmyBeforeTech);
            Assert.Equal(0, PlanBias.Plain.ArmyBeforeTech);
        }
        finally { Directory.Delete(a, true); Directory.Delete(b, true); }
    }

    [Theory]
    [InlineData("army_before_tech = -1\n")]
    [InlineData("army_before_tech = 201\n")]
    public void Key_OutOfRange_IsAProblem(string extra)
    {
        string dir = TempDirWith(Opener(extra));
        try { Assert.Contains("between", Assert.Throws<RulesException>(() => OpenerCatalog.Load(dir)).Message); }
        finally { Directory.Delete(dir, true); }
    }

    private static (int Research, int Infantry) Run(DifficultyProfile profile, int ticks)
    {
        MapData map = M4AiTests.QuadMap(48, 3);
        var sim = new Simulation(new SimSetup(3, map, 3, TestWorld.Rules.Sim, TestWorld.Rules.RulesHash)
        { Factions = [Faction.Authority, Faction.Authority, Faction.Authority], AllowDebug = true });
        SkirmishStart.Apply(sim);
        var driver = new AiDriver(3);
        driver.Add(0, new RecruitAi(profile), profile);
        driver.Add(1, new IdleAi(), profile);
        driver.Add(2, new IdleAi(), profile);
        var pending = new List<Command> { BuildPlanCodec.ToCommand(sim.Tick, 0, 50000, 0, BuildTempo.Normal) };
        int type = SimRules.IndexOf(TestWorld.Rules.Sim.Buildings, "auth_engineering", b => b.Id);
        for (int t = 0; t < ticks; t++)
        {
            driver.Collect(sim, pending);
            sim.Step(pending);
            pending.RemoveAll(c => c.ExecTick < sim.Tick);
        }
        int research = 0, army = 0;
        for (int i = 1; i < sim.Buildings.Capacity; i++)
            if (sim.Buildings.Slots.IsIndexAlive(i) && sim.Buildings.Player[i] == 0 && sim.Buildings.TypeIndex[i] == type) research++;
        for (int i = 1; i < sim.Infantry.Capacity; i++)
            if (sim.Infantry.Slots.IsIndexAlive(i) && sim.Infantry.Player[i] == 0) army++;
        return (research, army);
    }

    [Fact]
    public void Hold_KeepsTheTechStepBack_UntilTheArmyStands()
    {
        var free = Run(Tier3With(Opener("")), 6000);
        var held = Run(Tier3With(Opener("army_before_tech = 200\n")), 6000);
        Assert.True(free.Research >= 1, "without the key the opener's research step is built");
        Assert.Equal(0, held.Research);
        Assert.True(held.Infantry >= free.Infantry, $"the held side spends on units instead (held {held.Infantry}, free {free.Infantry})");
    }
}
