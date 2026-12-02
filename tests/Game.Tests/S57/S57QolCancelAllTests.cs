// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Ui.Sidebar;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S57;

/// <summary>S57 U-13 (cnc#22): a middle click on a cameo cancels every queued item of that type.</summary>
public sealed class S57QolCancelAllTests
{
    private static PlayerHud Hud(ProductionCategory category, int ready, params QueueItemView[] items) =>
        new(100, 0, 1000, 0, 0, new[] { new QueueView(category, items, ready) }, Array.Empty<(ProductionCategory, int)>(), false);

    private static BuildOption Opt(ProductionCategory c, int t) => new(c, t, true, QueueBlockReason.None, 100);

    [Fact]
    public void Every_item_of_the_type_is_cancelled_highest_position_first()
    {
        PlayerHud hud = Hud(ProductionCategory.Infantry, -1,
            new QueueItemView(3, 0, false), new QueueItemView(5, 0, false), new QueueItemView(3, 0, false), new QueueItemView(3, 0, false));
        IReadOnlyList<Command> all = SidebarCommands.CancelAll(0, hud, Opt(ProductionCategory.Infantry, 3));
        Assert.Equal(new[] { 3, 2, 0 }, all.Select(c => c.Arg2).ToArray());
        Assert.All(all, c => Assert.Equal(CommandKind.Cancel, c.Kind));
        Assert.All(all, c => Assert.Equal((int)ProductionCategory.Infantry, c.Arg));
    }

    [Fact]
    public void Other_types_stay_queued_and_an_empty_queue_gives_nothing()
    {
        PlayerHud hud = Hud(ProductionCategory.Vehicle, -1, new QueueItemView(2, 0, false), new QueueItemView(9, 0, false));
        Assert.Single(SidebarCommands.CancelAll(0, hud, Opt(ProductionCategory.Vehicle, 9)));
        Assert.Empty(SidebarCommands.CancelAll(0, hud, Opt(ProductionCategory.Vehicle, 4)));
        Assert.Empty(SidebarCommands.CancelAll(0, hud, Opt(ProductionCategory.Infantry, 2)));
    }

    [Fact]
    public void A_finished_structure_waiting_for_a_place_is_cancelled_too()
    {
        PlayerHud hud = Hud(ProductionCategory.Structure, 4, new QueueItemView(4, 0, false));
        IReadOnlyList<Command> all = SidebarCommands.CancelAll(0, hud, Opt(ProductionCategory.Structure, 4));
        Assert.Equal(2, all.Count);
        Assert.Equal(0, all[0].Arg2);
        Assert.Equal(Simulation.ReadyCancelPosition, all[1].Arg2);
    }
}
