// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Data;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;
using Rts.Sim.View;

namespace AI.Tests.S51;

/// <summary>S51 (Q-102 a, D-353): <c>[matchup.layout&lt;n&gt;.&lt;faction&gt;.&lt;enemy&gt;]</c> tables in difficulty.toml give a faction other AI keys only
/// on one map layout against one enemy faction; every other game keeps the faction's own keys.</summary>
public class MatchupKeysTests
{
    private static string Write(string text)
    {
        string path = Path.Combine(Path.GetTempPath(), $"diff_{Guid.NewGuid():N}.toml");
        File.WriteAllText(path, text);
        return path;
    }

    /// <summary>The shipped file without its own <c>[matchup...]</c> tables (a second table of the same name would be a TOML error).</summary>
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

    private static FactionAiKeys Load(string extra)
    {
        string path = Write(Shipped() + "\n" + extra + "\n");
        try { return DifficultyLoader.Load(path)[2].FactionKeys; }
        finally { File.Delete(path); }
    }

    private const int Auth = (int)Faction.Authority, Dir = (int)Faction.Directorate, Lb = (int)Faction.LeftBehind, Exp = (int)Faction.Expedition;

    [Fact]
    public void TableIsReadAndAppliesOnlyToItsLayoutFactionAndEnemy()
    {
        FactionAiKeys k = Load("[matchup.layout2.expedition.directorate]\naa_cap_before_air = 4\naa_needs_air = 1");
        MatchupOverride m = Assert.Single(k.Matchups);
        Assert.Equal(new MatchupOverride(2, Exp, Dir, AaNeedsAir: 1, AaCapBeforeAir: 4), m);
        int baseCap = k.AaCapBeforeAir(Exp);

        FactionAiKeys hit = k.ForMatch(2, Exp, [Dir]);
        Assert.Equal(4, hit.AaCapBeforeAir(Exp));
        Assert.True(hit.AaNeedsAir(Exp));
        Assert.Equal(k.HarassMinArmy(Exp), hit.HarassMinArmy(Exp));   // a key the table does not name keeps the faction's value
        Assert.Equal(k.RetreatFloor(Exp), hit.RetreatFloor(Exp));

        Assert.Same(k, k.ForMatch(1, Exp, [Dir]));          // other layout
        Assert.Same(k, k.ForMatch(2, Exp, [Auth, Lb]));     // other enemies
        Assert.Same(k, k.ForMatch(2, Dir, [Exp]));          // the other side of the pairing
        Assert.Same(k, k.ForMatch(0, Exp, [Dir]));          // unknown layout (a map file)
        Assert.Equal(4, k.ForMatch(2, Exp, [Auth, Dir]).AaCapBeforeAir(Exp));   // free-for-all: any Directorate enemy
        Assert.Equal(baseCap, k.AaCapBeforeAir(Exp));       // the loaded keys themselves are untouched
    }

    [Theory]
    [InlineData("[matchup.layout3.expedition.directorate]\naa_needs_air = 1", "matchup.layout3")]
    [InlineData("[matchup.layout2.navy.directorate]\naa_needs_air = 1", "matchup.layout2.navy")]
    [InlineData("[matchup.layout2.expedition.pirates]\naa_needs_air = 1", "matchup.layout2.expedition.pirates")]
    [InlineData("[matchup.layout2.expedition.directorate]\naa_needs_air = 2", "matchup.layout2.expedition.directorate.aa_needs_air")]
    [InlineData("[matchup.layout2.expedition.directorate]\nbore_bogus = 2", "matchup.layout2.expedition.directorate.bore_bogus")]
    public void BadTablesAreListed(string extra, string key)
    {
        string path = Write(Shipped() + "\n" + extra + "\n");
        try
        {
            var ex = Assert.Throws<RulesException>(() => DifficultyLoader.Load(path));
            Assert.Contains(ex.Problems, p => p.Key == key);
        }
        finally { File.Delete(path); }
    }

    private sealed class Capture : IAiPlayer
    {
        public AiContext? Context;
        public string Id => "capture";
        public void Start(AiContext ctx) => Context = ctx;
        public void Think(PlayerView view, ICommandSink sink) { }
    }

    private static (Capture Exp, Capture Dir) Start(int layout, FactionAiKeys keys)
    {
        MapData map = TestWorld.FlatSim().Setup.Map;
        var sim = new Simulation(new SimSetup(1, map, 2, TestWorld.Rules.Sim, TestWorld.Rules.RulesHash) { Factions = [Faction.Expedition, Faction.Directorate] });
        var profile = DifficultyProfile.Default with { FactionKeys = keys };
        var (e, d) = (new Capture(), new Capture());
        var driver = new AiDriver(1) { MapLayout = layout };
        driver.Add(0, e, profile);
        driver.Add(1, d, profile);
        driver.Collect(sim, new List<Command>());
        return (e, d);
    }

    [Fact]
    public void TheDriverAppliesTheTableOnlyOnItsLayoutAndOnlyToTheNamedFaction()
    {
        FactionAiKeys k = Load("[matchup.layout2.expedition.directorate]\naa_cap_before_air = 4");
        (Capture e2, Capture d2) = Start(2, k);
        Assert.Equal(4, e2.Context!.Profile.FactionKeys.AaCapBeforeAir(Exp));
        Assert.Same(k, d2.Context!.Profile.FactionKeys);
        (Capture e1, _) = Start(1, k);
        Assert.Same(k, e1.Context!.Profile.FactionKeys);
        (Capture e0, _) = Start(0, k);
        Assert.Same(k, e0.Context!.Profile.FactionKeys);
    }

    [Fact]
    public void ShippedFileHasTheTwoLayout2ExpeditionTables()
    {
        // S51 (D-354) and S53 (D-357): the shipped overrides; docs/balance/s51_layout2.md and s53_layout2.md hold the screens that chose the values.
        var keys = TestWorld.LoadedTiers[2].FactionKeys;
        // S55 (D-367): plus two biome-scoped retreat floors.
        // S59 (D-384): plus layout-1 biome cells.
        // S64 (D-399): plus the layout-1 Expedition v Authority table (tier rows only); the layout-2 one gained tier rows too.
        // S66 (D-415): plus 16 tier-only tables (Left Behind tiers 1-2 and Directorate tiers 4-5, against each of the four factions, on both layouts).
        // S68 (D-434): plus the Expedition navy at tiers 4-5 against every faction but the Left Behind (three new tables; the layout-2 Authority / Directorate ones and the layout-1 Authority one carry it too).
        // S69 (D-437): the Left Behind's early swarm cap at tiers 4-5 against the Expedition and at tier 4 against the Directorate (rows in existing tables).
        // S70 (D-441): ten more tables carry the pilot four's unit lists and the tier 1-4 army caps; the Left Behind tables gained tier rows.
        // plus six Ash Plains / Mountains tables with one tier-scoped army cap each.
        // S71 (D-446): tier rows for the eight new types in existing tables, and the Expedition v Left Behind tables gained their first.
        // S73 (D-453): the Expedition without a fleet on Mountains and Ash Plains against the three other factions, on both layouts (12 tables), and
        // tier rows for the other factions there; more tier rows in existing tables. S74 (D-460): one more biome table.
        Assert.Equal(60, keys.Matchups.Count);
        Assert.Equal(12, keys.Matchups.Count(m => m.Faction == Exp && m.Biome is Rts.Data.Biome.Mountains or Rts.Data.Biome.AshPlains && m.Tuning is { NavalMinTier: 0 }));
        Assert.Equal(6, keys.Matchups.Count(m => m.Faction == Exp && m.Biome is null && m.Tuning is { NavalMinTier: 4 }));
        Assert.Equal(2, keys.Matchups.Count(m => m.Faction == Lb && m.Biome is null && m.Tiers is { Count: 2 }));   // the mirror
        Assert.Equal(2, keys.Matchups.Count(m => m.Faction == Lb && m.Biome is null && m.Tiers is { Count: 4 }));   // v the Authority
        Assert.Equal(4, keys.Matchups.Count(m => m.Faction == Lb && m.Biome is null && m.Tiers is { Count: 5 }));   // v the Directorate and v the Expedition (S74 D-460: layout 1 gained tier 1)
        Assert.Single(keys.Matchups, m => m.Faction == Lb && m.Enemy == Exp && m.Layout == 2 && m.Biome is null && m.Tiers is { Count: 5 });
        Assert.Equal(8, keys.Matchups.Count(m => m.Faction == Dir && m.Biome is null && m.Tiers is { } t && t.Any(x => x.Tier == 1 && x.ArmyCap > 0) && t.Any(x => x.Tier == 5 && x.RespondToAttacks == 0)));
        Assert.Contains(keys.Matchups, m => m.Layout == 2 && m.Faction == Exp && m.Enemy == Dir && m.Biome is null && m.AaNeedsAir == 1 && m.Tiers is { Count: 4 });
        Assert.Contains(keys.Matchups, m => m.Layout == 2 && m.Faction == Exp && m.Enemy == Auth && m.Biome is null && m.AaCapBeforeAir == 7 && m.Tiers is { Count: 5 });
        Assert.Contains(keys.Matchups, m => m.Layout == 1 && m.Faction == Exp && m.Enemy == Auth && m.Biome is null && m.AaCapBeforeAir is null && m.Tiers is { Count: 5 });
        Assert.Contains(keys.Matchups, m => m.Layout == 2 && m.Faction == Lb && m.Enemy == Dir && m.Biome == Rts.Data.Biome.AshPlains && m.RetreatFloor == 15);
        Assert.Contains(keys.Matchups, m => m.Layout == 2 && m.Faction == Dir && m.Enemy == Auth && m.Biome == Rts.Data.Biome.Mountains && m.RetreatFloor == 40);
        Assert.Contains(keys.Matchups, m => m.Layout == 1 && m.Faction == Dir && m.Enemy == Auth && m.Biome == Rts.Data.Biome.AshPlains && m.RetreatFloor == 40);
        Assert.Contains(keys.Matchups, m => m.Layout == 1 && m.Faction == Exp && m.Enemy == Dir && m.Biome == Rts.Data.Biome.GlassCoast && m.RetreatFloor == 85);
        Assert.False(keys.AaNeedsAir(Exp));   // everywhere else the Expedition keeps its capped Sparkers
    }
}
