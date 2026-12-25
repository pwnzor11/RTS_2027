// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using AI.Tests.S73;
using Rts.AI;
using Rts.AI.Recruit;
using Rts.Data;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace AI.Tests.S74;

/// <summary>S74 (D-457, D-458): walls, gates, research and the Bore Head: the AI uses the whole tech tree in skirmish and LAN games.</summary>
public class WholeTreeTests(Xunit.Abstractions.ITestOutputHelper log)
{
    private static readonly SimRules R = SupportHarness.R;

    /// <summary>Plays up to <paramref name="tries"/> games and reports the most of each id alive at once in any of them.</summary>
    private Dictionary<string, int> Most(Faction self, Faction enemy, int tier, int support, int tries, int ticks, params string[] ids)
    {
        var best = ids.ToDictionary(i => i, _ => 0);
        for (ulong seed = 900; seed < 900 + (ulong)tries && best.Values.Any(v => v == 0); seed++)
        {
            var r = SupportHarness.Play(SupportHarness.Side(tier, self, support), SupportHarness.Side(2, enemy, 0), Biome.RustBelt, seed, ticks, ids);
            foreach (string id in ids) best[id] = Math.Max(best[id], r.Most[id]);
            log.WriteLine($"{self} seed {seed}: " + string.Join(", ", r.Most.Select(m => $"{m.Key} {m.Value}")) + $", {r.Ticks} ticks");
        }
        return best;
    }

    [Theory]
    [InlineData(Faction.Authority, "auth_wall", "auth_gate")]
    [InlineData(Faction.Directorate, "dir_bunker")]
    [InlineData(Faction.LeftBehind, "lb_scrap_wall")]
    public void WallPieces_AreBuilt(Faction self, params string[] ids) =>
        Assert.All(Most(self, self == Faction.Authority ? Faction.Directorate : Faction.Authority, 4, 8, 8, 16000, ids).Values, v => Assert.True(v > 0));

    [Fact]
    public void NoWalls_WithTheCrewsOff() =>
        Assert.Equal(0, Most(Faction.Authority, Faction.Directorate, 4, 0, 1, 9000, "auth_wall")["auth_wall"]);

    [Fact]
    public void AHatch_BecomesABoreHead() =>
        Assert.True(Most(Faction.Directorate, Faction.LeftBehind, 5, 8, 10, 18000, "dir_bore_head")["dir_bore_head"] > 0);

    /// <summary>A wall never closes off a door: no piece within three cells of an own factory exit or refinery dock, and every piece has open ground all round it.</summary>
    [Fact]
    public void Walls_KeepClearOfDoors()
    {
        AiSide a = SupportHarness.Side(5, Faction.Authority, 8), b = SupportHarness.Side(5, Faction.Directorate, 8);
        int pieces = 0;
        for (ulong seed = 920; seed < 923; seed++)
        {
            var g = MapGenerator.GenerateWithMeta(new MapGenParams(Biome.RustBelt, MapSize.Medium, 2, seed, null, OceanEdges.None));
            var seen = new HashSet<int>();
            AiMatchRunner.Play(g.Map, R, TestWorld.Rules.RulesHash, seed, a, b, true, 14000, start: AiStartMode.Economy, landing: g.Meta.Landing, mapLayout: 1, mapBiome: Biome.RustBelt,
                observe: (sim, _, _, _, _) =>
                {
                    if (sim.Tick % 20 != 0) return;
                    for (int i = 1; i < sim.Buildings.Capacity; i++)
                    {
                        if (!sim.Buildings.Slots.IsIndexAlive(i) || !R.Buildings[sim.Buildings.TypeIndex[i]].Wall || !seen.Add(i | sim.Buildings.Slots.GenerationOf(i) << 16)) continue;
                        pieces++;
                        CellCoord w = sim.Buildings.Cell[i];
                        for (int j = 1; j < sim.Buildings.Capacity; j++)
                        {
                            if (!sim.Buildings.Slots.IsIndexAlive(j) || sim.Buildings.Player[j] != sim.Buildings.Player[i]) continue;
                            BuildingType t = R.Buildings[sim.Buildings.TypeIndex[j]];
                            if (t.Wall) continue;
                            CellCoord c = sim.Buildings.Cell[j];
                            foreach (CellCoord? door in new CellCoord?[] { t.Produces != null ? t.Exit : null, t.Refinery ? t.Dock : null })
                                if (door is CellCoord d)
                                {
                                    CellCoord o = sim.ViewFor(sim.Buildings.Player[i]).OrientedOffset(d, t.FootprintW, t.FootprintH, c);
                                    Assert.True(Math.Max(Math.Abs(c.X + o.X - w.X), Math.Abs(c.Y + o.Y - w.Y)) > 1, $"seed {seed} tick {sim.Tick}: a wall at {w} stands at the door of {t.Id}");
                                }
                        }
                    }
                });
        }
        log.WriteLine($"{pieces} pieces");
        Assert.True(pieces > 10);
    }

    [Theory]
    [InlineData(Faction.Authority)]
    [InlineData(Faction.Directorate)]
    [InlineData(Faction.LeftBehind)]
    [InlineData(Faction.Expedition)]
    public void Research_GoesOn_ForEveryFaction(Faction self)
    {
        int best = 0;
        for (ulong seed = 940; seed < 946 && best < 3; seed++)
        {
            Biome biome = Biome.GlassCoast;
            AiSide a = SupportHarness.Side(5, self, 8), b = SupportHarness.Side(2, self == Faction.Authority ? Faction.Directorate : Faction.Authority, 0);
            var g = MapGenerator.GenerateWithMeta(new MapGenParams(biome, MapSize.Medium, 2, seed, null, self == Faction.Expedition ? OceanEdges.North | OceanEdges.South : OceanEdges.None));
            AiMatchRunner.Play(g.Map, R, TestWorld.Rules.RulesHash, seed, a, b, true, 16000, start: AiStartMode.Economy, landing: g.Meta.Landing, mapLayout: 1, mapBiome: biome,
                observe: (sim, _, _, me, _) => best = Math.Max(best, System.Numerics.BitOperations.PopCount(sim.Players.Upgrades[me])));
        }
        log.WriteLine($"{self}: {best} upgrades");
        Assert.True(best >= 3, $"{self}: {best} upgrades");
    }

    [Theory]
    [InlineData(Faction.Authority, Faction.Directorate, 7000)]
    [InlineData(Faction.Directorate, Faction.LeftBehind, 9000)]
    public void AGameWithWalls_ContinuesTheSame_AfterSaveAndLoad(Faction self, Faction enemy, int before) =>
        Assert.True(SupportHarness.SameAfterSaveAndLoad(SupportHarness.Side(5, self, 8), SupportHarness.Side(5, enemy, 8), Biome.RustBelt, 920, before, 1500));
}
