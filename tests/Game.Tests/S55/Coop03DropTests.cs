// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Game.Campaign;
using Rts.Game.Lan;
using Rts.Game.Screens;
using Rts.Net;
using Rts.Net.Loopback;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S55;

/// <summary>C-04-03 (D-364, design 24 §3.8): a dropped co-commander leaves the slot to the partner that is still connected; no AI takes it.</summary>
public sealed class Coop03DropTests
{
    private static Command Build(byte player) =>
        new(0, player, 0, CommandKind.Build, EntityId.None, EntityId.None, default, (int)ProductionCategory.Infantry, 0);

    [Fact]
    public void A_dropped_co_commander_leaves_the_slot_to_its_partner_and_a_lone_dropped_player_still_gets_an_AI()
    {
        string rulesDir = Coop03Machines.RulesDir;
        string folder = Path.Combine(Path.GetTempPath(), "rts_coop03d_" + Guid.NewGuid().ToString("N"));
        var sessions = new LanSession[3];
        try
        {
            var net = new LoopbackNetwork(31);
            INetTransport[] transports = { net.Host, net.AddClient(), net.AddClient() };
            var settings = new SkirmishSettings(
                new MapChoice(null, new MapGenParams(Biome.RustBelt, MapSize.Small, 2, 31)),
                new[]
                {
                    new SkirmishSlot(SlotKind.Human, Faction.Authority, SkirmishSettings.DefaultAiTier, 0, 0),
                    new SkirmishSlot(SlotKind.Human, Faction.Directorate, SkirmishSettings.DefaultAiTier, 1, 1),
                },
                31);
            var peerSlots = new Dictionary<int, int> { [0] = 0, [1] = 0, [2] = 1 };   // peers 0 and 1 share slot 0; peer 2 has slot 1 alone
            var names = new Dictionary<int, string> { [0] = "Hana", [1] = "Ivo", [2] = "Kit" };
            var commands = new List<(int Tick, Command Command)>();
            for (int peer = 0; peer < 3; peer++)
            {
                var setup = new LanMatchSetup(transports[peer], peer == 0, peer, settings, peerSlots, Array.Empty<int>(), names, NetProtocol.DefaultDelay);
                string own = Path.Combine(folder, "peer" + peer);
                sessions[peer] = new LanSession(setup, rulesDir, new LanSessionOptions(null, Path.Combine(own, "lan_last.rpl"), Path.Combine(own, "desync")));
            }

            sessions[0].Stepped += (tick, bundle) => { foreach (Command c in bundle) commands.Add((tick, c)); };
            long now = 0;
            void Run(int tick)
            {
                sessions[0].Host!.EndTick = tick;
                for (int i = 0; i < 400_000 && !sessions.All(s => s.Tick >= tick); i++)
                {
                    now += 10_000;
                    foreach (LanSession s in sessions) s.Update(now);
                }

                Assert.True(sessions.All(s => s.Tick >= tick), $"tick {tick} not reached");
            }

            Run(200);
            Assert.True(sessions[0].Drop(1));   // the co-commander of slot 0 goes
            Run(210);
            int dropTick = sessions[0].Tick;
            Run(900);
            Assert.DoesNotContain(commands, e => e.Tick > dropTick + 5 && e.Command.Player == 0);   // no AI plays slot 0: its partner keeps it
            Assert.Contains(sessions[0].Chat, l => l.Text == LanText.PartnerLeft);
            Assert.DoesNotContain(sessions[0].Chat, l => l.Text.Contains("AI takes over", StringComparison.Ordinal));

            // the partner still commands the slot: its order is sealed and runs
            sessions[0].Source.Host.Issue(Build(0));
            Run(1000);
            Assert.Contains(commands, e => e.Tick > 900 && e.Command.Player == 0 && e.Command.Kind == CommandKind.Build);
            Assert.Equal(sessions[0].Source.Sim.ComputeStateHash(), sessions[2].Source.Sim.ComputeStateHash());

            // a player alone on its slot that drops is still taken over by an AI, as before
            Assert.True(sessions[0].Drop(2));
            Run(1020);
            int secondDrop = sessions[0].Tick;
            Run(1700);
            Assert.Contains(commands, e => e.Tick > secondDrop && e.Command.Player == 1);
            Assert.Contains(sessions[0].Chat, l => l.Text.Contains("Kit left; an AI takes over", StringComparison.Ordinal));
        }
        finally
        {
            foreach (LanSession? s in sessions) s?.Dispose();
            try { Directory.Delete(folder, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    [Fact]
    public void In_a_mission_a_dropped_guest_gets_the_notice_your_partner_has_left_and_the_host_plays_on()
    {
        using var h = new Coop02Harness("auth_01", 3, CampaignProgress.New("authority"), lossPercent: 0);
        h.RunToTick(150);
        Assert.True(h.Host.Drop(1));
        int at = h.Host.Tick;
        h.Host.Host!.EndTick = null;
        h.RunUntil(() => h.Host.Tick >= at + 300, 200_000);   // the host keeps stepping without waiting for the guest
        Assert.Contains(h.Host.Chat, l => l.Text == LanText.PartnerLeft);
        Assert.False(h.Host.IsOver);
        Assert.Equal(0, h.Host.LocalPlayer);

        // the host's own order still runs for the mission's human player
        int ran = 0;
        h.Host.Stepped += (_, bundle) => ran += bundle.Count(c => c.Player == 0 && c.Kind == CommandKind.Build);
        h.Host.Source.Host.Issue(Build(0));
        h.RunUntil(() => ran > 0, 100_000);
        Assert.True(ran > 0);
    }
}
