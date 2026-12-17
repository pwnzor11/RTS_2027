// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Audio;

namespace Rts.Game.Tests.S66;

/// <summary>S66 U-13: the no-sound-device notice and its retries (the probe is a fake).</summary>
public sealed class S66QolAudioNoticeTests
{
    [Fact]
    public void A_working_device_at_start_shows_no_notice_and_never_retries()
    {
        int probes = 0;
        var watch = new AudioDeviceWatch(missing: false, () => { probes++; return true; });
        watch.Update(60f, onMenu: true);
        watch.FocusRegained();
        Assert.False(watch.Missing);
        Assert.Equal(0, probes);
    }

    [Fact]
    public void A_missing_device_retries_every_thirty_seconds_on_a_menu_only()
    {
        int probes = 0;
        var watch = new AudioDeviceWatch(missing: true, () => { probes++; return false; });
        watch.Update(29f, onMenu: true);
        Assert.Equal(0, probes);
        watch.Update(1f, onMenu: false);   // in a game: the timer runs but no retry
        Assert.Equal(0, probes);
        watch.Update(0f, onMenu: true);    // 30 s since the start have passed, so the menu retries now
        Assert.Equal(1, probes);
        watch.Update(29f, onMenu: true);
        Assert.Equal(1, probes);
        watch.Update(1f, onMenu: true);
        Assert.Equal(2, probes);
        Assert.True(watch.Missing);
    }

    [Fact]
    public void Regaining_focus_retries_at_once_and_a_working_device_clears_the_notice()
    {
        bool works = false;
        int probes = 0;
        var watch = new AudioDeviceWatch(missing: true, () => { probes++; return works; });
        watch.FocusRegained();
        Assert.Equal(1, probes);
        Assert.True(watch.Missing);
        works = true;
        watch.FocusRegained();
        Assert.Equal(2, probes);
        Assert.False(watch.Missing);
        watch.FocusRegained();
        watch.Update(60f, onMenu: true);
        Assert.Equal(2, probes);   // once it works, nothing more is probed
    }

    [Fact]
    public void The_notice_text_is_the_one_plain_line_from_the_plan()
    {
        Assert.Equal("No sound device found: the game is running without sound.", AudioDeviceWatch.NoticeText);
    }
}
