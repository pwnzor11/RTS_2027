// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Controls;
using Rts.Game.Sandbox;
using Rts.Sim.Core;

namespace Rts.Game.Tests.S57;

/// <summary>S57 U-13 (cnc#9, follow-up): Shift + the cycle key steps back through the unit types.</summary>
public sealed class S57QolSubtypeBackTests
{
    private static UnitKey K(ushort id) => new(ActorKind.Vehicle, new EntityId(id, 0));

    private static (UnitKind, int)? TypeOf(UnitKey k) => k.Id.Index switch
    {
        1 or 2 => (UnitKind.Vehicle, 10),
        3 => (UnitKind.Vehicle, 20),
        4 => (UnitKind.Infantry, 10),
        _ => null,
    };

    [Fact]
    public void Backwards_starts_with_the_last_type_and_ends_with_the_whole_group()
    {
        var cycle = new SubtypeCycle();
        UnitKey[] all = { K(1), K(2), K(3), K(4) };
        IReadOnlyList<UnitKey> a = cycle.Next(all, TypeOf, backwards: true)!;
        Assert.Equal(new[] { K(4) }, a);
        IReadOnlyList<UnitKey> b = cycle.Next(a, TypeOf, backwards: true)!;
        Assert.Equal(new[] { K(3) }, b);
        IReadOnlyList<UnitKey> c = cycle.Next(b, TypeOf, backwards: true)!;
        Assert.Equal(new[] { K(1), K(2) }, c);
        IReadOnlyList<UnitKey> d = cycle.Next(c, TypeOf, backwards: true)!;
        Assert.Equal(all, d);
    }

    [Fact]
    public void Forwards_and_backwards_undo_each_other_and_one_type_gives_nothing()
    {
        var cycle = new SubtypeCycle();
        UnitKey[] all = { K(1), K(2), K(3), K(4) };
        IReadOnlyList<UnitKey> first = cycle.Next(all, TypeOf)!;
        Assert.Equal(new[] { K(1), K(2) }, first);
        IReadOnlyList<UnitKey> second = cycle.Next(first, TypeOf)!;
        Assert.Equal(new[] { K(3) }, second);
        Assert.Equal(first, cycle.Next(second, TypeOf, backwards: true));
        Assert.Null(new SubtypeCycle().Next(new[] { K(1), K(2) }, TypeOf, backwards: true));
    }
}
