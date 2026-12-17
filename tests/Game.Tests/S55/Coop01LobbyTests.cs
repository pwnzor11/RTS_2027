// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Lan.Lobby;
using Rts.Game.Screens;
using Rts.Game.Tests.M9;
using Rts.Net;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S55;

/// <summary>C-04-01 (D-364): two humans share one lobby slot (co-commander): wire format, host rules, ready state, start.</summary>
public sealed class Coop01LobbyTests
{
    [Fact]
    public void The_new_fields_survive_a_codec_round_trip_and_the_protocol_is_version_2()
    {
        Assert.Equal(2, NetProtocol.Version);
        LobbyData d = LobbyHost.Initial("Hosty", LobbyMap.Curated);
        var slots = d.Slots.ToList();
        slots[0] = slots[0] with { CoPeer = 3, CoName = "Pia", CoReady = true };
        d = (d with { Slots = slots }) with { AllowSharedSlots = true };
        LobbyData back = LobbyCodec.Decode(LobbyCodec.Encode(d));
        Assert.True(back.AllowSharedSlots);
        Assert.Equal(3, back.Slots[0].CoPeer);
        Assert.Equal("Pia", back.Slots[0].CoName);
        Assert.True(back.Slots[0].CoReady);
        Assert.Equal(d, back);
        Assert.Equal(-1, back.Slots[1].CoPeer);
        Assert.False(LobbyCodec.Decode(LobbyCodec.Encode(LobbyHost.Initial("Hosty", LobbyMap.Curated))).AllowSharedSlots);
    }

    [Fact]
    public void A_co_commander_without_a_player_or_in_a_non_human_slot_is_refused_by_the_decoder()
    {
        LobbyData d = LobbyHost.Initial("Hosty", LobbyMap.Curated);
        var open = d.Slots.ToList();
        open[1] = open[1] with { CoPeer = 4, CoName = "X" };   // slot 1 is open: nobody to share with
        Assert.Throws<InvalidDataException>(() => LobbyCodec.Decode(LobbyCodec.Encode(d with { Slots = open })));
        var closed = d.Slots.ToList();
        closed[2] = closed[2] with { CoPeer = 4, CoName = "X" };
        Assert.Throws<InvalidDataException>(() => LobbyCodec.Decode(LobbyCodec.Encode(d with { Slots = closed })));
    }

    [Fact]
    public void The_join_as_co_commander_request_round_trips()
    {
        var c = new SlotChange(Faction.Directorate, 2, 1, 0, JoinAsCo: true);
        Assert.Equal(c, SlotChange.Decode(c.Encode()));
        Assert.Equal(new SlotChange(Faction.Authority, 0, 0), SlotChange.Decode(new SlotChange(Faction.Authority, 0, 0).Encode()));
        byte[] bad = new SlotChange(Faction.Authority, 0, 0, -1, true).Encode();
        Assert.Throws<InvalidDataException>(() => SlotChange.Decode(bad));
    }

    [Fact]
    public void The_host_refuses_a_co_commander_while_shared_slots_are_off()
    {
        using var rig = new LobbyRig();
        rig.Host.SetSlotKind(2, SlotKind.Closed);
        LobbyClient a = rig.Join("Ann");
        LobbyClient b = rig.Join("Bo");
        rig.Pump();
        Assert.Equal(LobbyClientState.InLobby, a.State);
        Assert.Equal(LobbyClientState.Rejected, b.State);   // full: no shared place
        a.RequestJoinAsCo(0);
        rig.Pump();
        Assert.Equal(1, rig.Host.Data.SlotOf(a.LocalPeer));
        Assert.False(rig.Host.Data.Slots[0].HasCo);
        Assert.False(rig.Host.Data.AllowSharedSlots);
    }

    private static (LobbyRig rig, LobbyClient ann, LobbyClient bo) Shared()
    {
        var rig = new LobbyRig();
        rig.Host.SetAllowSharedSlots(true);
        rig.Host.SetSlotKind(1, SlotKind.Ai);   // no open slot: the next joiner is a co-commander of the host
        LobbyClient ann = rig.Join("Ann");
        rig.Pump();
        return (rig, ann, null!);
    }

    [Fact]
    public void With_shared_slots_on_a_joiner_becomes_co_commander_and_both_peers_are_in_PeerSlots()
    {
        var (rig, ann, _) = Shared();
        using (rig)
        {
            Assert.Equal(LobbyClientState.InLobby, ann.State);
            LobbySlotState host = rig.Host.Data.Slots[0];
            Assert.Equal(0, host.Peer);
            Assert.Equal(ann.LocalPeer, host.CoPeer);
            Assert.Equal("Ann", host.CoName);
            Assert.True(ann.IsShared);
            Assert.Contains("+ Ann", LobbyText.SlotLine(host, 0, new[] { "T1", "T2", "T3", "T4" }, true));
            // PT-84: the joiner (Ann) is the lieutenant: "(you)" follows her name and the host's name is not marked
            string joinerView = LobbyText.SlotLine(host, 0, new[] { "T1", "T2", "T3", "T4" }, isLocal: false, coIsLocal: true);
            Assert.Contains("+ Ann (you)", joinerView);
            Assert.DoesNotContain("(host) (you)", joinerView);

            // both must be ready
            Assert.False(rig.Host.CanStart(out string? why));
            Assert.Contains("Ann", why);
            ann.SetReady(true);
            rig.Pump();
            SetupData? setup = rig.Host.Preview(out why);
            Assert.NotNull(setup);
            Assert.Equal(0, setup!.PeerSlots[0]);
            Assert.Equal(0, setup.PeerSlots[ann.LocalPeer]);
            Assert.Equal(2, setup.PeerSlots.Count);
            Assert.Equal("Ann", setup.Names[ann.LocalPeer]);
        }
    }

    [Fact]
    public void The_ready_flags_are_per_peer_and_every_peer_of_a_shared_slot_must_be_ready()
    {
        using var rig = new LobbyRig();
        rig.Host.SetAllowSharedSlots(true);
        LobbyClient ann = rig.Join("Ann");
        LobbyClient bo = rig.Join("Bo");   // no open slot is left (2 and 3 are closed): Bo shares the host's slot
        rig.Pump();
        Assert.Equal(LobbyClientState.InLobby, bo.State);
        Assert.Equal(bo.LocalPeer, rig.Host.Data.Slots[0].CoPeer);
        Assert.Equal(1, rig.Host.Data.SlotOf(ann.LocalPeer));
        // Bo's ready flag does not ready Ann
        bo.SetReady(true);
        rig.Pump();
        Assert.True(rig.Host.Data.Slots[0].CoReady);
        Assert.False(rig.Host.Data.Slots[1].Ready);
        Assert.False(rig.Host.CanStart(out string? why));
        Assert.Contains("Ann", why);
    }

    [Fact]
    public void Joining_as_co_commander_by_request_gives_up_the_own_slot()
    {
        using var rig = new LobbyRig();
        rig.Host.SetAllowSharedSlots(true);
        LobbyClient ann = rig.Join("Ann");
        rig.Pump();
        Assert.Equal(1, rig.Host.Data.SlotOf(ann.LocalPeer));
        ann.RequestJoinAsCo(0);
        rig.Pump();
        Assert.Equal(0, rig.Host.Data.SlotOf(ann.LocalPeer));
        Assert.True(rig.Host.Data.Slots[0].HasCo);
        Assert.True(rig.Host.Data.Slots[1].IsOpen);
        Assert.Equal(ann.LocalPeer, ann.Data!.Slots[0].CoPeer);
    }

    [Fact]
    public void Leaving_clears_the_co_commander_and_a_leaving_player_hands_the_slot_to_the_partner()
    {
        using var rig = new LobbyRig();
        rig.Host.SetAllowSharedSlots(true);
        rig.Host.SetSlotKind(2, SlotKind.Human);
        LobbyClient ann = rig.Join("Ann");
        LobbyClient bo = rig.Join("Bo");
        rig.Pump();
        Assert.Equal(LobbyClientState.InLobby, bo.State);
        Assert.Equal(1, rig.Host.Data.SlotOf(ann.LocalPeer));
        Assert.Equal(2, rig.Host.Data.SlotOf(bo.LocalPeer));
        bo.RequestJoinAsCo(1);   // Bo (slot 2) shares Ann's slot
        rig.Pump();
        Assert.Equal(1, rig.Host.Data.SlotOf(bo.LocalPeer));
        int boPeer = bo.LocalPeer, annPeer = ann.LocalPeer;
        Assert.Equal(boPeer, rig.Host.Data.Slots[1].CoPeer);

        rig.Host.Kick(boPeer);
        rig.Pump();
        Assert.False(rig.Host.Data.Slots[1].HasCo);
        Assert.Equal(annPeer, rig.Host.Data.Slots[1].Peer);

        bo = rig.Join("Cy");
        rig.Pump();
        bo.RequestJoinAsCo(1);
        rig.Pump();
        Assert.True(rig.Host.Data.Slots[1].HasCo);
        rig.Host.Kick(annPeer);   // the player leaves: the co-commander takes over the slot
        rig.Pump();
        Assert.Equal(bo.LocalPeer, rig.Host.Data.Slots[1].Peer);
        Assert.False(rig.Host.Data.Slots[1].HasCo);
        Assert.Equal("Cy", rig.Host.Data.Slots[1].Name);
    }

    [Fact]
    public void Turning_shared_slots_off_sends_the_co_commanders_away()
    {
        var (rig, ann, _) = Shared();
        using (rig)
        {
            rig.Host.SetAllowSharedSlots(false);
            rig.Pump();
            Assert.False(rig.Host.Data.Slots[0].HasCo);
            Assert.Equal(LobbyClientState.Disconnected, ann.State);
        }
    }
}
