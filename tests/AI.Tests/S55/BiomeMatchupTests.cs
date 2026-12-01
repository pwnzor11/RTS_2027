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

/// <summary>S55 (M16-A-06): <c>[matchup.layout&lt;n&gt;.&lt;biome&gt;.&lt;faction&gt;.&lt;enemy&gt;]</c> tables give one pairing other AI keys on one biome of one layout;
/// the biome table beats the layout-only table, which beats the faction keys.</summary>
public class BiomeMatchupTests
{
    private const int Auth = (int)Faction.Authority, Dir = (int)Faction.Directorate, Exp = (int)Faction.Expedition;

    private static string Write(string text)
    {
        string path = Path.Combine(Path.GetTempPath(), $"diff_{Guid.NewGuid():N}.toml");
        File.WriteAllText(path, text);
        return path;
    }

    /// <summary>The shipped file without its own <c>[matchup...]</c> tables.</summary>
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
    public void BiomeTableIsParsedAlongsideLayoutTables()
    {
        FactionAiKeys k = Load("[matchup.layout2.expedition.directorate]\naa_cap_before_air = 4\n[matchup.layout2.ash_plains.expedition.directorate]\naa_needs_air = 1\nretreat_floor_pct = 30");
        Assert.Equal(2, k.Matchups.Count);
        Assert.Contains(new MatchupOverride(2, Exp, Dir, AaCapBeforeAir: 4), k.Matchups);
        Assert.Contains(new MatchupOverride(2, Exp, Dir, AaNeedsAir: 1, RetreatFloor: 30, Biome: Biome.AshPlains), k.Matchups);
    }

    [Theory]
    [InlineData("[matchup.layout2.tundra.expedition.directorate]\naa_needs_air = 1", "matchup.layout2.tundra")]
    [InlineData("[matchup.layout2.ash_plains.navy.directorate]\naa_needs_air = 1", "matchup.layout2.ash_plains.navy")]
    [InlineData("[matchup.layout2.ash_plains.expedition.pirates]\naa_needs_air = 1", "matchup.layout2.ash_plains.expedition.pirates")]
    [InlineData("[matchup.layout2.ash_plains.expedition.directorate]\nbore_bogus = 2", "matchup.layout2.ash_plains.expedition.directorate.bore_bogus")]
    [InlineData("[matchup.layout2.ash_plains.expedition.directorate]\naa_needs_air = 2", "matchup.layout2.ash_plains.expedition.directorate.aa_needs_air")]
    public void BadBiomeTablesAreListedWithTheirKey(string extra, string key)
    {
        string path = Write(Shipped() + "\n" + extra + "\n");
        try
        {
            var ex = Assert.Throws<RulesException>(() => DifficultyLoader.Load(path));
            Assert.Contains(ex.Problems, p => p.Key == key);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void BiomeBeatsLayoutBeatsFactionAndUnsetKeysFallThrough()
    {
        FactionAiKeys k = Load(
            "[matchup.layout2.expedition.directorate]\naa_cap_before_air = 4\nretreat_floor_pct = 20\n" +
            "[matchup.layout2.ash_plains.expedition.directorate]\naa_cap_before_air = 9\nharass_min_army = 55");
        FactionAiKeys ash = k.ForMatch(2, Exp, [Dir], Biome.AshPlains);
        Assert.Equal(9, ash.AaCapBeforeAir(Exp));                            // biome over layout
        Assert.Equal(20, ash.RetreatFloor(Exp));                             // key only the layout table sets: falls through the biome table
        Assert.Equal(55, ash.HarassMinArmy(Exp));                            // key only the biome table sets
        Assert.Equal(k.CommitRatio(Exp), ash.CommitRatio(Exp));              // neither: the faction's own value

        FactionAiKeys other = k.ForMatch(2, Exp, [Dir], Biome.Mountains);   // another biome: layout table only
        Assert.Equal(4, other.AaCapBeforeAir(Exp));
        Assert.Equal(20, other.RetreatFloor(Exp));
        Assert.Equal(k.HarassMinArmy(Exp), other.HarassMinArmy(Exp));
        Assert.Equal(other, k.ForMatch(2, Exp, [Dir]));                      // no biome known = the layout table only

        // the order of the tables in the file does not matter: the biome table wins even when it is written first
        FactionAiKeys rev = Load(
            "[matchup.layout2.ash_plains.expedition.directorate]\naa_cap_before_air = 9\n[matchup.layout2.expedition.directorate]\naa_cap_before_air = 4");
        Assert.Equal(9, rev.ForMatch(2, Exp, [Dir], Biome.AshPlains).AaCapBeforeAir(Exp));
    }

    [Fact]
    public void ABiomeTableTouchesOnlyItsBiomeLayoutFactionAndEnemy()
    {
        FactionAiKeys k = Load("[matchup.layout2.ash_plains.expedition.directorate]\naa_needs_air = 1");
        Assert.True(k.ForMatch(2, Exp, [Dir], Biome.AshPlains).AaNeedsAir(Exp));
        Assert.Same(k, k.ForMatch(2, Exp, [Dir], Biome.RustBelt));
        Assert.Same(k, k.ForMatch(2, Exp, [Dir], Biome.GlassCoast));
        Assert.Same(k, k.ForMatch(2, Exp, [Dir], Biome.Mountains));
        Assert.Same(k, k.ForMatch(2, Exp, [Dir], null));                     // hand-made map or campaign mission: no biome
        Assert.Same(k, k.ForMatch(1, Exp, [Dir], Biome.AshPlains));          // other layout
        Assert.Same(k, k.ForMatch(2, Exp, [Auth], Biome.AshPlains));         // other enemy
        Assert.Same(k, k.ForMatch(2, Dir, [Exp], Biome.AshPlains));          // other side of the pairing
    }

    private sealed class Capture : IAiPlayer
    {
        public AiContext? Context;
        public string Id => "capture";
        public void Start(AiContext ctx) => Context = ctx;
        public void Think(PlayerView view, ICommandSink sink) { }
    }

    private static Capture StartExpedition(int layout, Biome? biome, FactionAiKeys keys)
    {
        MapData map = TestWorld.FlatSim().Setup.Map;
        var sim = new Simulation(new SimSetup(1, map, 2, TestWorld.Rules.Sim, TestWorld.Rules.RulesHash) { Factions = [Faction.Expedition, Faction.Directorate] });
        var profile = DifficultyProfile.Default with { FactionKeys = keys };
        var (e, d) = (new Capture(), new Capture());
        var driver = new AiDriver(1) { MapLayout = layout, MapBiome = biome };
        driver.Add(0, e, profile);
        driver.Add(1, d, profile);
        driver.Collect(sim, new List<Command>());
        return e;
    }

    [Fact]
    public void TheDriverHandsTheBiomeKeysToTheAiOnlyOnThatBiome()
    {
        FactionAiKeys k = Load("[matchup.layout2.ash_plains.expedition.directorate]\naa_cap_before_air = 4");
        Assert.Equal(4, StartExpedition(2, Biome.AshPlains, k).Context!.Profile.FactionKeys.AaCapBeforeAir(Exp));
        Assert.Same(k, StartExpedition(2, Biome.Mountains, k).Context!.Profile.FactionKeys);
        Assert.Same(k, StartExpedition(2, null, k).Context!.Profile.FactionKeys);
        Assert.Same(k, StartExpedition(1, Biome.AshPlains, k).Context!.Profile.FactionKeys);
    }

    [Fact]
    public void RecruitAiTakesTheBiomeKeysAtStart()
    {
        FactionAiKeys k = Load("[matchup.layout2.ash_plains.expedition.directorate]\naa_cap_before_air = 4");
        DifficultyProfile profile = TestWorld.LoadedTiers[2] with { FactionKeys = k };
        Assert.True(AiRegistry.TryCreate(AiRegistry.RecruitId, profile, out IAiPlayer? ash));
        Assert.True(AiRegistry.TryCreate(AiRegistry.RecruitId, profile, out IAiPlayer? mountains));
        MapData map = TestWorld.FlatSim().Setup.Map;
        foreach ((IAiPlayer ai, Biome biome) in new[] { (ash!, Biome.AshPlains), (mountains!, Biome.Mountains) })
        {
            var sim = new Simulation(new SimSetup(1, map, 2, TestWorld.Rules.Sim, TestWorld.Rules.RulesHash) { Factions = [Faction.Expedition, Faction.Directorate] });
            var driver = new AiDriver(1) { MapLayout = 2, MapBiome = biome };
            driver.Add(0, ai, profile);
            driver.Collect(sim, new List<Command>());
        }
        Assert.Equal(4, ((RecruitAi)ash!).ActiveProfile.FactionKeys.AaCapBeforeAir(Exp));
        Assert.Equal(k.AaCapBeforeAir(Exp), ((RecruitAi)mountains!).ActiveProfile.FactionKeys.AaCapBeforeAir(Exp));
    }

    // ---- played games (the `ai match --layout 2 --biome X --ledger 1` path: same map build, same runner) ------------------------------------

    private const int Ticks = 9000;

    private static AiGameResult PlayGame(Biome biome, IReadOnlyList<DifficultyProfile> tiers, Biome? driverBiome, Faction a = Faction.Expedition, Faction b = Faction.Authority)
    {
        var gen = MapGenerator.GenerateWithMeta(new MapGenParams(biome, MapSize.Small, 2, 1, null, OceanEdges.North | OceanEdges.South, 2));
        DifficultyProfile p = tiers[2];
        return AiMatchRunner.Play(gen.Map, TestWorld.Rules.Sim, TestWorld.Rules.RulesHash, 1, new AiSide(AiRegistry.RecruitId, p, a), new AiSide(AiRegistry.RecruitId, p, b),
            true, Ticks, landing: gen.Meta.Landing, mapLayout: 2, mapBiome: driverBiome);
    }

    [Fact]
    public void AFileWithoutBiomeTablesPlaysExactlyAsBefore()
    {
        // S55 (D-367): the shipped biome tables name other pairings on these biomes, so for the Expedition v Authority game played here telling
        // the driver the biome changes nothing. S56 (D-369): Ash Plains now has an Expedition v Authority table, so the check uses Mountains and Rust Belt.
        Biome[] biomes = { Biome.Mountains, Biome.RustBelt };
        foreach (Biome biome in biomes)
            Assert.Equal(PlayGame(biome, TestWorld.LoadedTiers, null), PlayGame(biome, TestWorld.LoadedTiers, biome));
        Assert.DoesNotContain(TestWorld.LoadedTiers[2].FactionKeys.Matchups, m => m.Biome is Biome b && Array.IndexOf(biomes, b) >= 0 && (m.Faction is (int)Faction.Expedition or (int)Faction.Authority) && (m.Enemy is (int)Faction.Expedition or (int)Faction.Authority));
    }

    [Fact]
    public void ABiomeTableMovesAGameOnItsBiomeAndLeavesAnotherBiomeAlone()
    {
        var plain = LoadTiers("");
        var scoped = LoadTiers("[matchup.layout2.ash_plains.expedition.authority]\naa_needs_air = 1\naa_cap_before_air = 0\nretreat_floor_pct = 60\nharass_min_army = 2");
        AiGameResult ashPlain = PlayGame(Biome.AshPlains, plain, Biome.AshPlains), ashScoped = PlayGame(Biome.AshPlains, scoped, Biome.AshPlains);
        AiGameResult mtPlain = PlayGame(Biome.Mountains, plain, Biome.Mountains), mtScoped = PlayGame(Biome.Mountains, scoped, Biome.Mountains);
        Console.WriteLine($"S55 proof ash_plains plain:  {ashPlain}");
        Console.WriteLine($"S55 proof ash_plains scoped: {ashScoped}");
        Console.WriteLine($"S55 proof mountains plain:   {mtPlain}");
        Console.WriteLine($"S55 proof mountains scoped:  {mtScoped}");
        Assert.NotEqual(ashPlain, ashScoped);   // the lever moves the game on its biome
        Assert.Equal(mtPlain, mtScoped);        // and only there
    }
}
