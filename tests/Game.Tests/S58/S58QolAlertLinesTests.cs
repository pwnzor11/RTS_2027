// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Ui.Alerts;

namespace Rts.Game.Tests.S58;

/// <summary>S58 U-13 (cnc#34, feel): how many alert lines show at once.</summary>
public sealed class S58QolAlertLinesTests
{
    private static void Fill(AlertLog log)
    {
        AlertKind[] kinds = { AlertKind.BaseUnderAttack, AlertKind.LowPower, AlertKind.UnitLost, AlertKind.BuildingLost, AlertKind.UpgradeComplete, AlertKind.ConstructionComplete, AlertKind.HarvesterIdle };
        for (int i = 0; i < kinds.Length; i++) log.Add(new GameAlert(kinds[i], 10 + i));
    }

    [Fact]
    public void The_default_shows_four_lines_as_always_and_the_setting_changes_it()
    {
        var log = new AlertLog();
        Fill(log);
        Assert.Equal(AlertLog.MaxLines, log.MaxShown);
        Assert.Equal(4, log.Lines(20).Count);
        log.MaxShown = 2;
        Assert.Equal(2, log.Lines(20).Count);
        log.MaxShown = 6;
        Assert.Equal(6, log.Lines(20).Count);
        log.MaxShown = 0;   // never less than one line
        Assert.Single(log.Lines(20));
    }

    [Fact]
    public void The_setting_defaults_to_four_round_trips_and_snaps()
    {
        Assert.Equal(4, Settings.Default.AlertLines);
        Assert.Equal(6, Settings.Parse((Settings.Default with { AlertLines = 6 }).ToToml()).AlertLines);
        Assert.Equal(4, Settings.Parse("version = 2\n").AlertLines);
        Assert.Equal(6, Settings.Parse("version = 2\nalert_lines = 9\n").AlertLines);
        Assert.Equal(6, PlayChoices.Step(PlayChoices.AlertLineCounts, 4, 1));
        Assert.Equal(2, PlayChoices.Step(PlayChoices.AlertLineCounts, 6, 1));
        Assert.Equal("4 lines (normal)", PlayChoices.AlertLinesText(4));
    }
}
