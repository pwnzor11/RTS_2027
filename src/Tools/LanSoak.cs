// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Net;
using Rts.AI;
using Rts.Data;
using Rts.Net;
using Rts.Net.Lockstep;
using Rts.Net.Loopback;
using Rts.Net.Udp;
using Rts.Scripting;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace Rts.Tools;

/// <summary>Settings of one `lan soak` run.</summary>
internal sealed record LanSoakOptions(int Players, int Ticks, int LatencyMs, int JitterMs, int LossPercent, ulong Seed, int Delay, int Tier,
    bool Udp);

/// <summary>What a `lan soak` run found.</summary>
internal sealed record LanSoakResult(int HashesCompared, int Desyncs, int Unchecked, bool AllAgree, bool ReplayMatches, bool Finished,
    ulong FinalHash, int Bundles, int Commands, int Rejected);

/// <summary>C-04-02: settings of one `lan soak --mission` run (the shared LAN options plus the mission, its tier and C-03 choices).</summary>
internal sealed record LanMissionSoakOptions(LanSoakOptions Lan, string MissionId, int MissionTier, IReadOnlyList<string> Choices);

/// <summary>C-04-02: what a `lan soak --mission` run found. <see cref="Skipped"/> names why the AI cannot play the mission (then nothing else counts).</summary>
internal sealed record LanMissionSoakResult(LanSoakResult? Lan, string? Skipped, string Outcome, int OutcomeTick, int GuestOrders,
    int StartTechCount, int OutsideAllowList, int Player0Commands);

/// <summary>
/// M9-03: a whole LAN match in one process. The host and players-1 clients each build the same Simulation (the `ai match` map for two
/// players, the biome generator's small map for three or four; real rules; skirmish start), the host runs one tiered AI per slot, and
/// the lockstep layer carries everything over a transport with injected latency, jitter and loss. Driven by a virtual clock in 10 ms
/// steps, so a run is repeatable. Afterwards every peer's final hash and a replay of the host's bundle stream are compared.
/// </summary>
internal static class LanSoak
{
    private const long StepMicroseconds = 10_000;

    /// <summary>Plays the soak. Null when the UDP handshake does not finish.</summary>
    public static LanSoakResult? Run(LanSoakOptions o, SimRules rules, ulong rulesHash, IReadOnlyList<DifficultyProfile> tiers)
    {
        int clients = o.Players - 1;
        (INetTransport host, INetTransport[] peers)? transports = o.Udp ? CreateUdp(clients, rulesHash) : CreateLoopback(o, clients);
        if (transports is null) return null;
        (INetTransport hostTransport, INetTransport[] clientTransports) = transports.Value;

        MapData map = BuildMap(o.Players, o.Seed);
        Simulation hostSim = BuildSim(map, rules, rulesHash, o);
        var clientSims = new Simulation[clients];
        for (int i = 0; i < clients; i++) clientSims[i] = BuildSim(map, rules, rulesHash, o);

        DifficultyProfile tier = tiers[o.Tier - 1];
        var driver = new AiDriver(o.Seed);
        for (int p = 0; p < o.Players; p++)
        {
            if (!AiRegistry.TryCreate(AiRegistry.TieredId, tier, out IAiPlayer? ai)) throw new InvalidOperationException("tiered AI missing");
            driver.Add((byte)p, ai, tier);
        }

        var bundles = new List<NetMessage.TurnBundle>();
        var host = new LockstepHost(hostTransport, o.Delay, (_, b) => hostSim.Step(b))
        {
            EndTick = o.Ticks,
            CollectAi = (_, list) => driver.Collect(hostSim, list),
            HashAt = t =>
            {
                foreach ((int Tick, ulong Hash) h in hostSim.RecentHashes) if (h.Tick == t) return h.Hash;
                return null;
            },
        };
        host.BundleSealed += bundles.Add;
        var lockstepClients = new LockstepClient[clients];
        for (int i = 0; i < clients; i++)
        {
            Simulation sim = clientSims[i];
            lockstepClients[i] = new LockstepClient(clientTransports[i], o.Delay, (_, b) => sim.Step(b), _ =>
            {
                IReadOnlyList<(string Part, ulong Hash)> subs = sim.ComputeHashes(out ulong full);
                var arr = new ulong[subs.Count];
                for (int k = 0; k < arr.Length; k++) arr[k] = subs[k].Hash;
                return (full, arr);
            });
        }

        int expected = clients * (o.Ticks / SimConstants.HashIntervalTicks);
        // generous cap: real time is ticks x 50 ms; allow ten times that before calling it stalled
        long maxSteps = (long)o.Ticks * 50 + 100_000;
        long now = 0;
        bool finished = false;
        for (long step = 0; step < maxSteps; step++)
        {
            if (host.Tick == o.Ticks && lockstepClients.All(c => c.Tick == o.Ticks) && host.HashesCompared + host.HashesUnchecked >= expected)
            {
                finished = true;
                break;
            }
            if (host.Desync is not null) break;
            now += StepMicroseconds;
            host.Update(now);
            foreach (LockstepClient c in lockstepClients) c.Update(now);
        }

        ulong final = hostSim.ComputeStateHash();
        bool agree = finished && clientSims.All(s => s.ComputeStateHash() == final);
        bool replay = finished && Replay(map, rules, rulesHash, o, bundles) == final;
        hostTransport.Dispose();
        foreach (INetTransport t in clientTransports) t.Dispose();
        return new LanSoakResult(host.HashesCompared, host.HashMismatches, host.HashesUnchecked, agree, replay, finished, final,
            bundles.Count, bundles.Sum(b => b.Commands.Length), host.RejectedCommands);
    }

    /// <summary>
    /// C-04-02 (design 24 §4 C-04-02): a campaign mission over LAN under shared control. The host and peers-1 guests each build the mission
    /// from the same start values (mission id, tier, choices, start tech: what the host's mission setup carries; nothing is read from a
    /// progress file), every peer is mapped to the mission's human player, the host runs the mission's AI slots and one AI on the human
    /// player (design 24 §2.2 item 9), and each guest also sends a no-op order for the human player now and then, so commands from two
    /// peers for one player go through the scheduler. The start tech is the mission's own restriction plus its <c>starts_with</c> (an
    /// empty campaign: <c>CampaignService.AllowListFor</c> with no progress). Every tick the host checks that the human player's queues hold
    /// nothing outside the allow-list. Mission AI hooks (<c>AI.*</c>, Game-side MissionAiHooks) are not attached: they steer the host's AIs
    /// only and never touch lockstep. Skips (no exception) when the mission has no human player or the AI on it stops on an error.
    /// </summary>
    public static LanMissionSoakResult RunMission(LanMissionSoakOptions mo, string dataDir, IReadOnlyList<DifficultyProfile> tiers)
    {
        LanSoakOptions o = mo.Lan;
        MissionDef def = MissionLoader.Load(MissionLoader.FolderOf(dataDir, mo.MissionId));
        MissionPlayer? human = def.Players.FirstOrDefault(p => p.Role == "human");
        if (human is null) return Skip($"mission '{mo.MissionId}' has no human player");
        IReadOnlyList<string>? startTech = EmptyCampaignAllowList(def, human);
        byte humanPlayer = (byte)human.Slot;

        int clients = o.Players - 1;
        (INetTransport hostTransport, INetTransport[] clientTransports) = CreateLoopback(o, clients);
        MissionSession hostSession = BuildMission(dataDir, mo, startTech);
        var clientSessions = new MissionSession[clients];
        for (int i = 0; i < clients; i++) clientSessions[i] = BuildMission(dataDir, mo, startTech);
        Simulation hostSim = hostSession.Sim;

        DifficultyProfile enemyTier = tiers[Math.Clamp(mo.MissionTier, 1, tiers.Count) - 1];
        DifficultyProfile humanTier = tiers[o.Tier - 1];
        string aiId = AiRegistry.Contains(AiRegistry.RecruitId) ? AiRegistry.RecruitId : AiRegistry.SkirmisherId;   // as the game's mission AI
        var driver = new AiDriver(o.Seed);
        foreach (byte slot in hostSession.AiSlots)
        {
            if (!AiRegistry.TryCreate(aiId, enemyTier, out IAiPlayer? ai)) throw new InvalidOperationException($"AI '{aiId}' missing");
            driver.Add(slot, ai, enemyTier);
        }
        if (!AiRegistry.TryCreate(aiId, humanTier, out IAiPlayer? commander)) throw new InvalidOperationException($"AI '{aiId}' missing");
        driver.Add(humanPlayer, commander, humanTier);

        var bundles = new List<NetMessage.TurnBundle>();
        int outside = 0;
        string outcome = "None";
        int outcomeTick = -1;
        var host = new LockstepHost(hostTransport, o.Delay, (_, b) =>
        {
            hostSim.Step(b);
            outside += CountOutsideAllowList(hostSim, humanPlayer);
            if (outcomeTick < 0 && hostSession.Host.Outcome != MissionOutcome.None)
            {
                outcome = hostSession.Host.Outcome.ToString();
                outcomeTick = hostSim.Tick;
            }
        })
        {
            EndTick = o.Ticks,
            CollectAi = (_, list) => driver.Collect(hostSim, list),
            HashAt = t =>
            {
                foreach ((int Tick, ulong Hash) h in hostSim.RecentHashes) if (h.Tick == t) return h.Hash;
                return null;
            },
        };
        host.SetSlot(LockstepHost.HostPeer, humanPlayer);
        for (int i = 0; i < clients; i++) { host.SetSlot(i + 1, humanPlayer); host.AddPeer(i + 1); }
        host.BundleSealed += bundles.Add;
        var lockstepClients = new LockstepClient[clients];
        for (int i = 0; i < clients; i++)
        {
            Simulation sim = clientSessions[i].Sim;
            lockstepClients[i] = new LockstepClient(clientTransports[i], o.Delay, (_, b) => sim.Step(b), _ =>
            {
                IReadOnlyList<(string Part, ulong Hash)> subs = sim.ComputeHashes(out ulong full);
                var arr = new ulong[subs.Count];
                for (int k = 0; k < arr.Length; k++) arr[k] = subs[k].Hash;
                return (full, arr);
            });
        }

        int expected = clients * (o.Ticks / SimConstants.HashIntervalTicks);
        long maxSteps = (long)o.Ticks * 50 + 100_000;   // iteration cap on the virtual clock (T-12: never a wall-clock deadline)
        long now = 0;
        bool finished = false;
        int guestOrders = 0;
        int[] lastOrderTick = new int[clients];
        string? skipped = null;
        for (long step = 0; step < maxSteps; step++)
        {
            if (host.Tick == o.Ticks && lockstepClients.All(c => c.Tick == o.Ticks) && host.HashesCompared + host.HashesUnchecked >= expected)
            {
                finished = true;
                break;
            }
            if (host.Desync is not null) break;
            if (driver.IsFaulted(humanPlayer))
            {
                skipped = $"the AI on the human player of '{mo.MissionId}' stopped on an error at tick {hostSim.Tick} (see the line above)";
                break;
            }
            now += StepMicroseconds;
            host.Update(now);
            for (int i = 0; i < clients; i++)
            {
                LockstepClient c = lockstepClients[i];
                c.Update(now);
                // the guest commander: a no-op order (rally of no factory, ignored by the sim) for the shared player every 100 ticks
                if (c.Tick > 0 && c.Tick % 100 == 0 && lastOrderTick[i] != c.Tick && c.Tick < o.Ticks - 2 * o.Delay)
                {
                    lastOrderTick[i] = c.Tick;
                    c.Submit(new Command(0, humanPlayer, 0, CommandKind.Rally, EntityId.None, EntityId.None, default, (int)ActorKind.Building));
                    guestOrders++;
                }
            }
        }

        if (skipped is not null)
        {
            hostTransport.Dispose();
            foreach (INetTransport t in clientTransports) t.Dispose();
            return Skip(skipped);
        }
        ulong final = hostSim.ComputeStateHash();
        bool agree = finished && clientSessions.All(s => s.Sim.ComputeStateHash() == final);
        bool replay = finished && ReplayMission(dataDir, mo, startTech, o.Ticks, bundles) == final;
        int player0 = bundles.Sum(b => b.Commands.Count(c => c.Player == humanPlayer));
        hostTransport.Dispose();
        foreach (INetTransport t in clientTransports) t.Dispose();
        var lan = new LanSoakResult(host.HashesCompared, host.HashMismatches, host.HashesUnchecked, agree, replay, finished, final,
            bundles.Count, bundles.Sum(b => b.Commands.Length), host.RejectedCommands);
        return new LanMissionSoakResult(lan, null, outcome, outcomeTick, guestOrders, startTech?.Count ?? -1, outside, player0);
    }

    private static LanMissionSoakResult Skip(string why) => new(null, why, "None", -1, 0, -1, 0, 0);

    /// <summary>The human start tech of a campaign start with an empty progress (as CampaignService.AllowListFor); null = no restriction.</summary>
    private static IReadOnlyList<string>? EmptyCampaignAllowList(MissionDef def, MissionPlayer human)
    {
        if (human.Tech == null && def.StartsWith.Count == 0) return null;
        var set = new SortedSet<string>(StringComparer.Ordinal);
        if (human.Tech != null) foreach (string id in human.Tech) set.Add(id);
        foreach (string id in def.StartsWith) set.Add(id);
        return set.ToList();
    }

    // Every peer builds the mission from the same start values, as a LAN mission does from the host's setup (C-04-02).
    private static MissionSession BuildMission(string dataDir, LanMissionSoakOptions mo, IReadOnlyList<string>? startTech)
    {
        MissionSession session = MissionSession.Create(dataDir, mo.MissionId, startTech is null ? null : d => MissionReplay.WithHumanTech(d, startTech));
        session.Host.SetDifficulty(mo.MissionTier);
        if (mo.Choices.Count > 0) session.Host.SetCampaignChoices(mo.Choices);
        return session;
    }

    // Queued or finished-and-waiting items of the human player that its mission allow-list does not grant (0 expected: the sim refuses them).
    private static int CountOutsideAllowList(Simulation sim, byte player)
    {
        if (sim.UnlockFilter is not { } allowed) return 0;
        int n = 0;
        for (var c = ProductionCategory.Infantry; c <= ProductionCategory.Defence; c++)
        {
            for (int k = 0; k < sim.Production.QueueLength(player, c); k++)
                if (!allowed(player, c, sim.Production.QueuedType(player, c, k))) n++;
            int ready = sim.Production.ReadyType(player, c);
            if (ready >= 0 && !allowed(player, c, ready)) n++;
        }
        return n;
    }

    private static ulong ReplayMission(string dataDir, LanMissionSoakOptions mo, IReadOnlyList<string>? startTech, int ticks, List<NetMessage.TurnBundle> bundles)
    {
        Simulation sim = BuildMission(dataDir, mo, startTech).Sim;
        var byTick = new Dictionary<int, Command[]>();
        foreach (NetMessage.TurnBundle b in bundles) byTick[b.Tick] = b.Commands;
        for (int t = 0; t < ticks; t++) sim.Step(byTick.TryGetValue(t, out Command[]? c) ? c : Array.Empty<Command>());
        return sim.ComputeStateHash();
    }

    private static (INetTransport, INetTransport[]) CreateLoopback(LanSoakOptions o, int clients)
    {
        var net = new LoopbackNetwork(o.Seed * 7919 + 1) { LatencyMs = o.LatencyMs, JitterMs = o.JitterMs, UnreliableLossPercent = o.LossPercent };
        var peers = new INetTransport[clients];
        for (int i = 0; i < clients; i++) peers[i] = net.AddClient();
        return (net.Host, peers);
    }

    /// <summary>
    /// The real UdpTransport on 127.0.0.1: one host socket and one socket per client on ephemeral ports. The handshake runs first on a
    /// virtual clock (Hello, Accept, Welcome) so every client has its peer id before the lockstep layer starts. Latency, jitter and loss
    /// options do not apply: the kernel's loopback is the network. Null when the handshake does not finish.
    /// </summary>
    private static (INetTransport, INetTransport[])? CreateUdp(int clients, ulong contentHash)
    {
        UdpTransport host = UdpTransport.Host(0, NetProtocol.TimeoutMs, IPAddress.Loopback);
        var endPoint = new IPEndPoint(IPAddress.Loopback, host.LocalEndPoint.Port);
        var peers = new UdpTransport[clients];
        for (int i = 0; i < clients; i++)
            peers[i] = UdpTransport.Connect(endPoint, new NetMessage.Hello(NetProtocol.Version, BuildInfo.Version, contentHash, $"soak{i + 1}", false));

        int accepted = 0;
        long now = 0;
        bool done = false;
        for (int step = 0; step < 6000 && !done; step++)   // 60 s of virtual time at most
        {
            now += StepMicroseconds;
            host.Poll(now);
            foreach (UdpTransport c in peers) c.Poll(now);
            while (host.TryReceive(out int from, out NetMessage m))
            {
                if (m is not NetMessage.Hello || from >= 0) continue;
                int id = ++accepted;
                if (host.Accept(from, id)) host.Send(id, new NetMessage.Welcome(id));
            }
            foreach (UdpTransport c in peers) while (c.TryReceive(out _, out _)) { }   // Welcome
            foreach (UdpTransport c in peers) while (c.TryGetEvent(out _)) { }
            while (host.TryGetEvent(out _)) { }
            done = accepted == clients && peers.All(c => c.LocalPeer >= 1);
        }
        if (!done)
        {
            host.Dispose();
            foreach (UdpTransport c in peers) c.Dispose();
            return null;
        }
        return (host, peers);
    }

    internal static MapData BuildMap(int players, ulong seed)
    {
        if (players == 2) return AiCommands.BuildMatchMap(null, Faction.Authority, Faction.Authority, 64, (int)seed).Map;   // the `ai match` map
        MapData map = MapGenerator.Generate(new MapGenParams(Biome.RustBelt, MapSize.Small, players, seed));
        if (map.StartPositions.Count < players)
            throw new InvalidOperationException($"the map generator gave {map.StartPositions.Count} starts for {players} players");
        return map;
    }

    internal static Simulation BuildSim(MapData map, SimRules rules, ulong rulesHash, LanSoakOptions o)
    {
        var sim = new Simulation(new SimSetup(o.Seed, map, o.Players, rules, rulesHash) { NoRebuildDefeat = true });   // as AiMatchRunner
        SkirmishStart.Apply(sim);
        return sim;
    }

    internal static ulong Replay(MapData map, SimRules rules, ulong rulesHash, LanSoakOptions o, List<NetMessage.TurnBundle> bundles)
    {
        Simulation sim = BuildSim(map, rules, rulesHash, o);
        var byTick = new Dictionary<int, Command[]>();
        foreach (NetMessage.TurnBundle b in bundles) byTick[b.Tick] = b.Commands;
        for (int t = 0; t < o.Ticks; t++) sim.Step(byTick.TryGetValue(t, out Command[]? c) ? c : Array.Empty<Command>());
        return sim.ComputeStateHash();
    }
}
