// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Audio;
using Rts.Game.Ui.Alerts;
using Rts.Game.Screens;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S66;

/// <summary>S66 U-13: the "Storage full" alert (once per fill, re-armed below 90 percent) and its Settings row.</summary>
public sealed class S66QolStorageAlertTests
{
    private static SimSnapshot Snap(int tick) =>
        new(tick, 128, 128, Array.Empty<UnitView>(), Array.Empty<LandType>(), 0UL, Array.Empty<BuildingView>(), 0, Array.Empty<byte>(), null);

    private static PlayerHud Hud(int stored, int cap) =>
        new(0, stored, cap, 0, 0, Array.Empty<QueueView>(), Array.Empty<(ProductionCategory Category, int TypeIndex)>(), false);

    // One step of the deriver with the given stored credits; returns the alerts raised by that step.
    private static List<GameAlert> Step(AlertDeriver d, int tick, int stored, int cap)
    {
        var alerts = new List<GameAlert>();
        d.Derive(new AudioFrame(Snap(tick - 1), Snap(tick), 0) { CurrentHud = Hud(stored, cap) }, Array.Empty<AudioEvent>(), alerts);
        return alerts;
    }

    [Fact]
    public void Reaching_the_cap_raises_storage_full_once_until_the_stored_credits_drop_below_ninety_percent()
    {
        var d = new AlertDeriver();
        Assert.Empty(Step(d, 2, 900, 1000));
        Assert.Contains(Step(d, 3, 1000, 1000), a => a.Kind == AlertKind.StorageFull);
        Assert.Empty(Step(d, 4, 1000, 1000));   // still full: no repeat
        Assert.Empty(Step(d, 5, 950, 1000));    // 95 percent: still latched
        Assert.Empty(Step(d, 6, 1000, 1000));
        Assert.Empty(Step(d, 7, 899, 1000));    // below 90: re-armed, no alert on the way down
        Assert.Contains(Step(d, 8, 1000, 1000), a => a.Kind == AlertKind.StorageFull);
    }

    [Fact]
    public void No_silo_means_no_storage_alert()
    {
        var d = new AlertDeriver();
        Assert.Empty(Step(d, 2, 0, 0));
        Assert.Empty(Step(d, 3, 0, 0));
    }

    [Fact]
    public void The_storage_alert_is_a_warning_with_its_own_text_in_its_own_settings_category()
    {
        Assert.Equal("Storage full", AlertInfo.Text(AlertKind.StorageFull));
        Assert.Equal(AlertTone.Warning, AlertInfo.Tone(AlertKind.StorageFull));
        Assert.Equal(AlertCategory.Storage, AlertMix.CategoryOf(AlertKind.StorageFull));
        Assert.True(AlertInfo.IntervalTicks(AlertKind.StorageFull) >= 10 * AlertInfo.TicksPerSecond);
        Assert.False(AlertInfo.InJumpList(AlertKind.StorageFull));
    }

    [Fact]
    public void The_storage_category_is_on_by_default_and_has_a_settings_row()
    {
        Assert.Equal(100, AlertMix.Default.Get(AlertCategory.Storage));
        Assert.Equal("Storage full: 100%", AlertsSettingsScreen.RowText(Settings.Default, AlertCategory.Storage));
        Assert.Equal("storage", AlertMix.IdOf(AlertCategory.Storage));
    }
}
