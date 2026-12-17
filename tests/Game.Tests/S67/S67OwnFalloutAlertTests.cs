// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Audio;
using Rts.Game.Menu;
using Rts.Game.Ui;
using Rts.Game.Ui.Alerts;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S67;

/// <summary>PT-53 (D-424): the own-fallout warning.</summary>
public sealed class S67OwnFalloutAlertTests
{
    private static SimSnapshot Snap(int tick) =>
        new(tick, 128, 128, Array.Empty<UnitView>(), Array.Empty<LandType>(), 0UL, Array.Empty<BuildingView>(), 0, Array.Empty<byte>(), null);

    private static PlayerHud Hud(int clock = 0, int fallout = 0) =>
        new(0, 0, 0, 0, 0, Array.Empty<QueueView>(), Array.Empty<(ProductionCategory Category, int TypeIndex)>(), false) { NoRebuildSecondsLeft = clock, OwnFalloutUnits = fallout };

    private static List<GameAlert> Step(AlertDeriver d, int tick, PlayerHud hud)
    {
        var alerts = new List<GameAlert>();
        d.Derive(new AudioFrame(Snap(tick - 1), Snap(tick), 0) { CurrentHud = hud }, Array.Empty<AudioEvent>(), alerts);
        return alerts;
    }

    [Fact]
    public void The_own_fallout_alert_repeats_slowly_while_units_stand_in_it()
    {
        var d = new AlertDeriver();
        Assert.Contains(Step(d, 100, Hud(fallout: 3)), a => a.Kind == AlertKind.OwnFallout);
        Assert.Empty(Step(d, 120, Hud(fallout: 3)));
        Assert.Contains(Step(d, 100 + AlertInfo.IntervalTicks(AlertKind.OwnFallout), Hud(fallout: 3)), a => a.Kind == AlertKind.OwnFallout);
        Assert.Empty(Step(d, 10_000, Hud()));
    }

    [Fact]
    public void The_own_fallout_warning_has_plain_text_and_a_warning_tone()
    {
        Assert.Contains("own fallout", AlertInfo.Text(AlertKind.OwnFallout));
        Assert.Equal(AlertTone.Warning, AlertInfo.Tone(AlertKind.OwnFallout));
        Assert.DoesNotContain("\u2014", AlertInfo.Text(AlertKind.OwnFallout));
    }
}
