// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Audio;
using Rts.Game.Menu;
using Rts.Game.Ui;
using Rts.Game.Ui.Alerts;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S67;

/// <summary>PT-47 / PT-8 (D-426, D-423): the no-rebuild warning and countdown line; How to Play says the rule.</summary>
public sealed class S67NoRebuildAlertTests
{
    private static SimSnapshot Snap(int tick) =>
        new(tick, 128, 128, Array.Empty<UnitView>(), Array.Empty<LandType>(), 0UL, Array.Empty<BuildingView>(), 0, Array.Empty<byte>(), null);

    private static PlayerHud Hud(int clock = 0) =>
        new(0, 0, 0, 0, 0, Array.Empty<QueueView>(), Array.Empty<(ProductionCategory Category, int TypeIndex)>(), false) { NoRebuildSecondsLeft = clock };

    private static List<GameAlert> Step(AlertDeriver d, int tick, PlayerHud hud)
    {
        var alerts = new List<GameAlert>();
        d.Derive(new AudioFrame(Snap(tick - 1), Snap(tick), 0) { CurrentHud = hud }, Array.Empty<AudioEvent>(), alerts);
        return alerts;
    }

    [Fact]
    public void The_no_rebuild_alert_is_raised_once_when_the_clock_starts_and_again_after_it_stops_and_restarts()
    {
        var d = new AlertDeriver();
        Assert.Empty(Step(d, 2, Hud()));
        Assert.Contains(Step(d, 3, Hud(clock: 120)), a => a.Kind == AlertKind.NoRebuildClock);
        Assert.Empty(Step(d, 4, Hud(clock: 119)));
        Assert.Empty(Step(d, 5, Hud()));
        Assert.Contains(Step(d, 6, Hud(clock: 120)), a => a.Kind == AlertKind.NoRebuildClock);
    }

    [Fact]
    public void The_no_rebuild_warning_has_plain_text_and_a_warning_tone()
    {
        Assert.Contains("2 minutes", AlertInfo.Text(AlertKind.NoRebuildClock));
        Assert.Equal(AlertTone.Warning, AlertInfo.Tone(AlertKind.NoRebuildClock));
        Assert.DoesNotContain("\u2014", AlertInfo.Text(AlertKind.NoRebuildClock));
    }

    [Fact]
    public void The_countdown_line_shows_minutes_and_seconds()
    {
        Assert.Equal("NO WAY TO REBUILD: you lose in 01:05", UiText.Format(UiText.NoRebuildCountdown, "time", MatchClock.Format(65 * SimConstants.TicksPerSecond)));
    }

    [Fact]
    public void How_to_play_states_the_defeat_rule()
    {
        string all = string.Join(" ", HowToPlayContent.Pages.SelectMany(p => p.Lines));
        Assert.Contains("no buildings who cannot build again is beaten after two minutes", all);
    }
}
