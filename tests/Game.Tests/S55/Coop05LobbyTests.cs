// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Campaign;
using Rts.Game.Lan;
using Rts.Game.Lan.Lobby;
using Rts.Game.Screens;
using Rts.Game.Tests.M9;

namespace Rts.Game.Tests.S55;

/// <summary>C-04-05 (D-364, Q-111 b): C-03 choices in the co-op lobby: the host decides, the guest's preference travels to the host.</summary>
public sealed class Coop05LobbyTests
{
    private const string Slot = "auth_08", OptionB = "auth_08b";

    /// <summary>The host's co-op file with every mission before the slot won (so the slot is open), and the given choices.</summary>
    private static CampaignProgress HostFile(IDictionary<string, string>? choices = null)
    {
        string[] before = CampaignDef.Load(CampaignDef.PathOf(Coop03Machines.DataDir, "authority")).Missions.TakeWhile(x => x.Id != Slot).Select(x => x.Id).ToArray();
        return Coop03Machines.Done("authority", before, ["auth_tank"], choices);
    }

    private static (LobbyRig rig, Coop03Machines m, LobbyClient ann) CoopLobbyAtSlot(IDictionary<string, string>? choices = null, string pick = Slot)
    {
        var m = new Coop03Machines();
        var rig = new LobbyRig();
        HostFile(choices).Save(m.CoopFile(0, "authority"));
        rig.Host.CoopContext = new CoopHostContext(Coop03Machines.DataDir, m.Coop(0));
        LobbyClient ann = rig.Join("Ann");
        rig.Pump();
        Assert.True(rig.Host.SetCoopMode(true));
        Assert.True(rig.Host.SetCoopMission("authority", pick));
        rig.Pump();
        return (rig, m, ann);
    }

    [Fact]
    public void The_preference_survives_the_lobby_codec_and_the_slot_request_codec()
    {
        Assert.Equal(5, LobbyCodec.Version);
        LobbyData d = LobbyHost.Initial("Hosty", LobbyMap.Curated) with { AllowSharedSlots = true, Coop = new CoopLobby("authority", Slot, 4, OptionB, true) };
        LobbyData back = LobbyCodec.Decode(LobbyCodec.Encode(d));
        Assert.Equal(new CoopLobby("authority", Slot, 4, OptionB, true), back.Coop);
        Assert.Equal(d, back);
        // a preference on a slot that is not open, or an unsafe one, is refused
        Assert.Throws<InvalidDataException>(() => LobbyCodec.Decode(LobbyCodec.Encode(d with { Coop = new CoopLobby("authority", Slot, 4, OptionB, false) })));
        Assert.Throws<InvalidDataException>(() => LobbyCodec.Decode(LobbyCodec.Encode(d with { Coop = new CoopLobby("authority", Slot, 4, "../x", true) })));

        var change = new SlotChange(Rts.Sim.Rules.Faction.Authority, 1, 0, Prefer: OptionB);
        Assert.Equal(OptionB, SlotChange.Decode(change.Encode()).Prefer);
        Assert.Equal("", SlotChange.Decode((change with { Prefer = "" }).Encode()).Prefer);
        Assert.Null(SlotChange.Decode((change with { Prefer = null }).Encode()).Prefer);
    }

    [Fact]
    public void The_host_view_of_an_open_slot_shows_the_prompt_and_both_options_and_the_guests_preference()
    {
        var (rig, m, ann) = CoopLobbyAtSlot();
        using (m) using (rig)
        {
            CoopLobby coop = rig.Host.Data.Coop!;
            Assert.True(coop.ChoiceOpen);
            Assert.Equal("", coop.Prefer);
            ChoiceModel view = CoopChoiceView.Build(Coop03Machines.DataDir, coop)!;
            Assert.Equal(Slot, view.SlotId);
            Assert.True(view.Open);
            Assert.NotEmpty(view.Prompt);
            Assert.Equal([Slot, OptionB], view.Options.Select(o => o.Id));
            Assert.All(view.Options, o => Assert.True(o.CanStart));
            Assert.Null(CoopChoiceView.PreferredTitle(Coop03Machines.DataDir, coop));

            // the guest marks option B: it reaches the host's lobby and the guest's own lobby copy
            ann.SetPreference(OptionB);
            rig.Pump();
            Assert.Equal(OptionB, rig.Host.Data.Coop!.Prefer);
            Assert.Equal(OptionB, ann.Data!.Coop!.Prefer);
            string title = CoopChoiceView.PreferredTitle(Coop03Machines.DataDir, rig.Host.Data.Coop)!;
            Assert.Equal(view.Options[1].Title, title);
            Assert.Equal("Lieutenant prefers: " + title, CoopText.PrefersLine(title));
            Assert.Equal(Slot, rig.Host.Data.Coop.MissionId);   // the preference does not decide

            // the guest's view is the same model, built from the wire state alone
            ChoiceModel guestView = CoopChoiceView.Build(Coop03Machines.DataDir, ann.Data.Coop!)!;
            Assert.Equal(view.Options.Select(o => o.Text), guestView.Options.Select(o => o.Text));

            // toggling again clears it; a stranger's id and a request from the host's side do nothing
            ann.SetPreference("");
            rig.Pump();
            Assert.Equal("", rig.Host.Data.Coop!.Prefer);
            ann.SetPreference("auth_01");
            rig.Pump();
            Assert.Equal("", rig.Host.Data.Coop!.Prefer);
        }
    }

    [Fact]
    public void The_host_pick_decides_and_goes_into_the_mission_setup_choices()
    {
        var (rig, m, ann) = CoopLobbyAtSlot();
        using (m) using (rig)
        {
            ann.SetPreference(Slot);   // the guest wants A, the host takes B
            rig.Pump();
            Assert.True(rig.Host.SetCoopMission("authority", OptionB));
            rig.Pump();
            Assert.Equal(OptionB, ann.Data!.Coop!.MissionId);
            Assert.Equal(Slot, ann.Data.Coop.Prefer);   // still the same open slot: the mark stays
            MissionSetupData setup = rig.Host.PreviewCoop(out string? why)!;
            Assert.Null(why);
            Assert.Equal(OptionB, setup.MissionId);

            // once the host's file has the slot decided (here: option B won, as RecordWin writes it) the lobby shows the won option
            // and the other as not taken; the setup's Choices (Mission.Chose) carry the host's decided slots
            HostFile(new SortedDictionary<string, string>(StringComparer.Ordinal) { [Slot] = OptionB }).Save(m.CoopFile(0, "authority"));
            Assert.True(rig.Host.SetCoopMission("authority", OptionB));
            rig.Host.SetCoopMission("authority", "auth_07");   // leave the slot and come back: the state is read afresh
            Assert.True(rig.Host.SetCoopMission("authority", OptionB));
            rig.Pump();
            CoopLobby decided = ann.Data!.Coop!;
            Assert.False(decided.ChoiceOpen);
            Assert.Equal("", decided.Prefer);
            Assert.False(rig.Host.SetCoopMission("authority", Slot));   // the other option cannot be started any more
            Assert.Contains(OptionB, rig.Host.PreviewCoop(out _)!.Choices);
        }
    }

    [Fact]
    public void A_decided_slot_shows_the_won_option_and_not_taken_on_both_machines()
    {
        var (rig, m, ann) = CoopLobbyAtSlot(new SortedDictionary<string, string>(StringComparer.Ordinal) { [Slot] = OptionB }, OptionB);
        using (m) using (rig)
        {
            Assert.True(rig.Host.SetCoopMission("authority", OptionB));
            rig.Pump();
            foreach (CoopLobby coop in new[] { rig.Host.Data.Coop!, ann.Data!.Coop! })
            {
                Assert.False(coop.ChoiceOpen);
                ChoiceModel view = CoopChoiceView.Build(Coop03Machines.DataDir, coop)!;
                Assert.False(view.Open);
                Assert.Contains("[taken, completed]", view.Options[1].Text);
                Assert.EndsWith("[not taken]", view.Options[0].Text);
                Assert.False(view.Options[0].CanStart);
            }

            ann.SetPreference(Slot);   // nothing to prefer on a decided slot
            rig.Pump();
            Assert.Equal("", rig.Host.Data.Coop!.Prefer);
            Assert.Null(CoopChoiceView.Build(Coop03Machines.DataDir, new CoopLobby("authority", "auth_07", 3)));   // a plain mission has no choice view
        }
    }

    [Fact]
    public void A_preference_goes_when_the_guest_leaves_or_the_host_moves_to_another_slot()
    {
        var (rig, m, ann) = CoopLobbyAtSlot();
        using (m) using (rig)
        {
            ann.SetPreference(OptionB);
            rig.Pump();
            Assert.Equal(OptionB, rig.Host.Data.Coop!.Prefer);
            rig.Host.SetCoopMission("authority", "auth_07");
            rig.Pump();
            Assert.Equal("", rig.Host.Data.Coop!.Prefer);
            rig.Host.SetCoopMission("authority", Slot);
            ann.SetPreference(Slot);
            rig.Pump();
            Assert.Equal(Slot, rig.Host.Data.Coop!.Prefer);
            ann.Leave("bye");
            rig.Pump();
            Assert.Equal("", rig.Host.Data.Coop!.Prefer);
        }
    }

    [Fact]
    public void The_debrief_notice_for_a_guest_whose_file_took_the_other_option_says_so()
    {
        Assert.Equal("This win is not recorded here: your co-op campaign took the other option at this slot.", CoopText.OtherOptionNotice);
        Assert.DoesNotContain("disk", CoopText.OtherOptionNotice);
        Assert.Equal("Win not recorded", CoopText.OtherOptionTitle);

        // the flow marks it: a guest co-op file with the slot decided the other way cannot record the host's option
        using var m = new Coop03Machines();
        HostFile(new SortedDictionary<string, string>(StringComparer.Ordinal) { [Slot] = Slot }).Save(m.CoopFile(1, "authority"));
        CampaignService guest = m.Coop(1);
        Assert.Throws<InvalidOperationException>(() => guest.RecordWin("authority", OptionB, 3));
        CampaignProgress before = guest.Progress("authority");
        Assert.True(guest.Campaign("authority").SlotOf(OptionB) is { Alternative: not null } slot && before.ChoiceOf(slot.Id) is { } won && won != OptionB);
    }
}
