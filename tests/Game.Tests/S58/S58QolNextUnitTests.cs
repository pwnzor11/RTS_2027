// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;
using Rts.Game.Sandbox;
using Rts.Sim.Core;

namespace Rts.Game.Tests.S58;

/// <summary>S58 U-13 (classic next-unit key): Alt + N steps through your units one at a time.</summary>
public sealed class S58QolNextUnitTests
{
    private static RenderUnit U(ushort n, byte player = 0, bool carried = false) =>
        new(new UnitView(new EntityId(n, 1), UnitKind.Infantry, player, 3, default, 0, 10) { Carried = carried }, new Vector2(n, n));

    private static UnitKey K(ushort n) => new(ActorKind.Infantry, new EntityId(n, 1));

    [Fact]
    public void It_starts_at_the_first_unit_and_steps_on_one_by_one_wrapping_round()
    {
        var units = new List<RenderUnit> { U(5), U(2), U(9, player: 1), U(7), U(3, carried: true) };   // own: 2, 5, 7 (the enemy and the carried one are left out)
        Assert.Equal(K(2), UnitStepper.Step(units, 0, Array.Empty<UnitKey>(), false));
        Assert.Equal(K(5), UnitStepper.Step(units, 0, new[] { K(2) }, false));
        Assert.Equal(K(7), UnitStepper.Step(units, 0, new[] { K(5) }, false));
        Assert.Equal(K(2), UnitStepper.Step(units, 0, new[] { K(7) }, false));
    }

    [Fact]
    public void Backwards_starts_at_the_last_unit_and_steps_the_other_way()
    {
        var units = new List<RenderUnit> { U(5), U(2), U(7) };
        Assert.Equal(K(7), UnitStepper.Step(units, 0, Array.Empty<UnitKey>(), true));
        Assert.Equal(K(5), UnitStepper.Step(units, 0, new[] { K(7) }, true));
        Assert.Equal(K(7), UnitStepper.Step(units, 0, new[] { K(2) }, true));
    }

    [Fact]
    public void A_group_or_a_dead_unit_selected_starts_over_and_no_unit_gives_nothing()
    {
        var units = new List<RenderUnit> { U(5), U(2) };
        Assert.Equal(K(2), UnitStepper.Step(units, 0, new[] { K(2), K(5) }, false));
        Assert.Equal(K(2), UnitStepper.Step(units, 0, new[] { K(99) }, false));
        Assert.Null(UnitStepper.Step(units, 1, Array.Empty<UnitKey>(), false));
        Assert.Null(UnitStepper.Step(new List<RenderUnit>(), 0, Array.Empty<UnitKey>(), false));
    }

    [Fact]
    public void The_key_is_Alt_N_and_free()
    {
        Assert.Equal(new KeyChord(Keys.N, true), KeyBindings.Default.GetChord(GameAction.SelectNextUnit));
        Assert.Empty(KeyBindings.Default.Conflicts());
        Assert.Empty(KeyBindings.Laptop.Conflicts());
        Assert.Contains(GameKeys.Rows, r => r.Action == GameAction.SelectNextUnit);
    }
}
