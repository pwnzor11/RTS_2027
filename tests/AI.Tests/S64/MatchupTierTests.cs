// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Data;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace AI.Tests.S64;

/// <summary>S64 (Q-s63-1 a): <c>[matchup.layout&lt;n&gt;.[&lt;biome&gt;.]&lt;faction&gt;.&lt;enemy&gt;.tier&lt;N&gt;]</c> subtables set the keys of a
/// <c>[faction.&lt;id&gt;.tier&lt;N&gt;]</c> table for one pairing on one layout (and biome).</summary>
public class MatchupTierTests
{
    private const int Auth = (int)Faction.Authority, Dir = (int)Faction.Directorate, Exp = (int)Faction.Expedition;
    private static readonly string[] Repertoire = ["exp_pile_house", "exp_dredge_works", "exp_anchorage", "exp_billet", "exp_hover_yard", "exp_plotting_room", "exp_pile_house", "exp_hover_yard", "exp_billet", "exp_beacon"];
    private const string RepertoireToml = "[\"exp_pile_house\", \"exp_dredge_works\", \"exp_anchorage\", \"exp_billet\", \"exp_hover_yard\", \"exp_plotting_room\", \"exp_pile_house\", \"exp_hover_yard\", \"exp_billet\", \"exp_beacon\"]";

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

    private static string[] Problems(string extra)
    {
        string path = Write(Shipped() + "\n" + extra + "\n");
        try { return Assert.Throws<RulesException>(() => DifficultyLoader.Load(path)).Problems.Select(p => p.Key + "|" + p.Message).ToArray(); }
        finally { File.Delete(path); }
    }

    // ---- loader ------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void TierSubtablesAreParsedWithTheirKeys()
    {
        FactionAiKeys k = LoadTiers($"[matchup.layout1.expedition.authority]\nharass_min_army = 20\n[matchup.layout1.expedition.authority.tier1]\narmy_cap = 12\nrespond_to_attacks = 0\nbuild_repertoire = {RepertoireToml}\n" +
            "[matchup.layout1.expedition.authority.tier3]\nwave_search = 1")[0].FactionKeys;
        MatchupOverride m = Assert.Single(k.Matchups);
        Assert.Equal(20, m.HarassMinArmy);
        Assert.Equal(2, m.Tiers!.Count);
        TierPatch t1 = m.Tiers[0];
        Assert.Equal(1, t1.Tier); Assert.Equal(12, t1.ArmyCap); Assert.Equal(0, t1.RespondToAttacks); Assert.Null(t1.AttackThreshold);
        Assert.Equal(Repertoire, t1.BuildRepertoire);
        Assert.Equal(3, m.Tiers[1].Tier); Assert.Equal(1, m.Tiers[1].WaveSearch);
    }

    [Fact]
    public void BiomeScopedTierSubtablesAreParsed()
    {
        FactionAiKeys k = LoadTiers("[matchup.layout2.ash_plains.expedition.directorate.tier2]\nunit_reserve = 300")[0].FactionKeys;
        MatchupOverride m = Assert.Single(k.Matchups);
        Assert.Equal(Biome.AshPlains, m.Biome);
        Assert.Equal(300, Assert.Single(m.Tiers!).UnitReserve);
    }

    [Fact]
    public void AnUnknownKeyInATierSubtableIsReportedWithTheAllowedKeys()
    {
        string[] p = Problems("[matchup.layout1.expedition.authority.tier1]\nbogus = 1");
        string line = Assert.Single(p, x => x.StartsWith("matchup.layout1.expedition.authority.tier1.bogus|", StringComparison.Ordinal));
        Assert.Contains("army_cap", line); Assert.Contains("build_repertoire", line);
        Assert.Contains(Problems("[matchup.layout1.expedition.authority.tier1]\nharass_min_army = 3"), x => x.StartsWith("matchup.layout1.expedition.authority.tier1.harass_min_army|", StringComparison.Ordinal));   // a matchup key is not a tier key
    }

    [Fact]
    public void AValueOutOfRangeInATierSubtableIsReported() =>
        Assert.Contains(Problems("[matchup.layout1.expedition.authority.tier1]\nharvester_target = 9"), x => x.StartsWith("matchup.layout1.expedition.authority.tier1.harvester_target|", StringComparison.Ordinal));

    [Fact]
    public void ARepertoireOfAnotherFactionIsReported() =>
        Assert.Contains(Problems("[matchup.layout1.expedition.authority.tier1]\nbuild_repertoire = [\"auth_power\"]"), x => x.StartsWith("matchup.layout1.expedition.authority.tier1.build_repertoire|", StringComparison.Ordinal));

    [Theory]
    [InlineData("tier0")]
    [InlineData("tier6")]
    [InlineData("tier10")]
    [InlineData("tiers")]
    public void ATierIdOtherThanOneToFiveIsReported(string id) =>
        Assert.Contains(Problems($"[matchup.layout1.expedition.authority.{id}]\narmy_cap = 3"), x => x.StartsWith($"matchup.layout1.expedition.authority.{id}|", StringComparison.Ordinal) && x.Contains("tier"));

    [Fact]
    public void ATierSubtableInABiomeTableIsCheckedToo() =>
        Assert.Contains(Problems("[matchup.layout2.ash_plains.expedition.directorate.tier1]\nnope = 1"), x => x.StartsWith("matchup.layout2.ash_plains.expedition.directorate.tier1.nope|", StringComparison.Ordinal));

    // ---- what reaches the AI -----------------------------------------------------------------------------------------------------------

    private const string Rows = $"[matchup.layout1.expedition.authority.tier1]\narmy_cap = 9\nbuild_repertoire = {RepertoireToml}\n";

    private static RecruitAi Play(DifficultyProfile profile, int layout, Biome? biome, Faction enemy)
    {
        Assert.True(AiRegistry.TryCreate(AiRegistry.RecruitId, profile, out IAiPlayer? ai));
        var sim = new Simulation(new SimSetup(1, TestWorld.FlatSim().Setup.Map, 2, TestWorld.Rules.Sim, TestWorld.Rules.RulesHash) { Factions = [Faction.Expedition, enemy] });
        var driver = new AiDriver(1) { MapLayout = layout, MapBiome = biome };
        driver.Add(0, ai!, profile);
        driver.Collect(sim, new List<Command>());
        return (RecruitAi)ai!;
    }

    [Fact]
    public void AnExpeditionTierOneAiVTheAuthorityTakesTheSubtable()
    {
        DifficultyProfile tier1 = LoadTiers(Rows)[0];
        DifficultyProfile plain = LoadTiers("")[0].ForFaction(Exp);
        Assert.NotEqual(9, plain.ArmyCap);
        DifficultyProfile got = Play(tier1, 1, null, Faction.Authority).ActiveProfile.ForFaction(Exp);
        Assert.Equal(9, got.ArmyCap);
        Assert.Equal(Repertoire, got.BuildRepertoire);
        Assert.Equal(plain.AttackThreshold, got.AttackThreshold);          // keys the subtable does not set keep the faction-tier value
        Assert.Equal(plain.UnitReserve, got.UnitReserve);
    }

    [Fact]
    public void TheSubtableDoesNotApplyV_AnotherEnemyOnAnotherLayoutOrAtAnotherTier()
    {
        DifficultyProfile tier1 = LoadTiers(Rows)[0];
        DifficultyProfile plain = LoadTiers("")[0].ForFaction(Exp);
        foreach (RecruitAi ai in new[] { Play(tier1, 1, null, Faction.Directorate), Play(tier1, 2, null, Faction.Authority), Play(tier1, 2, Biome.AshPlains, Faction.Authority) })
        {
            DifficultyProfile got = ai.ActiveProfile.ForFaction(Exp);
            Assert.Equal(plain.ArmyCap, got.ArmyCap);
            Assert.Equal(plain.BuildRepertoire, got.BuildRepertoire);
        }
        DifficultyProfile tier2 = LoadTiers(Rows)[1];                       // the row names tier 1 only
        Assert.Equal(LoadTiers("")[1].ForFaction(Exp).ArmyCap, Play(tier2, 1, null, Faction.Authority).ActiveProfile.ForFaction(Exp).ArmyCap);
    }

    [Fact]
    public void ABiomeRowBeatsALayoutRow()
    {
        string layout = Rows + "[matchup.layout1.expedition.directorate.tier1]\nunit_reserve = 99\n";
        DifficultyProfile tier1 = LoadTiers(layout + "[matchup.layout1.ash_plains.expedition.authority.tier1]\narmy_cap = 7\nunit_reserve = 55\n")[0];
        DifficultyProfile ash = Play(tier1, 1, Biome.AshPlains, Faction.Authority).ActiveProfile.ForFaction(Exp);
        Assert.Equal(7, ash.ArmyCap);                                        // biome over layout
        Assert.Equal(55, ash.UnitReserve);
        Assert.Equal(Repertoire, ash.BuildRepertoire);                       // set only by the layout row: falls through
        DifficultyProfile rust = Play(tier1, 1, Biome.RustBelt, Faction.Authority).ActiveProfile.ForFaction(Exp);
        Assert.Equal(9, rust.ArmyCap);                                      // another biome: layout row only
        Assert.Equal(LoadTiers("")[0].ForFaction(Exp).UnitReserve, rust.UnitReserve);
        // an AI against two enemies takes a row if any enemy matches
        FactionAiKeys keys = tier1.FactionKeys.ForMatch(1, Exp, [Dir, Auth]);
        Assert.Equal(2, keys.TierPatches!.Count);
    }

    [Fact]
    public void ForMatchWithoutATierRowKeepsTheSameKeysAndProfileInstances()
    {
        DifficultyProfile tier1 = LoadTiers(Rows)[0];
        FactionAiKeys k = tier1.FactionKeys;
        Assert.Null(k.TierPatches);
        Assert.Same(k, k.ForMatch(2, Exp, [Auth]));
        Assert.Same(k, k.ForMatch(1, Exp, [Dir]));
        Assert.Same(k, k.ForMatch(1, Dir, [Auth]));
        // the AI of a game with no matching row keeps the keys instance and the faction versions of the shipped file
        // (the shipped file has Expedition tier rows against the Authority since s64, D-399: play it against the Directorate)
        DifficultyProfile shipped = TestWorld.LoadedTiers[0];
        RecruitAi ai = Play(shipped, 1, null, Faction.Directorate);
        Assert.Same(shipped.FactionKeys, ai.ActiveProfile.FactionKeys);
        Assert.Null(ai.ActiveProfile.FactionKeys.TierPatches);
        // a profile without patches keeps its faction versions' values through WithFactionKeys
        Assert.Equal(shipped.ForFaction(Exp).ArmyCap, shipped.WithFactionKeys(shipped.FactionKeys).ForFaction(Exp).ArmyCap);
    }
}
