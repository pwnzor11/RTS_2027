// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using Rts.AI;
using Rts.Data;
using Rts.Net;
using Rts.Net.Discovery;
using Rts.Net.Lockstep;
using Rts.Net.Udp;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace Rts.Tools;

/// <summary>Setting of a `lan host` run. <see cref="OnListening"/> reports the bound game port (tests bind port 0).</summary>
internal sealed record LanHostOptions(int Players, int Ticks, ulong Seed, int Tier, int Delay, int Port, IPAddress? Bind, int WaitSeconds,
    bool Advertise, int DiscoveryPort = NetProtocol.DefaultDiscoveryPort, Action<int>? OnListening = null);

/// <summary>
/// Setting of a `lan join` run. Players, Ticks, Seed and Delay are null when not given on the command line (the host's value is taken);
/// when given they must equal the host's. Tier is the joiner's own AI tier (it need not match the host's).
/// </summary>
internal sealed record LanJoinOptions(IPEndPoint? Host, bool Discover, int? Players, int? Ticks, ulong? Seed, int? Tier, int? Delay, int WaitSeconds,
    int DiscoveryPort = NetProtocol.DefaultDiscoveryPort);

/// <summary>What one peer's run found. <see cref="ExitCode"/>: 0 finished in sync, 1 desync, stall or error, 2 transport could not start.</summary>
internal sealed record LanPeerResult(int ExitCode, string ResultLine);

/// <summary>
/// S60-LAN (M9-16): one side of a LAN match run as its own process over real UDP and the real clock. The host owns slot 0 and runs one tiered
/// AI for it; each joiner owns the slot of its peer id and runs a tiered AI for that slot locally, sending the commands through
/// <see cref="LockstepClient.Submit"/> (the host's scheduler accepts them because the peer's slot is set). The handshake is the game's:
/// Hello (protocol, build version, rules hash) answered by Accept + Welcome, then the host sends the match setup as a chat line so the joiner
/// can check seed, ticks, players and delay against its own options.
/// </summary>
internal static class LanPeer
{
    private const string SetupTag = "RTS27-LAN-SETUP ";
    private const string FinalTag = "RTS27-LAN-FINAL ";
    private const long PollSleepMs = 5;

    private static long Micros(Stopwatch sw) => (long)(sw.ElapsedTicks * 1_000_000.0 / Stopwatch.Frequency);

    private static string Fmt(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);

    /// <summary>The Hello a joiner sends; shared by host check and join.</summary>
    internal static NetMessage.Hello MakeHello(ulong rulesHash) => new(NetProtocol.Version, BuildInfo.Version, rulesHash, "headless", false);

    /// <summary>The host's reason to refuse a Hello (as the lobby's Handshake: protocol, game version, game data), or null.</summary>
    internal static string? CheckHello(NetMessage.Hello h, ulong rulesHash)
    {
        if (h.Protocol != NetProtocol.Version)
            return $"Network protocol differs: you have {h.Protocol}, the host has {NetProtocol.Version}. Use the same build as the host.";
        if (h.BuildVersion != BuildInfo.Version)
            return $"Game version differs: you have {h.BuildVersion}, the host has {BuildInfo.Version}. Use the same build as the host.";
        if (h.ContentHash != rulesHash)
            return $"Game data differs: yours is {h.ContentHash:x16}, the host's is {rulesHash:x16}. Use the same rules as the host.";
        return null;
    }

    private static string SetupLine(int players, int ticks, ulong seed, int tier, int delay, int slot) =>
        FormattableString.Invariant($"{SetupTag}players={players} ticks={ticks} seed={seed} tier={tier} delay={delay} slot={slot}");

    private static bool TryParseSetup(string text, out Dictionary<string, long> v)
    {
        v = new Dictionary<string, long>(StringComparer.Ordinal);
        if (!text.StartsWith(SetupTag, StringComparison.Ordinal)) return false;
        foreach (string part in text[SetupTag.Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            int eq = part.IndexOf('=');
            if (eq <= 0 || !long.TryParse(part[(eq + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out long n)) return false;
            v[part[..eq]] = n;
        }
        return new[] { "players", "ticks", "seed", "tier", "delay", "slot" }.All(v.ContainsKey);
    }

    private static AiDriver SingleAi(ulong seed, byte slot, DifficultyProfile tier)
    {
        var driver = new AiDriver(seed);
        if (!AiRegistry.TryCreate(AiRegistry.TieredId, tier, out IAiPlayer? ai)) throw new InvalidOperationException("tiered AI missing");
        driver.Add(slot, ai, tier);
        return driver;
    }

    /// <summary>Hosts a match; blocks until it ends. Progress and the result go to <paramref name="log"/>.</summary>
    public static LanPeerResult RunHost(LanHostOptions o, SimRules rules, ulong rulesHash, IReadOnlyList<DifficultyProfile> tiers, TextWriter log)
    {
        var wall = Stopwatch.StartNew();
        var sopt = new LanSoakOptions(o.Players, o.Ticks, 0, 0, 0, o.Seed, o.Delay, o.Tier, true);
        MapData map = LanSoak.BuildMap(o.Players, o.Seed);
        Simulation sim = LanSoak.BuildSim(map, rules, rulesHash, sopt);
        AiDriver driver = SingleAi(o.Seed, 0, tiers[o.Tier - 1]);

        UdpTransport transport;
        try { transport = UdpTransport.Host(o.Port, NetProtocol.TimeoutMs, o.Bind); }
        catch (SocketException e)
        {
            log.WriteLine($"error: cannot open UDP port {o.Port}: {e.Message}");
            return new LanPeerResult(2, ResultLine("host", 0, 0, false, 0, 0, 0, 0, null, 0));
        }
        int gamePort = transport.LocalEndPoint.Port;
        o.OnListening?.Invoke(gamePort);
        DiscoveryResponder? responder = null;
        if (o.Advertise)
        {
            try { responder = new DiscoveryResponder(new DiscoveryInfo(DiscoveryInfo.GameName, NetProtocol.Version, "headless host", 1, o.Players, gamePort, true, false), o.DiscoveryPort, o.Bind); }
            catch (SocketException e) { log.WriteLine($"warning: discovery responder not started: {e.Message}"); }
        }
        log.WriteLine($"LAN host: {o.Players} players, {o.Ticks} ticks, seed {o.Seed}, delay {o.Delay}, host AI tier {o.Tier}, game port {gamePort}" +
            (responder is null ? "" : $", discovery port {responder.LocalEndPoint.Port}") + $"; waiting for {o.Players - 1} joiner(s)");

        try
        {
            // Lobby: accept Hellos that pass the game's handshake checks until everyone is in.
            int accepted = 0;
            var joined = new List<int>();
            long lobbyDeadline = (long)o.WaitSeconds * 1_000_000;
            while (accepted < o.Players - 1)
            {
                long now = Micros(wall);
                if (now > lobbyDeadline)
                {
                    log.WriteLine($"error: only {accepted} of {o.Players - 1} joiners arrived within {o.WaitSeconds} s");
                    return new LanPeerResult(1, ResultLine("host", 0, 0, false, 0, 0, 0, 0, null, wall.Elapsed.TotalSeconds));
                }
                transport.Poll(now);
                responder?.Poll();
                while (transport.TryGetEvent(out _)) { }
                while (transport.TryReceive(out int from, out NetMessage m))
                {
                    if (m is not NetMessage.Hello hello || from >= 0) continue;
                    string? why = CheckHello(hello, rulesHash) ?? (accepted >= o.Players - 1 ? "The lobby is full." : null);
                    if (why is not null)
                    {
                        log.WriteLine($"rejected a joiner: {why}");
                        transport.Reject(from, why);
                        continue;
                    }
                    int id = ++accepted;
                    if (!transport.Accept(from, id)) { accepted--; continue; }
                    transport.Send(id, new NetMessage.Welcome(id));
                    transport.Send(id, new NetMessage.Chat(0, 0, SetupLine(o.Players, o.Ticks, o.Seed, o.Tier, o.Delay, id)));
                    joined.Add(id);
                    log.WriteLine($"joiner {id} accepted ({accepted}/{o.Players - 1})");
                    if (responder is not null) responder.Info = responder.Info with { Players = accepted + 1, Open = accepted < o.Players - 1 };
                }
                if (accepted < o.Players - 1) Thread.Sleep((int)PollSleepMs);
            }
            responder?.Dispose();
            responder = null;

            var bundles = new List<NetMessage.TurnBundle>();
            var host = new LockstepHost(transport, o.Delay, (_, b) => sim.Step(b))
            {
                EndTick = o.Ticks,
                CollectAi = (_, list) => driver.Collect(sim, list),
                HashAt = t =>
                {
                    foreach ((int Tick, ulong Hash) h in sim.RecentHashes) if (h.Tick == t) return h.Hash;
                    return null;
                },
            };
            host.SetSlot(LockstepHost.HostPeer, 0);
            foreach (int id in joined) { host.SetSlot(id, (byte)id); host.AddPeer(id); }
            host.BundleSealed += bundles.Add;

            int clients = o.Players - 1;
            int expected = clients * (o.Ticks / SimConstants.HashIntervalTicks);
            long capSeconds = (long)o.Ticks / 2 + 300;   // generous: real time for the match is ticks / 20
            int nextReport = 1000;
            long rttSum = 0, rttCount = 0, nextRtt = 0;
            bool finished = false;
            long? endSeen = null;
            int droppedDuring = 0;   // S60: drops before the last tick (a joiner closing after the end is not counted)
            host.PeerDropped += d =>
            {
                if (d.Tick >= o.Ticks) return;
                droppedDuring++;
                log.WriteLine($"peer dropped: peer {d.Peer} (slot {d.Player}) at tick {d.Tick}, {d.Reason}; the match goes on without it");
            };
            while (wall.Elapsed.TotalSeconds < capSeconds)
            {
                long now = Micros(wall);
                host.Update(now);
                if (now >= nextRtt)
                {
                    nextRtt = now + 250_000;
                    foreach (int id in joined) { int r = transport.RoundTripMs(id); if (r > 0) { rttSum += r; rttCount++; } }
                }
                if (host.Tick >= nextReport)
                {
                    log.WriteLine($"tick {host.Tick} rtt_ms {Fmt(rttCount == 0 ? 0 : (double)rttSum / rttCount)} hashes {host.HashesCompared} desyncs {host.HashMismatches}");
                    nextReport += 1000;
                }
                if (host.Desync is not null) break;
                if (host.Tick == o.Ticks && host.HashesCompared + host.HashesUnchecked >= expected) { finished = true; break; }
                // S60: a dropped joiner never sends the rest of its hashes; once every live joiner has stepped to the end, wait 5 s more and finish
                if (host.Tick == o.Ticks && joined.Any(host.IsDropped) && joined.Where(id => !host.IsDropped(id)).All(id => host.ProgressOf(id) >= o.Ticks - 1))   // progress is the last stepped tick
                {
                    endSeen ??= now;
                    if (now - endSeen.Value >= 5_000_000) { finished = true; break; }
                }
                Thread.Sleep((int)PollSleepMs);
            }

            ulong final = sim.ComputeStateHash();
            if (finished)
            {
                // Tell the joiners the final hash, and keep polling until each reports it has stepped to the end (or 30 s pass).
                host.SendChat(0, FinalTag + final.ToString("x16"));
                long until = Micros(wall) + 30_000_000;
                while (Micros(wall) < until && joined.Any(id => host.ProgressOf(id) < o.Ticks && !host.IsDropped(id)))
                {
                    host.Update(Micros(wall));
                    Thread.Sleep((int)PollSleepMs);
                }
                long flush = Micros(wall) + 500_000;   // let the final chat and acks leave
                while (Micros(wall) < flush) { host.Update(Micros(wall)); Thread.Sleep((int)PollSleepMs); }
            }
            log.WriteLine($"dropped joiners: {droppedDuring}");
            log.WriteLine("commands by slot: " + string.Join(", ", Enumerable.Range(0, o.Players).Select(p => $"{p}={bundles.Sum(b => b.Commands.Count(c => c.Player == p))}")) + $", rejected {host.RejectedCommands}");
            bool replay = finished && LanSoak.Replay(map, rules, rulesHash, sopt, bundles) == final;
            double rtt = rttCount == 0 ? 0 : (double)rttSum / rttCount;
            int desyncs = host.HashMismatches + (host.Desync is not null && host.HashMismatches == 0 ? 1 : 0);
            string line = ResultLine("host", 0, host.Tick, finished, host.HashesCompared, desyncs, final, rtt, replay ? "ok" : "bad", wall.Elapsed.TotalSeconds);
            if (!finished) log.WriteLine(host.Desync is not null ? $"error: desync at tick {host.Desync.Value.Tick}" : $"error: stalled at tick {host.Tick} (waiting for {string.Join(",", host.WaitingFor)})");
            return new LanPeerResult(finished && desyncs == 0 && replay ? 0 : 1, line);
        }
        finally
        {
            responder?.Dispose();
            transport.Dispose();
        }
    }

    private static string ResultLine(string role, int peer, int ticks, bool finished, int hashes, int desyncs, ulong final, double rtt, string? replay, double wallS) =>
        FormattableString.Invariant($"LAN RESULT role={role} peer={peer} ticks={ticks} finished={(finished ? "true" : "false")} hashes={hashes} desyncs={desyncs} final={final:x16} rtt_ms={Fmt(rtt)} wall_s={Fmt(wallS)}") +
        (replay is null ? "" : " replay=" + replay);

    /// <summary>Joins a match; blocks until it ends.</summary>
    public static LanPeerResult RunJoin(LanJoinOptions o, SimRules rules, ulong rulesHash, IReadOnlyList<DifficultyProfile> tiers, TextWriter log)
    {
        var wall = Stopwatch.StartNew();
        IPEndPoint? target = o.Host;
        if (target is null && o.Discover)
        {
            try { target = Discover(o, wall, log); }
            catch (SocketException e)
            {
                log.WriteLine($"error: discovery failed: {e.Message}");
                return new LanPeerResult(2, ResultLine("join", 0, 0, false, 0, 0, 0, 0, null, wall.Elapsed.TotalSeconds));
            }
            if (target is null)
            {
                log.WriteLine($"error: no compatible host answered the discovery probe within {Math.Min(o.WaitSeconds, 5)} s");
                return new LanPeerResult(1, ResultLine("join", 0, 0, false, 0, 0, 0, 0, null, wall.Elapsed.TotalSeconds));
            }
        }
        if (target is null) throw new ArgumentException("no host", nameof(o));

        UdpTransport transport;
        try { transport = UdpTransport.Connect(target, MakeHello(rulesHash)); }
        catch (SocketException e)
        {
            log.WriteLine($"error: cannot open a UDP socket: {e.Message}");
            return new LanPeerResult(2, ResultLine("join", 0, 0, false, 0, 0, 0, 0, null, wall.Elapsed.TotalSeconds));
        }
        try
        {
            log.WriteLine($"LAN join: connecting to {target}");
            Dictionary<string, long>? setup = null;
            long deadline = (long)o.WaitSeconds * 1_000_000;
            while (setup is null)
            {
                long now = Micros(wall);
                if (now > deadline)
                {
                    log.WriteLine($"error: the host did not start the match within {o.WaitSeconds} s");
                    return new LanPeerResult(1, ResultLine("join", Math.Max(0, transport.LocalPeer), 0, false, 0, 0, 0, 0, null, wall.Elapsed.TotalSeconds));
                }
                transport.Poll(now);
                while (transport.TryGetEvent(out PeerEvent e))
                {
                    if (!e.Connected && e.Peer == LockstepHost.HostPeer)
                    {
                        log.WriteLine($"error: the host refused or dropped the connection: {e.Reason}");
                        return new LanPeerResult(1, ResultLine("join", Math.Max(0, transport.LocalPeer), 0, false, 0, 0, 0, 0, null, wall.Elapsed.TotalSeconds));
                    }
                }
                while (setup is null && transport.TryReceive(out int from, out NetMessage m))
                {
                    if (from != LockstepHost.HostPeer) continue;
                    if (m is NetMessage.Reject r)
                    {
                        log.WriteLine($"error: the host refused the connection: {r.Reason}");
                        return new LanPeerResult(1, ResultLine("join", 0, 0, false, 0, 0, 0, 0, null, wall.Elapsed.TotalSeconds));
                    }
                    if (m is NetMessage.Chat c && TryParseSetup(c.Text, out Dictionary<string, long>? parsed)) setup = parsed;
                }
                if (setup is null) Thread.Sleep((int)PollSleepMs);
            }

            int players = (int)setup["players"], ticks = (int)setup["ticks"], delay = (int)setup["delay"], slot = (int)setup["slot"];
            ulong seed = (ulong)setup["seed"];
            var bad = new List<string>();
            if (o.Players is int p && p != players) bad.Add($"--players {p} (host: {players})");
            if (o.Ticks is int t && t != ticks) bad.Add($"--ticks {t} (host: {ticks})");
            if (o.Seed is ulong s && s != seed) bad.Add($"--seed {s} (host: {seed})");
            if (o.Delay is int d && d != delay) bad.Add($"--delay {d} (host: {delay})");
            if (bad.Count > 0)
            {
                log.WriteLine($"error: match setup differs from the host's: {string.Join(", ", bad)}. Drop the option to take the host's value.");
                transport.Send(LockstepHost.HostPeer, new NetMessage.Bye("setup mismatch"));
                transport.Poll(Micros(wall));
                return new LanPeerResult(1, ResultLine("join", slot, 0, false, 0, 0, 0, 0, null, wall.Elapsed.TotalSeconds));
            }
            if (slot < 1 || slot >= players || players < 2 || players > 4 || ticks < 1 || !NetProtocol.DelayChoices.Contains(delay))
            {
                log.WriteLine("error: the host sent an unusable match setup");
                return new LanPeerResult(1, ResultLine("join", slot, 0, false, 0, 0, 0, 0, null, wall.Elapsed.TotalSeconds));
            }
            int tierNo = o.Tier ?? (int)setup["tier"];
            if (tierNo < 1 || tierNo > tiers.Count) tierNo = 3;
            log.WriteLine($"LAN join: peer {slot}, {players} players, {ticks} ticks, seed {seed}, delay {delay}, own AI tier {tierNo} on slot {slot}");

            var sopt = new LanSoakOptions(players, ticks, 0, 0, 0, seed, delay, tierNo, true);
            MapData map = LanSoak.BuildMap(players, seed);
            Simulation sim = LanSoak.BuildSim(map, rules, rulesHash, sopt);
            AiDriver driver = SingleAi(seed, (byte)slot, tiers[tierNo - 1]);

            int hashesAnswered = 0;
            LockstepClient? client = null;
            var aiOut = new List<Command>();
            client = new LockstepClient(transport, delay, (_, b) =>
            {
                sim.Step(b);
                // this peer's own AI commands the peer's own slot; the host stamps and schedules them
                if (sim.Tick < ticks - delay)
                {
                    aiOut.Clear();
                    driver.Collect(sim, aiOut);
                    foreach (Command c in aiOut) client!.Submit(c);
                }
            }, _ =>
            {
                hashesAnswered++;
                IReadOnlyList<(string Part, ulong Hash)> subs = sim.ComputeHashes(out ulong full);
                var arr = new ulong[subs.Count];
                for (int k = 0; k < arr.Length; k++) arr[k] = subs[k].Hash;
                return (full, arr);
            });
            ulong? hostFinal = null;
            client.ChatReceived += c =>
            {
                if (c.Text.StartsWith(FinalTag, StringComparison.Ordinal) && ulong.TryParse(c.Text[FinalTag.Length..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong h)) hostFinal = h;
            };

            long capSeconds = (long)ticks / 2 + 300;
            int nextReport = 1000;
            long rttSum = 0, rttCount = 0, nextRtt = 0;
            string? failure = null;
            while (wall.Elapsed.TotalSeconds < capSeconds)
            {
                long now = Micros(wall);
                client.Update(now);
                if (now >= nextRtt)
                {
                    nextRtt = now + 250_000;
                    int r = transport.RoundTripMs(LockstepHost.HostPeer);
                    if (r > 0) { rttSum += r; rttCount++; }
                }
                if (client.Tick >= nextReport)
                {
                    log.WriteLine($"tick {client.Tick} rtt_ms {Fmt(rttCount == 0 ? 0 : (double)rttSum / rttCount)} hashes {hashesAnswered} desyncs {(client.Desync is null ? 0 : 1)}");
                    nextReport += 1000;
                }
                if (client.Desync is not null) { failure = $"desync at tick {client.Desync.Value.Tick}"; break; }
                if (client.HostLost || client.DroppedSelf) { failure = client.DroppedSelf ? "dropped by the host" : "lost the host"; break; }
                if (client.Tick >= ticks && hostFinal is not null) break;
                Thread.Sleep((int)PollSleepMs);
            }
            if (failure is null && client.Tick < ticks) failure = $"stalled at tick {client.Tick}";
            if (failure is null && hostFinal is null) failure = "the host never reported its final hash";

            // flush the last hash answers and progress
            long flush = Micros(wall) + 1_000_000;
            while (Micros(wall) < flush) { client.Update(Micros(wall)); Thread.Sleep((int)PollSleepMs); }

            ulong final = sim.ComputeStateHash();
            if (failure is null && hostFinal != final) failure = $"final hash {final:x16} differs from the host's {hostFinal:x16}";
            bool finished = client.Tick >= ticks;
            int desyncs = client.Desync is not null || (hostFinal is not null && hostFinal != final) ? 1 : 0;
            if (failure is not null) log.WriteLine($"error: {failure}");
            string line = ResultLine("join", slot, client.Tick, finished, hashesAnswered, desyncs, final, rttCount == 0 ? 0 : (double)rttSum / rttCount, null, wall.Elapsed.TotalSeconds);
            return new LanPeerResult(failure is null && desyncs == 0 ? 0 : 1, line);
        }
        finally
        {
            transport.Dispose();
        }
    }

    private static IPEndPoint? Discover(LanJoinOptions o, Stopwatch wall, TextWriter log)
    {
        int windowMs = Math.Min(o.WaitSeconds, 5) * 1000;
        using var probe = new DiscoveryProbe(o.DiscoveryPort);
        log.WriteLine($"LAN join: discovering hosts on UDP port {o.DiscoveryPort} for {windowMs / 1000} s");
        probe.Start(Micros(wall), windowMs);
        while (!probe.IsComplete)
        {
            probe.Poll(Micros(wall));
            Thread.Sleep((int)PollSleepMs);
        }
        foreach (DiscoveredHost h in probe.Results)
            log.WriteLine($"found {h.GameEndPoint}: \"{h.Info.LobbyName}\", {h.Info.Players}/{h.Info.MaxPlayers} players, protocol {h.Info.Protocol}, {(h.Info.Open ? "open" : "closed")}{(h.Info.Compatible ? "" : " (incompatible)")}");
        return probe.Results.FirstOrDefault(h => h.Info.Compatible && h.Info.Open && !h.Info.Started)?.GameEndPoint;
    }
}
