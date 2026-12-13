// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Net;
using Rts.Net.Lockstep;
using Rts.Net.Loopback;
using Rts.Sim.Core;

namespace Net.Tests.Lockstep;

/// <summary>S63-LAN: a client the host dropped learns it, stops waiting (never for itself) and never waits forever. Loopback, virtual clock.</summary>
public sealed class LanDropNoticeTests
{
    /// <summary>A client's transport that swallows the first messages of chosen kinds, as if they were lost while the process was frozen.</summary>
    private sealed class Lossy : INetTransport
    {
        private readonly INetTransport _inner;
        public int SwallowPeerDropped;
        public int SwallowEmptyWaiting;
        public int Swallowed;

        public Lossy(INetTransport inner) => _inner = inner;
        public int LocalPeer => _inner.LocalPeer;
        public IReadOnlyList<int> Peers => _inner.Peers;
        public void Poll(long nowMicroseconds) => _inner.Poll(nowMicroseconds);
        public void Send(int peer, NetMessage message, bool reliable = true) => _inner.Send(peer, message, reliable);
        public void Broadcast(NetMessage message, bool reliable = true) => _inner.Broadcast(message, reliable);
        public bool TryGetEvent(out PeerEvent peerEvent) => _inner.TryGetEvent(out peerEvent);
        public int RoundTripMs(int peer) => _inner.RoundTripMs(peer);
        public void Dispose() => _inner.Dispose();

        public bool TryReceive(out int fromPeer, out NetMessage message)
        {
            while (_inner.TryReceive(out fromPeer, out message))
            {
                if (message is NetMessage.PeerDropped && SwallowPeerDropped > 0) { SwallowPeerDropped--; Swallowed++; continue; }
                if (message is NetMessage.Waiting { Peers.Length: 0 } && SwallowEmptyWaiting > 0) { SwallowEmptyWaiting--; Swallowed++; continue; }
                return true;
            }
            return false;
        }
    }

    private sealed class Rig
    {
        public readonly LoopbackNetwork Net = new(5);
        public readonly LockstepHost Host;
        public readonly LockstepClient[] Clients;
        public readonly Lossy[] Wires;
        public readonly bool[] Frozen;
        public readonly int[] Ticks;
        public int HostTick;
        public long Now;

        public Rig(int clients)
        {
            Host = new LockstepHost(Net.Host, 3, (_, _) => HostTick++);
            Clients = new LockstepClient[clients];
            Wires = new Lossy[clients];
            Frozen = new bool[clients];
            Ticks = new int[clients];
            for (int i = 0; i < clients; i++)
            {
                int k = i;
                Wires[i] = new Lossy(Net.AddClient());
                Clients[i] = new LockstepClient(Wires[i], 3, (_, _) => Ticks[k]++, t => (1UL, new ulong[] { 1UL }));
            }
            for (int i = 0; i < clients; i++) Host.SetSlot(i + 1, (byte)(i + 1));
        }

        public void Run(long microseconds, long stepUs = 10_000)
        {
            long end = Now + microseconds;
            while (Now < end)
            {
                Now += stepUs;
                Host.Update(Now);
                for (int i = 0; i < Clients.Length; i++) if (!Frozen[i]) Clients[i].Update(Now);
            }
        }
    }

    [Fact]
    public void A_client_never_lists_itself_in_its_waiting_peers()
    {
        var rig = new Rig(2);
        rig.Run(500_000);
        rig.Frozen[1] = true;   // client peer 2 stalls; the host's Waiting names it, and the host sends it to every client, the stalled one too
        rig.Run(3_000_000);
        Assert.Equal(new[] { 2 }, rig.Host.WaitingFor);
        Assert.Equal(new[] { 2 }, rig.Clients[0].Waiting.Peers);
        rig.Frozen[1] = false;
        rig.Clients[1].Update(rig.Now + 10_000);   // reads what queued up while it was frozen: Waiting [2], which is itself
        Assert.Empty(rig.Clients[1].Waiting.Peers);
        Assert.Equal(0, rig.Clients[1].Waiting.WaitedMs);
    }

    [Fact]
    public void A_dropped_client_that_missed_the_notice_is_told_again_when_it_talks()
    {
        var rig = new Rig(2);
        rig.Run(500_000);
        rig.Frozen[1] = true;
        rig.Run(NetProtocol.HostMayDropMs * 1000L + 1_000_000);
        Assert.True(rig.Host.CanDrop(2));
        rig.Wires[1].SwallowPeerDropped = 1;      // the first notice (and the Waiting-is-over message) never reach it
        rig.Wires[1].SwallowEmptyWaiting = 1;
        Assert.True(rig.Host.Drop(2, "dropped by the host"));
        rig.Run(200_000);
        Assert.True(rig.Host.IsDropped(2));
        rig.Frozen[1] = false;
        rig.Run(300_000);
        Assert.False(rig.Clients[1].DroppedSelf, "the first notice was lost; the repeat is rate limited to once a second");
        rig.Run(2_000_000);
        Assert.True(rig.Clients[1].DroppedSelf, "the host answers the dropped client's traffic with PeerDropped");
        Assert.Empty(rig.Clients[1].Waiting.Peers);
        Assert.Equal(new[] { 2 }, rig.Clients[1].DroppedPeers);
    }

    [Fact]
    public void The_host_repeats_the_drop_notice_at_most_once_a_second_and_the_client_stops_talking_once_told()
    {
        var rig = new Rig(1);
        var heard = new List<NetMessage.PeerDropped>();
        rig.Clients[0].PeerDropped += heard.Add;
        rig.Run(500_000);
        rig.Wires[0].SwallowPeerDropped = 1;
        Assert.True(rig.Host.Drop(1, "dropped by the host"));
        rig.Run(5_000_000);   // lost once, then one repeat; the client sends nothing more after it hears it
        Assert.True(rig.Clients[0].DroppedSelf);
        Assert.Single(heard);
        Assert.Equal(1, rig.Wires[0].Swallowed);
        Assert.Equal(1, heard[0].Peer);
        Assert.True(rig.Clients[0].DroppedSelf);
    }

    [Fact]
    public void A_client_that_hears_nothing_more_from_the_host_ends_at_host_lost_not_at_a_stale_waiting_list()
    {
        var rig = new Rig(2);
        rig.Run(500_000);
        rig.Frozen[0] = true;   // the host waits for client 1; client 2 is told so
        rig.Run(3_000_000);
        Assert.Equal(new[] { 1 }, rig.Clients[1].Waiting.Peers);
        rig.Net.Disconnect(2, "silence");   // the transport gives up on client 2: it hears nothing from the host any more
        rig.Run(100_000);
        Assert.True(rig.Clients[1].HostLost);
        Assert.Empty(rig.Clients[1].Waiting.Peers);
    }

    [Fact]
    public void The_notice_stops_the_waiting_overlay_on_the_dropped_client_even_when_the_waiting_message_comes_after_it()
    {
        var rig = new Rig(1);
        rig.Run(500_000);
        Assert.True(rig.Host.Drop(1, "dropped by the host"));
        rig.Run(200_000);
        Assert.True(rig.Clients[0].DroppedSelf);
        // a late Waiting that still names the client (or anyone) is ignored by a dropped client
        rig.Net.Host.Send(1, new NetMessage.Waiting(new[] { 1, 0 }, 4000));
        rig.Run(100_000);
        Assert.Empty(rig.Clients[0].Waiting.Peers);
    }
}
