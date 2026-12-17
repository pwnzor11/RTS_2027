// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.AI.Recruit;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;
using Xunit;
using Xunit.Abstractions;

namespace AI.Tests.S66;

/// <summary>A-11 (open half of M13-40): the AI's base sites must not leave a passable gap exactly one cell wide between two of its own
/// buildings (units and harvesters meet head-on in it and jam). Gap 0 (touching) or 2+ is fine; with no other legal site the old
/// behaviour is the fallback so the AI never stops building.</summary>
public sealed class OneWideGapTests(ITestOutputHelper output)
{
    private const int Size = 64;

    /// <summary>Cells that are free but have our buildings on both opposite sides (N+S or E+W).</summary>
    private static int GapCells(HashSet<(int X, int Y)> own)
    {
        var seen = new HashSet<(int, int)>();
        foreach (var (x, y) in own)
            foreach (var (dx, dy) in new[] { (1, 0), (0, 1) })
            {
                var mid = (x + dx, y + dy);
                if (!own.Contains(mid) && own.Contains((x + 2 * dx, y + 2 * dy))) seen.Add(mid);
            }
        return seen.Count;
    }

    private static void Cover(HashSet<(int, int)> set, BuildingType t, CellCoord c)
    {
        for (int y = c.Y; y < c.Y + t.FootprintH; y++)
            for (int x = c.X; x < c.X + t.FootprintW; x++) set.Add((x, y));
    }

    [Theory]
    [InlineData("auth_conyard", "auth_power")]
    [InlineData("dir_shaft", "dir_reactor_vent")]
    // The Left Behind is not in this list either: it keeps the pre-s66 rule (the gap-free rule made it too strong, s66).
    // The Expedition is not in this list: after the two-cell tier it falls back to the pre-s66 one-cell rule (a touching site stopped its base growing), so it can still leave a gap.
    public void RepeatedPlacements_LeaveNoOneWideGap(string yardId, string smallId)
    {
        SimRules rules = TestWorld.Rules.Sim;
        int yard = SimRules.IndexOf(rules.Buildings, yardId, b => b.Id), small = SimRules.IndexOf(rules.Buildings, smallId, b => b.Id);
        Assert.True(yard >= 0 && small >= 0);
        var sim = new Simulation(new SimSetup(1, MapData.CreateFlat(Size, Size), 2, rules, TestWorld.Rules.RulesHash));
        Assert.False(sim.PlaceBuilding(0, yard, new CellCoord(20, 20)).IsNone);
        Assert.False(sim.PlaceBuilding(1, yard, new CellCoord(40, 40)).IsNone);
        var own = new HashSet<(int, int)>();
        Cover(own, rules.Buildings[yard], new CellCoord(20, 20));
        var search = new PlacementSearch();
        int placed = 0;
        for (int i = 0; i < 14; i++)
        {
            var k = new RecruitKnowledge();
            k.Refresh(sim.ViewFor(0), yardId);
            if (!search.Find(k, small, false, out CellCoord c)) break;
            Assert.False(sim.PlaceBuilding(0, small, c).IsNone);
            Cover(own, rules.Buildings[small], c);
            placed++;
        }
        output.WriteLine($"{yardId}: placed {placed}, gap cells {GapCells(own)}");
        Assert.True(placed >= 10);
        Assert.Equal(0, GapCells(own));
    }

    [Fact]
    public void OnlyGapSitesLeft_FallsBackToTheOneWideGap()
    {
        // 7 x 3 map: the yard fills x 0..2, 1x1 walls fill x 3 (so no site touches the yard); every remaining 2x2 site is 1 cell from the yard
        SimRules rules = TestWorld.Rules.Sim;
        int yard = SimRules.IndexOf(rules.Buildings, "auth_conyard", b => b.Id), power = SimRules.IndexOf(rules.Buildings, "auth_power", b => b.Id);
        int wall = SimRules.IndexOf(rules.Buildings, "auth_wall", b => b.Id);
        var sim = new Simulation(new SimSetup(1, MapData.CreateFlat(7, 3), 2, rules, TestWorld.Rules.RulesHash));
        Assert.False(sim.PlaceBuilding(0, yard, new CellCoord(0, 0)).IsNone);
        for (int y = 0; y < 3; y++) Assert.False(sim.PlaceBuilding(0, wall, new CellCoord(3, y)).IsNone);
        var k = new RecruitKnowledge();
        k.Refresh(sim.ViewFor(0), "auth_conyard");
        Assert.True(new PlacementSearch().Find(k, power, false, out CellCoord c));
        Assert.True(c.X >= 4);
        Assert.True(sim.ViewFor(0).CanPlace(power, c));
    }

    /// <summary>Step 1(a) of A-11: two vehicles ordered through a 1-wide, 3-long gap between two buildings from opposite ends. Recorded, not asserted:
    /// whether they ever resolve is the sim's matter (reported to the lead).</summary>
    [Fact]
    public void HeadOn_InAOneWideGap_IsMeasured()
    {
        SimRules rules = TestWorld.Rules.Sim;
        int yard = SimRules.IndexOf(rules.Buildings, "auth_conyard", b => b.Id), tank = TestWorld.Vehicle("auth_tank");
        var sim = new Simulation(new SimSetup(1, MapData.CreateFlat(Size, Size), 2, rules, TestWorld.Rules.RulesHash) { AllowDebug = true });
        Assert.False(sim.PlaceBuilding(0, yard, new CellCoord(20, 20)).IsNone);   // x 20..22, y 20..22
        Assert.False(sim.PlaceBuilding(0, yard, new CellCoord(20, 24)).IsNone);   // x 20..22, y 24..26: the gap is row 23
        Assert.False(sim.PlaceBuilding(1, yard, new CellCoord(50, 50)).IsNone);
        EntityId west = sim.SpawnVehicle(0, tank, new CellCoord(15, 23)), east = sim.SpawnVehicle(0, tank, new CellCoord(28, 23));
        var cmds = new[]
        {
            new Command(sim.Tick, 0, 1, CommandKind.Move, west, default, new CellCoord(28, 23), (int)ActorKind.Vehicle),
            new Command(sim.Tick, 0, 2, CommandKind.Move, east, default, new CellCoord(15, 23), (int)ActorKind.Vehicle),
        };
        sim.Step(cmds);
        int doneAt = -1;
        for (int t = 0; t < 1500 && doneAt < 0; t++)
        {
            sim.Step(Array.Empty<Command>());
            if (sim.Units.Position[west.Index].ToCell().X >= 26 && sim.Units.Position[east.Index].ToCell().X <= 17) doneAt = sim.Tick;
        }
        output.WriteLine($"head-on in a 1-wide gap: both through at tick {doneAt}; west unit at {sim.Units.Position[west.Index].ToCell()}, east unit at {sim.Units.Position[east.Index].ToCell()}");
    }
}
