// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Controls;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S57;

/// <summary>S57 U-13 (QOL-10 follow-up): the rally flags of all your production buildings.</summary>
public sealed class S57QolRallyLinesTests
{
    private static BuildingView B(int id, byte player, int type, int x, int y, bool ghost = false) =>
        new(new EntityId((ushort)id, 0), player, type, new CellCoord(x, y), 2, 2, 100, ghost);

    private static ProductionCategory? Produces(int type) => type switch { 1 => ProductionCategory.Infantry, 2 => ProductionCategory.Vehicle, _ => null };

    private static CellCoord? Rally(ProductionCategory c) => c == ProductionCategory.Infantry ? new CellCoord(9, 9) : null;

    [Fact]
    public void Own_finished_producers_with_a_rally_point_get_a_flag()
    {
        var all = new[] { B(1, 0, 1, 10, 10), B(2, 0, 1, 20, 20), B(3, 0, 0, 30, 30), B(4, 0, 2, 40, 40) };
        IReadOnlyList<RallyLines.Flag> flags = RallyLines.Flags(all, 0, EntityId.None, Produces, Rally);
        Assert.Equal(2, flags.Count);   // the two barracks; a non-producer and a lane without a rally point are left out
        Assert.Equal(new CellCoord(9, 9), flags[0].Rally);
        Assert.Equal((10 + 1) * 64f, flags[0].From.X);   // the centre of a 2 x 2 building at cell 10
    }

    [Fact]
    public void Enemies_ghosts_and_the_selected_building_are_left_out()
    {
        var all = new[] { B(1, 1, 1, 10, 10), B(2, 0, 1, 20, 20, ghost: true), B(3, 0, 1, 30, 30), B(4, 0, 1, 40, 40) };
        IReadOnlyList<RallyLines.Flag> flags = RallyLines.Flags(all, 0, new EntityId((ushort)3, 0), Produces, Rally);
        Assert.Single(flags);
        Assert.Equal((40 + 1) * 64f, flags[0].From.X);
    }

    [Fact]
    public void The_setting_defaults_off_and_round_trips()
    {
        Assert.False(Settings.Default.ShowAllRallies);
        Assert.True(Settings.Parse((Settings.Default with { ShowAllRallies = true }).ToToml()).ShowAllRallies);
    }
}
