// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Campaign;
using Rts.Game.Lan;
using Rts.Game.Lan.Lobby;
using Rts.Game.Screens;
using Rts.Game.Tests.M9;
using Rts.Scripting;

namespace Rts.Game.Tests.S55;

/// <summary>C-04-03 (D-364): the co-op mode of the LAN lobby: host-only choices from the host's co-op file, shown to the guest, and a start the guest builds from the blob.</summary>
public sealed class Coop03LobbyTests
{
    private static readonly string[] ThreeDone = ["auth_01", "auth_02", "auth_03"];

    private static (LobbyRig rig, Coop03Machines m, LobbyClient ann) CoopLobbyWithGuest(bool hostFileFull = true)
    {
        var m = new Coop03Machines();
        var rig = new LobbyRig();
        Coop03Machines.Done("authority", hostFileFull ? ThreeDone : [], hostFileFull ? ["auth_tank", "auth_turret"] : []).Save(m.CoopFile(0, "authority"));
        // the guest's own co-op file says something else entirely; nothing may read it for the start
        Coop03Machines.Done("authority", ["auth_01"], ["guest_only_tech"]).Save(m.CoopFile(1, "authority"));
        rig.Host.CoopContext = new CoopHostContext(Coop03Machines.DataDir, m.Coop(0));
        LobbyClient ann = rig.Join("Ann");
        rig.Pump();
        return (rig, m, ann);
    }

    [Fact]
    public void The_co_op_block_survives_the_lobby_codec_and_a_bad_one_is_refused()
    {
        LobbyData d = LobbyHost.Initial("Hosty", LobbyMap.Curated) with { AllowSharedSlots = true, Coop = new CoopLobby("authority", "auth_01", 4) };
        LobbyData back = LobbyCodec.Decode(LobbyCodec.Encode(d));
        Assert.Equal(new CoopLobby("authority", "auth_01", 4), back.Coop);
        Assert.Equal(d, back);
        Assert.Equal(5, LobbyCodec.Version);
        Assert.Null(LobbyCodec.Decode(LobbyCodec.Encode(LobbyHost.Initial("Hosty", LobbyMap.Curated))).Coop);
        Assert.Throws<InvalidDataException>(() => LobbyCodec.Decode(LobbyCodec.Encode(d with { Coop = new CoopLobby("authority", "../x", 4) })));
        Assert.Throws<InvalidDataException>(() => LobbyCodec.Decode(LobbyCodec.Encode(d with { Coop = new CoopLobby("authority", "auth_01", 9) })));
        Assert.Throws<InvalidDataException>(() => LobbyCodec.Decode(LobbyCodec.Encode(d with { AllowSharedSlots = false })));   // a co-op lobby always shares its slot
    }

    [Fact]
    public void The_host_switches_to_co_op_and_the_guest_becomes_the_lieutenant_and_sees_the_choices()
    {
        var (rig, m, ann) = CoopLobbyWithGuest();
        using (m) using (rig)
        {
            Assert.Equal(1, rig.Host.Data.SlotOf(ann.LocalPeer));   // in a skirmish lobby Ann has her own slot
            Assert.True(rig.Host.SetCoopMode(true));
            rig.Pump();
            LobbyData d = rig.Host.Data;
            Assert.True(d.IsCoop);
            Assert.True(d.AllowSharedSlots);
            Assert.Equal(ann.LocalPeer, d.Slots[0].CoPeer);   // she moved in as co-commander
            Assert.All(d.Slots.Skip(1), s => Assert.Equal(SlotKind.Closed, s.Slot.Kind));
            Assert.Equal(d, ann.Data);   // the guest's lobby shows the same choices
            Assert.NotNull(ann.Data!.Coop);

            // only the host's co-op file lists the open missions: auth_01..03 completed, the first one still to play is picked
            IReadOnlyList<CoopMissionOption> open = CoopMissions.Options(m.Coop(0), Coop03Machines.DataDir, "authority");
            Assert.Equal(open.First(o => o.State == CampaignMissionState.Next).MissionId, d.Coop!.MissionId);
            Assert.Contains(open, o => o.MissionId == "auth_01" && o.State == CampaignMissionState.Completed);
            Assert.True(rig.Host.SetCoopMission("authority", "auth_02"));
            Assert.Equal(3, rig.Host.Data.Coop!.Tier);
            rig.Host.SetCoopTier(4);
            rig.Pump();
            Assert.Equal(new CoopLobby("authority", "auth_02", 4), ann.Data!.Coop);
            Assert.False(rig.Host.SetCoopMission("authority", "auth_09"));   // locked in the host's file
            Assert.Equal("auth_02", rig.Host.Data.Coop!.MissionId);

            // the controls the co-op lobby fixes: no map, no extra slots, shared slots stay on
            Assert.False(rig.Host.SetMap(LobbyMap.FromGenerated(new Rts.Data.MapGenParams(Rts.Data.Biome.RustBelt, Rts.Data.MapSize.Small, 2, 5))));
            rig.Host.SetSlotKind(1, SlotKind.Human);
            rig.Host.SetAllowSharedSlots(false);
            Assert.Equal(SlotKind.Closed, rig.Host.Data.Slots[1].Slot.Kind);
            Assert.True(rig.Host.Data.AllowSharedSlots);

            // a third joiner finds no place (two humans at most)
            LobbyClient bo = rig.Join("Bo");
            rig.Pump();
            Assert.Equal(LobbyClientState.Rejected, bo.State);

            // back to skirmish: the guest keeps a place of its own and the lobby is as before
            Assert.True(rig.Host.SetCoopMode(false));
            rig.Pump();
            Assert.False(rig.Host.Data.IsCoop);
            Assert.False(rig.Host.Data.AllowSharedSlots);
            Assert.Equal(SlotKind.Human, rig.Host.Data.Slots[1].Slot.Kind);
            Assert.Equal(LobbyClientState.InLobby, ann.State);
        }
    }

    [Fact]
    public void Co_op_mode_needs_an_open_mission()
    {
        var m = new Coop03Machines();
        using (m) using (var rig = new LobbyRig())
        {
            Assert.False(rig.Host.SetCoopMode(true));   // no context: not a co-op host
            rig.Host.CoopContext = new CoopHostContext(Coop03Machines.DataDir, m.Coop(0));
            Assert.True(rig.Host.SetCoopMode(true));    // an empty co-op file still opens auth_01
            Assert.Equal("auth_01", rig.Host.Data.Coop!.MissionId);
            Assert.Equal(CoopLobby.DefaultTier, rig.Host.Data.Coop.Tier);
        }
    }

    [Fact]
    public void The_host_lobby_builds_the_mission_setup_from_the_hosts_co_op_file_and_ignores_the_guests()
    {
        var (rig, m, ann) = CoopLobbyWithGuest();
        using (m) using (rig)
        {
            rig.Host.SetCoopMode(true);
            rig.Host.SetCoopMission("authority", "auth_01");
            rig.Host.SetCoopTier(4);
            rig.Pump();
            MissionSetupData? setup = rig.Host.PreviewCoop(out string? why);
            Assert.Null(why);
            Assert.NotNull(setup);
            Assert.Equal("auth_01", setup!.MissionId);
            Assert.Equal(4, setup.Tier);
            // S67 PT-77: auth_01 is already won in the host's file, so it starts with the tech it had on first play, not the later tech in the file
            Assert.DoesNotContain("auth_tank", setup.StartTech!);
            Assert.DoesNotContain("guest_only_tech", setup.StartTech!);
            Assert.Equal(0, setup.PeerSlots[0]);
            Assert.Equal(0, setup.PeerSlots[ann.LocalPeer]);   // both commanders on the mission's one human player
            Assert.Equal("Ann", setup.Names[ann.LocalPeer]);

            // the co-op file decides, not the solo one: a solo file with more progress changes nothing
            Coop03Machines.Done("authority", ThreeDone.Append("auth_05").ToArray(), ["solo_tech"]).Save(m.SoloFile(0, "authority"));
            MissionSetupData? again = rig.Host.PreviewCoop(out _);
            Assert.Equal(setup.StartTech, again!.StartTech);

            // Start sends the mission blob; the guest decodes it by its kind byte and builds the mission match
            LanMatchSetup? host = rig.Host.Start(out why);
            Assert.NotNull(host);
            Assert.True(host!.IsMission);
            rig.Pump();
            Assert.Equal(LobbyClientState.Started, ann.State);
            LanMatchSetup guest = ann.Setup!;
            Assert.True(guest.IsMission);
            Assert.False(guest.IsHost);
            Assert.Equal(ann.LocalPeer, guest.LocalPeer);
            Assert.Equal(host.Mission!.MissionId, guest.Mission!.MissionId);
            Assert.Equal(host.Mission.ScriptHash, guest.Mission.ScriptHash);
            Assert.Equal(host.Mission.Tier, guest.Mission.Tier);
            Assert.Equal(host.Mission.StartTech, guest.Mission.StartTech);
            Assert.Equal(host.Mission.PeerSlots.OrderBy(p => p.Key), guest.Mission.PeerSlots.OrderBy(p => p.Key));
        }
    }

    [Fact]
    public void A_choice_slot_lists_both_options_and_the_hosts_choices_travel_in_the_setup()
    {
        var m = new Coop03Machines();
        using (m) using (var rig = new LobbyRig())
        {
            // everything before the first choice slot (auth_08) is done in the host's file
            string[] done = ["auth_01", "auth_02", "auth_03", "auth_04", "auth_05", "auth_06", "auth_07"];
            Coop03Machines.Done("authority", done, ["auth_tank"]).Save(m.CoopFile(0, "authority"));
            CampaignService svc = m.Coop(0);
            IReadOnlyList<CoopMissionOption> options = CoopMissions.Options(svc, Coop03Machines.DataDir, "authority");
            Assert.Contains(options, o => o.MissionId == "auth_08" && o.IsChoice);
            Assert.Contains(options, o => o.MissionId == "auth_08b" && o.IsChoice);

            Coop03Machines.Done("authority", done.Append("auth_08b").ToArray(), ["auth_tank"], new Dictionary<string, string> { ["auth_08"] = "auth_08b" }).Save(m.CoopFile(0, "authority"));
            options = CoopMissions.Options(svc, Coop03Machines.DataDir, "authority");
            Assert.DoesNotContain(options, o => o.MissionId == "auth_08");   // decided: "not taken"
            Assert.Contains(options, o => o.MissionId == "auth_08b");

            rig.Host.CoopContext = new CoopHostContext(Coop03Machines.DataDir, svc);
            rig.Host.SetCoopMode(true);
            Assert.True(rig.Host.SetCoopMission("authority", "auth_09"));
            MissionSetupData setup = rig.Host.PreviewCoop(out _)!;
            Assert.Equal(new[] { "auth_08b" }, setup.Choices);
            Assert.Equal(setup, SetupCodec.DecodeMission(SetupCodec.Encode(setup)));
        }
    }

    [Fact]
    public void A_start_with_the_mission_missing_is_refused_with_a_reason_and_nobody_starts()
    {
        var (rig, m, ann) = CoopLobbyWithGuest();
        using (m) using (rig)
        {
            rig.Host.SetCoopMode(true);
            Coop03Machines.Done("authority", [], []).Save(m.CoopFile(0, "authority"));   // the file changed under the lobby: auth_04 is no longer open
            Assert.False(rig.Host.CanStart(out string? why));
            Assert.Contains("not open", why);
            Assert.Null(rig.Host.Start(out _));
            rig.Pump();
            Assert.Equal(LobbyClientState.InLobby, ann.State);
        }
    }
}
