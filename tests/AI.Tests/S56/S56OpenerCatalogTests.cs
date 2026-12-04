// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI.Recruit;
using Rts.Data;
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Xunit;

namespace AI.Tests.S56;

/// <summary>S56 A-09 (design 23): data/ai/openers.toml and its loader.</summary>
public class S56OpenerCatalogTests
{
    private static readonly Faction[] Playable = [Faction.Authority, Faction.Directorate, Faction.LeftBehind, Faction.Expedition];

    private static string AiDir => Path.GetDirectoryName(DifficultyLoader.PathBesideRules(TestWorld.RulesDir))!;

    private static OpenerCatalog Shipped => OpenerCatalog.Load(AiDir);

    private static string TempDirWith(string? text)
    {
        string dir = Path.Combine(Path.GetTempPath(), "s56-openers-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        if (text is not null) File.WriteAllText(Path.Combine(dir, OpenerCatalog.FileName), text);
        return dir;
    }

    private const string Good = """
        [tempo]
        slow_permille = 1300
        fast_permille = 700

        [[opener]]
        id = "a"
        faction = "authority"
        title = "a test"
        summary = "One line."
        repertoire = ["auth_power", "auth_refinery"]
        expansion_tick_permille = 900
        infantry_share = 300
        vehicle_share = 700
        air_share = 0
        """;

    [Fact]
    public void MissingFile_IsEmpty()
    {
        string dir = TempDirWith(null);
        try { Assert.Same(OpenerCatalog.Empty, OpenerCatalog.Load(dir)); }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void GoodFile_Loads_WithTempo()
    {
        string dir = TempDirWith(Good);
        try
        {
            var c = OpenerCatalog.Load(dir);
            var o = Assert.Single(c.For(Faction.Authority));
            Assert.Equal(("a", "a test", 900, 300, 700, 0), (o.Id, o.Title, o.ExpansionTickPermille, o.InfantrySharePermille, o.VehicleSharePermille, o.AirSharePermille));
            Assert.Empty(c.For(Faction.Directorate));
            Assert.Equal((1300, 700, 1000), (c.TempoPermille(BuildTempo.Slow), c.TempoPermille(BuildTempo.Fast), c.TempoPermille(BuildTempo.Normal)));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Theory]
    [InlineData("infantry_share = 300", "infantry_share = 301", "must be 1000")]
    [InlineData("id = \"a\"", "id = \"\"", "non-empty")]
    [InlineData("faction = \"authority\"", "faction = \"martians\"", "unknown faction")]
    [InlineData("repertoire = [\"auth_power\", \"auth_refinery\"]", "repertoire = []", "non-empty array")]
    [InlineData("air_share = 0", "air_share = 0\nbogus = 1", "unknown key")]
    [InlineData("expansion_tick_permille = 900", "expansion_tick_permille = 5", "between")]
    public void BadFile_ThrowsRulesException(string find, string replace, string expected)
    {
        string dir = TempDirWith(Good.Replace(find, replace));
        try
        {
            var ex = Assert.Throws<RulesException>(() => OpenerCatalog.Load(dir));
            Assert.Contains(expected, ex.Message);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void DuplicateIdInOneFaction_IsAProblem_ButSameIdInTwoFactionsIsNot()
    {
        string block = Good[Good.IndexOf("[[opener]]", StringComparison.Ordinal)..];
        string dir = TempDirWith(Good + "\n\n" + block);
        try { Assert.Contains("duplicate", Assert.Throws<RulesException>(() => OpenerCatalog.Load(dir)).Message); }
        finally { Directory.Delete(dir, true); }
        string dir2 = TempDirWith(Good + "\n\n" + block.Replace("\"authority\"", "\"directorate\"").Replace("auth_", "dir_"));
        try { Assert.Equal(2, OpenerCatalog.Load(dir2).All.Count); }
        finally { Directory.Delete(dir2, true); }
    }

    [Fact]
    public void ManyProblems_AreCollectedTogether()
    {
        string dir = TempDirWith(Good.Replace("infantry_share = 300", "infantry_share = 1").Replace("faction = \"authority\"", "faction = \"x\""));
        try { Assert.True(Assert.Throws<RulesException>(() => OpenerCatalog.Load(dir)).Problems.Count >= 1); }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Shipped_HasOnlyScreenedOpeners_AndTempoValues()
    {
        // s57/s58 screens: only openers that held 40-65 % over 64 games against plain tier 5 ship; the rest wait in openers_unscreened.toml (docs/balance/s57_openers.md)
        var c = Shipped;
        foreach (Faction f in Playable) Assert.InRange(c.For(f).Count, 0, OpenerCatalog.MaxPerFaction);
        Assert.Equal(new[] { "fast_expand", "two_factory_rush", "tech_to_air", "early_superweapon", "turtle_economy" }, c.For(Faction.Authority).Select(o => o.Id));
        Assert.Equal(new[] { "turtle_economy", "early_superweapon", "fast_expand", "tech_to_air", "two_factory_rush", "radiation_siege" }, c.For(Faction.Directorate).Select(o => o.Id));
        Assert.Equal(new[] { "fast_expand", "two_factory_rush", "tech_to_air", "turtle_economy", "early_superweapon" }, c.For(Faction.LeftBehind).Select(o => o.Id));
        Assert.Equal(new[] { "fast_expand", "two_factory_rush", "tech_to_air", "turtle_economy", "naval_push", "early_superweapon" }, c.For(Faction.Expedition).Select(o => o.Id));
        Assert.Equal((1250, 800), (c.SlowPermille, c.FastPermille));
    }

    [Fact]
    public void Shipped_IdsAreUniquePerFaction_SharesSum1000_TitlesAreLowerCasePhrases()
    {
        foreach (Faction f in Playable)
        {
            var list = Shipped.For(f);
            Assert.Equal(list.Count, list.Select(o => o.Id).Distinct().Count());
            foreach (OpenerDef o in list)
            {
                Assert.Equal(1000, o.InfantrySharePermille + o.VehicleSharePermille + o.AirSharePermille);
                Assert.Equal(o.Title.ToLowerInvariant(), o.Title);
                Assert.False(string.IsNullOrWhiteSpace(o.Summary));
                Assert.DoesNotContain('\n', o.Summary);
            }
        }
    }

    [Fact]
    public void Shipped_EveryRepertoireIdIsARealBuildingOfThatFaction_AndPrerequisitesComeFirst()
    {
        var rules = TestWorld.Rules.Sim;
        foreach (Faction f in Playable)
        {
            string yard = RecruitFaction.For(f).YardId;
            foreach (OpenerDef o in Shipped.For(f))
            {
                var have = new HashSet<string> { yard };
                foreach (string id in o.Repertoire)
                {
                    int t = SimRules.IndexOf(rules.Buildings, id, b => b.Id);
                    Assert.True(t >= 0, $"{f}/{o.Id}: '{id}' is not a building");
                    Assert.Equal(f, rules.Buildings[t].Faction);
                    foreach (string pre in rules.Buildings[t].Prerequisites)
                        if (SimRules.IndexOf(rules.Buildings, pre, b => b.Id) >= 0)
                            Assert.True(have.Contains(pre), $"{f}/{o.Id}: '{id}' needs '{pre}' earlier in the list");
                    have.Add(id);
                }
            }
        }
    }

    [Fact]
    public void DifficultyLoader_AttachesTheCatalogToEveryTier()
    {
        foreach (DifficultyProfile p in TestWorld.LoadedTiers)
            Assert.Equal(Shipped.All.Count, p.Openers.All.Count);
    }

    [Fact]
    public void Parked_unscreened_openers_still_load_and_name_real_buildings()
    {
        string dir = TempDirWith(File.ReadAllText(Path.Combine(AiDir, "openers_unscreened.toml")));
        try
        {
            OpenerCatalog c = OpenerCatalog.Load(dir);
            Assert.Empty(c.All);   // s59 (D-383): the last parked opener (Expedition early_superweapon) ships
            foreach (OpenerDef o in c.All) Assert.Equal(1000, o.InfantrySharePermille + o.VehicleSharePermille + o.AirSharePermille);
        }
        finally { Directory.Delete(dir, true); }
    }
}
