// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Host;
using Rts.Game.Sandbox;
using Rts.Game.Tests.Saves;

namespace Rts.Game.Tests.M8_08;

/// <summary>S65 (M17-07): in the real game the tutorial's enemy slot runs the built-in AI; its camp riflemen must stay home while the
/// player does nothing, so an idle new player keeps the four starting riflemen.</summary>
public sealed class TutorialCampHoldsTests
{
    [Fact]
    public void An_idle_player_keeps_the_starting_riflemen_for_five_minutes()
    {
        using var t = new SaveTestSupport();
        MissionGame game = MissionGame.Create(t.RulesDir, "tut_01", 1);
        int start = game.Sim.SupplyUsed(0);
        var host = new SimHost(game.Sim) { Ai = game.Ai };
        host.StepTicks(6000);
        Assert.Equal(start, game.Sim.SupplyUsed(0));
        Assert.False(game.Sim.GameOver);
    }
}
