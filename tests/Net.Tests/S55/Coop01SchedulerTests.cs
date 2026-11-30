// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Net.Lockstep;
using Rts.Sim.Core;

namespace Net.Tests.S55;

/// <summary>C-04-01 (D-364): two peers share one player; a peer of another player cannot command it.</summary>
public sealed class Coop01SchedulerTests
{
    private static Command Cmd(byte player, int arg) =>
        new(0, player, 0, CommandKind.Stop, EntityId.None, EntityId.None, default, arg);

    [Fact]
    public void Both_peers_of_a_shared_player_have_their_commands_sealed_in_one_ordered_bundle()
    {
        var s = new TurnScheduler(2);
        s.SetSlot(0, 0);
        s.SetSlot(1, 0);   // the co-commander
        s.SetSlot(2, 1);
        Assert.True(s.Submit(0, Cmd(0, 10), 0));
        Assert.True(s.Submit(1, Cmd(0, 11), 0));
        Assert.True(s.Submit(2, Cmd(1, 12), 0));
        Assert.True(s.Submit(1, Cmd(0, 13), 0));
        Command[] bundle = s.Seal(2);
        Assert.Equal(new[] { 10, 11, 13, 12 }, bundle.Select(c => c.Arg).ToArray());
        Assert.Equal(new byte[] { 0, 0, 0, 1 }, bundle.Select(c => c.Player).ToArray());
        Assert.Equal(new ushort[] { 0, 1, 2, 0 }, bundle.Select(c => c.Sequence).ToArray());   // one sequence counter per player, not per peer
        Assert.Equal(0, s.Rejected);
    }

    [Fact]
    public void A_peer_mapped_to_another_player_cannot_command_the_shared_player()
    {
        var s = new TurnScheduler(2);
        s.SetSlot(0, 0);
        s.SetSlot(1, 0);
        s.SetSlot(2, 1);
        Assert.False(s.Submit(2, Cmd(0, 1), 0));
        Assert.Equal(1, s.Rejected);
        Assert.Empty(s.Seal(2));
        s.ClearSlot(1);   // the co-commander left: they can no longer command, the partner still can
        Assert.False(s.Submit(1, Cmd(0, 2), 3));
        Assert.True(s.Submit(0, Cmd(0, 3), 3));
    }
}
