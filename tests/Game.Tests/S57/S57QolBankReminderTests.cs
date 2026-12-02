// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Ui;

namespace Rts.Game.Tests.S57;

/// <summary>S57 U-13 (modern F3): the bank reminder.</summary>
public sealed class S57QolBankReminderTests
{
    [Fact]
    public void It_fires_after_a_minute_above_the_level_and_then_every_two_minutes()
    {
        var r = new BankReminder();
        Assert.False(r.Update(6000, 100, 5000));
        Assert.False(r.Update(6000, 100 + BankReminder.HoldTicks - 1, 5000));
        Assert.True(r.Update(6000, 100 + BankReminder.HoldTicks, 5000));
        Assert.False(r.Update(6000, 100 + BankReminder.HoldTicks + 1, 5000));
        Assert.True(r.Update(6000, 100 + BankReminder.HoldTicks + BankReminder.RepeatTicks, 5000));
    }

    [Fact]
    public void Spending_below_the_level_starts_the_count_over()
    {
        var r = new BankReminder();
        r.Update(6000, 0, 5000);
        Assert.False(r.Update(4000, 1000, 5000));
        Assert.False(r.Update(6000, 1100, 5000));
        Assert.False(r.Update(6000, BankReminder.HoldTicks, 5000));   // only 1100 + a minute counts now
        Assert.True(r.Update(6000, 1100 + BankReminder.HoldTicks, 5000));
    }

    [Fact]
    public void Off_never_fires_and_a_restart_resets()
    {
        var r = new BankReminder();
        Assert.False(r.Update(99999, 0, 0));
        Assert.False(r.Update(99999, 100000, 0));
        r.Update(9000, 5000, 2000);
        Assert.False(r.Update(9000, 10, 2000));   // the tick went back: counting starts again
        Assert.False(r.Update(9000, 10 + BankReminder.HoldTicks - 1, 2000));
        Assert.True(r.Update(9000, 10 + BankReminder.HoldTicks, 2000));
    }

    [Fact]
    public void The_setting_defaults_off_and_snaps_to_a_level()
    {
        Assert.Equal(0, Settings.Default.BankReminderCredits);
        Assert.Equal(10000, Settings.Parse((Settings.Default with { BankReminderCredits = 10000 }).ToToml()).BankReminderCredits);
        Assert.Equal(5000, Settings.Parse("version = 2\nbank_reminder_credits = 4000\n").BankReminderCredits);
        Assert.Equal(2000, PlayChoices.Step(PlayChoices.BankReminders, 0, 1));
        Assert.Equal(0, PlayChoices.Step(PlayChoices.BankReminders, 10000, 1));
    }
}
