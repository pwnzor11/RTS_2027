// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Rules;

namespace AI.Tests.S70;

/// <summary>s70 (M21-02): a <c>[matchup....&lt;enemy&gt;.tier&lt;N&gt;]</c> subtable may name the unit lists; they hold for that tier, faction and enemy only.</summary>
public class TierUnitListTests
{
    private const int Dir = (int)Faction.Directorate, Exp = (int)Faction.Expedition, Auth = (int)Faction.Authority;

    private static IReadOnlyList<DifficultyProfile> LoadTiers(string extra)
    {
        string path = Path.Combine(Path.GetTempPath(), $"diff_{Guid.NewGuid():N}.toml");
        var keep = new List<string>(); bool skip = false;
        foreach (string line in File.ReadAllText(DifficultyLoader.PathBesideRules(TestWorld.RulesDir)).Replace("\r", "").Split('\n'))
        {
            string t = line.TrimStart();
            if (t.StartsWith('[')) skip = t.StartsWith("[matchup.", StringComparison.Ordinal);
            if (!skip) keep.Add(line);
        }
        File.WriteAllText(path, string.Join('\n', keep) + "\n" + extra + "\n");
        try { return DifficultyLoader.Load(path); }
        finally { File.Delete(path); }
    }

    private static FactionTuning Tuned(DifficultyProfile p, int layout, int self, int enemy)
    {
        DifficultyProfile q = p.WithFactionKeys(p.FactionKeys.ForMatch(layout, self, new[] { enemy })).ForFaction(self);
        return q.FactionKeys.TuningOf(self);
    }

    [Fact]
    public void ListsReachOnlyTheNamedTierFactionAndEnemy()
    {
        IReadOnlyList<DifficultyProfile> t = LoadTiers("[matchup.layout1.directorate.expedition]\nvehicle_bag = [\"all\"]\n[matchup.layout1.directorate.expedition.tier1]\nvehicle_bag = [\"one\"]\nroster_infantry = [\"r\"]\narmy_cap = 9");
        FactionTuning one = Tuned(t[0], 1, Dir, Exp);
        Assert.Equal(new[] { "one" }, one.VehicleBag);
        Assert.Equal(new[] { "r" }, one.RosterInfantry);
        Assert.Null(one.InfantryBag);                                                   // not named: the built-in list
        Assert.Equal(new[] { "all" }, Tuned(t[1], 1, Dir, Exp).VehicleBag);             // tier 2 keeps the pairing's list
        Assert.Null(Tuned(t[1], 1, Dir, Exp).RosterInfantry);
        Assert.Null(Tuned(t[0], 1, Dir, Auth).VehicleBag);                              // another enemy
        Assert.Null(Tuned(t[0], 2, Dir, Exp).VehicleBag);                               // another layout
        Assert.Null(t[0].FactionKeys.TuningOf(Dir).VehicleBag);                         // the shared profile is untouched
    }

    [Theory]
    [InlineData("vehicle_bag = []", "vehicle_bag")]
    [InlineData("bore_max = 1", "bore_max")]
    public void BadOrForeignKeysAreListed(string line, string key)
    {
        var ex = Assert.Throws<RulesException>(() => LoadTiers($"[matchup.layout1.directorate.expedition.tier1]\n{line}"));
        Assert.Contains(ex.Problems, p => p.Key.EndsWith(key, StringComparison.Ordinal));
    }
}
