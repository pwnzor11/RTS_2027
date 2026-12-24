// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.Tests.S18;

namespace Rts.Sim.Tests.S71;

/// <summary>s71 (M22, D-443): the other eight types on the shipped rules: what each one finds, hits and spares.</summary>
public sealed class NewTypesTests
{
    private static void Dive(S18World w, byte player, EntityId sub)
    {
        w.Run(1, w.Cmd(player, CommandKind.Deploy, sub, default, default, (int)ActorKind.Vehicle));
        w.Run(120);
        Assert.True(w.Sim.IsHiddenSub(ActorKind.Vehicle, sub.Index));
    }

    [Fact]
    public void ShoreBattery_SinksADivedSubmarineItsSonarFinds_AndNeverShootsATank()
    {
        var w = new S18World(Faction.Authority, Faction.Expedition, waterFromX: 40);
        w.Place(0, "auth_power", 20, 20);
        w.Place(0, "auth_shore_battery", 37, 30);
        EntityId tank = w.Veh(1, "exp_glide_tank", 30, 36);
        EntityId sub = w.Veh(1, "exp_missile_sub", 60, 30);
        Dive(w, 1, sub);
        int tankHp = w.VehHp(tank);
        w.Run(1, w.Cmd(1, CommandKind.Move, sub, default, new CellCoord(44, 30), (int)ActorKind.Vehicle));
        w.Run(900);
        Assert.Equal(0, w.VehHp(sub));
        Assert.Equal(tankHp, w.VehHp(tank));
    }

    [Fact]
    public void ShoreBattery_IsOutrangedByTheCruiser()
    {
        SimRules r = S18World.RealRules;
        Assert.True(r.Weapons.Single(x => x.Id == "auth_shore_gun").Range < r.Weapons.Single(x => x.Id == "exp_cruiser_gun").Range);
    }

    [Theory]
    [InlineData("lb_dowser_mast", 7, true, true, false)]
    [InlineData("exp_geophone", 8, true, false, false)]
    [InlineData("dir_listening_gallery", 8, true, true, true)]
    public void Detector_FindsWhatItsEntrySays_AndNothingElse(string id, int radius, bool burrow, bool sub, bool stealth)
    {
        Faction f = S18World.RealRules.Buildings.Single(b => b.Id == id).Faction;
        var w = new S18World(f, Faction.Expedition, waterFromX: f == Faction.Expedition ? 40 : -1, keepAlive: f != Faction.Expedition);
        if (f == Faction.Directorate) w.Place(0, "dir_reactor_vent", 20, 20);
        if (f == Faction.Expedition) w.Place(0, "exp_landing_depot", 30, 34);   // inside the beachhead
        EntityId det = w.Place(0, id, 30, 30);
        w.Run(2);
        CellCoord eye = w.Sim.VisionCellOf(ActorKind.Building, det.Index);
        var near = new CellCoord(eye.X, eye.Y - radius);
        var far = new CellCoord(eye.X, eye.Y - radius - 2);
        Assert.Equal(burrow, w.Sim.IsSeismicRevealed(0, near));
        Assert.False(w.Sim.IsSeismicRevealed(0, far));
        Assert.Equal(sub, w.Sim.IsSonarRevealed(0, new CellCoord(30, 30 - radius)));   // sonar counts from the edge of the footprint
        Assert.False(w.Sim.IsSonarRevealed(0, new CellCoord(30, 30 - radius - 1)));
        Assert.Equal(stealth, w.Sim.IsStealthRevealed(0, new CellCoord(eye.X, eye.Y - 6)));
        Assert.False(w.Sim.IsStealthRevealed(0, new CellCoord(eye.X, eye.Y - 7)));
        Assert.False(w.Sim.IsSeismicRevealed(1, near));   // the enemy learns nothing
    }

    [Fact]
    public void ListeningGallery_GoesDeafWithoutPower_ButTheOlderDetectorsDoNot()
    {
        var c = new CellCoord(30, 26);
        foreach (bool powered in new[] { false, true })
        {
            var w = new S18World(Faction.Directorate, Faction.Authority, keepAlive: false);
            w.Place(0, "dir_listening_gallery", 30, 30);
            w.Place(1, "auth_seismograph", 50, 50);   // no Power Plant: it never needed one
            if (powered) w.Place(0, "dir_reactor_vent", 20, 20);
            w.Run(2);
            Assert.Equal(powered, w.Sim.IsSeismicRevealed(0, c));
            Assert.Equal(powered, w.Sim.IsSonarRevealed(0, c));
            Assert.Equal(powered, w.Sim.IsStealthRevealed(0, c));
            Assert.True(w.Sim.IsSeismicRevealed(1, new CellCoord(50, 46)));
        }
    }

    [Fact]
    public void StormDirigible_FindsAndSinksADivedSubmarine()
    {
        var w = new S18World(Faction.Directorate, Faction.Expedition, waterFromX: 40);
        EntityId sub = w.Veh(1, "exp_missile_sub", 50, 30);
        EntityId ship = w.Veh(0, "dir_storm_dirigible", 46, 30);
        Dive(w, 1, sub);
        w.Run(1, w.Attack(0, ActorKind.Vehicle, ship, ActorKind.Vehicle, sub));
        w.Run(900);
        Assert.Equal(0, w.VehHp(sub));
    }

    [Fact]
    public void FlakHalftrack_ShootsAircraftAndHoldsFireOnTheGround()
    {
        var w = new S18World(Faction.Authority, Faction.Expedition);
        EntityId flak = w.Veh(0, "auth_flak_halftrack", 30, 30);
        EntityId heli = w.Veh(1, "exp_gyro", 33, 30);
        EntityId skiff = w.Veh(1, "exp_survey_hover", 27, 30);
        int hover = w.VehHp(skiff);
        w.Run(1, w.Attack(0, ActorKind.Vehicle, flak, ActorKind.Vehicle, skiff));
        w.Run(200);
        Assert.Equal(hover, w.VehHp(skiff));   // a direct order does not help either
        w.Run(1, w.Attack(0, ActorKind.Vehicle, flak, ActorKind.Vehicle, heli));
        w.Run(400);
        Assert.Equal(0, w.VehHp(heli));
        Assert.Equal(hover, w.VehHp(skiff));
    }

    [Fact]
    public void Breacher_BreaksABuildingInHalfTheTimeOfAGlideTank_AndLosesToATank()
    {
        static int Ticks(string id, int n)
        {
            var w = new S18World(Faction.Expedition, Faction.Directorate);
            EntityId hatch = w.Place(1, "dir_assembly_bore", 34, 30);
            var u = Enumerable.Range(0, n).Select(i => w.Veh(0, id, 31, 30 + i)).ToArray();
            w.Run(1, u.Select(x => w.Attack(0, ActorKind.Vehicle, x, ActorKind.Building, hatch)).ToArray());
            int t = 0;
            while (w.BldHp(hatch) > 0 && t++ < 5000) w.Run(1);
            return t;
        }
        Assert.True(Ticks("exp_breacher", 1) * 2 <= Ticks("exp_glide_tank", 1));
        var d = new S18World(Faction.Expedition, Faction.Authority);
        EntityId b = d.Veh(0, "exp_breacher", 30, 30), tank = d.Veh(1, "auth_tank", 34, 30);
        d.Run(1, d.Attack(0, ActorKind.Vehicle, b, ActorKind.Vehicle, tank), d.Attack(1, ActorKind.Vehicle, tank, ActorKind.Vehicle, b));
        d.Run(1200);
        Assert.Equal(0, d.VehHp(b));
        Assert.True(d.VehHp(tank) > 0);
    }

    // ---- the Long Sling Rig ----

    private static (S18World W, EntityId Rig) Sling()
    {
        var w = new S18World(Faction.LeftBehind, Faction.Authority, keepAlive: false);
        w.Place(1, "auth_power", 55, 55);
        return (w, w.Veh(0, "lb_long_sling_packed", 20, 30));
    }

    [Fact]
    public void LongSling_FiresOnlyWhileUnpacked_AndPacksAgain()
    {
        var (w, rig) = Sling();
        w.Place(0, "lb_mother_rig", 5, 5);
        EntityId turret = w.Place(1, "auth_turret", 28, 30);   // 8 cells away: a Turret cannot answer
        w.Place(0, "lb_lookout", 20, 25);   // someone has to see the target (sight 8, outside the Turret's range)
        int full = w.BldHp(turret);
        w.Run(300);
        Assert.Equal(full, w.BldHp(turret));
        w.Run(1, w.Cmd(0, CommandKind.Pack, rig, default, new CellCoord(20, 30), (int)ActorKind.Vehicle));
        w.Run(120);
        Assert.False(w.Sim.Units.Slots.IsAlive(rig));
        int b = Enumerable.Range(1, w.Sim.Buildings.Capacity - 1).Single(i => w.Sim.Buildings.Slots.IsIndexAlive(i) && w.Sim.Buildings.TypeIndex[i] == w.B("lb_long_sling"));
        w.Run(1500);
        Assert.True(w.BldHp(turret) < full);
        w.Run(1, w.Cmd(0, CommandKind.Pack, w.Sim.Buildings.Slots.IdOf(b), default, default, (int)ActorKind.Building));
        w.Run(120);
        Assert.False(w.Sim.Buildings.Slots.IsIndexAlive(b) && w.Sim.Buildings.TypeIndex[b] == w.B("lb_long_sling"));
        Assert.Contains(Enumerable.Range(1, w.Sim.Units.Capacity - 1), i => w.Sim.Units.Slots.IsIndexAlive(i) && w.Sim.Units.TypeIndex[i] == w.V("lb_long_sling_packed"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LongSling_IsAGunAndNotABase_NeitherFormKeepsAPlayerAlive(bool unpacked)
    {
        var (w, rig) = Sling();
        EntityId home = w.Place(0, "lb_mother_rig", 5, 5);
        w.Run(2);
        if (unpacked)
        {
            w.Run(1, w.Cmd(0, CommandKind.Pack, rig, default, new CellCoord(20, 30), (int)ActorKind.Vehicle));
            w.Run(120);
        }
        Assert.False(w.Sim.Players.Defeated[0]);
        w.Sim.Buildings.Health[home.Index] = 0;
        w.Run(5);
        Assert.True(w.Sim.Players.Defeated[0]);
    }

    [Fact]
    public void LongSling_UsesTheSameSupplyInBothForms()
    {
        var (w, rig) = Sling();
        w.Place(0, "lb_mother_rig", 5, 5);
        w.Run(1);
        int packed = w.Sim.SupplyUsed(0);
        Assert.True(packed > 0);
        w.Run(1, w.Cmd(0, CommandKind.Pack, rig, default, new CellCoord(20, 30), (int)ActorKind.Vehicle));
        w.Run(120);
        Assert.False(w.Sim.Units.Slots.IsAlive(rig));
        Assert.Equal(packed, w.Sim.SupplyUsed(0));
    }
}
