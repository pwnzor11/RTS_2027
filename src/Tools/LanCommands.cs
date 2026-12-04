// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Globalization;
using Rts.Data;
using Rts.Net;

namespace Rts.Tools;

/// <summary>
/// `Tools lan soak` (M9-03): plays a headless LAN match (host plus clients, every slot a host-run AI) through the lockstep layer and
/// reports how many state hashes were compared and how many disagreed (0 expected). Exit codes: 0 in sync, 1 desync, stall or data
/// error, 2 bad arguments or transport not available. `lan host` and `lan join` (M9-16) play one match as separate processes over real UDP.
/// </summary>
public static class LanCommands
{
    private const string Usage =
        "usage: lan soak [--players 2..4] [--ticks 4000] [--latency-ms 0] [--jitter-ms 40] [--loss 0] [--seed 1] [--delay 2|3|4] [--tier 1..5] [--udp]\n" +
        "         Runs one host and players-1 clients over the in-process loopback network (latency and jitter in ms, loss in % of\n" +
        "         unreliable messages). --udp uses real UDP sockets on 127.0.0.1 instead (latency, jitter and loss are then ignored).\n" +
        "       lan soak --mission <id> [--tier 1..5] [--choices a,b] [--ticks 4000] [--peers 2..4] [--latency-ms 0] [--jitter-ms 40] [--loss 0]\n" +
        "                [--seed 1] [--delay 2|3|4]\n" +
        "         C-04-02: a campaign mission under shared control: every peer (host + peers-1 guests, loopback) commands the human player,\n" +
        "         the host runs the mission's AIs and an AI on the human player; --tier is the mission tier, --choices the C-03 won ids.\n" +
        "         Exit 3 when the AI cannot play the mission (the reason is printed).\n" +
        "       lan host [--players 2..4] [--port 47270] [--ticks 4000] [--seed 1] [--tier 1..5] [--delay 2|3|4] [--bind <ip>] [--wait-s 300]\n" +
        "                [--advertise] [--discovery-port 47271]\n" +
        "         Hosts a LAN match on real UDP (this process plays slot 0 with an AI), waits for players-1 joiners, then plays on the real clock.\n" +
        "       lan join (--host <ip>[:port] | --discover) [--players n] [--ticks n] [--seed n] [--tier 1..5] [--delay 2|3|4] [--wait-s 300]\n" +
        "                [--discovery-port 47271]\n" +
        "         Joins a hosted match and commands its own slot with an AI. Players, ticks, seed and delay are taken from the host; when\n" +
        "         given they must equal the host's. --tier is this machine's own AI tier.\n" +
        "         Both print one progress line per 1000 ticks and a final 'LAN RESULT ...' line. Exit 0 in sync, 1 desync, stall or error, 2 bad arguments\n" +
        "         or no transport.";

    private static readonly string[] SoakOptions = ["players", "ticks", "latency-ms", "jitter-ms", "loss", "seed", "delay", "tier", "udp"];

    private static readonly string[] MissionSoakOptions = ["mission", "peers", "choices", "ticks", "latency-ms", "jitter-ms", "loss", "seed", "delay", "tier"];

    /// <summary>Runs `lan ...` (args exclude the leading "lan").</summary>
    public static int Run(string[] args)
    {
        if (args.Length == 0) return UsageError("missing subcommand (soak, host, join)");
        return args[0] switch
        {
            "soak" => Soak(args[1..]),
            "host" => Host(args[1..]),
            "join" => Join(args[1..]),
            _ => UsageError($"unknown subcommand '{args[0]}'"),
        };
    }

    private static int Soak(string[] args)
    {
        // --udp is a bare switch; MatchSetup.TryParse wants a value after every option, so take it out first
        if (args.Contains("--mission")) return MissionSoak(args);
        bool udp = args.Contains("--udp");
        string[] rest = args.Where(a => a != "--udp").ToArray();
        if (!MatchSetup.TryParse(rest, SoakOptions, out var flags, out var positional, out string? error) || positional.Count > 0)
            return UsageError(error ?? $"unexpected argument '{positional[0]}'");
        if (!Int(flags, "players", 4, out int players) || players < 2 || players > 4) return UsageError("--players must be 2..4");
        if (!Int(flags, "ticks", 4000, out int ticks) || ticks < 1) return UsageError("--ticks must be a positive integer");
        if (!Int(flags, "latency-ms", 0, out int latency) || latency > 10_000) return UsageError("--latency-ms must be 0..10000");
        if (!Int(flags, "jitter-ms", 40, out int jitter) || jitter > 10_000) return UsageError("--jitter-ms must be 0..10000");
        if (!Int(flags, "loss", 0, out int loss) || loss > 100) return UsageError("--loss must be 0..100");
        if (!Int(flags, "seed", 1, out int seed) || seed < 1) return UsageError("--seed must be a positive integer");
        if (!Int(flags, "delay", NetProtocol.DefaultDelay, out int delay) || !NetProtocol.DelayChoices.Contains(delay))
            return UsageError("--delay must be 2, 3 or 4");
        if (!Int(flags, "tier", 3, out int tier) || tier < 1 || tier > 5) return UsageError("--tier must be 1..5");

        var rules = MatchSetup.LoadRules(null, out string rulesDir);
        if (rules is null) return 1;
        IReadOnlyList<DifficultyProfile> tiers;
        try { tiers = DifficultyLoader.Load(DifficultyLoader.PathBesideRules(rulesDir)); }
        catch (RulesException ex)
        {
            foreach (RulesProblem p in ex.Problems) Console.Error.WriteLine($"{p.File}: {p.Key}: {p.Message}");
            return 1;
        }

        var options = new LanSoakOptions(players, ticks, latency, jitter, loss, (ulong)seed, delay, tier, udp);
        Console.WriteLine($"LAN soak: {players} players (host + {players - 1} clients, all AI tier {tier}), {ticks} ticks, delay {delay}, " +
            $"latency {latency} ms + jitter 0..{jitter} ms, loss {loss} %, seed {seed}, transport {(udp ? "udp" : "loopback")}");
        LanSoakResult? r;
        try { r = LanSoak.Run(options, rules.Sim, rules.RulesHash, tiers); }
        catch (InvalidOperationException e)
        {
            Console.Error.WriteLine($"error: {e.Message}");
            return 1;
        }
        if (r is null)
        {
            Console.Error.WriteLine("error: the UDP handshake on 127.0.0.1 did not finish");
            return 2;
        }

        Console.WriteLine($"hashes compared {r.HashesCompared}, desyncs {r.Desyncs}, unchecked {r.Unchecked}");
        Console.WriteLine($"final hash 0x{r.FinalHash:x16}, all peers agree: {YesNo(r.AllAgree)}, bundle replay matches: {YesNo(r.ReplayMatches)}");
        Console.WriteLine($"bundles {r.Bundles}, commands {r.Commands}, rejected {r.Rejected}{(r.Finished ? "" : ", STOPPED EARLY (desync or stall)")}");
        bool ok = r.Finished && r.Desyncs == 0 && r.AllAgree && r.ReplayMatches;
        Console.WriteLine(ok ? "OK: in sync" : "FAIL: out of sync");
        return ok ? 0 : 1;
    }

    private static readonly string[] HostOptions = ["players", "port", "ticks", "seed", "tier", "delay", "bind", "wait-s", "advertise", "discovery-port"];

    private static readonly string[] JoinOptions = ["host", "discover", "players", "ticks", "seed", "tier", "delay", "wait-s", "discovery-port"];

    private static bool TakeSwitch(ref string[] args, string name)
    {
        bool has = args.Contains("--" + name);
        if (has) args = args.Where(a => a != "--" + name).ToArray();
        return has;
    }

    private static bool LoadMatchData(out RuleSet? rules, out IReadOnlyList<DifficultyProfile> tiers)
    {
        tiers = [];
        rules = MatchSetup.LoadRules(null, out string rulesDir);
        if (rules is null) return false;
        try { tiers = DifficultyLoader.Load(DifficultyLoader.PathBesideRules(rulesDir)); }
        catch (RulesException ex)
        {
            foreach (RulesProblem p in ex.Problems) Console.Error.WriteLine($"{p.File}: {p.Key}: {p.Message}");
            return false;
        }
        return true;
    }

    // M9-16: `lan host`.
    private static int Host(string[] args)
    {
        bool advertise = TakeSwitch(ref args, "advertise");
        if (!MatchSetup.TryParse(args, HostOptions, out var flags, out var positional, out string? error) || positional.Count > 0)
            return UsageError(error ?? $"unexpected argument '{positional[0]}'");
        if (!Int(flags, "players", 2, out int players) || players < 2 || players > 4) return UsageError("--players must be 2..4");
        if (!Int(flags, "port", NetProtocol.DefaultGamePort, out int port) || port > 65535) return UsageError("--port must be 0..65535");
        if (!Int(flags, "discovery-port", NetProtocol.DefaultDiscoveryPort, out int discoveryPort) || discoveryPort < 1 || discoveryPort > 65535) return UsageError("--discovery-port must be 1..65535");
        if (!Int(flags, "ticks", 4000, out int ticks) || ticks < 1) return UsageError("--ticks must be a positive integer");
        if (!Int(flags, "seed", 1, out int seed) || seed < 1) return UsageError("--seed must be a positive integer");
        if (!Int(flags, "delay", NetProtocol.DefaultDelay, out int delay) || !NetProtocol.DelayChoices.Contains(delay)) return UsageError("--delay must be 2, 3 or 4");
        if (!Int(flags, "tier", 3, out int tier) || tier < 1 || tier > 5) return UsageError("--tier must be 1..5");
        if (!Int(flags, "wait-s", 300, out int waitS) || waitS < 1 || waitS > 86_400) return UsageError("--wait-s must be 1..86400");
        System.Net.IPAddress? bind = null;
        if (flags.TryGetValue("bind", out string? bindText) && (!System.Net.IPAddress.TryParse(bindText, out bind) || bind.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork))
            return UsageError("--bind must be an IPv4 address");
        if (!LoadMatchData(out var rules, out var tiers)) return 1;

        LanPeerResult r;
        try { r = LanPeer.RunHost(new LanHostOptions(players, ticks, (ulong)seed, tier, delay, port, bind, waitS, advertise, discoveryPort), rules!.Sim, rules.RulesHash, tiers, Console.Out); }
        catch (Exception e) when (e is InvalidOperationException or InvalidDataException)
        {
            Console.Error.WriteLine($"error: {e.Message}");
            return 1;
        }
        Console.WriteLine(r.ResultLine);
        return r.ExitCode;
    }

    // M9-16: `lan join`.
    private static int Join(string[] args)
    {
        bool discover = TakeSwitch(ref args, "discover");
        if (!MatchSetup.TryParse(args, JoinOptions, out var flags, out var positional, out string? error) || positional.Count > 0)
            return UsageError(error ?? $"unexpected argument '{positional[0]}'");
        bool hasHost = flags.TryGetValue("host", out string? hostText);
        if (hasHost == discover) return UsageError("give exactly one of --host <ip>[:port] or --discover");
        System.Net.IPEndPoint? target = null;
        if (hasHost && !TryParseHost(hostText!, out target)) return UsageError("--host must be an IPv4 address or host name, optionally with :port");
        int? players = null, ticks = null, tier = null, delay = null;
        ulong? seed = null;
        if (flags.ContainsKey("players")) { if (!Int(flags, "players", 0, out int v) || v < 2 || v > 4) return UsageError("--players must be 2..4"); players = v; }
        if (flags.ContainsKey("ticks")) { if (!Int(flags, "ticks", 0, out int v) || v < 1) return UsageError("--ticks must be a positive integer"); ticks = v; }
        if (flags.ContainsKey("seed")) { if (!Int(flags, "seed", 0, out int v) || v < 1) return UsageError("--seed must be a positive integer"); seed = (ulong)v; }
        if (flags.ContainsKey("tier")) { if (!Int(flags, "tier", 0, out int v) || v < 1 || v > 5) return UsageError("--tier must be 1..5"); tier = v; }
        if (flags.ContainsKey("delay")) { if (!Int(flags, "delay", 0, out int v) || !NetProtocol.DelayChoices.Contains(v)) return UsageError("--delay must be 2, 3 or 4"); delay = v; }
        if (!Int(flags, "wait-s", 300, out int waitS) || waitS < 1 || waitS > 86_400) return UsageError("--wait-s must be 1..86400");
        if (!Int(flags, "discovery-port", NetProtocol.DefaultDiscoveryPort, out int discoveryPort) || discoveryPort < 1 || discoveryPort > 65535) return UsageError("--discovery-port must be 1..65535");
        if (!LoadMatchData(out var rules, out var tiers)) return 1;

        LanPeerResult r;
        try { r = LanPeer.RunJoin(new LanJoinOptions(target, discover, players, ticks, seed, tier, delay, waitS, discoveryPort), rules!.Sim, rules.RulesHash, tiers, Console.Out); }
        catch (Exception e) when (e is InvalidOperationException or InvalidDataException)
        {
            Console.Error.WriteLine($"error: {e.Message}");
            return 1;
        }
        Console.WriteLine(r.ResultLine);
        return r.ExitCode;
    }

    internal static bool TryParseHost(string text, out System.Net.IPEndPoint? endPoint)
    {
        endPoint = null;
        int port = NetProtocol.DefaultGamePort;
        string host = text;
        int colon = text.LastIndexOf(':');
        if (colon >= 0 && text.IndexOf(':') == colon)   // one colon: host:port (a bare IPv6 address is not supported)
        {
            host = text[..colon];
            if (!int.TryParse(text[(colon + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out port) || port < 1 || port > 65535) return false;
        }
        if (host.Length == 0) return false;
        if (!System.Net.IPAddress.TryParse(host, out System.Net.IPAddress? ip))
        {
            try { ip = System.Net.Dns.GetHostAddresses(host).FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork); }
            catch (System.Net.Sockets.SocketException) { return false; }
            if (ip is null) return false;
        }
        endPoint = new System.Net.IPEndPoint(ip, port);
        return true;
    }

    // C-04-02: `lan soak --mission <id>`.
    private static int MissionSoak(string[] args)
    {
        if (!MatchSetup.TryParse(args, MissionSoakOptions, out var flags, out var positional, out string? error) || positional.Count > 0)
            return UsageError(error ?? $"unexpected argument '{positional[0]}'");
        string mission = flags.GetValueOrDefault("mission", "");
        if (!IsSafeId(mission)) return UsageError("--mission needs a mission id (a folder under data/missions)");
        if (!Int(flags, "peers", 2, out int peers) || peers < 2 || peers > 4) return UsageError("--peers must be 2..4");
        if (!Int(flags, "ticks", 4000, out int ticks) || ticks < 1) return UsageError("--ticks must be a positive integer");
        if (!Int(flags, "latency-ms", 0, out int latency) || latency > 10_000) return UsageError("--latency-ms must be 0..10000");
        if (!Int(flags, "jitter-ms", 40, out int jitter) || jitter > 10_000) return UsageError("--jitter-ms must be 0..10000");
        if (!Int(flags, "loss", 0, out int loss) || loss > 100) return UsageError("--loss must be 0..100");
        if (!Int(flags, "seed", 1, out int seed) || seed < 1) return UsageError("--seed must be a positive integer");
        if (!Int(flags, "delay", NetProtocol.DefaultDelay, out int delay) || !NetProtocol.DelayChoices.Contains(delay))
            return UsageError("--delay must be 2, 3 or 4");
        if (!Int(flags, "tier", 3, out int tier) || tier < 1 || tier > 5) return UsageError("--tier must be 1..5");
        string[] choices = flags.TryGetValue("choices", out string? list)
            ? list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray()
            : [];
        if (choices.Any(c => !IsSafeId(c))) return UsageError("--choices takes mission ids separated by commas");

        var rules = MatchSetup.LoadRules(null, out string rulesDir);
        if (rules is null) return 1;
        string dataDir = Path.GetFullPath(Path.Combine(rulesDir, ".."));
        if (!Directory.Exists(Rts.Scripting.MissionLoader.FolderOf(dataDir, mission))) return UsageError($"no mission '{mission}' under {Path.Combine(dataDir, "missions")}");
        IReadOnlyList<DifficultyProfile> tiers;
        try { tiers = DifficultyLoader.Load(DifficultyLoader.PathBesideRules(rulesDir)); }
        catch (RulesException ex)
        {
            foreach (RulesProblem p in ex.Problems) Console.Error.WriteLine($"{p.File}: {p.Key}: {p.Message}");
            return 1;
        }

        var lan = new LanSoakOptions(peers, ticks, latency, jitter, loss, (ulong)seed, delay, tier, false);
        Console.WriteLine($"LAN mission soak: {mission}, tier {tier}, choices [{string.Join(",", choices)}], {peers} peers on the human player " +
            $"(host + {peers - 1} guests; AI tier {tier} plays it), {ticks} ticks, delay {delay}, latency {latency} ms + jitter 0..{jitter} ms, loss {loss} %, seed {seed}");
        LanMissionSoakResult m;
        try { m = LanSoak.RunMission(new LanMissionSoakOptions(lan, mission, tier, choices), dataDir, tiers); }
        catch (Exception e) when (e is InvalidOperationException or InvalidDataException or RulesException or IOException)
        {
            Console.Error.WriteLine($"error: {e.Message}");
            return 1;
        }
        if (m.Skipped is not null || m.Lan is null)
        {
            Console.WriteLine($"SKIPPED: {m.Skipped}");
            return 3;
        }
        LanSoakResult r = m.Lan;
        Console.WriteLine($"hashes compared {r.HashesCompared}, desyncs {r.Desyncs}, unchecked {r.Unchecked}");
        Console.WriteLine($"final hash 0x{r.FinalHash:x16}, all peers agree: {YesNo(r.AllAgree)}, bundle replay matches: {YesNo(r.ReplayMatches)}");
        Console.WriteLine($"bundles {r.Bundles}, commands {r.Commands} (human player {m.Player0Commands}, guest orders {m.GuestOrders}), rejected {r.Rejected}" +
            $"{(r.Finished ? "" : ", STOPPED EARLY (desync or stall)")}");
        Console.WriteLine($"start tech {(m.StartTechCount < 0 ? "unrestricted" : m.StartTechCount + " ids")}, queued outside the allow-list {m.OutsideAllowList}, " +
            $"mission outcome {m.Outcome}{(m.OutcomeTick >= 0 ? $" at tick {m.OutcomeTick}" : "")}");
        bool ok = r.Finished && r.Desyncs == 0 && r.AllAgree && r.ReplayMatches && m.OutsideAllowList == 0;
        Console.WriteLine(ok ? "OK: in sync" : "FAIL: out of sync");
        return ok ? 0 : 1;
    }

    private static bool IsSafeId(string id) =>
        id.Length is > 0 and <= 64 && id.All(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_' or '-');

    private static string YesNo(bool value) => value ? "yes" : "no";

    private static bool Int(Dictionary<string, string> flags, string name, int fallback, out int value)
    {
        value = fallback;
        return !flags.TryGetValue(name, out string? text) || int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    private static int UsageError(string message)
    {
        Console.Error.WriteLine($"error: {message}");
        Console.Error.WriteLine(Usage);
        return 2;
    }
}
