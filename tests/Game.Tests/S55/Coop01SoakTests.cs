// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Game.Lan;
using Rts.Game.Screens;
using Rts.Net;
using Rts.Net.Loopback;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Tests.S55;

/// <summary>C-04-01 (D-364): two peers on one slot of a skirmish play a few thousand ticks over the loopback network with no desync (virtual clock, iteration cap).</summary>
public sealed class Coop01SoakTests
{
    private static Command Build(byte player, ProductionCategory category) =>
        new(0, player, 0, CommandKind.Build, EntityId.None, EntityId.None, default, (int)category, 0);

    [Fact]
    public void Two_peers_on_one_slot_stay_in_sync_for_three_thousand_ticks()
    {
        string rulesDir = RulesLocator.FindRulesDir(AppContext.BaseDirectory) ?? throw new InvalidOperationException("data/rules not found");
        string folder = Path.Combine(Path.GetTempPath(), "rts_coop01_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var sessions = new LanSession[2];
        try
        {
            var net = new LoopbackNetwork(55) { LatencyMs = 20, JitterMs = 10, UnreliableLossPercent = 5 };
            INetTransport[] transports = { net.Host, net.AddClient() };
            var settings = new SkirmishSettings(
                new MapChoice(null, new MapGenParams(Biome.RustBelt, MapSize.Small, 2, 55)),
                new[]
                {
                    new SkirmishSlot(SlotKind.Human, Faction.Authority, SkirmishSettings.DefaultAiTier, 0, 0),
                    new SkirmishSlot(SlotKind.Ai, Faction.Authority, 3, 1, 1),
                },
                55);
            var peerSlots = new Dictionary<int, int> { [0] = 0, [1] = 0 };   // both peers command slot 0
            var names = new Dictionary<int, string> { [0] = "Hana", [1] = "Ivo" };
            var stepped = new List<(int Tick, Command Command)>[2];
            for (int peer = 0; peer < 2; peer++)
            {
                stepped[peer] = new List<(int, Command)>();
                var setup = new LanMatchSetup(transports[peer], peer == 0, peer, settings, peerSlots, Array.Empty<int>(), names, NetProtocol.DefaultDelay);
                string own = Path.Combine(folder, "peer" + peer);
                sessions[peer] = new LanSession(setup, rulesDir, new LanSessionOptions(null, Path.Combine(own, "lan_last.rpl"), Path.Combine(own, "desync")));
                int index = peer;
                sessions[peer].Stepped += (tick, bundle) => { foreach (Command c in bundle) stepped[index].Add((tick, c)); };
            }

            Assert.Equal(0, sessions[0].LocalPlayer);
            Assert.Equal(0, sessions[1].LocalPlayer);   // the co-commander commands the same player

            long now = 0;
            void Run(int tick)
            {
                sessions[0].Host!.EndTick = tick;
                for (int i = 0; i < 400_000 && !(sessions[0].Tick >= tick && sessions[1].Tick >= tick); i++)
                {
                    now += 10_000;
                    foreach (LanSession s in sessions) s.Update(now);
                }
                Assert.True(sessions[0].Tick >= tick && sessions[1].Tick >= tick, $"tick {tick} not reached (host {sessions[0].Tick}, co {sessions[1].Tick})");
            }

            Run(100);
            sessions[0].Source.Host.Issue(Build(0, ProductionCategory.Infantry));
            sessions[1].Source.Host.Issue(Build(0, ProductionCategory.Vehicle));
            Run(150);
            sessions[1].Source.Host.Issue(Build(0, ProductionCategory.Infantry));
            Run(3000);

            // both partners' orders ran, for player 0, on the same tick in both sims
            var ordered = stepped[0].Where(e => e.Command.Player == 0 && e.Command.Kind == CommandKind.Build).ToList();
            Assert.True(ordered.Count >= 3, $"only {ordered.Count} build orders ran");
            foreach ((int tick, Command command) in ordered) Assert.Contains(stepped[1], e => e.Tick == tick && e.Command == command);
            Assert.Equal(sessions[0].Source.Sim.ComputeStateHash(), sessions[1].Source.Sim.ComputeStateHash());
            Assert.True(sessions[0].HashesCompared > 50, $"only {sessions[0].HashesCompared} hashes compared");
            Assert.Equal(0, sessions[0].HashMismatches);
            Assert.Null(sessions[0].DesyncTick);
            Assert.Null(sessions[1].DesyncTick);
        }
        finally
        {
            foreach (LanSession? s in sessions) s?.Dispose();
            try { Directory.Delete(folder, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
