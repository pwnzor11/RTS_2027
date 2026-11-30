// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Campaign;
using Rts.Game.Lan;
using Rts.Game.Menu;
using Rts.Game.Screens;
using Rts.Game.Tests.S18;
using Rts.Sim.Replay;

namespace Rts.Game.Tests.S55;

/// <summary>C-04-05 (D-364): a co-op mission match records a format-17 replay (tier, choices, start tech) that plays back headless without drift.</summary>
public sealed class Coop05ReplayTests
{
    private const int Ticks = 300;

    // the host's co-op file: auth_08 decided as option B, so the choices carry one entry, plus a campaign tech set
    private static CampaignProgress HostProgress() => new(CampaignProgress.CurrentVersion, "authority", ["auth_01", "auth_02", "auth_03"],
        new SortedDictionary<string, int>(StringComparer.Ordinal) { ["auth_01"] = 3, ["auth_02"] = 3, ["auth_03"] = 4 }, ["auth_tank", "auth_turret"],
        new SortedDictionary<string, string>(StringComparer.Ordinal) { ["auth_08"] = "auth_08b" });

    [Fact]
    public void A_co_op_mission_match_records_a_format_17_replay_that_plays_back_headless_without_drift()
    {
        using var h = new Coop02Harness("auth_09", 4, HostProgress());
        h.RunToTick(Ticks);
        ulong finalHash = h.HashOf(0);
        Assert.Equal(finalHash, h.HashOf(1));
        Assert.True(h.Host.SaveReplay());
        Assert.True(h.Guest.SaveReplay());
        string hostReplay = Path.Combine(h.Folder, "peer0", "lan_last.rpl");
        string guestReplay = Path.Combine(h.Folder, "peer1", "lan_last.rpl");

        foreach (string path in new[] { hostReplay, guestReplay })
        {
            ReplayData data;
            using (FileStream f = File.OpenRead(path)) data = ReplayReader.Read(f);
            Assert.NotNull(data.Mission);
            Assert.Equal("auth_09", data.Mission!.Id);
            Assert.Equal(4, data.Mission.Tier);
            Assert.Equal(["auth_08b"], data.Mission.Choices);
            Assert.Equal(h.Setup.StartTech, data.Mission.StartTech);   // the host's allow-list, on the guest's replay too
            Assert.NotNull(data.Mission.StartTech);
            Assert.Contains("auth_tank", data.Mission.StartTech!);

            ReplayPlayback play = ReplayPlaybackLoader.Open(path, Coop02Harness.RulesDir);
            Assert.Equal(4, play.Host!.DifficultyTier);
            Assert.Equal(["auth_08b"], play.Host.CampaignChoices);
            while (play.Sim.Tick < Ticks) play.StepOne();
            Assert.Equal(-1, play.DesyncTick);
            Assert.Equal(finalHash, play.Sim.ComputeStateHash());
            Assert.True(play.IsMissionReplay);
        }
    }

    [Fact]
    public void A_win_on_a_mission_whose_other_option_this_file_took_is_not_recorded_and_says_why()
    {
        using var h = new Coop02Harness("auth_08b", 3, HostProgress());   // the host's file has option B; the guest's has A
        h.RunToTick(200);
        CampaignTestKit.ForceWin(h.Host.MissionScript!, h.Host.Source.Sim);
        CampaignTestKit.ForceWin(h.Guest.MissionScript!, h.Guest.Source.Sim);

        string profile = Path.Combine(h.Folder, "guestprofile");
        var guestSvc = new CampaignService(Coop02Harness.DataDir, profile, new Rts.Game.Archive.ArchiveProgress(), Path.Combine(h.Folder, "guest_archive.toml"), coop: true);
        (HostProgress() with { Choices = new SortedDictionary<string, string>(StringComparer.Ordinal) { ["auth_08"] = "auth_08" } }).Save(guestSvc.ProgressPath("authority"));
        CampaignWinOutcome guest = CoopFlow.RecordWin(h.Guest, guestSvc, Path.Combine(h.Folder, "guest_medals.toml"), Rts.Game.Archive.ArchiveCatalog.Empty);
        Assert.False(guest.Saved);
        Assert.True(guest.OtherOption);
        Assert.False(guestSvc.Progress("authority").IsCompleted("auth_08b"));   // nothing was written
        Assert.Equal("This win is not recorded here: your co-op campaign took the other option at this slot.", CoopText.OtherOptionNotice);

        // the host's own file has no such conflict: its win is recorded normally
        var hostSvc = new CampaignService(Coop02Harness.DataDir, Path.Combine(h.Folder, "hostprofile"), new Rts.Game.Archive.ArchiveProgress(), Path.Combine(h.Folder, "host_archive.toml"), coop: true);
        HostProgress().Save(hostSvc.ProgressPath("authority"));
        CampaignWinOutcome host = CoopFlow.RecordWin(h.Host, hostSvc, Path.Combine(h.Folder, "host_medals.toml"), Rts.Game.Archive.ArchiveCatalog.Empty);
        Assert.True(host.Saved);
        Assert.False(host.OtherOption);
    }
}
