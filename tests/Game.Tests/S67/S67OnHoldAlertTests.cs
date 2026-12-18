// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Audio;
using Rts.Game.Ui.Alerts;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S67;

/// <summary>S67 #64: a queue whose front item is on hold because the building that unlocked it is gone raises "Production on hold".</summary>
public sealed class S67OnHoldAlertTests
{
    private static SimSnapshot Snap(int tick) =>
        new(tick, 64, 64, Array.Empty<UnitView>(), Array.Empty<LandType>(), 0UL, Array.Empty<BuildingView>(), 0, Array.Empty<byte>(), null);

    private static PlayerHud Hud(bool held, bool stalled = false) =>
        new(1000, 0, 0, 0, 0, new[] { new QueueView(ProductionCategory.Vehicle, new[] { new QueueItemView(3, 400, stalled, held) }, -1) },
            Array.Empty<(ProductionCategory Category, int TypeIndex)>(), false);

    private static List<GameAlert> Derive(PlayerHud hud)
    {
        var alerts = new List<GameAlert>();
        new AlertDeriver().Derive(new AudioFrame(Snap(1), Snap(2), 0) { CurrentHud = hud }, Array.Empty<AudioEvent>(), alerts);
        return alerts;
    }

    [Fact]
    public void A_held_front_item_raises_production_on_hold()
    {
        Assert.Contains(Derive(Hud(held: true)), a => a.Kind == AlertKind.ProductionOnHold);
        Assert.DoesNotContain(Derive(Hud(held: false)), a => a.Kind == AlertKind.ProductionOnHold);
    }

    [Fact]
    public void The_alert_is_a_warning_with_its_own_text_and_is_not_per_area()
    {
        Assert.Equal(AlertTone.Warning, AlertInfo.Tone(AlertKind.ProductionOnHold));
        Assert.Contains("on hold", AlertInfo.Text(AlertKind.ProductionOnHold));
        Assert.False(AlertInfo.PerArea(AlertKind.ProductionOnHold));
        Assert.False(AlertInfo.ShowsCount(AlertKind.ProductionOnHold));
    }
}
