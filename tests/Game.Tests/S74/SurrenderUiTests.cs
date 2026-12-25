// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Ui.Alerts;
using Rts.Game.Ui.Spectator;
using Rts.Data;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;

namespace Rts.Game.Tests.S74;

/// <summary>S74 (D-456): the player is told that an enemy gave up, in the match and on the final table.</summary>
public class SurrenderUiTests
{
    private static Simulation ThreeSides()
    {
        var rules = RulesLoader.Load(RulesLocator.FindRulesDir(AppContext.BaseDirectory)!);
        return new Simulation(new SimSetup(1, MapData.CreateFlat(40, 40), 3, rules.Sim, rules.RulesHash) { NoRebuildDefeat = true });
    }

    [Fact]
    public void AnEnemysSurrender_GivesOneLine_AnOldOneNone()
    {
        Simulation sim = ThreeSides();
        var log = new AlertLog();
        var watch = new SurrenderWatch();
        watch.Observe(sim, 0, 10, log);
        sim.Players.Surrendered[1] = true;
        watch.Observe(sim, 0, 11, log);
        watch.Observe(sim, 0, 12, log);
        AlertLine line = Assert.Single(log.Lines(12));
        Assert.Equal(AlertKind.EnemySurrendered, line.Kind);
        Assert.Equal("An enemy has surrendered", AlertInfo.Text(AlertKind.EnemySurrendered));
        Assert.Equal(AlertTone.Good, AlertInfo.Tone(AlertKind.EnemySurrendered));

        var after = new AlertLog();
        new SurrenderWatch().Observe(sim, 0, 13, after);   // a loaded game
        Assert.Empty(after.Lines(13));
    }

    [Fact]
    public void TheFinalTable_SaysWhoSurrendered()
    {
        Simulation sim = ThreeSides();
        sim.Players.Defeated[1] = true; sim.Players.Surrendered[1] = true;
        sim.Players.Defeated[2] = true;
        IReadOnlyList<string> table = SpectatorTable.Final(SpectatorTable.Collect(sim), s => s.Length);
        Assert.EndsWith("SURRENDERED", table[2].TrimEnd());
        Assert.EndsWith("OUT", table[3].TrimEnd());
        Assert.DoesNotContain("OUT", table[1].Replace("ALL", ""));
    }
}
