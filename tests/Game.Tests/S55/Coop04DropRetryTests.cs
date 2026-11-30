// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Reflection;
using Rts.Game.Archive;
using Rts.Game.Campaign;
using Rts.Game.Lan;
using Rts.Game.Lan.Lobby;
using Rts.Game.Menu;
using Rts.Game.Sandbox;
using Rts.Game.Saves;
using Rts.Game.Screens;
using Rts.Game.Tests.S18;
using Rts.Net;
using Rts.Scripting;

namespace Rts.Game.Tests.S55;

/// <summary>
/// C-04-04 (D-364, design 24 §3.8, §3.9): the co-op host leaves mid-mission and the guest gets "Continue alone" (a solo mission save with co-op
/// linkage; a win goes to the guest's co-op file only); after a co-op loss the host's Retry restarts both peers into the briefing. Loopback,
/// virtual clock, iteration caps (T-12).
/// </summary>
public sealed class Coop04DropRetryTests
{
    private static CampaignProgress Fresh() => Coop03Machines.Done("authority", [], ["auth_tank"]);

    private static void End(MissionHost host, bool won)
    {
        MethodInfo end = typeof(MissionHost).GetMethod("EndMission", BindingFlags.NonPublic | BindingFlags.Instance)!;
        end.Invoke(host, new object[] { 0, won });
    }

    private static (List<string> Lines, List<string> Buttons) Describe(LanSession s)
    {
        var lines = new List<string>();
        var buttons = new List<(string Label, LanOverlayAction Action)>();
        LanOverlay.Describe(s, lines, buttons);
        return (lines, buttons.Select(b => b.Label).ToList());
    }

    [Fact]
    public void Host_leaves_the_guest_is_offered_Continue_alone_and_the_save_loads_as_a_co_op_mission_whose_win_goes_to_the_co_op_file()
    {
        using var m = new Coop03Machines();
        using var h = new Coop02Harness("auth_01", 4, Fresh(), lossPercent: 0);
        h.RunToTick(300);
        Assert.Equal(h.HashOf(0), h.HashOf(1));

        LanSession guest = h.Guest;
        h.Host.Dispose();   // the host leaves (a Bye; a pulled cable ends the same way)
        for (int i = 0; i < 400_000 && !guest.HostGone; i++) { h.Now += 10_000; guest.Update(h.Now); }
        Assert.True(guest.HostGone);
        (List<string> lines, List<string> buttons) = Describe(guest);
        Assert.Equal(new[] { CoopText.CommanderLeft }, lines);
        Assert.Equal(new[] { CoopText.ContinueAlone, CoopText.Leave }, buttons);

        int tick = guest.Tick;
        ulong hash = h.HashOf(1);
        var catalog = new SaveCatalog(Path.Combine(m.Root, "saves"));
        string path = guest.WriteContinueSave(catalog);
        LoadedGame loaded = GameLoader.Load(path, Coop02Harness.RulesDir);
        Assert.Equal(SaveMode.Mission, loaded.Header.Mode);
        Assert.True(loaded.Header.Coop);
        Assert.Equal("auth_01", loaded.Header.MissionId);
        Assert.Equal(tick, loaded.Sim.Tick);
        Assert.Equal(hash, loaded.Sim.ComputeStateHash());

        // it plays on as a normal single-player mission
        var source = new Rts.Game.Sandbox.SimSnapshotSource(loaded) { Local = loaded.Header.LocalPlayer };
        source.StepTicks(120);
        Assert.Equal(tick + 120, source.Tick);

        // a win after continuing alone is recorded in the guest's co-op file, never its solo file
        MissionGame game = MissionGame.FromSave(loaded);
        CampaignService coop = m.Coop(1);
        Assert.NotNull(coop.CampaignMissionOf(game.Host));
        CampaignTestKit.ForceWin(game.Host, game.Sim);
        CampaignWinOutcome? win = CoopFlow.RecordContinuedWin(coop, game, m.MedalsOf(1), ArchiveCatalog.Empty);
        Assert.NotNull(win);
        Assert.True(win!.Saved);
        Assert.True(m.Coop(1).Progress("authority").IsCompleted("auth_01"));
        Assert.Equal(4, m.Coop(1).Progress("authority").Difficulty["auth_01"]);
        Assert.True(File.Exists(m.CoopFile(1, "authority")));
        Assert.False(File.Exists(m.SoloFile(1, "authority")), "the solo file must not be written");
        Assert.False(m.Solo(1).Progress("authority").IsCompleted("auth_01"));
        Assert.Throws<ArgumentException>(() => CoopFlow.RecordContinuedWin(m.Solo(1), game, m.MedalsOf(1), ArchiveCatalog.Empty));
    }

    [Fact]
    public void A_mission_host_leaving_never_says_against_AI()
    {
        using var h = new Coop02Harness("auth_01", 4, Fresh(), lossPercent: 0);
        h.RunToTick(100);
        h.Host.Dispose();
        for (int i = 0; i < 400_000 && !h.Guest.HostGone; i++) { h.Now += 10_000; h.Guest.Update(h.Now); }
        Assert.Contains(CoopText.ContinueAlone, Describe(h.Guest).Buttons);   // a mission never says "against AI"
        Assert.DoesNotContain(LanText.ContinueAgainstAi, Describe(h.Guest).Buttons);
    }

    [Fact]
    public void Save_header_round_trips_the_co_op_flag_and_older_versions_read_it_as_false()
    {
        GameSaveHeader h = new() { Mode = SaveMode.Mission, MissionId = "auth_01", MapId = "file:x", MapName = "x", Coop = true };
        GameSaveHeader Round(GameSaveHeader x, int version)
        {
            using var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true)) (x with { Version = version }).Write(w);
            ms.Position = 0;
            using var r = new BinaryReader(ms);
            return GameSaveHeader.Read(r, version);
        }

        Assert.Equal(11, GameSaveHeader.CurrentVersion);
        Assert.True(Round(h, GameSaveHeader.CurrentVersion).Coop);
        Assert.False(Round(h with { Coop = false }, GameSaveHeader.CurrentVersion).Coop);
        Assert.False(Round(h, 10).Coop);   // version 10 has no such byte
        GameSaveHeader skirmish = Round(new GameSaveHeader { Mode = SaveMode.Skirmish, Coop = true }, GameSaveHeader.CurrentVersion);
        Assert.False(skirmish.Coop);   // only a mission save carries it
    }

    [Fact]
    public void After_a_loss_the_host_retries_and_both_peers_go_back_to_the_briefing_of_the_same_mission()
    {
        using var m = new Coop03Machines();
        using var h = new Coop02Harness("auth_01", 4, Fresh(), lossPercent: 0);
        h.RunToTick(300);
        Assert.False(h.Host.CanRetry);   // not before the mission is over
        End(h.Host.MissionScript!, false);
        End(h.Guest.MissionScript!, false);
        Assert.True(h.Host.IsOver && !h.Host.LocalWon);
        Assert.True(h.Host.CanRetry);
        Assert.False(h.Guest.CanRetry);   // host only
        Assert.Throws<InvalidOperationException>(() => h.Guest.Retry());

        LanMatchSetup hostNext = h.Host.Retry();
        Assert.True(hostNext.IsHost && hostNext.IsMission);
        Assert.Equal(h.Setup, hostNext.Mission);   // the same setup, no new seed
        Assert.False(h.Host.CanRetry);   // the old session is finished

        LanMatchSetup? guestNext = null;
        for (int i = 0; i < 400_000 && guestNext is null; i++)
        {
            h.Now += 10_000;
            h.Guest.Update(h.Now);
            if (h.Guest.RetryOffer is not null) guestNext = h.Guest.AcceptRetry();
        }

        Assert.NotNull(guestNext);
        Assert.False(guestNext!.IsHost);
        Assert.Equal(h.Setup, guestNext.Mission);

        var hb = new CoopBriefing(hostNext);
        var gb = new CoopBriefing(guestNext);
        long now = h.Now;
        void Pump(Func<bool> until)
        {
            for (int i = 0; i < 100_000 && !until(); i++) { now += 10_000; hb.Poll(now); gb.Poll(now); }
            Assert.True(until(), "the briefings did not reach the expected state");
        }

        hb.SetReady(true);
        Pump(() => now > h.Now + 2_000_000);
        Assert.False(hb.Go);   // the guest sees the briefing again and must press Ready
        gb.SetReady(true);
        Pump(() => hb.Go && gb.Go);
        Assert.Null(gb.Ended);

        // and the restarted match plays: fresh sessions over the same transports, tick 0 again
        using var host2 = new LanSession(hb.MatchSetup, Coop02Harness.RulesDir, new LanSessionOptions(null, Path.Combine(m.Root, "r0", "lan_last.rpl"), Path.Combine(m.Root, "r0", "d")));
        using var guest2 = new LanSession(gb.MatchSetup, Coop02Harness.RulesDir, new LanSessionOptions(null, Path.Combine(m.Root, "r1", "lan_last.rpl"), Path.Combine(m.Root, "r1", "d")));
        host2.Host!.EndTick = 200;
        for (int i = 0; i < 400_000 && !(host2.Tick >= 200 && guest2.Tick >= 200); i++) { now += 10_000; host2.Update(now); guest2.Update(now); }
        Assert.True(host2.Tick >= 200 && guest2.Tick >= 200);
        Assert.Equal(host2.Source.Sim.ComputeStateHash(), guest2.Source.Sim.ComputeStateHash());
        Assert.False(host2.IsOver);
    }

    [Fact]
    public void A_restart_offer_is_ignored_while_the_mission_is_still_running()
    {
        using var h = new Coop02Harness("auth_01", 4, Fresh(), lossPercent: 0);
        h.RunToTick(100);
        Assert.Throws<InvalidOperationException>(() => h.Host.Retry());
        for (int i = 0; i < 2000; i++) h.Advance();
        Assert.Null(h.Guest.RetryOffer);
    }
}
