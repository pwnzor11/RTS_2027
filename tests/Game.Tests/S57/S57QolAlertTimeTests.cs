// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Ui.Alerts;

namespace Rts.Game.Tests.S57;

/// <summary>S57 U-13 (cnc#34, feel): how long alert lines stay on screen.</summary>
public sealed class S57QolAlertTimeTests
{
    private static GameAlert At(int tick) => new(AlertKind.UnitUnderAttack, tick);

    [Fact]
    public void The_default_is_todays_life_and_the_setting_round_trips()
    {
        Assert.Equal(100, Settings.Default.AlertTimePercent);
        Assert.Equal(AlertLog.LifeTicks, new AlertLog().Life);
        Assert.Equal(200, Settings.Parse((Settings.Default with { AlertTimePercent = 200 }).ToToml()).AlertTimePercent);
        Assert.Equal(100, Settings.Parse("version = 2\nalert_time_percent = 90\n").AlertTimePercent);
        Assert.Equal(100, Settings.Parse("version = 2\n").AlertTimePercent);
    }

    [Fact]
    public void A_short_life_removes_the_line_sooner_and_a_long_one_keeps_it_longer()
    {
        var shortLog = new AlertLog { LifePercent = 67 };
        shortLog.Add(At(0));
        Assert.Single(shortLog.Lines(shortLog.Life - 1));
        Assert.Empty(shortLog.Lines(shortLog.Life));
        Assert.True(shortLog.Life < AlertLog.LifeTicks);

        var longLog = new AlertLog { LifePercent = 200 };
        longLog.Add(At(0));
        Assert.Single(longLog.Lines(AlertLog.LifeTicks + 10));
        Assert.Empty(longLog.Lines(2 * AlertLog.LifeTicks));
    }

    [Fact]
    public void Stepping_wraps_and_the_texts_name_the_seconds()
    {
        Assert.Equal(200, PlayChoices.Step(PlayChoices.AlertTimes, 100, 1));
        Assert.Equal(67, PlayChoices.Step(PlayChoices.AlertTimes, 200, 1));
        Assert.Equal("Short (3 s)", PlayChoices.AlertTimeText(67));
        Assert.Equal("Normal (4.5 s)", PlayChoices.AlertTimeText(100));
    }
}
