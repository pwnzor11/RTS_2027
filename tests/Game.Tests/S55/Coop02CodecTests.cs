// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Lan;
using Rts.Game.Lan.Lobby;
using Rts.Game.Screens;
using Rts.Game.Tests.M9;
using Rts.Net.Loopback;

namespace Rts.Game.Tests.S55;

/// <summary>C-04-02: the mission variant of the Start setup blob (kind byte, round trip, strict decoding).</summary>
public class Coop02CodecTests
{
    private static MissionSetupData Sample(IReadOnlyList<string>? tech = null) => new(
        "authority", "auth_08b", 0x0123_4567_89ab_cdefUL, 4, ["auth_08b", "auth_11"], tech ?? ["auth_power", "auth_rifleman", "auth_tank"], 99UL,
        new Dictionary<int, int> { [0] = 0, [3] = 0 }, [5], new Dictionary<int, string> { [0] = "Hana", [3] = "Ivo", [5] = "Kit" }, 3);

    [Fact]
    public void Mission_setup_round_trips_with_tier_choices_tech_and_two_commanders_on_one_player()
    {
        MissionSetupData d = Sample();
        byte[] blob = SetupCodec.Encode(d);
        Assert.Equal(SetupCodec.KindMission, SetupCodec.KindOf(blob));
        MissionSetupData back = SetupCodec.DecodeMission(blob);
        Assert.Equal(d, back);
        Assert.Equal(4, back.Tier);
        Assert.Equal(new[] { "auth_08b", "auth_11" }, back.Choices);
        Assert.Equal(new[] { "auth_power", "auth_rifleman", "auth_tank" }, back.StartTech);
        Assert.Equal(0, back.PeerSlots[0]);
        Assert.Equal(0, back.PeerSlots[3]);
        Assert.Equal(d.ToReplayMission(), back.ToReplayMission());
    }

    [Fact]
    public void Null_start_tech_and_no_choices_round_trip()
    {
        MissionSetupData d = Sample() with { StartTech = null, Choices = [] };
        MissionSetupData back = SetupCodec.DecodeMission(SetupCodec.Encode(d));
        Assert.Null(back.StartTech);
        Assert.Empty(back.Choices);
        Assert.Equal(d, back);
    }

    [Fact]
    public void Skirmish_blob_starts_with_kind_zero_and_the_two_decoders_refuse_each_others_kind()
    {
        var skirmish = new SetupData(LobbyMap.Curated, SkirmishSettings.Default.Slots, 1UL, new Dictionary<int, int> { [0] = 0 },
            Array.Empty<int>(), new Dictionary<int, string> { [0] = "H" }, 3);
        byte[] s = SetupCodec.Encode(skirmish);
        byte[] m = SetupCodec.Encode(Sample());
        Assert.Equal(SetupCodec.KindSkirmish, SetupCodec.KindOf(s));
        Assert.Equal(1UL, SetupCodec.Decode(s).SimSeed);
        Assert.Throws<InvalidDataException>(() => SetupCodec.Decode(m));
        Assert.Throws<InvalidDataException>(() => SetupCodec.DecodeMission(s));
        Assert.Throws<InvalidDataException>(() => SetupCodec.KindOf([7, 1]));
    }

    [Fact]
    public void Commanders_on_different_players_too_many_commanders_or_unsafe_ids_are_refused()
    {
        var split = Sample() with { PeerSlots = new Dictionary<int, int> { [0] = 0, [3] = 1 } };
        Assert.Throws<InvalidDataException>(() => SetupCodec.DecodeMission(SetupCodec.Encode(split)));
        var three = Sample() with
        {
            PeerSlots = new Dictionary<int, int> { [0] = 0, [3] = 0, [4] = 0 },
            Names = new Dictionary<int, string> { [0] = "a", [3] = "b", [4] = "c", [5] = "d" },
        };
        Assert.Throws<ArgumentException>(() => SetupCodec.Encode(three));
        Assert.Throws<ArgumentException>(() => SetupCodec.Encode(Sample() with { MissionId = "../auth_01" }));
        Assert.Throws<ArgumentException>(() => SetupCodec.Encode(Sample() with { Tier = 6 }));
    }

    [Fact]
    public void Truncations_and_mutations_of_a_mission_blob_only_ever_throw_invalid_data()
    {
        byte[] good = SetupCodec.Encode(Sample());
        for (int len = 0; len < good.Length; len++)
            Assert.Throws<InvalidDataException>(() => SetupCodec.DecodeMission(good[..len]));
        var rng = new Random(2055);
        for (int i = 0; i < 3000; i++)
        {
            var b = (byte[])good.Clone();
            for (int k = rng.Next(1, 4); k > 0; k--) b[rng.Next(b.Length)] = (byte)rng.Next(256);
            try { SetupCodec.DecodeMission(b); } catch (InvalidDataException) { }
            try { SetupCodec.Decode(b); } catch (InvalidDataException) { }
        }
    }

    [Fact]
    public void A_mission_match_setup_carries_the_mission_and_its_peers()
    {
        var net = new LoopbackNetwork(1);
        LanMatchSetup m = Sample().ToMatch(net.Host, isHost: true, localPeer: 0);
        Assert.True(m.IsMission);
        Assert.Equal("auth_08b", m.Mission!.MissionId);
        Assert.Equal(2, m.PeerSlots.Count);
        Assert.Equal(new[] { 5 }, m.Spectators);
        Assert.Equal(3, m.CommandDelay);
        net.Host.Dispose();
    }

    [Fact]
    public void A_skirmish_start_with_two_peers_on_one_slot_decodes_but_a_peer_listed_twice_or_three_on_a_slot_does_not()
    {
        IReadOnlyList<SkirmishSlot> slots = SkirmishSettings.Default.Slots;
        var shared = new SetupData(LobbyMap.Curated, slots, 5UL, new Dictionary<int, int> { [0] = 0, [1] = 0 }, Array.Empty<int>(),
            new Dictionary<int, string> { [0] = "H", [1] = "A" }, 3);
        SetupData back = SetupCodec.Decode(SetupCodec.Encode(shared));
        Assert.Equal(0, back.PeerSlots[0]);
        Assert.Equal(0, back.PeerSlots[1]);

        var three = shared with
        {
            PeerSlots = new Dictionary<int, int> { [0] = 0, [1] = 0, [2] = 0 },
            Names = new Dictionary<int, string> { [0] = "H", [1] = "A", [2] = "B" },
        };
        Assert.Throws<InvalidDataException>(() => SetupCodec.Decode(SetupCodec.Encode(three)));

        // a peer listed twice: write the entry by hand (a dictionary cannot hold it)
        // tail after the second player entry: spectator count (1), name count (1), two names (peer I32, length, one byte) = 14 bytes;
        // the entry is (peer I32, slot U8), so its peer id's low byte sits 19 bytes from the end
        byte[] twice = SetupCodec.Encode(shared);
        Assert.Equal(1, twice[^19]);
        twice[^19] = 0;
        Assert.Throws<InvalidDataException>(() => SetupCodec.Decode(twice));
    }

    [Fact]
    public void The_guest_decodes_a_shared_slot_start_from_the_lobby()
    {
        using var rig = new LobbyRig();
        rig.Host.SetAllowSharedSlots(true);
        rig.Host.SetSlotKind(1, SlotKind.Ai);   // no open slot: the joiner shares the host's slot
        LobbyClient ann = rig.Join("Ann");
        rig.Pump();
        Assert.Equal(ann.LocalPeer, rig.Host.Data.Slots[0].CoPeer);
        ann.SetReady(true);
        rig.Pump();
        LanMatchSetup? host = rig.Host.Start(out string? why);
        Assert.True(host is not null, why);
        rig.Pump();
        Assert.Equal(LobbyClientState.Started, ann.State);
        LanMatchSetup guest = ann.Setup!;
        Assert.Equal(0, guest.PeerSlots[0]);
        Assert.Equal(0, guest.PeerSlots[ann.LocalPeer]);
        Assert.Equal(host!.Settings.SimSeed, guest.Settings.SimSeed);
    }
}
