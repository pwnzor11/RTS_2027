// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Audio;
using Rts.Game.Campaign;
using Rts.Game.Input;
using Rts.Game.Lan;
using Rts.Game.Lan.Lobby;
using Rts.Game.Screens;
using Rts.Game.Tests.M9;
using Rts.Game.Tests.S18;
using Rts.Net;
using Rts.Scripting;

namespace Rts.Game.Tests.S55;

/// <summary>
/// C-04-03 (D-364): the co-op play flow on both machines, over the loopback network with a virtual clock: lobby start, the briefing with a
/// Ready per peer, the match, a forced win, and the win recorded in each machine's own co-op file with the debrief models.
/// </summary>
[Collection("UiStatics")]
public sealed class Coop03FlowTests
{
    private sealed class Dummy : IScreen
    {
        public bool BlocksUpdateBelow => true;
        public bool BlocksDrawBelow => true;
        public void Enter() { }
        public void Exit() { }
        public void Update(InputFrame input, GameTime t) { }
        public void Draw(SpriteBatch sb) { }
    }

    private static InputFrame NoInput() => new(new KeyboardState(), new KeyboardState(), new MouseState(), new MouseState());

    private static string OptionsFolder(Coop03Machines m, int machine) => Path.Combine(m.Root, "net" + machine);

    private static LanSessionOptions Options(Coop03Machines m, int machine) =>
        new(null, Path.Combine(OptionsFolder(m, machine), "lan_last.rpl"), Path.Combine(OptionsFolder(m, machine), "desync"));

    // Lobby: host in co-op mode with Ann as co-commander, then Start; returns both match setups.
    private static (LobbyRig rig, LanMatchSetup host, LanMatchSetup guest) StartedLobby(Coop03Machines m, string mission = "auth_01", int tier = 4)
    {
        var rig = new LobbyRig();
        Coop03Machines.Done("authority", [], ["auth_tank"]).Save(m.CoopFile(0, "authority"));   // a fresh co-op campaign: auth_01 is the first mission
        rig.Host.CoopContext = new CoopHostContext(Coop03Machines.DataDir, m.Coop(0));
        LobbyClient ann = rig.Join("Ann");
        rig.Pump();
        rig.Host.SetCoopMode(true);
        rig.Host.SetCoopMission("authority", mission);
        rig.Host.SetCoopTier(tier);
        rig.Pump();
        LanMatchSetup? host = rig.Host.Start(out string? why);
        Assert.True(host is not null, why);
        rig.Pump();
        Assert.Equal(LobbyClientState.Started, ann.State);
        return (rig, host!, ann.Setup!);
    }

    private static void RunBriefings(CoopBriefing[] briefings, ref long now, Func<bool> until, int maxIterations = 20_000)
    {
        for (int i = 0; i < maxIterations && !until(); i++)
        {
            now += 10_000;
            foreach (CoopBriefing b in briefings) b.Poll(now);
        }

        Assert.True(until(), "the briefing did not reach the expected state");
    }

    [Fact]
    public void Both_machines_brief_press_ready_and_the_host_starts_only_when_both_are_ready()
    {
        using var m = new Coop03Machines();
        var (rig, host, guest) = StartedLobby(m);
        using (rig)
        {
            var hb = new CoopBriefing(host);
            var gb = new CoopBriefing(guest);
            CoopBriefing[] both = [hb, gb];
            long now = 1_000_000_000;
            Assert.Equal(new[] { 0, 1 }, hb.Commanders.Select(c => c.Peer).ToArray());

            hb.SetReady(true);   // the host is ready first: it still waits for the guest
            long until = now + 5_000_000;
            RunBriefings(both, ref now, () => now > until, 100_000);
            Assert.False(hb.Go);
            Assert.False(gb.Go);
            Assert.Contains("Ann", CoopText.StatusLine(hb));

            gb.SetReady(true);
            RunBriefings(both, ref now, () => hb.Go && gb.Go);
            Assert.Null(hb.Ended);
            Assert.Null(gb.Ended);
            Assert.True(gb.Commanders.All(c => c.Present));
        }
    }

    [Fact]
    public void A_guest_that_leaves_in_the_briefing_is_not_waited_for_and_a_host_that_leaves_ends_the_guests_briefing()
    {
        using var m = new Coop03Machines();
        var (rig, host, guest) = StartedLobby(m);
        using (rig)
        {
            var hb = new CoopBriefing(host);
            var gb = new CoopBriefing(guest);
            long now = 1_000_000_000;
            hb.SetReady(true);
            LanMatch.Abandon(guest);   // the guest leaves (Esc on its briefing)
            RunBriefings([hb, gb], ref now, () => hb.Go);
            Assert.True(hb.PartnerLeft);
            Assert.Equal(LanText.PartnerLeft, CoopText.StatusLine(hb));
            Assert.DoesNotContain(1, hb.MatchSetup.PeerSlots.Keys);   // the match starts with the host alone
        }

        using var m2 = new Coop03Machines();
        var (rig2, host2, guest2) = StartedLobby(m2);
        using (rig2)
        {
            var hb = new CoopBriefing(host2);
            var gb = new CoopBriefing(guest2);
            long now = 1_000_000_000;
            LanMatch.Abandon(host2);   // the host closes its game
            RunBriefings([hb, gb], ref now, () => gb.Ended is not null);
            Assert.False(gb.Go);
        }
    }

    [Fact]
    public void The_briefing_screen_shows_the_hosts_tier_and_hands_over_to_the_match_when_the_host_starts()
    {
        using var m = new Coop03Machines();
        var (rig, host, guest) = StartedLobby(m, tier: 4);
        using (rig)
        {
            long clock = 2_000_000_000;
            var stack = new ScreenStack();
            var s = new GameServices(null!, null!, null!, Coop03Machines.RulesDir, NullAudio.Instance, new Settings(), stack, () => { })
            {
                ViewportOverride = () => new Viewport(0, 0, 1280, 720),
                SaveRoot = Path.Combine(m.Root, "saves"),
                NetMicros = () => clock,
            };
            var built = new List<LanMatchSetup>();
            IScreen Factory(GameServices gs, LanMatchSetup setup) { built.Add(setup); return new Dummy(); }
            var hostCoop = new CoopBriefing(host);
            var guestCoop = new CoopBriefing(guest);
            var hostScreen = new BriefingScreen(s, hostCoop, Factory);
            var guestScreen = new BriefingScreen(s, guestCoop, Factory);
            Assert.Equal(4, hostScreen.Model.Tier);
            Assert.Equal(4, guestScreen.Model.Tier);   // the guest sees the host's tier, from the blob
            Assert.Equal(hostScreen.Model.Title, guestScreen.Model.Title);
            Assert.Contains("chosen by the host", CoopText.TierLine(guestScreen.Model.TierName));
            stack.Push(new Dummy());
            stack.Push(hostScreen);   // no graphics device: Enter would load the still, which the headless test does not need

            hostCoop.SetReady(true);
            guestCoop.SetReady(true);
            for (int i = 0; i < 2_000 && built.Count == 0; i++)
            {
                clock += 10_000;
                guestCoop.Poll(clock);   // the guest's screen is not on the stack; its wait is pumped directly
                stack.Update(NoInput(), new GameTime(TimeSpan.FromSeconds(i), TimeSpan.FromMilliseconds(16)));
            }

            for (int i = 0; i < 2_000 && !guestCoop.Go; i++) { clock += 10_000; guestCoop.Poll(clock); }
            Assert.Single(built);
            Assert.True(built[0].IsHost);
            Assert.True(built[0].IsMission);
            Assert.True(guestCoop.Go);
        }
    }

    [Fact]
    public void A_two_peer_co_op_mission_starts_plays_and_a_forced_win_is_recorded_in_both_peers_co_op_files_only()
    {
        using var m = new Coop03Machines();
        var (rig, hostSetup, guestSetup) = StartedLobby(m, "auth_01", 4);
        using (rig)
        {
            var hb = new CoopBriefing(hostSetup);
            var gb = new CoopBriefing(guestSetup);
            long now = 1_000_000_000;
            hb.SetReady(true);
            gb.SetReady(true);
            RunBriefings([hb, gb], ref now, () => hb.Go && gb.Go);

            // both create their matches; the guest builds the mission from the blob only (its own co-op file lists just auth_01)
            using var host = new LanSession(hb.MatchSetup, Coop03Machines.RulesDir, Options(m, 0));
            using var guest = new LanSession(gb.MatchSetup, Coop03Machines.RulesDir, Options(m, 1));
            LanSession[] sessions = [host, guest];
            Assert.True(host.IsMission && guest.IsMission);
            Assert.Equal("auth_01", guest.MissionId);
            Assert.Equal(4, guest.MissionScript!.DifficultyTier);
            void Run(int tick)
            {
                host.Host!.EndTick = tick;
                for (int i = 0; i < 400_000 && !sessions.All(x => x.Tick >= tick); i++)
                {
                    now += 10_000;
                    foreach (LanSession x in sessions) x.Update(now);
                }

                Assert.True(sessions.All(x => x.Tick >= tick), $"tick {tick} not reached (host {host.Tick}, guest {guest.Tick})");
            }

            Run(300);
            Assert.Equal(host.Source.Sim.ComputeStateHash(), guest.Source.Sim.ComputeStateHash());
            Assert.Equal(0, host.HashMismatches);
            Assert.False(host.IsOver);
            Assert.False(guest.IsOver);
            Assert.NotEmpty(guest.MissionScript.VisibleObjectives);   // the objectives panel has content on the guest too

            // the script wins on both peers at the same tick
            CampaignTestKit.ForceWin(host.MissionScript!, host.Source.Sim);
            CampaignTestKit.ForceWin(guest.MissionScript!, guest.Source.Sim);
            Assert.True(host.IsOver && host.LocalWon);
            Assert.True(guest.IsOver && guest.LocalWon);

            // each machine records the win in its own co-op file, with its own profile, and shows its own debrief
            var wins = new CampaignWinOutcome[2];
            for (int peer = 0; peer < 2; peer++)
                wins[peer] = CoopFlow.RecordWin(sessions[peer], m.Coop(peer), m.MedalsOf(peer), Rts.Game.Archive.ArchiveCatalog.Empty);
            foreach (int peer in new[] { 0, 1 })
            {
                CampaignProgress coop = m.Coop(peer).Progress("authority");
                Assert.True(coop.IsCompleted("auth_01"), $"machine {peer}");
                Assert.Equal(4, coop.Difficulty["auth_01"]);
                Assert.True(wins[peer].Saved);
                Assert.Equal(4, wins[peer].Model.Tier);
                Assert.Equal(new[] { "auth_01" }, coop.Completed);
                Assert.True(File.Exists(m.CoopFile(peer, "authority")));
                Assert.False(File.Exists(m.SoloFile(peer, "authority")), "a co-op win must not create the solo file");
                Assert.False(m.Solo(peer).Progress("authority").IsCompleted("auth_01"));
            }

            Assert.Equal(wins[0].Model.Seconds, wins[1].Model.Seconds);   // the same run
            Assert.Equal(wins[0].Model.Lines(), wins[1].Model.Lines());
            Assert.Equal(wins[0].Model.Title, wins[1].Model.Title);
            Assert.True(File.Exists(m.MedalsOf(0)) && File.Exists(m.MedalsOf(1)));   // medals per machine, as for a solo win
            // what the mission unlocks reached both co-op files alike
            MissionDef def = MissionLoader.Load(MissionLoader.FolderOf(Coop03Machines.DataDir, "auth_01"));
            foreach (int peer in new[] { 0, 1 })
                foreach (string id in def.UnlocksOnWin) Assert.Contains(id, m.Coop(peer).Progress("authority").TechSet);
        }
    }
}
