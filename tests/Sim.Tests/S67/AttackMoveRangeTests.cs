// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Core;
using Rts.Sim.Rules;
using Rts.Sim.Tests.S18;

namespace Rts.Sim.Tests.S67;

/// <summary>PT-46: a squad on Attack-Move that is shot by an enemy with a longer weapon must close to its own range, not stop and die.</summary>
public sealed class AttackMoveRangeTests
{
    private static (S18World W, EntityId[] Conscripts, EntityId[] Riflemen) Scene(Faction enemy = Faction.Authority)
    {
        var w = new S18World(Faction.Directorate, enemy);
        var c = new EntityId[8];
        for (int i = 0; i < c.Length; i++) c[i] = w.Inf(0, "dir_conscript", 14 + i / 4, 30 + i % 4);
        var r = new[] { w.Inf(1, "auth_rifleman", 30, 30), w.Inf(1, "auth_rifleman", 30, 31) };
        return (w, c, r);
    }

    [Fact]
    public void RiflemenOutrangeConscripts_ByTheRules()
    {
        var w = new S18World(Faction.Directorate, Faction.Authority);
        Assert.True(w.W("auth_rifle").Range > w.W("dir_rifle").Range);
    }

    [Fact]
    public void ConscriptsOnAttackMove_CloseOnRiflemenThatOutrangeThem_AndWin()
    {
        var (w, conscripts, riflemen) = Scene();
        var cmds = conscripts.Select(c => w.Cmd(0, CommandKind.AttackMove, c, default, new CellCoord(50, 30), (int)ActorKind.Infantry)).ToArray();
        w.Run(900, cmds);
        int alive = conscripts.Count(c => w.InfHp(c) > 0), foes = riflemen.Count(r => w.InfHp(r) > 0);
        Assert.True(foes == 0, $"the riflemen should be dead (alive {foes}); conscripts alive {alive}");
    }

    [Fact]
    public void ConscriptsArrivingAtTheirGoal_JustOutsideTheirRange_OfShootingRiflemen_StillCloseAndWin()
    {
        var w = new S18World(Faction.Directorate, Faction.Authority);
        var conscripts = new EntityId[8];
        for (int i = 0; i < conscripts.Length; i++) conscripts[i] = w.Inf(0, "dir_conscript", 20 + i % 4, 20 + i / 4);
        var riflemen = new[] { w.Inf(1, "auth_rifleman", 22, 17), w.Inf(1, "auth_rifleman", 23, 17) };   // about 3 cells north of the goal, in their reach, not in the conscripts'
        w.Run(1, riflemen.Select(r => w.Cmd(1, CommandKind.Guard, r, default, new CellCoord(22, 17), (int)ActorKind.Infantry)).ToArray());
        w.Run(1, conscripts.Select(c => w.Cmd(0, CommandKind.AttackMove, c, default, new CellCoord(22, 20), (int)ActorKind.Infantry)).ToArray());
        w.Run(600);
        int foes = riflemen.Count(r => w.InfHp(r) > 0), alive = conscripts.Count(c => w.InfHp(c) > 0);
        Assert.True(foes == 0, $"riflemen alive {foes}, conscripts alive {alive}");
    }

    // The dir_05 case: the squad's nearest target is an enemy building inside its range, so it fires at that and never looks up, while
    // two riflemen that outrange it shoot it dead. A unit that is shot by a mobile enemy it can see must turn on it.
    [Fact]
    public void ConscriptsShootingABuilding_TurnOnRiflemenThatAreShootingThem()
    {
        var w = new S18World(Faction.Directorate, Faction.Authority);
        w.Place(1, "auth_power", 23, 12);
        var conscripts = new EntityId[8];
        for (int i = 0; i < conscripts.Length; i++) conscripts[i] = w.Inf(0, "dir_conscript", 21 + i % 2, 10 + i / 2);
        var riflemen = new[] { w.Inf(1, "auth_rifleman", 24, 8), w.Inf(1, "auth_rifleman", 25, 8) };   // 2.8 cells from the nearest conscript: in their reach, not in the conscripts'
        w.Run(1, riflemen.Select(r => w.Cmd(1, CommandKind.Guard, r, default, new CellCoord(r.Index == riflemen[0].Index ? 24 : 25, 8), (int)ActorKind.Infantry)).ToArray());
        w.Run(1, conscripts.Select(c => w.Cmd(0, CommandKind.AttackMove, c, default, new CellCoord(25, 11), (int)ActorKind.Infantry)).ToArray());
        w.Run(600);
        int foes = riflemen.Count(r => w.InfHp(r) > 0), alive = conscripts.Count(c => w.InfHp(c) > 0);
        Assert.True(foes == 0, $"riflemen alive {foes}, conscripts alive {alive}");
    }
}
