// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Data;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace AI.Tests.S55;

/// <summary>S55 (M16-A-06): matchup tables (layout-only and biome-scoped) also take every <c>[faction.&lt;id&gt;]</c> build lever
/// (<c>army_before_tech</c>, <c>adapt_*</c>, <c>bore_*</c>, unit lists, <c>naval_*</c>): same names, ranges and errors; biome over layout over faction.</summary>
public class BiomeTuningTests
{
    private const int Auth = (int)Faction.Authority, Dir = (int)Faction.Directorate, Lb = (int)Faction.LeftBehind;

    private static string Write(string text)
    {
        string path = Path.Combine(Path.GetTempPath(), $"diff_{Guid.NewGuid():N}.toml");
        File.WriteAllText(path, text);
        return path;
    }

    private static string Shipped()
    {
        var keep = new List<string>(); bool skip = false;
        foreach (string line in File.ReadAllText(DifficultyLoader.PathBesideRules(TestWorld.RulesDir)).Replace("\r", "").Split('\n'))
        {
            string t = line.TrimStart();
            if (t.StartsWith('[')) skip = t.StartsWith("[matchup.", StringComparison.Ordinal);
            if (!skip) keep.Add(line);
        }
        return string.Join('\n', keep);
    }

    private static IReadOnlyList<DifficultyProfile> LoadTiers(string extra)
    {
        string path = Write(Shipped() + "\n" + extra + "\n");
        try { return DifficultyLoader.Load(path); }
        finally { File.Delete(path); }
    }

    private static FactionAiKeys Load(string extra) => LoadTiers(extra)[2].FactionKeys;

    [Fact]
    public void EveryFactionLeverIsParsedInALayoutAndABiomeTable()
    {
        FactionAiKeys k = Load(
            "[matchup.layout2.directorate.left_behind]\narmy_before_tech = 12\nadapt_cash = 900\nbore_max = 1\nvehicle_bag = [\"a\"]\n" +
            "[matchup.layout2.mountains.authority.directorate]\narmy_before_adapt = 5\nadapt_max_production = 4\ntier2_gate_tick = 1800\nadapt_build = 1\n" +
            "adapt_rich_cash = 2000\nadapt_rich_max = 3\nbore_army = 2\nbore_gap_ticks = 600\nbore_dig_short = 9\nbore_sites = 2\nbore_min_cash = 50\n" +
            "infantry_bag = [\"x\"]\ninfantry_tier2 = [\"y\"]\nvehicle_tier2 = [\"z\"]\nvehicle_tier3 = [\"w\"]\nroster_infantry = [\"ri\"]\nroster_vehicles = [\"rv\"]\nnaval_min_tier = 2\nnaval_cruisers = 3\nnaval_carriers = 1\nnaval_minelayers = 2\nnaval_return_pct = 50");
        MatchupOverride lay = k.Matchups.Single(m => m.Biome is null);
        Assert.Equal(12, lay.Tuning!.ArmyBeforeTech);
        Assert.Equal(900, lay.Tuning.AdaptCash);
        Assert.Equal(1, lay.Tuning.BoreMax);
        Assert.Equal(new[] { "a" }, lay.Tuning.VehicleBag);
        Assert.Null(lay.Tuning.ArmyBeforeAdapt);
        TuningPatch p = k.Matchups.Single(m => m.Biome == Biome.Mountains).Tuning!;
        Assert.Equal((5, 4, 1800, 1, 2000, 3), (p.ArmyBeforeAdapt!.Value, p.AdaptMaxProduction!.Value, p.Tier2GateTick!.Value, p.AdaptBuild!.Value, p.AdaptRichCash!.Value, p.AdaptRichMax!.Value));
        Assert.Equal((2, 600, 9, 2, 50), (p.BoreArmy!.Value, p.BoreGapTicks!.Value, p.BoreDigShort!.Value, p.BoreSites!.Value, p.BoreMinCash!.Value));
        Assert.Equal((2, 3, 1, 2, 50), (p.NavalMinTier!.Value, p.NavalCruisers!.Value, p.NavalCarriers!.Value, p.NavalMinelayers!.Value, p.NavalReturnPct!.Value));
        Assert.Equal(new[] { "x" }, p.InfantryBag); Assert.Equal(new[] { "y" }, p.InfantryTier2); Assert.Equal(new[] { "z" }, p.VehicleTier2); Assert.Equal(new[] { "w" }, p.VehicleTier3);
        Assert.Equal(new[] { "ri" }, p.RosterInfantry); Assert.Equal(new[] { "rv" }, p.RosterVehicles);
    }

    [Theory]
    [InlineData("army_before_tech = 0", "army_before_tech")]
    [InlineData("army_before_adapt = 1001", "army_before_adapt")]
    [InlineData("adapt_max_production = 1", "adapt_max_production")]
    [InlineData("adapt_build = 2", "adapt_build")]
    [InlineData("tier2_gate_tick = -1", "tier2_gate_tick")]
    [InlineData("bore_sites = 3", "bore_sites")]
    [InlineData("naval_return_pct = 101", "naval_return_pct")]
    [InlineData("vehicle_bag = []", "vehicle_bag")]
    [InlineData("adapt_cash = \"x\"", "adapt_cash")]
    public void BadLeversAreListedWithTheirKeyInBothTableKinds(string line, string key)
    {
        foreach (string table in new[] { "matchup.layout2.authority.directorate", "matchup.layout2.mountains.authority.directorate" })
        {
            string path = Write(Shipped() + $"\n[{table}]\n{line}\n");
            try
            {
                var ex = Assert.Throws<RulesException>(() => DifficultyLoader.Load(path));
                Assert.Contains(ex.Problems, p => p.Key == table + "." + key);
            }
            finally { File.Delete(path); }
        }
    }

    [Fact]
    public void FactionTablesStillParseTheSameLevers()
    {
        FactionAiKeys k = Load("[faction.directorate]\nbore_max = 2\narmy_before_tech = 9\nvehicle_tier3 = [\"q\"]\nnaval_cruisers = 1");
        FactionTuning t = k.TuningOf(Dir);
        Assert.Equal((2, 9, 1), (t.BoreMax, t.ArmyBeforeTech, t.NavalCruisers));
        Assert.Equal(new[] { "q" }, t.VehicleTier3);
        Assert.Equal(FactionTuning.Default, k.TuningOf(Auth));
    }

    [Fact]
    public void BiomeBeatsLayoutBeatsFactionForTheLevers()
    {
        FactionAiKeys k = Load(
            "[faction.authority]\nadapt_cash = 2500\narmy_before_tech = 40\n" +
            "[matchup.layout2.authority.directorate]\narmy_before_tech = 20\nadapt_cash = 1000\ntier2_gate_tick = 500\n" +
            "[matchup.layout2.mountains.authority.directorate]\nadapt_cash = 700\nbore_max = 3");
        FactionTuning faction = k.TuningOf(Auth);
        FactionTuning m = k.ForMatch(2, Auth, [Dir], Biome.Mountains).TuningOf(Auth);
        Assert.Equal(700, m.AdaptCash);                    // biome over layout
        Assert.Equal(20, m.ArmyBeforeTech);                // layout over faction, through the biome table
        Assert.Equal(500, m.Tier2GateTick);
        Assert.Equal(3, m.BoreMax);
        Assert.Equal(faction.ArmyBeforeAdapt, m.ArmyBeforeAdapt);   // named by neither: the faction's value
        FactionTuning g = k.ForMatch(2, Auth, [Dir], Biome.GlassCoast).TuningOf(Auth);   // another biome: layout table only
        Assert.Equal((1000, 20, 500, faction.BoreMax), (g.AdaptCash, g.ArmyBeforeTech, g.Tier2GateTick, g.BoreMax));
        // the other factions and the loaded keys are untouched
        Assert.Equal(k.TuningOf(Dir), k.ForMatch(2, Auth, [Dir], Biome.Mountains).TuningOf(Dir));
        Assert.Equal(2500, k.TuningOf(Auth).AdaptCash);
        Assert.Same(k, k.ForMatch(2, Auth, [Lb], Biome.Mountains));
        // the table order in the file does not matter
        FactionAiKeys rev = Load(
            "[matchup.layout2.mountains.authority.directorate]\nadapt_cash = 700\n[matchup.layout2.authority.directorate]\nadapt_cash = 1000");
        Assert.Equal(700, rev.ForMatch(2, Auth, [Dir], Biome.Mountains).TuningOf(Auth).AdaptCash);
    }

    private sealed class Capture : IAiPlayer
    {
        public AiContext? Context;
        public string Id => "capture";
        public void Start(AiContext ctx) => Context = ctx;
        public void Think(PlayerView view, ICommandSink sink) { }
    }

    [Fact]
    public void TheDriverAndRecruitAiTakeTheLeversOnlyOnThatBiome()
    {
        FactionAiKeys k = Load("[matchup.layout2.ash_plains.authority.directorate]\narmy_before_tech = 11\nadapt_cash = 333");
        DifficultyProfile profile = TestWorld.LoadedTiers[2] with { FactionKeys = k };
        MapData map = TestWorld.FlatSim().Setup.Map;
        foreach ((Biome biome, int expect) in new[] { (Biome.AshPlains, 11), (Biome.Mountains, k.TuningOf(Auth).ArmyBeforeTech) })
        {
            var sim = new Simulation(new SimSetup(1, map, 2, TestWorld.Rules.Sim, TestWorld.Rules.RulesHash) { Factions = [Faction.Authority, Faction.Directorate] });
            var cap = new Capture();
            Assert.True(AiRegistry.TryCreate(AiRegistry.RecruitId, profile, out IAiPlayer? ai));
            var driver = new AiDriver(1) { MapLayout = 2, MapBiome = biome };
            driver.Add(0, cap, profile);
            driver.Add(1, ai!, profile);
            driver.Collect(sim, new List<Command>());
            Assert.Equal(expect, cap.Context!.Profile.FactionKeys.TuningOf(Auth).ArmyBeforeTech);
        }
        // RecruitAi swaps the keys in at Start, so its tier planner (TuningOf) sees them
        Assert.True(AiRegistry.TryCreate(AiRegistry.RecruitId, profile, out IAiPlayer? recruit));
        var sim2 = new Simulation(new SimSetup(1, map, 2, TestWorld.Rules.Sim, TestWorld.Rules.RulesHash) { Factions = [Faction.Authority, Faction.Directorate] });
        var d2 = new AiDriver(1) { MapLayout = 2, MapBiome = Biome.AshPlains };
        d2.Add(0, recruit!, profile);
        d2.Collect(sim2, new List<Command>());
        FactionTuning tuned = ((RecruitAi)recruit!).ActiveProfile.FactionKeys.TuningOf(Auth);
        Assert.Equal((11, 333), (tuned.ArmyBeforeTech, tuned.AdaptCash));
    }

    private const int Ticks = 9000;

    private static AiGameResult PlayGame(Biome biome, IReadOnlyList<DifficultyProfile> tiers)
    {
        var gen = MapGenerator.GenerateWithMeta(new MapGenParams(biome, MapSize.Small, 2, 1, null, OceanEdges.North | OceanEdges.South, 2));
        DifficultyProfile p = tiers[2];
        return AiMatchRunner.Play(gen.Map, TestWorld.Rules.Sim, TestWorld.Rules.RulesHash, 1, new AiSide(AiRegistry.RecruitId, p, Faction.Authority), new AiSide(AiRegistry.RecruitId, p, Faction.Directorate),
            true, Ticks, landing: gen.Meta.Landing, mapLayout: 2, mapBiome: biome);
    }

    [Fact]
    public void ABiomeTableWithBuildLeversMovesAGameOnItsBiomeOnly()
    {
        var plain = LoadTiers("");
        var scoped = LoadTiers("[matchup.layout2.ash_plains.authority.directorate]\narmy_before_adapt = 0\nadapt_cash = 0\nadapt_max_production = 6\narmy_before_tech = 1\ntier2_gate_tick = 0");
        AiGameResult ashPlain = PlayGame(Biome.AshPlains, plain), ashScoped = PlayGame(Biome.AshPlains, scoped);
        AiGameResult mtPlain = PlayGame(Biome.Mountains, plain), mtScoped = PlayGame(Biome.Mountains, scoped);
        Console.WriteLine($"S55 levers ash plain: {ashPlain}\nS55 levers ash scoped: {ashScoped}\nS55 levers mt plain: {mtPlain}\nS55 levers mt scoped: {mtScoped}");
        Assert.NotEqual(ashPlain, ashScoped);
        Assert.Equal(mtPlain, mtScoped);
    }
}
