// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.Tests.S18;

namespace Rts.Sim.Tests.S67;

/// <summary>PT-47 (D-426): the HUD carries the seconds left on the no-rebuild clock while it runs.</summary>
public sealed class NoRebuildHudTests
{
    [Fact]
    public void HudShowsTheSecondsLeft_WhileThePlayerHasNothingThatCanBuild_AndCountsDown()
    {
        var w = new S18World(Faction.Authority, Faction.Authority, noRebuild: true);   // keep-alive power plants only: nothing can build again
        EntityId barracks = w.Place(0, "auth_barracks", 20, 20);
        w.Run(5);
        Assert.Equal(0, w.Sim.HudFor(0).NoRebuildSecondsLeft);   // a barracks builds units: no clock
        w.Sim.Buildings.Health[barracks.Index] = 0;   // the barracks falls: a power plant is a base but cannot build, so the clock starts
        w.Run(40);
        int first = w.Sim.HudFor(0).NoRebuildSecondsLeft;
        Assert.InRange(first, 117, 120);
        w.Run(100);
        Assert.True(w.Sim.HudFor(0).NoRebuildSecondsLeft < first, "the countdown runs down");
    }
}
