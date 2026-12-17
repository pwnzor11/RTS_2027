// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Audio;
using Rts.Game.Menu;
using Rts.Game.Ui;
using Rts.Game.Ui.Alerts;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S67;

/// <summary>PT-6: the placement ghost names a blocked dock or exit.</summary>
public sealed class S67PlacementReasonTests
{
    [Fact]
    public void The_placement_ghost_gives_a_clear_reason_for_a_blocked_dock_or_exit()
    {
        Assert.Equal("Blocks a refinery dock", Rts.Game.Ui.Sidebar.PlacementCheck.Reason(Rts.Sim.World.PlacementResult.OnDock, true, Rts.Game.Ui.Sidebar.CellProblem.None));
        Assert.Equal("Blocks a factory exit", Rts.Game.Ui.Sidebar.PlacementCheck.Reason(Rts.Sim.World.PlacementResult.OnExit, true, Rts.Game.Ui.Sidebar.CellProblem.None));
        Assert.Equal("Its dock would be blocked", Rts.Game.Ui.Sidebar.PlacementCheck.Reason(Rts.Sim.World.PlacementResult.DockCovered, true, Rts.Game.Ui.Sidebar.CellProblem.None));
        Assert.Equal("Its exit would be blocked", Rts.Game.Ui.Sidebar.PlacementCheck.Reason(Rts.Sim.World.PlacementResult.ExitCovered, true, Rts.Game.Ui.Sidebar.CellProblem.None));
    }
}
