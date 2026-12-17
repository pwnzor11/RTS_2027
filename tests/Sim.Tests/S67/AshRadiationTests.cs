// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.Tests.S18;

namespace Rts.Sim.Tests.S67;

/// <summary>PT-10 (D-424): the Ash Sower and Ash Thrower take no radiation damage.</summary>
public sealed class AshRadiationTests
{
    [Fact]
    public void AshSower_SowingRadiationOnASealedCarrier_Survives()
    {
        var w = new S18World(Faction.Directorate, Faction.Authority);
        EntityId sower = w.Veh(0, "dir_ash_sower", 24, 30);
        EntityId carrier = w.Veh(1, "auth_carrier", 27, 30);
        int hp = w.VehHp(sower);
        w.Run(1, w.Attack(0, ActorKind.Vehicle, sower, ActorKind.Vehicle, carrier));
        w.Run(1500);
        Assert.Equal(hp, w.VehHp(sower));
        Assert.True(w.Sim.Ground.RadiationAt(new CellCoord(27, 30)) >= w.Rules.Radiation.DamageThreshold, "radiation was laid where the sower stands");
    }

    [Fact]
    public void AshThrower_TakesNoRadiationDamage_ARifleman_Does()
    {
        var w = new S18World(Faction.Directorate, Faction.Authority);
        EntityId thrower = w.Inf(0, "dir_ashthrower", 30, 30), conscript = w.Inf(0, "dir_conscript", 31, 30);
        for (int y = 28; y <= 32; y++) for (int x = 28; x <= 33; x++) w.Sim.Ground.Radiation[w.Sim.Ground.IndexOf(new CellCoord(x, y))] = 200;
        int hp = w.InfHp(thrower);
        w.Run(100);
        Assert.Equal(hp, w.InfHp(thrower));
        Assert.True(w.InfHp(conscript) < hp, "the conscript is hurt, so the field is live");
    }
}
