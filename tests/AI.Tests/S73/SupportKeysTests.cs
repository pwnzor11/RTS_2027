// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace AI.Tests.S73;

/// <summary>S73 (D-452): the data keys <c>support_crews</c>, <c>support_roles</c> and <c>finish_beaten</c>.</summary>
public class SupportKeysTests
{
    private static IReadOnlyList<DifficultyProfile> Load(string extra)
    {
        string path = Path.Combine(Path.GetTempPath(), $"diff_{Guid.NewGuid():N}.toml");
        File.WriteAllText(path, File.ReadAllText(DifficultyLoader.PathBesideRules(TestWorld.RulesDir)) + "\n" + extra + "\n");
        try { return DifficultyLoader.Load(path); }
        finally { File.Delete(path); }
    }

    [Fact]
    public void TheShareActsOnlyOnGeneratorMaps_LikeRosterMix()
    {
        DifficultyProfile p = TestWorld.LoadedTiers[4] with { SupportCrews = 8 };
        Assert.Equal(0, p.SupportPct);                 // campaign missions and hand-made maps
        Assert.Equal(8, p.WithRoster().SupportPct);
    }

    [Fact]
    public void AMatchupTierTable_TakesTheShare_AndRefusesNonsense()
    {
        const string table = "[matchup.layout2.mountains.authority.left_behind.tier1]\n";
        Assert.NotEmpty(Load(table + "support_crews = 5"));
        var ex = Assert.Throws<RulesException>(() => Load(table + "support_crews = 51"));
        Assert.Contains(ex.Problems, q => q.Key.EndsWith("support_crews", StringComparison.Ordinal));
    }

    [Fact]
    public void RolesAndFinishBeaten_AreFactionAndMatchupKeys()
    {
        const string table = "[matchup.layout2.mountains.authority.left_behind]\n";
        Assert.NotEmpty(Load(table + "support_roles = [\"engineer\"]\nfinish_beaten = 1"));
        Assert.Throws<RulesException>(() => Load(table + "finish_beaten = 2"));
        Assert.Throws<RulesException>(() => Load(table + "support_roles = []"));
    }
}
