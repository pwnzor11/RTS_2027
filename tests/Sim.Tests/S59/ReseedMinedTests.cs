// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using static Rts.Sim.Tests.Combat.CombatFixture;
using static Rts.Sim.Tests.Economy.EconomyFixture;

namespace Rts.Sim.Tests.S59;

/// <summary>S59 (B-03, D-385): <c>reseed_mined_ticks</c> brings mined-out ashfall cells of the starting map back at density 1; off by default.</summary>
public class ReseedMinedTests
{
    private static Simulation Mined(int reseed, out CellCoord cell, out CellCoord neverOre)
    {
        SimRules rules = Loaded.Sim with { Economy = Loaded.Sim.Economy with { RegrowthIntervalTicks = 10, ReseedMinedTicks = reseed } };
        var sim = NewSim(PaintMap(OverlayKind.Ashfall, 5), rules);
        cell = new CellCoord(Field.X + 1, Field.Y + 1);
        neverOre = new CellCoord(25, 25);
        sim.Map.SetOverlay(cell, OverlayKind.None, 0);   // mined to nothing
        sim.Step(None);
        return sim;
    }

    [Fact]
    public void Off_MinedCellStaysEmpty()
    {
        var sim = Mined(0, out CellCoord cell, out _);
        Run(sim, 200);
        Assert.Equal(OverlayKind.None, sim.Map.OverlayAt(cell));
    }

    [Fact]
    public void On_MinedCellComesBack_ButNeverOreCellsDoNot()
    {
        var sim = Mined(30, out CellCoord cell, out CellCoord neverOre);
        Run(sim, 40);
        Assert.Equal(OverlayKind.Ashfall, sim.Map.OverlayAt(cell));
        Assert.True(sim.Map.DensityAt(cell) >= 1);
        Assert.Equal(OverlayKind.None, sim.Map.OverlayAt(neverOre));
    }

    [Fact]
    public void On_ReseedsOnlyOncePerPeriod()
    {
        var sim = Mined(1000, out CellCoord cell, out _);
        Run(sim, 15);   // the reseed visit of period 0 has passed (tick 0..9)
        Assert.Equal(OverlayKind.Ashfall, sim.Map.OverlayAt(cell));
        sim.Map.SetOverlay(cell, OverlayKind.None, 0);   // mined again
        Run(sim, 500);  // regrowth visits pass, but the next reseed is at tick 1000
        Assert.Equal(OverlayKind.None, sim.Map.OverlayAt(cell));
    }
}
