// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.Tests.S18;

namespace Rts.Sim.Tests.S67;

/// <summary>PT-53 (D-424): a player is told when their units stand in fallout from their own superweapon.</summary>
public sealed class OwnFalloutTests
{
    [Fact]
    public void OwnSuperweaponFallout_IsReportedToItsOwner_NotForImmuneUnits()
    {
        var w = new S18World();
        w.Place(0, "auth_power", 10, 10); w.Place(0, "auth_power", 13, 10); w.Place(0, "auth_power", 16, 10);
        EntityId battery = w.Place(0, "auth_atomic_battery", 10, 14);
        w.Place(0, "auth_barracks", 14, 14); w.Place(0, "auth_factory", 18, 14);
        w.Inf(0, "auth_rifleman", 40, 40);
        w.Run(5);
        Assert.Equal(0, w.Sim.HudFor(0).OwnFalloutUnits);
        w.Sim.Effects.BuildingCharge[battery.Index] = w.Rules.Buildings[w.B("auth_atomic_battery")].SuperweaponChargeTicks;
        w.Run(1, w.Cmd(0, CommandKind.Special, battery, default, new CellCoord(40, 40)));
        w.Run(2);
        Assert.True(w.Sim.HudFor(0).OwnFalloutUnits >= 1, "the rifleman stands in the fallout of its own battery");
        Assert.Equal(0, w.Sim.HudFor(1).OwnFalloutUnits);
    }
}
