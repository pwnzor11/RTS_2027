// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Globalization;
using Rts.Data;
using Rts.Net;

namespace Rts.Tools;

/// <summary>
/// `Tools lan soak` (M9-03): plays a headless LAN match (host plus clients, every slot a host-run AI) through the lockstep layer and
/// reports how many state hashes were compared and how many disagreed (0 expected). Exit codes: 0 in sync, 1 desync, stall or data
/// error, 2 bad arguments or transport not available.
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
        "         Exit 3 when the AI cannot play the mission (the reason is printed).";

    private static readonly string[] SoakOptions = ["players", "ticks", "latency-ms", "jitter-ms", "loss", "seed", "delay", "tier", "udp"];

    private static readonly string[] MissionSoakOptions = ["mission", "peers", "choices", "ticks", "latency-ms", "jitter-ms", "loss", "seed", "delay", "tier"];

    /// <summary>Runs `lan ...` (args exclude the leading "lan").</summary>
    public static int Run(string[] args)
    {
        if (args.Length == 0) return UsageError("missing subcommand (soak)");
        return args[0] switch
        {
            "soak" => Soak(args[1..]),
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
