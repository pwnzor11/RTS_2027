// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;
using Rts.Game.Sandbox;
using Rts.Sim.Core;

namespace Rts.Game.Tests.S58;

/// <summary>S58 U-13: Alt + C selects the combat units in view.</summary>
public sealed class S58QolArmyScreenTests
{
    private static RenderUnit U(ushort n, int type, float x, float y, byte player = 0, bool carried = false) =>
        new(new UnitView(new EntityId(n, 1), UnitKind.Infantry, player, type, default, 0, 10) { Carried = carried }, new Vector2(x, y));

    private static UnitKey K(ushort n) => new(ActorKind.Infantry, new EntityId(n, 1));

    [Fact]
    public void Only_your_fighters_inside_the_view_are_taken()
    {
        var units = new List<RenderUnit>
        {
            U(1, 1, 10, 10), U(2, 1, 90, 90),                 // fighters in view
            U(3, 1, 500, 500),                                // a fighter far off screen
            U(4, 2, 20, 20),                                  // a harvester type in view (not a fighter)
            U(5, 1, 30, 30, player: 1),                       // an enemy in view
            U(6, 1, 40, 40, carried: true),                   // garrisoned
        };
        List<UnitKey> got = Selection.ArmyInside(units, new Vector2(0, 0), new Vector2(100, 100), 0, v => v.TypeIndex == 1).ToList();
        Assert.Equal(new[] { K(1), K(2) }, got);
        Assert.Empty(Selection.ArmyInside(units, new Vector2(600, 600), new Vector2(700, 700), 0, v => true));
    }

    [Fact]
    public void The_key_is_Alt_C_and_free_and_plain_C_still_selects_the_whole_army()
    {
        Assert.Equal(new KeyChord(Keys.C, true), KeyBindings.Default.GetChord(GameAction.SelectArmyOnScreen));
        Assert.Equal(new KeyChord(Keys.C, false), KeyBindings.Default.GetChord(GameAction.SelectAll));
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Empty(KeyBindings.Laptop.Conflicts());
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.SelectArmyOnScreen);
    }
}
