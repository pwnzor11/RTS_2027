// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI;
using Rts.Data;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace AI.Tests.S71;

/// <summary>s71 (M22, D-443): with its data key on, the AI builds and works each specialist in a real game; without the keys it never does.</summary>
public class SpecialistUseTests(Xunit.Abstractions.ITestOutputHelper log)
{
    private static readonly SimRules R = TestWorld.Rules.Sim;

    private static AiSide Side(int tier, Faction f, TuningPatch? keys)
    {
        DifficultyProfile p = TestWorld.LoadedTiers[tier - 1];
        if (keys is not null)
        {
            int i = f switch { Faction.Authority => 0, Faction.Directorate => 1, Faction.LeftBehind => 2, _ => 3 };
            FactionTuning[] all = Enumerable.Range(0, 4).Select(j => p.FactionKeys.Tuning is { } cur && j < cur.Length ? cur[j] : FactionTuning.Default).ToArray();
            all[i] = keys.Apply(all[i]);
            p = p.WithFactionKeys(p.FactionKeys with { Tuning = all });
        }
        return new AiSide("tiered", p, f);
    }

    /// <summary>Most alive at once of each watched type, and the damage the enemy's structures or ships took from range while it stood.</summary>
    private Dictionary<string, int> Play(int tier, Faction self, Faction enemy, TuningPatch? keys, Biome biome, ulong seed, string[] watch, int enemyTier = 0)
    {
        var most = watch.ToDictionary(w => w, _ => 0);
        OceanEdges ocean = self == Faction.Expedition || enemy == Faction.Expedition ? OceanEdges.North | OceanEdges.South : OceanEdges.None;
        var g = MapGenerator.GenerateWithMeta(new MapGenParams(biome, MapSize.Medium, 2, seed, null, ocean));
        AiMatchRunner.Play(g.Map, R, TestWorld.Rules.RulesHash, seed, Side(tier, self, keys), Side(enemyTier > 0 ? enemyTier : tier, enemy, null), true, 24000, start: AiStartMode.Economy,
            landing: g.Meta.Landing, mapLayout: 1, mapBiome: biome,
            observe: (sim, ai, _, a, _) =>
            {
                if (ai is RecruitAi ra) _unpacks = Math.Max(_unpacks, ra.SiegeUnpacks);
                if (sim.Tick % 40 != 0) return;
                foreach (string id in watch)
                {
                    int n = 0, b = SimRules.IndexOf(R.Buildings, id, x => x.Id), v = SimRules.IndexOf(R.Vehicles, id, x => x.Id);
                    if (b >= 0) { for (int i = 1; i < sim.Buildings.Capacity; i++) if (sim.Buildings.Slots.IsIndexAlive(i) && sim.Buildings.Player[i] == a && sim.Buildings.TypeIndex[i] == b) n++; }
                    else for (int i = 1; i < sim.Units.Capacity; i++) if (sim.Units.Slots.IsIndexAlive(i) && sim.Units.Player[i] == a && sim.Units.TypeIndex[i] == v) n++;
                    if (n > most[id]) most[id] = n;
                }
            });
        log.WriteLine($"{self} v {enemy} T{tier} {biome} seed {seed}: " + string.Join(", ", most.Select(m => m.Key + "=" + m.Value)));
        return most;
    }

    private int _unpacks;

    [Fact]
    public void Authority_BuildsAntiAirCarsAndAShoreBattery_AgainstTheExpedition()
    {
        var on = Play(4, Faction.Authority, Faction.Expedition, new() { MobileAaMax = 2, ExtraStructures = ["auth_shore_battery"] }, Biome.GlassCoast, 1, ["auth_flak_halftrack", "auth_shore_battery"]);
        Assert.InRange(on["auth_flak_halftrack"], 1, 2);
        Assert.Equal(1, on["auth_shore_battery"]);
    }

    [Fact]
    public void Directorate_BuildsAStormDirigibleAndAGallery_OnlyWithTheKeys()
    {
        // against a weaker Expedition: the airship is bought only while the Directorate is ahead
        // S74: single games move with every balance change, so up to eight are looked through; never more than two at once in any
        int ships = 0, galleries = 0;
        for (ulong seed = 1; seed <= 8 && (ships == 0 || galleries == 0); seed++)
        {
            var on = Play(4, Faction.Directorate, Faction.Expedition, new() { FleetHunterMax = 2, ExtraStructures = ["dir_listening_gallery"] }, Biome.GlassCoast, seed, ["dir_storm_dirigible", "dir_listening_gallery"], enemyTier: 2);
            Assert.InRange(on["dir_storm_dirigible"], 0, 2);
            Assert.InRange(on["dir_listening_gallery"], 0, 1);
            ships += on["dir_storm_dirigible"]; galleries += on["dir_listening_gallery"];
        }
        Assert.True(ships > 0);
        Assert.True(galleries > 0);
        // tier 5 alternates its aircraft (roster_mix): without the key it must never pick the airship that cannot hit land
        Assert.Equal(0, Play(5, Faction.Directorate, Faction.Authority, new() { FleetHunterMax = 0 }, Biome.RustBelt, 3, ["dir_storm_dirigible"])["dir_storm_dirigible"]);
    }

    [Fact]
    public void LeftBehind_BringsAtMostTwoSiegeGuns_AndUnpacksThemInRange()
    {
        int stood = 0;
        for (ulong seed = 2; seed <= 9 && (stood == 0 || _unpacks == 0); seed++)   // S74: see above
        {
            var on = Play(4, Faction.LeftBehind, Faction.LeftBehind, new() { FieldGunMax = 2 }, Biome.RustBelt, seed, ["lb_long_sling_packed", "lb_long_sling"], enemyTier: 2);   // bought only while ahead
            Assert.InRange(on["lb_long_sling_packed"], 0, 2);
            Assert.InRange(on["lb_long_sling"], 0, 2);
            stood += on["lb_long_sling"];
        }
        Assert.True(stood > 0);
        Assert.True(_unpacks > 0);
    }
}
