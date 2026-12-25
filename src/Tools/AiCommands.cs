// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Rts.AI;
using Rts.Data;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;
using Rts.Sim.World;

namespace Rts.Tools;

/// <summary>
/// `Tools ai match` and `Tools ai matrix`: headless AI-vs-AI games (M1.5-06). Every seed generates a map and is
/// played twice with the start positions swapped. Exit codes: 0 ok, 1 data error, 2 bad arguments.
/// </summary>
public static class AiCommands
{
    private const int DefaultTier = 2;
    private const string Usage =
        "usage: ai match --a <aiId>[:<tier>] --b <aiId>[:<tier>] [--seeds 8] [--ticks 30000] [--size 64] [--out file.md] [--record-dir dir] [--flat 1] [--starts alt|slot|swap] [--start economy|army] [--first 1] [--faction-a authority|directorate|left_behind|expedition] [--faction-b ...] [--layout 1|2] [--biome rust_belt|glass_coast|mountains|ash_plains] [--income 1] [--mopup on|off] [--ledger 1] [--frozen 6000] [--trace N --game G [--econ 1]]\n" +
        "         --layout / --biome (M12-12) build the map with the biome generator (size 64 = small, 96 = medium, else large) instead of the synthetic map; layout 2 is the zoned layout, no flag = unchanged. --income prints harvested credits at 3/5/10 min.\n" +
        "         example (M7-10): ai match --a tiered:2 --b tiered:2 --faction-a expedition --faction-b authority --size 96 --seeds 4   (an Expedition side gets ocean north+south edges; 96 = medium)\n" +
        "       ai matrix --ai <aiId> [--faction authority|directorate] [--tiers 1-5] [--seeds 4] [--ticks 30000] [--size 64] [--layout 1|2] [--out file.md]\n" +
        "       ai matrix --players 2-4 [--ai tiered] [--tiers 3] [--faction authority|directorate|mixed] [--biome rust_belt|glass_coast|mountains|ash_plains|all] [--size s|m|l|<cells>] [--layout 1|2] [--seeds 2] [--ticks 25000] [--out file.md]\n" +
        "       ai timeline --a <aiId>[:<tier>] --b <aiId>[:<tier>] [--seed 1] [--ticks 30000] [--size 64] [--swap 0|1] [--trace N] [--dump 1] [--layout 1|2] [--biome ...]\n" +
        "       ai commander --a <aiId>[:<tier>] --b <aiId>[:<tier>] --provider openai|anthropic [--model <name>] [--seed 1] [--ticks 30000] [--size 64] [--swap 0|1] [--faction-a <f>] [--faction-b <f>] [--out dir]   (side A = LLM commander; key from OPENAI_API_KEY or ANTHROPIC_API_KEY)\n" +
        "       ai duel --a <spec> --b <spec> [--count 1] [--count-b N] [--ticks 3000] [--gap 12]   (spec = id[:n][,id[:n]...], e.g. auth_tank:3,auth_turret:1)\n" +
        "       ai mirror --a <aiId>[:<tier>] [--faction authority|...] [--seed 1] [--ticks 6000] [--size 96] [--layout 1] [--biome rust_belt] [--show 12]\n" +
        "         (s32) a mirror game, both AIs on one random stream: prints the first tick at which player 0 is no longer the 180-degree image of player 1\n" +
        "  <tier> is 1..5 or recruit|regular|veteran|elite|commissar (default regular). Seeds are first..first+N-1 (first defaults to 1).";

    private static readonly string[] MatchOptions = ["standing", "a", "b", "seeds", "ticks", "size", "out", "record-dir", "flat", "starts", "start", "first", "faction-a", "faction-b", "trace", "game", "extras", "layout", "biome", "income", "gaps", "mopup", "ledger", "econ", "frozen", "handicap-a", "handicap-b"];
    private static readonly string[] TimelineOptions = ["a", "b", "seed", "ticks", "size", "swap", "trace", "dump", "faction-a", "faction-b", "layout", "biome"];
    private static readonly string[] MirrorOptions = ["a", "seed", "ticks", "size", "faction", "layout", "biome", "show"];
    private static readonly string[] DuelsOptions = ["units", "a", "b", "budget", "seeds", "ticks", "out", "shard", "mirror"];
    private static readonly string[] DuelOptions = ["a", "b", "count", "count-b", "ticks", "gap"];
    private static readonly string[] MatrixOptions = ["ai", "tiers", "seeds", "ticks", "size", "out", "faction", "players", "biome", "layout"];

    /// <summary>Runs `ai ...` (args exclude the leading "ai").</summary>
    public static int Run(string[] args)
    {
        if (args.Length == 0) return UsageError("missing subcommand (match or matrix)");
        string[] rest = args[1..];
        return args[0] switch
        {
            "match" => Match(rest),
            "matrix" => Matrix(rest),
            "timeline" => Timeline(rest),
            "mirror" => Mirror(rest),
            "commander" => CommanderMatchCommand.Run(rest),
            "duel" => Duel(rest),
            "duels" => Duels(rest),   // s41 M13-43
            "ffa" => Ffa(rest),
            _ => UsageError($"unknown subcommand '{args[0]}'"),
        };
    }

    // ---- ai match -----------------------------------------------------------------------------

    private static int Match(string[] args)
    {
        if (!MatchSetup.TryParse(args, MatchOptions, out var flags, out var positional, out string? error) || positional.Count > 0)
            return UsageError(error ?? $"unexpected argument '{positional[0]}'");
        if (!Common(flags, 8, out int seeds, out int ticks, out int size, out error)) return UsageError(error!);
        if (!flags.TryGetValue("a", out string? aArg) || !flags.TryGetValue("b", out string? bArg))
            return UsageError("--a and --b are required");

        if (!LoadData(out var world, out var tiers)) return 1;
        if (!ParseSide(aArg, tiers!, out AiSide? a, out error) || !ParseSide(bArg, tiers!, out AiSide? b, out error))
            return UsageError(error!);
        // M3-14: cross-faction matches (default authority for both sides).
        if (flags.TryGetValue("faction-a", out string? fa) && !(Enum.TryParse(fa.Replace("_", ""), true, out Faction facA) && (a = a! with { Faction = facA }) is not null))
            return UsageError("--faction-a must be authority, directorate, left_behind or expedition");
        if (flags.TryGetValue("faction-b", out string? fb) && !(Enum.TryParse(fb.Replace("_", ""), true, out Faction facB) && (b = b! with { Faction = facB }) is not null))
            return UsageError("--faction-b must be authority, directorate, left_behind or expedition");

        // S22: --mopup on|off switches the mop-up (finishing a beaten enemy) for both sides; default = the profile's (on for tiers with respond_to_attacks)
        if (flags.TryGetValue("mopup", out string? mopupArg))
        {
            if (mopupArg is not ("on" or "off")) return UsageError("--mopup must be on or off");
            a = a! with { Profile = a.Profile.WithMopup(mopupArg == "on") };
            b = b! with { Profile = b.Profile.WithMopup(mopupArg == "on") };
        }
        // S38 (M5-15): --handicap-a / --handicap-b (10..200, default 100) belong to the A/B side and follow it when the start sides swap
        if (!ParseHandicap(flags, "handicap-a", out int handicapA, out error) || !ParseHandicap(flags, "handicap-b", out int handicapB, out error)) return UsageError(error!);
        a = a! with { Handicap = handicapA }; b = b! with { Handicap = handicapB };
        if (!ParseMapChoice(flags, out MapChoice? choice, out error)) return UsageError(error!);
        _income = flags.ContainsKey("income");
        _gapsOn = flags.ContainsKey("gaps");
        bool army = false;
        if (flags.TryGetValue("start", out string? startArg))
        {
            if (startArg == "army") army = true;
            else if (startArg != "economy") return UsageError("--start must be economy or army");
        }
        if (!Int(flags, "first", 1, out int firstSeed) || firstSeed < 1) return UsageError("--first must be a positive integer");
        string? recordDir = flags.TryGetValue("record-dir", out string? rd) ? rd : null;
        // M4-16 round 3: --trace N --game G (with --first S --seeds 1) prints a per-side diagnostic line every N ticks for game G of the pair only
        if (!Int(flags, "trace", 0, out _traceEvery) || !Int(flags, "game", 0, out _traceGame)) return UsageError("--trace and --game must be integers");
        _extras = flags.ContainsKey("extras");
        _ledger = null;   // S23: per-type made/lost (created on the first game)
        _ledgerOn = flags.ContainsKey("ledger");
        _standing = flags.TryGetValue("standing", out string? standingFile) ? new StreamWriter(standingFile) : null;   // S74
        _econ = flags.ContainsKey("econ");   // S23 (M13-23): with --trace, an economy line per side (EconDiag)
        // S73: --frozen N reports games where nothing was bought, built or lost for N ticks or more
        if (!Int(flags, "frozen", 0, out _frozenTicks)) return UsageError("--frozen must be a non-negative integer");
        _frozenDraws = 0;
        _extraSum = new long[2, 4];
        var clock = Stopwatch.StartNew();
        MatchTally tally;
        try { tally = PlayPair(world!, a!, b!, seeds, ticks, size, recordDir, verbose: true, flat: flags.ContainsKey("flat"), startMode: flags.TryGetValue("starts", out string? sm) ? sm : "alt", start: army ? AiStartMode.Army : AiStartMode.Economy, firstSeed: firstSeed, mapChoice: choice); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            Console.Error.WriteLine($"error: {e.Message}");
            return 1;
        }
        clock.Stop();

        string table = MatchTable(a!, b!, tally, seeds, ticks, size, choice);
        Console.WriteLine(table);
        if (_frozenTicks > 0) Console.WriteLine($"frozen: {_frozenDraws} of {tally.Draws} draws (nothing bought or lost for the last {_frozenTicks} ticks or more)");
        if (_extras)
            for (int side = 0; side < 2; side++)
                Console.WriteLine($"Left Behind extras, side {(side == 0 ? "A" : "B")}: games with a Hauler {_extraSum[side, 0]}/{tally.Games}, salvage orders {_extraSum[side, 1]}, ash drained from wrecks {_extraSum[side, 2]}, Second Drift orders {_extraSum[side, 3]}");
        _standing?.Dispose();
        if (_ledger is not null)
            foreach (string line in _ledger.Lines(tally.Games)) Console.WriteLine(line);
        PrintSpeed(tally.Ticks, clock);
        return WriteOut(flags, table);
    }

    /// <summary>Reads an integer handicap flag (10..200, default 100).</summary>
    internal static bool ParseHandicap(Dictionary<string, string> flags, string name, out int percent, out string? error)
    {
        percent = SimSetup.DefaultHandicap; error = null;
        if (!flags.TryGetValue(name, out string? text)) return true;
        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out percent) && percent >= SimSetup.MinHandicap && percent <= SimSetup.MaxHandicap) return true;
        error = $"--{name} must be an integer {SimSetup.MinHandicap} to {SimSetup.MaxHandicap}";
        return false;
    }

    private static string MatchTable(AiSide a, AiSide b, MatchTally t, int seeds, int ticks, int size, MapChoice? choice = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# AI match: {a.Label} (A) vs {b.Label} (B)");
        if (a.Handicap != SimSetup.DefaultHandicap || b.Handicap != SimSetup.DefaultHandicap)
        {
            sb.AppendLine();
            sb.AppendLine($"Handicap (percent of production speed and income): A {a.Handicap}, B {b.Handicap}.");
        }
        sb.AppendLine();
        sb.AppendLine($"{seeds} seeds x 2 (start positions swapped), {ticks} ticks per game, map size {size}{(choice is null ? "" : $", {choice.Value.BiomeName} layout {choice.Value.Layout}")}.");
        sb.AppendLine();
        sb.AppendLine("| Games | A wins | B wins | Draws | Avg end tick | A win % | AdjW | AdjL | AdjEven |");
        sb.AppendLine("|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        sb.AppendLine($"| {t.Games} | {t.AWins} | {t.BWins} | {t.Draws} | {t.AvgEndTick} | {Pct(t.AWins, t.Games)} | {t.AdjWins} | {t.AdjLosses} | {t.AdjEven} |");
        sb.AppendLine().AppendLine($"Wins by start corner: start 0 (4,4) {t.StartWins[0]}, start 1 (mirror) {t.StartWins[1]}. Wins by player slot: slot 0 {t.SlotWins[0]}, slot 1 {t.SlotWins[1]}.");
        if (t.Draws > 0)
        {
            sb.AppendLine().AppendLine($"Draw tiebreak (remaining health): A ahead in {t.DrawsAAhead}, B ahead in {t.DrawsBAhead}, level in {t.Draws - t.DrawsAAhead - t.DrawsBAhead}.");
            sb.AppendLine().AppendLine("Adjudicated draws (time limit, score = army + structures without walls + credits; a side wins at 10 % more, else even): AdjW A ahead, AdjL B ahead, AdjEven level. The W-L-D columns are unchanged.");
        }
        return sb.ToString();
    }

    // ---- ai matrix ----------------------------------------------------------------------------

    private static int Matrix(string[] args)
    {
        if (!MatchSetup.TryParse(args, MatrixOptions, out var flags, out var positional, out string? error) || positional.Count > 0)
            return UsageError(error ?? $"unexpected argument '{positional[0]}'");
        if (flags.ContainsKey("players") || flags.ContainsKey("biome")) return MultiMatrix(flags);
        if (!Common(flags, 4, out int seeds, out int ticks, out int size, out error)) return UsageError(error!);
        if (!flags.TryGetValue("ai", out string? aiId)) return UsageError("--ai is required");
        if (!AiRegistry.Contains(aiId)) return UsageError($"unknown AI '{aiId}' (known: {string.Join(", ", AiRegistry.Ids)})");
        if (!ParseTiers(flags.TryGetValue("tiers", out string? tierArg) ? tierArg : "1-5", out List<int>? list, out error))
            return UsageError(error!);

        Faction faction = Faction.Authority;
        if (flags.TryGetValue("faction", out string? facArg) && !Enum.TryParse(facArg, true, out faction))
            return UsageError("--faction must be authority or directorate");
        if (!ParseMapChoice(flags, out MapChoice? mchoice, out error)) return UsageError(error!);
        if (!LoadData(out var world, out var profiles)) return 1;
        int n = list!.Count;
        var wins = new int[n, n];    // wins of row tier over column tier
        var draws = new int[n, n];
        var ahead = new int[n, n];   // draws in which the row tier has more remaining health
        var games = new int[n, n];
        long totalTicks = 0;
        var clock = Stopwatch.StartNew();
        try
        {
            for (int r = 0; r < n; r++)
                for (int c = r; c < n; c++)
                {
                    var sa = new AiSide(aiId, profiles![list[r] - 1], faction);
                    var sb = new AiSide(aiId, profiles[list[c] - 1], faction);
                    MatchTally t = PlayPair(world!, sa, sb, seeds, ticks, size, null, verbose: false,
                        start: aiId == AiRegistry.SkirmisherId ? AiStartMode.Army : AiStartMode.Economy, mapChoice: mchoice);
                    totalTicks += t.Ticks;
                    games[r, c] = t.Games; draws[r, c] = t.Draws; wins[r, c] = t.AWins; ahead[r, c] = t.DrawsAAhead;
                    games[c, r] = t.Games; draws[c, r] = t.Draws; ahead[c, r] = c == r ? t.DrawsAAhead : t.DrawsBAhead; wins[c, r] = c == r ? t.AWins : t.BWins;
                }
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        {
            Console.Error.WriteLine($"error: {e.Message}");
            return 1;
        }
        clock.Stop();

        var md = new StringBuilder();
        md.AppendLine($"# AI tier matrix: {aiId} ({faction})");
        md.AppendLine();
        md.AppendLine($"Row tier's win % against the column tier. {seeds} seeds x 2 sides per cell, {ticks} ticks per game, map size {size}. Draws count as non-wins.");
        md.AppendLine();
        WriteMatrix(md, "Win %", list, profiles!, (r, c) => Pct(wins[r, c], games[r, c]));
        md.AppendLine();
        WriteMatrix(md, "Draw %", list, profiles!, (r, c) => Pct(draws[r, c], games[r, c]));
        md.AppendLine();
        md.AppendLine("Draws are decided by remaining health (both sides alive at the tick limit); the table below counts a win plus every draw in which the row tier is ahead.");
        md.AppendLine();
        WriteMatrix(md, "Win % incl. draws ahead on health", list, profiles!, (r, c) => Pct(wins[r, c] + ahead[r, c], games[r, c]));
        string text = md.ToString();
        Console.WriteLine(text);
        PrintSpeed(totalTicks, clock);
        return WriteOut(flags, text);
    }

    // ---- ai matrix --players (M4-12) -------------------------------------------------------------

    private static readonly (string Name, Biome Biome)[] BiomeNames =
        [("rust_belt", Biome.RustBelt), ("glass_coast", Biome.GlassCoast), ("mountains", Biome.Mountains), ("ash_plains", Biome.AshPlains)];

    /// <summary>
    /// M4-12: free-for-all games of N equal AIs per biome. Every seed is played N times with the sides rotated over the starts, so each
    /// side (and each faction, with --faction mixed) plays from every start. Reports per biome: decisive games, draws at the tick limit
    /// (stalls), the average end tick and, per START, the win share and the outlast share (of all opponent pairs, how often the player
    /// at that start lasted longer: 50 % is fair for any N).
    /// </summary>
    private static int MultiMatrix(Dictionary<string, string> flags)
    {
        if (!Int(flags, "players", 2, out int players) || players < 2 || players > 4) return UsageError("--players must be 2..4");
        if (!Int(flags, "seeds", 2, out int seeds) || seeds < 1) return UsageError("--seeds must be a positive integer");
        if (!Int(flags, "ticks", 25000, out int ticks) || ticks < 1) return UsageError("--ticks must be a positive integer");
        string aiId = flags.TryGetValue("ai", out string? ai) ? ai : AiRegistry.TieredId;
        if (!AiRegistry.Contains(aiId)) return UsageError($"unknown AI '{aiId}'");
        if (!ParseTiers(flags.TryGetValue("tiers", out string? tierArg) ? tierArg : "3", out List<int>? tierList, out string? error)) return UsageError(error!);
        string facArg = flags.TryGetValue("faction", out string? fa) ? fa : "authority";
        if (facArg is not ("authority" or "directorate" or "mixed")) return UsageError("--faction must be authority, directorate or mixed");
        var biomes = new List<(string Name, Biome Biome)>();
        string biomeArg = flags.TryGetValue("biome", out string? ba) ? ba : "all";
        foreach ((string name, Biome b) in BiomeNames) if (biomeArg == "all" || biomeArg == name) biomes.Add((name, b));
        if (biomes.Count == 0) return UsageError("--biome must be rust_belt, glass_coast, mountains, ash_plains or all");
        string sizeArg = flags.TryGetValue("size", out string? sa) ? sa : "m";
        MapSize? sizeClass = sizeArg switch { "s" => MapSize.Small, "m" => MapSize.Medium, "l" => MapSize.Large, _ => null };
        int cells = 0;
        if (sizeClass is null && (!int.TryParse(sizeArg, NumberStyles.None, CultureInfo.InvariantCulture, out cells) || cells < MapGenerator.MinSize || cells > SimConstants.MaxMapCells))
            return UsageError($"--size must be s, m, l or {MapGenerator.MinSize}..{SimConstants.MaxMapCells}");
        int layout = MapGenerator.CurrentLayout;
        if (flags.TryGetValue("layout", out string? layArg) && (!int.TryParse(layArg, NumberStyles.None, CultureInfo.InvariantCulture, out layout) || layout is not (1 or 2)))
            return UsageError("--layout must be 1 or 2");
        if (!LoadData(out var world, out var profiles)) return 1;

        var md = new StringBuilder();
        md.AppendLine($"# AI free-for-all: {players} x {aiId} ({facArg})");
        md.AppendLine();
        md.AppendLine($"{seeds} seeds x {players} rotations per biome, {ticks} ticks per game, map size {sizeArg}. Win % and outlast % are per start position (outlast: share of opponent pairs the player at that start outlived or, both alive, out-healthed; 50 % is fair).");
        long totalTicks = 0;
        var clock = Stopwatch.StartNew();
        string? mapNote = null;
        foreach (int tier in tierList!)
        {
            DifficultyProfile profile = profiles![tier - 1];
            md.AppendLine();
            md.AppendLine($"## Tier {profile.Id}");
            md.AppendLine();
            md.Append("| Biome | Games | Decisive | Draws | Avg end tick |");
            for (int st = 0; st < players; st++) md.Append($" start {st} win / outlast |");
            md.AppendLine();
            md.Append("|---|---:|---:|---:|---:|");
            for (int st = 0; st < players; st++) md.Append("---:|");
            md.AppendLine();
            foreach ((string bname, Biome biome) in biomes)
            {
                int games = 0, decisive = 0, draws = 0;
                long endSum = 0;
                var startWins = new int[players];
                var outlast = new int[players];
                var pairs = new int[players];
                for (int seed = 1; seed <= seeds; seed++)
                {
                    MapData map = MultiMap(biome, sizeClass, cells, players, (ulong)seed, out string? note, layout);
                    mapNote ??= note;
                    for (int rot = 0; rot < players; rot++)
                    {
                        var sides = new List<AiSide>();
                        for (int i = 0; i < players; i++)
                        {
                            Faction f = facArg == "directorate" || (facArg == "mixed" && (i & 1) == 1) ? Faction.Directorate : Faction.Authority;
                            sides.Add(new AiSide(aiId, profile, f));
                        }
                        AiMultiResult r;
                        // the game seed differs per rotation too: with equal sides a rotation alone would replay the same game
                        try { r = AiMatchRunner.PlayN(map, world!.Rules, world.RulesHash, (ulong)(seed * 16 + rot), sides, rot, ticks); }
                        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
                        {
                            Console.Error.WriteLine($"error: {e.Message}");
                            return 1;
                        }
                        games++;
                        totalTicks += r.EndTick;
                        endSum += r.EndTick;
                        if (r.Winner >= 0) { decisive++; startWins[r.Start[r.Winner]]++; } else draws++;
                        for (int a = 0; a < players; a++)
                            for (int b = 0; b < players; b++)
                            {
                                if (a == b) continue;
                                pairs[r.Start[a]]++;
                                if (r.Outlasted(a, b)) outlast[r.Start[a]]++;
                            }
                        Console.WriteLine($"tier {profile.Id} {bname} seed {seed} rot {rot}: {(r.Winner >= 0 ? $"side {r.Winner} (start {r.Start[r.Winner]}) wins" : "draw")} at tick {r.EndTick}; defeat ticks {string.Join(",", r.DefeatTick)}");
                    }
                }
                md.Append($"| {bname} | {games} | {decisive} | {draws} | {(games == 0 ? 0 : endSum / games)} |");
                for (int st = 0; st < players; st++) md.Append($" {Pct(startWins[st], games)} / {Pct(outlast[st], pairs[st])} |");
                md.AppendLine();
            }
        }
        if (mapNote is not null) md.AppendLine().AppendLine(mapNote);
        clock.Stop();
        string text = md.ToString();
        Console.WriteLine(text);
        PrintSpeed(totalTicks, clock);
        return WriteOut(flags, text);
    }

    /// <summary>
    /// M4-12: the map for an N-player matrix game. Uses <see cref="MapGenerator.Generate(MapGenParams)"/> (biome, size class, players,
    /// seed). While that generator still returns fewer than N starts (the M4-02 stub returns the 2-player map), a stand-in is built:
    /// the top-left quadrant of the generated map mirrored into all four quadrants (4-fold symmetric, a start in every corner), checked
    /// for connectivity, and <paramref name="note"/> says so. An explicit cell size always uses the legacy generator (plus the stand-in).
    /// </summary>
    private static MapData MultiMap(Biome biome, MapSize? sizeClass, int cells, int players, ulong seed, out string? note, int layout = MapGenerator.CurrentLayout)
    {
        note = null;
        MapData m = sizeClass is MapSize sc ? MapGenerator.Generate(new MapGenParams(biome, sc, players, seed, null, OceanEdges.None, layout)) : MapGenerator.Generate(cells, seed);
        if (m.StartPositions.Count >= players) return m;
        note = $"Note: the map generator returned {m.StartPositions.Count} starts for {players} players (M4-02 not merged yet), so these games used a stand-in: the generated map's top-left quadrant mirrored into all four corners. Biome is not used by the stand-in.";
        for (ulong attempt = 0; attempt < 10; attempt++)
        {
            MapData src = attempt == 0 ? m : sizeClass is MapSize sc2 ? MapGenerator.Generate(new MapGenParams(biome, sc2, players, seed + attempt * 1000)) : MapGenerator.Generate(cells, seed + attempt * 1000);
            MapData q = QuadMirror(src, players);
            if (MapGenerator.IsConnected(q, Locomotion.Tracked)) return q;
        }
        throw new InvalidOperationException($"no connected {players}-start stand-in map from seed {seed}");
    }

    /// <summary>Mirrors the top-left quadrant into the other three (x, y and both), so every corner is a copy of the first start's.</summary>
    private static MapData QuadMirror(MapData m, int players)
    {
        int w = m.Width, h = m.Height, n = w * h;
        var tpl = new ushort[n]; var land = new LandType[n]; var hgt = new byte[n]; var ov = new OverlayKind[n]; var den = new byte[n];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int sx = x < (w + 1) / 2 ? x : w - 1 - x, sy = y < (h + 1) / 2 ? y : h - 1 - y;
                int d = y * w + x, src = sy * w + sx;
                tpl[d] = m.Template[src]; land[d] = m.Land[src]; hgt[d] = m.HeightLevel[src]; ov[d] = m.Overlay[src]; den[d] = m.Density[src];
            }
        CellCoord s0 = m.StartPositions[0];
        var corners = new List<CellCoord> { s0, new(w - 1 - s0.X, h - 1 - s0.Y), new(w - 1 - s0.X, s0.Y), new(s0.X, h - 1 - s0.Y) };
        return new MapData(m.Name + "_quad", m.Theater, w, h, tpl, land, hgt, ov, den, corners.GetRange(0, Math.Max(2, players)));
    }

    private static void WriteMatrix(StringBuilder md, string title, List<int> tiers, IReadOnlyList<DifficultyProfile> profiles,
        Func<int, int, string> cell)
    {
        md.AppendLine($"## {title}");
        md.AppendLine();
        md.Append("| row \\ col |");
        foreach (int t in tiers) md.Append($" {profiles[t - 1].Id} |");
        md.AppendLine();
        md.Append("|---|");
        foreach (int _ in tiers) md.Append("---:|");
        md.AppendLine();
        for (int r = 0; r < tiers.Count; r++)
        {
            md.Append($"| **{profiles[tiers[r] - 1].Id}** |");
            for (int c = 0; c < tiers.Count; c++) md.Append($" {cell(r, c)} |");
            md.AppendLine();
        }
    }


    // ---- ai mirror (s32) ----------------------------------------------------------------------

    /// <summary>s32 start-corner bias probe: plays a mirror game (same faction, same AI, same random stream for both) on a point-symmetric
    /// generated map and reports the first tick at which the two sides stop being 180-degree images of each other (map, money, buildings,
    /// vehicles, infantry), with the differing entries.</summary>
    private static int Mirror(string[] args)
    {
        if (!MatchSetup.TryParse(args, MirrorOptions, out var flags, out var positional, out string? error) || positional.Count > 0)
            return UsageError(error ?? $"unexpected argument '{positional[0]}'");
        if (!Int(flags, "seed", 1, out int seed) || seed < 1) return UsageError("--seed must be a positive integer");
        if (!Int(flags, "ticks", 6000, out int ticks) || !Int(flags, "size", 96, out int size) || !Int(flags, "show", 12, out int show))
            return UsageError("--ticks, --size and --show must be integers");
        if (!flags.TryGetValue("a", out string? aArg)) return UsageError("--a is required");
        if (!LoadData(out var world, out var tiers)) return 1;
        if (!ParseSide(aArg, tiers!, out AiSide? a, out error)) return UsageError(error!);
        Faction f = Faction.Authority;
        if (flags.TryGetValue("faction", out string? fArg) && !Enum.TryParse(fArg.Replace("_", ""), true, out f))
            return UsageError("--faction must be authority, directorate, left_behind or expedition");
        if (!flags.ContainsKey("layout")) flags["layout"] = "1";
        if (!flags.ContainsKey("biome")) flags["biome"] = "rust_belt";
        if (!ParseMapChoice(flags, out MapChoice? choice, out error)) return UsageError(error!);
        SimRules rules = world!.Rules;
        (MapData map, IReadOnlyList<CellCoord>? landing) = BuildMatchMap(choice, f, f, size, seed);
        int W = map.Width, H = map.Height, n = W * H;
        // s36 (M13-31): the probe images player 1 by the map's own symmetry (rot2, mirror_x or mirror_y): the one with the fewest differing cells.
        int Diff(Func<int, int, int> img)
        {
            int d = 0;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x, j = img(x, y);
                    if (map.Land[i] != map.Land[j] || map.Overlay[i] != map.Overlay[j] || map.Density[i] != map.Density[j] || map.HeightLevel[i] != map.HeightLevel[j]) d++;
                }
            return d;
        }
        var syms = new (string Name, bool FlipX, bool FlipY)[] { ("180-degree", true, true), ("mirror_x", true, false), ("mirror_y", false, true) };
        int[] diffs = syms.Select(sy => Diff((x, y) => (sy.FlipY ? H - 1 - y : y) * W + (sy.FlipX ? W - 1 - x : x))).ToArray();
        int best = Array.IndexOf(diffs, diffs.Min());
        (string symName, bool fx, bool fy) = syms[best];
        int mapDiff = diffs[best];
        Console.WriteLine($"# mirror {f} {a!.Label} seed {seed}, {W}x{H}: map cells not equal to their {symName} image: {mapDiff} (180-degree {diffs[0]}, mirror_x {diffs[1]}, mirror_y {diffs[2]}); starts {string.Join(" ", map.StartPositions)}");
        var sim = new Simulation(new SimSetup((ulong)seed, map, 2, rules, world.RulesHash)
        {
            Factions = f == Faction.Authority ? null : [f, f], NoRebuildDefeat = true,
            LandingMarkers = landing ?? Array.Empty<CellCoord>(),
        });
        SkirmishStart.Apply(sim);
        var driver = new AiDriver((ulong)seed) { SharedRandomForMirrorProbe = true };
        if (!AiRegistry.TryCreate(a.AiId, a.Profile, out IAiPlayer? aiA) || !AiRegistry.TryCreate(a.AiId, a.Profile, out IAiPlayer? aiB)) return UsageError("unknown AI");
        driver.Add(0, aiA!, a.Profile);
        driver.Add(1, aiB!, a.Profile);
        List<string> Side(int p, bool image)
        {
            var list = new List<string>();
            int pw = W * 256, ph = H * 256;
            for (int i = 1; i < sim.Buildings.Capacity; i++)
            {
                if (!sim.Buildings.Slots.IsIndexAlive(i) || sim.Buildings.Player[i] != p) continue;
                BuildingType bt = rules.Buildings[sim.Buildings.TypeIndex[i]];
                CellCoord c = sim.Buildings.Cell[i];
                if (image) c = new CellCoord(fx ? W - c.X - bt.FootprintW : c.X, fy ? H - c.Y - bt.FootprintH : c.Y);
                list.Add($"B {bt.Id} {c.X},{c.Y} hp{sim.Buildings.Health[i]}");
            }
            void Mob(MobileStore st, string kind, Func<int, string> id)
            {
                for (int i = 1; i < st.Capacity; i++)
                {
                    if (!st.Slots.IsIndexAlive(i) || st.Player[i] != p) continue;
                    LeptonCoord q = st.Position[i];
                    if (image) q = new LeptonCoord(fx ? pw - q.X : q.X, fy ? ph - q.Y : q.Y);
                    list.Add($"{kind} {id(st.TypeIndex[i])} {q.X},{q.Y} hp{st.Health[i]} {st.Mission[i]}");
                }
            }
            Mob(sim.Units, "V", t => rules.Vehicles[t].Id);
            Mob(sim.Infantry, "I", t => rules.Infantry[t].Id);
            list.Sort(StringComparer.Ordinal);
            list.Add($"$ cash {sim.Players.Cash[p]} stored {sim.Players.Stored[p]}");
            return list;
        }
        var pending = new List<Command>();
        var history = new List<(int Tick, Command C)>();
        string Cmd(Command c) => $"{c.Kind} subj {SubjectName(c.Subject)} cell {(c.Player == 1 && c.Cell.X >= 0 && (c.Cell.X | c.Cell.Y) != 0 ? new CellCoord(fx ? W - 1 - c.Cell.X : c.Cell.X, fy ? H - 1 - c.Cell.Y : c.Cell.Y) : c.Cell)} arg {c.Arg}";
        string SubjectName(EntityId id)
        {
            if (id.IsNone) return "-";
            foreach (MobileStore st in new MobileStore[] { sim.Units, sim.Infantry })
                if (st.Slots.IsAlive(id)) return (st == sim.Units ? rules.Vehicles[st.TypeIndex[id.Index]].Id : rules.Infantry[st.TypeIndex[id.Index]].Id);
            if (sim.Buildings.Slots.IsAlive(id)) return rules.Buildings[sim.Buildings.TypeIndex[id.Index]].Id;
            return "?";
        }
        for (int t = 0; t < ticks; t++)
        {
            int before = pending.Count;
            driver.Collect(sim, pending);
            for (int i = before; i < pending.Count; i++) history.Add((sim.Tick, pending[i]));
            sim.Step(pending);
            pending.RemoveAll(c => c.ExecTick < sim.Tick);
            List<string> s0 = Side(0, false), s1 = Side(1, true);
            if (s0.SequenceEqual(s1)) continue;
            Console.WriteLine($"first divergence at tick {sim.Tick} (player 0 at {map.StartPositions[0]} v the {symName} image of player 1):");
            var h0 = history.Where(x => x.C.Player == 0 && x.Tick >= sim.Tick - 60).Select(x => $"t{x.Tick} {Cmd(x.C)}").ToList();
            var h1 = history.Where(x => x.C.Player == 1 && x.Tick >= sim.Tick - 60).Select(x => $"t{x.Tick} {Cmd(x.C)}").ToList();
            foreach (string x in h0.Except(h1).Take(show)) Console.WriteLine("  p0 cmd only: " + x);
            foreach (string x in h1.Except(h0).Take(show)) Console.WriteLine("  p1 cmd only (imaged): " + x);
            var only0 = s0.Except(s1).Take(show).ToList(); var only1 = s1.Except(s0).Take(show).ToList();
            foreach (string x in only0) Console.WriteLine("  p0 only: " + x);
            foreach (string x in only1) Console.WriteLine("  p1 only (imaged): " + x);
            return 0;
        }
        Console.WriteLine($"no divergence in {ticks} ticks");
        return 0;
    }

    // ---- ai timeline --------------------------------------------------------------------------

    /// <summary>Plays one game and prints when each side first got income and first owned each type (M2-14 balance pass).</summary>
    private static int Timeline(string[] args)
    {
        if (!MatchSetup.TryParse(args, TimelineOptions, out var flags, out var positional, out string? error) || positional.Count > 0)
            return UsageError(error ?? $"unexpected argument '{positional[0]}'");
        if (!Common(flags, 1, out _, out int ticks, out int size, out error)) return UsageError(error!);
        if (!Int(flags, "seed", 1, out int seed) || seed < 1) return UsageError("--seed must be a positive integer");
        if (!Int(flags, "swap", 0, out int swap) || swap > 1) return UsageError("--swap must be 0 or 1");
        bool dump = flags.ContainsKey("dump");
        if (!Int(flags, "trace", 0, out int trace)) return UsageError("--trace must be a non-negative integer");
        if (!flags.TryGetValue("a", out string? aArg) || !flags.TryGetValue("b", out string? bArg)) return UsageError("--a and --b are required");
        if (!LoadData(out var world, out var tiers)) return 1;
        if (!ParseSide(aArg, tiers!, out AiSide? a, out error) || !ParseSide(bArg, tiers!, out AiSide? b, out error)) return UsageError(error!);

        SimRules rules = world!.Rules;
        if (!ParseMapChoice(flags, out MapChoice? tchoice, out error)) return UsageError(error!);
        Faction tfa = Faction.Authority, tfb = Faction.Authority;
        if ((flags.TryGetValue("faction-a", out string? tfaArg) && !Enum.TryParse(tfaArg.Replace("_", ""), true, out tfa))
            || (flags.TryGetValue("faction-b", out string? tfbArg) && !Enum.TryParse(tfbArg.Replace("_", ""), true, out tfb)))
            return UsageError("--faction-a / --faction-b must be authority, directorate, left_behind or expedition");
        (MapData map, IReadOnlyList<CellCoord>? landing) = BuildMatchMap(tchoice, tfa, tfb, size, seed);
        if (swap == 1) { var st = new List<CellCoord>(map.StartPositions); st.Reverse(); map = new MapData(map.Name, map.Theater, map.Width, map.Height, map.Template.ToArray(), map.Land.ToArray(), map.HeightLevel.ToArray(), map.Overlay.ToArray(), map.Density.ToArray(), st); }
        var sim = new Simulation(new SimSetup((ulong)seed, map, 2, rules, world.RulesHash)
        {
            Factions = tfa == Faction.Authority && tfb == Faction.Authority ? null : [tfa, tfb], NoRebuildDefeat = true,   // M4-17 (D-173)
            LandingMarkers = landing ?? Array.Empty<CellCoord>(),   // M7-10: public map data for the Expedition AI, as `ai match` passes it
        });
        SkirmishStart.Apply(sim);
        var driver = new AiDriver((ulong)seed);
        if (!AiRegistry.TryCreate(a!.AiId, a.Profile, out IAiPlayer? aiA) || !AiRegistry.TryCreate(b!.AiId, b.Profile, out IAiPlayer? aiB)) return UsageError("unknown AI");
        driver.Add(0, aiA!, a.Profile);
        driver.Add(1, aiB!, b.Profile);

        var firstOwned = new Dictionary<string, int>[2] { new(), new() };
        var firstIncome = new[] { -1, -1 };
        var firstDamage = -1;
        var health = new Dictionary<ulong, int>();
        var prevMoney = new[] { sim.Players.Cash[0] + sim.Players.Stored[0], sim.Players.Cash[1] + sim.Players.Stored[1] };
        var cashLog = new List<string>();
        var income = new long[2];
        int startField = FieldUnits(sim);
        var pending = new List<Command>();
        int winner = -1;
        for (int t = 0; t < ticks; t++)
        {
            driver.Collect(sim, pending);
            sim.Step(pending);
            pending.RemoveAll(c => c.ExecTick < sim.Tick);
            for (int p = 0; p < 2; p++)
            {
                int money = sim.Players.Cash[p] + sim.Players.Stored[p];
                if (money > prevMoney[p] && firstIncome[p] < 0 && sim.Tick > 2) firstIncome[p] = sim.Tick;
                if (money > prevMoney[p] && sim.Tick > 2) income[p] += money - prevMoney[p];
                prevMoney[p] = money;
            }
            if (sim.Tick % 1200 == 0)
                cashLog.Add($"{sim.Tick}: A {sim.Players.Cash[0]}+{sim.Players.Stored[0]} (income {income[0]}) pw {sim.Players.PowerOut[0]}/{sim.Players.PowerUse[0]} | B {sim.Players.Cash[1]}+{sim.Players.Stored[1]} (income {income[1]}) pw {sim.Players.PowerOut[1]}/{sim.Players.PowerUse[1]}");
            if (trace > 0 && sim.Tick % trace == 0)
            {
                Console.WriteLine(TraceLine(sim));
                Console.WriteLine("      " + AiLine(sim, 0, aiA) + " | " + AiLine(sim, 1, aiB));
            }
            if (sim.Tick % 4 != 0) continue;
            ScanFirst(sim, rules, firstOwned, health, ref firstDamage);
            bool aliveA = !sim.Players.Defeated[0], aliveB = !sim.Players.Defeated[1];
            if (aliveA && aliveB) continue;
            winner = aliveA ? 0 : aliveB ? 1 : -1;
            break;
        }
        Console.WriteLine($"# timeline seed {seed}{(swap == 1 ? " (swapped starts)" : "")}: slot 0 = {a.Label}, slot 1 = {b.Label}; 20 ticks = 1 second");
        Console.WriteLine($"end: tick {sim.Tick} ({sim.Tick / 20}s), winner slot {(winner < 0 ? "none" : winner.ToString())}; first damage anywhere: tick {firstDamage}");
        for (int p = 0; p < 2; p++)
        {
            Console.WriteLine($"slot {p}: first income tick {firstIncome[p]}");
            var parts = new List<string>();
            foreach (var kv in firstOwned[p]) parts.Add($"{kv.Key}@{kv.Value}");
            Console.WriteLine("  first owned: " + string.Join(", ", parts));
        }
        foreach (string line in cashLog) Console.WriteLine("  cash " + line);
        for (int i = 1; i < sim.Units.Capacity; i++)
            if (sim.Units.Slots.IsIndexAlive(i) && rules.Vehicles[sim.Units.TypeIndex[i]].HarvestCapacity > 0)
                Console.WriteLine($"  harvester slot {sim.Units.Player[i]}: at {sim.Units.Position[i].X / 256},{sim.Units.Position[i].Y / 256} mission {sim.Units.Mission[i]} step {sim.Economy.HarvestState[i]} goal {sim.Economy.Goal[i].X},{sim.Economy.Goal[i].Y} last {sim.Economy.LastFieldCell[i].X},{sim.Economy.LastFieldCell[i].Y} cargo {sim.Economy.Cargo[i]} hp {sim.Units.Health[i]}");
        if (dump)
            for (int p = 0; p < 2; p++)
            {
                PlayerHud hud = sim.HudFor((byte)p);
                var q = new List<string>();
                foreach (QueueView qv in hud.Queues)
                    q.Add($"{qv.Category}:[{string.Join(",", qv.Items.Select(i => (qv.Category is ProductionCategory.Vehicle ? rules.Vehicles[i.TypeIndex].Id : qv.Category is ProductionCategory.Infantry ? rules.Infantry[i.TypeIndex].Id : qv.Category is ProductionCategory.Upgrade ? rules.Upgrades[i.TypeIndex].Id : rules.Buildings[i.TypeIndex].Id) + (i.Stalled ? "(stalled)" : "") + i.ProgressPermille))}] ready {qv.ReadyTypeIndex}");
                Console.WriteLine($"  P{p} hud: cash {hud.Cash}+{hud.Stored} power {hud.PowerOut}/{hud.PowerUse} queues {string.Join(" ", q)}; buildable {hud.Buildable.Count}");
            }
        if (dump)
        {
            for (int i = 1; i < sim.Units.Capacity; i++)
                if (sim.Units.Slots.IsIndexAlive(i))
                    Console.WriteLine($"  unit P{sim.Units.Player[i]} {rules.Vehicles[sim.Units.TypeIndex[i]].Id} at {sim.Units.Position[i].X / 256},{sim.Units.Position[i].Y / 256} mission {sim.Units.Mission[i]} hp {sim.Units.Health[i]} goal {sim.CombatData.At(ActorKind.Vehicle, i).GuardPoint.X},{sim.CombatData.At(ActorKind.Vehicle, i).GuardPoint.Y} tgt {sim.CombatData.At(ActorKind.Vehicle, i).AttackTarget.Kind}:{sim.CombatData.At(ActorKind.Vehicle, i).AttackTarget.Id.Index} chase {sim.CombatData.At(ActorKind.Vehicle, i).ChaseCell.X},{sim.CombatData.At(ActorKind.Vehicle, i).ChaseCell.Y}");
            for (int i = 1; i < sim.Infantry.Capacity; i++)
                if (sim.Infantry.Slots.IsIndexAlive(i))
                    Console.WriteLine($"  inf P{sim.Infantry.Player[i]} {rules.Infantry[sim.Infantry.TypeIndex[i]].Id} at {sim.Infantry.Position[i].X / 256},{sim.Infantry.Position[i].Y / 256} mission {sim.Infantry.Mission[i]} hp {sim.Infantry.Health[i]} goal {sim.CombatData.At(ActorKind.Infantry, i).GuardPoint.X},{sim.CombatData.At(ActorKind.Infantry, i).GuardPoint.Y} tgt {sim.CombatData.At(ActorKind.Infantry, i).AttackTarget.Kind}:{sim.CombatData.At(ActorKind.Infantry, i).AttackTarget.Id.Index}");
            for (int i = 1; i < sim.Buildings.Capacity; i++)
                if (sim.Buildings.Slots.IsIndexAlive(i))
                    Console.WriteLine($"  bldg #{i} P{sim.Buildings.Player[i]} {rules.Buildings[sim.Buildings.TypeIndex[i]].Id} at {sim.Buildings.Cell[i].X},{sim.Buildings.Cell[i].Y} hp {sim.Buildings.Health[i]}");
        }
        if (dump)
            for (int y = 0; y < 30; y++)
            {
                var row = new StringBuilder();
                for (int x = 0; x < 40; x++)
                {
                    var c = new CellCoord(x, y);
                    char ch = sim.Map.BuildingAt(c) != EntityId.None ? 'B' : sim.Map.VehicleAt(c) != EntityId.None ? 'V' : sim.Map.InfantryAt(c, 0) != EntityId.None ? 'i' :
                        sim.Map.OverlayAt(c) != OverlayKind.None ? (char)('0' + Math.Min(9, (int)sim.Map.DensityAt(c))) : sim.Map.LandAt(c) == LandType.Clear ? '.' : '#';
                    row.Append(ch);
                }
                Console.WriteLine(row);
            }
        Console.WriteLine($"  field (ashfall+pitchblende density units) at start {startField}, at end {FieldUnits(sim)}");
        return 0;
    }

    /// <summary>One line: per slot the mobile actors (infantry+vehicles, harvesters excluded) and their centroid, structures alive.</summary>
    private static string TraceLine(Simulation sim)
    {
        var sb = new StringBuilder($"t{sim.Tick}:");
        for (int p = 0; p < 2; p++)
        {
            int n = 0, hp = 0, b = 0, harvHp = 0; long sx = 0, sy = 0;
            for (int i = 1; i < sim.Units.Capacity; i++)
                if (sim.Units.Slots.IsIndexAlive(i) && sim.Units.Player[i] == p)
                {
                    if (sim.Setup.Rules.Vehicles[sim.Units.TypeIndex[i]].HarvestCapacity > 0) { harvHp += sim.Units.Health[i]; continue; }
                    n++; hp += sim.Units.Health[i]; sx += sim.Units.Position[i].X / 256; sy += sim.Units.Position[i].Y / 256;
                }
            for (int i = 1; i < sim.Infantry.Capacity; i++)
                if (sim.Infantry.Slots.IsIndexAlive(i) && sim.Infantry.Player[i] == p)
                { n++; hp += sim.Infantry.Health[i]; sx += sim.Infantry.Position[i].X / 256; sy += sim.Infantry.Position[i].Y / 256; }
            for (int i = 1; i < sim.Buildings.Capacity; i++)
                if (sim.Buildings.Slots.IsIndexAlive(i) && sim.Buildings.Player[i] == p) b++;
            sb.Append($"  P{p} army {n} hp {hp} at {(n == 0 ? "-" : (sx / n) + "," + (sy / n))} bldg {b} cash {sim.Funds((byte)p)} scraper hp {harvHp};");
        }
        return sb.ToString();
    }

    /// <summary>M4-12: the Recruit framework's own counters for one slot (tier, target, waves, garrison, rescue) and the enemy
    /// buildings its view knows.</summary>
    private static string AiLine(Simulation sim, byte p, IAiPlayer? ai)
    {
        var known = new List<Rts.Sim.View.ViewActor>();
        sim.ViewFor(p).CopyKnownEnemyBuildings(known);
        if (ai is not RecruitAi r) return $"P{p} known {known.Count}";
        return $"P{p} tier {sim.TierOf(p)} known {known.Count} target {r.TargetPlayer} waves {r.Waves} reinf {r.Reinforcements} stale {r.StaleWaves} " +
               $"garrison {r.PeakGarrisoned}/{r.GarrisonOrders} sold {r.StructuresSold} up {r.UpgradesOrdered} air {r.AircraftOrdered} sw {r.SuperweaponsFired} [{r.MilitaryDebug}]";
    }

    private static int FieldUnits(Simulation sim)
    {
        int n = 0;
        for (int y = 0; y < sim.Map.Height; y++)
            for (int x = 0; x < sim.Map.Width; x++)
                if (sim.Map.OverlayAt(new CellCoord(x, y)) != OverlayKind.None) n += sim.Map.DensityAt(new CellCoord(x, y));
        return n;
    }

    private static void ScanFirst(Simulation sim, SimRules rules, Dictionary<string, int>[] first, Dictionary<ulong, int> health, ref int firstDamage)
    {
        for (int i = 1; i < sim.Buildings.Capacity; i++)
            if (sim.Buildings.Slots.IsIndexAlive(i))
                Note(first, sim.Buildings.Player[i], rules.Buildings[sim.Buildings.TypeIndex[i]].Id, sim.Tick);
        for (int i = 1; i < sim.Units.Capacity; i++)
            if (sim.Units.Slots.IsIndexAlive(i))
            {
                Note(first, sim.Units.Player[i], rules.Vehicles[sim.Units.TypeIndex[i]].Id, sim.Tick);
                Damage(health, 2UL << 40 | (ulong)i << 8 | (uint)sim.Units.Slots.GenerationOf(i) & 0xFF, sim.Units.Health[i], sim.Tick, ref firstDamage);
            }
        for (int i = 1; i < sim.Infantry.Capacity; i++)
            if (sim.Infantry.Slots.IsIndexAlive(i))
            {
                Note(first, sim.Infantry.Player[i], rules.Infantry[sim.Infantry.TypeIndex[i]].Id, sim.Tick);
                Damage(health, 3UL << 40 | (ulong)i << 8 | (uint)sim.Infantry.Slots.GenerationOf(i) & 0xFF, sim.Infantry.Health[i], sim.Tick, ref firstDamage);
            }
    }

    private static void Note(Dictionary<string, int>[] first, int player, string id, int tick)
    {
        if (player < 0 || player > 1) return;
        first[player].TryAdd(id, tick);
    }

    private static void Damage(Dictionary<ulong, int> health, ulong key, int hp, int tick, ref int firstDamage)
    {
        if (health.TryGetValue(key, out int prev) && hp < prev && firstDamage < 0) firstDamage = tick;
        health[key] = hp;
    }

    // ---- ai ffa (M4-12) ------------------------------------------------------------------------

    private static readonly string[] FfaOptions = ["players", "tier", "seed", "rot", "ticks", "size", "trace", "faction"];

    /// <summary>M4-12: one traced free-for-all game (the `ai matrix --players` setup for one seed and rotation), to find stalls.</summary>
    private static int Ffa(string[] args)
    {
        if (!MatchSetup.TryParse(args, FfaOptions, out var flags, out var positional, out string? error) || positional.Count > 0)
            return UsageError(error ?? $"unexpected argument '{positional[0]}'");
        if (!Int(flags, "players", 4, out int players) || players < 2 || players > 4) return UsageError("--players must be 2..4");
        if (!Int(flags, "tier", 3, out int tier) || tier < 1 || tier > 5) return UsageError("--tier must be 1..5");
        if (!Int(flags, "seed", 1, out int seed) || !Int(flags, "rot", 0, out int rot) || !Int(flags, "ticks", 25000, out int ticks)
            || !Int(flags, "size", 64, out int size) || !Int(flags, "trace", 2500, out int trace) || trace < 1) return UsageError("bad number");
        string fac = flags.TryGetValue("faction", out string? fa) ? fa : "authority";
        if (!LoadData(out var world, out var profiles)) return 1;
        MapData map = MultiMap(Biome.RustBelt, null, size, players, (ulong)seed, out _);
        int n = players;
        var slotOf = new int[n];
        var factions = new Faction[n];
        var sides = new AiSide[n];
        for (int i = 0; i < n; i++)
        {
            sides[i] = new AiSide(AiRegistry.TieredId, profiles![tier - 1], fac == "directorate" || (fac == "mixed" && (i & 1) == 1) ? Faction.Directorate : Faction.Authority);
            slotOf[i] = (i + rot) % n;
            factions[slotOf[i]] = sides[i].Faction;
        }
        ulong gameSeed = (ulong)(seed * 16 + rot);
        var sim = new Simulation(new SimSetup(gameSeed, map, n, world!.Rules, world.RulesHash) { Factions = factions, NoRebuildDefeat = true });   // M4-17 (D-173)
        SkirmishStart.Apply(sim);
        var driver = new AiDriver(gameSeed);
        var ais = new IAiPlayer?[n];
        for (int i = 0; i < n; i++)
        {
            AiRegistry.TryCreate(sides[i].AiId, sides[i].Profile, out IAiPlayer? created);
            ais[slotOf[i]] = created;
            driver.Add((byte)slotOf[i], created!, sides[i].Profile);
        }
        var pending = new List<Command>();
        for (int t = 0; t < ticks; t++)
        {
            driver.Collect(sim, pending);
            sim.Step(pending);
            pending.RemoveAll(c => c.ExecTick < sim.Tick);
            if (sim.Tick % trace != 0) continue;
            Console.WriteLine($"t{sim.Tick}");
            for (byte p = 0; p < n; p++)
            {
                int army = 0, bldg = 0;
                for (int i = 1; i < sim.Units.Capacity; i++) if (sim.Units.Slots.IsIndexAlive(i) && sim.Units.Player[i] == p) army++;
                for (int i = 1; i < sim.Infantry.Capacity; i++) if (sim.Infantry.Slots.IsIndexAlive(i) && sim.Infantry.Player[i] == p) army++;
                for (int i = 1; i < sim.Buildings.Capacity; i++) if (sim.Buildings.Slots.IsIndexAlive(i) && sim.Buildings.Player[i] == p) bldg++;
                Console.WriteLine($"   P{p}{(sim.Players.Defeated[p] ? " DEFEATED" : "")} mobiles {army} bldg {bldg} funds {sim.Funds(p)} {AiLine(sim, p, ais[p])}");
            }
        }
        SimRules rules = world.Rules;
        for (int i = 1; i < sim.Units.Capacity; i++)
            if (sim.Units.Slots.IsIndexAlive(i))
                Console.WriteLine($"  unit P{sim.Units.Player[i]} {rules.Vehicles[sim.Units.TypeIndex[i]].Id} at {sim.Units.Position[i].X / 256},{sim.Units.Position[i].Y / 256} {sim.Units.Mission[i]} hp {sim.Units.Health[i]} goal {sim.CombatData.At(ActorKind.Vehicle, i).GuardPoint}");
        for (int i = 1; i < sim.Infantry.Capacity; i++)
            if (sim.Infantry.Slots.IsIndexAlive(i))
                Console.WriteLine($"  inf P{sim.Infantry.Player[i]} {rules.Infantry[sim.Infantry.TypeIndex[i]].Id} at {sim.Infantry.Position[i].X / 256},{sim.Infantry.Position[i].Y / 256} {sim.Infantry.Mission[i]} hp {sim.Infantry.Health[i]}");
        for (int i = 1; i < sim.Buildings.Capacity; i++)
            if (sim.Buildings.Slots.IsIndexAlive(i))
                Console.WriteLine($"  bldg P{sim.Buildings.Player[i]} {rules.Buildings[sim.Buildings.TypeIndex[i]].Id} at {sim.Buildings.Cell[i].X},{sim.Buildings.Cell[i].Y} hp {sim.Buildings.Health[i]}");
        return 0;
    }

    // ---- ai duel ------------------------------------------------------------------------------

    private static int Duel(string[] args)
    {
        if (!MatchSetup.TryParse(args, DuelOptions, out var flags, out var positional, out string? error) || positional.Count > 0)
            return UsageError(error ?? $"unexpected argument '{positional[0]}'");
        if (!Int(flags, "count", 1, out int countA) || countA < 1 || countA > 40) return UsageError("--count must be 1..40");
        if (!Int(flags, "count-b", countA, out int countB) || countB < 1 || countB > 40) return UsageError("--count-b must be 1..40");
        if (!Int(flags, "ticks", 3000, out int ticks) || ticks < 1) return UsageError("--ticks must be a positive integer");
        if (!Int(flags, "gap", 12, out int gap) || gap < 2 || gap > 40) return UsageError("--gap must be 2..40 (cells between the two groups)");
        if (!flags.TryGetValue("a", out string? specA) || !flags.TryGetValue("b", out string? specB)) return UsageError("--a and --b are required");
        if (!LoadData(out var world, out _)) return 1;
        SimRules rules = world!.Rules;
        MapData map = Flatten(MapGenerator.Generate(64, 1));
        var sim = new Simulation(new SimSetup(1, map, 2, rules, world.RulesHash));
        int cy = map.Height / 2, cxA = map.Width / 2 - gap / 2, cxB = map.Width / 2 + (gap + 1) / 2;
        var groupA = SpawnSpec(sim, rules, 0, specA, countA, cxA, cy, -1, out string? errA);
        var groupB = SpawnSpec(sim, rules, 1, specB, countB, cxB, cy, 1, out string? errB);
        if (errA is not null || errB is not null) return UsageError(errA ?? errB!);
        var cmds = new List<Command>();
        ushort seq = 0;
        foreach (var (id, kind) in groupA) if (kind != ActorKind.Building) cmds.Add(new Command(0, 0, seq++, CommandKind.AttackMove, id, EntityId.None, new CellCoord(cxB, cy), (int)kind));
        foreach (var (id, kind) in groupB) if (kind != ActorKind.Building) cmds.Add(new Command(0, 1, seq++, CommandKind.AttackMove, id, EntityId.None, new CellCoord(cxA, cy), (int)kind));
        int end = ticks;
        int hpA0 = Health(sim, 0), hpB0 = Health(sim, 1);
        for (int t = 0; t < ticks; t++)
        {
            sim.Step(cmds);
            cmds.RemoveAll(c => c.ExecTick < sim.Tick);
            if (sim.Tick % 4 != 0) continue;
            if (Alive(sim, 0) == 0 || Alive(sim, 1) == 0) { end = sim.Tick; break; }
        }
        int aliveA = Alive(sim, 0), aliveB = Alive(sim, 1);
        string result = aliveA > 0 && aliveB == 0 ? "A wins" : aliveB > 0 && aliveA == 0 ? "B wins" : aliveA == 0 ? "mutual kill" : "no result";
        Console.WriteLine($"| {specA} x{countA} vs {specB} x{countB} | {result} | tick {end} ({end / 20}s) | A left {aliveA} ({Health(sim, 0)}/{hpA0} hp) | B left {aliveB} ({Health(sim, 1)}/{hpB0} hp) |");
        return 0;
    }

    /// <summary>
    /// s41 (M13-43): `ai duels` plays equal-cost unit-v-unit matchups without AI (<see cref="DuelMatrix"/>). <c>--units</c> is a ';'-separated
    /// list of side specs (<c>id[:w][+id[:w]]</c>; default every armed ground unit); every pair of different factions is played (<c>--mirror 1</c>
    /// also plays same-faction pairs), or just <c>--a</c> v <c>--b</c>. <c>--shard i/n</c> plays every n-th pair (cluster fan-out).
    /// Prints one line per matchup and writes CSV to <c>--out</c>.
    /// </summary>
    private static int Duels(string[] args)
    {
        if (!MatchSetup.TryParse(args, DuelsOptions, out var flags, out var positional, out string? error) || positional.Count > 0)
            return UsageError(error ?? $"unexpected argument '{positional[0]}'");
        if (!Int(flags, "budget", 3000, out int budget) || budget < 100) return UsageError("--budget must be at least 100");
        if (!Int(flags, "seeds", 4, out int seeds) || seeds < 1) return UsageError("--seeds must be positive");
        if (!Int(flags, "ticks", 3000, out int ticks) || ticks < 1) return UsageError("--ticks must be positive");
        if (!Int(flags, "mirror", 0, out int mirror)) return UsageError("--mirror must be 0 or 1");
        int shard = 0, shards = 1;
        if (flags.TryGetValue("shard", out string? sh))
        {
            string[] p = sh.Split('/');
            if (p.Length != 2 || !int.TryParse(p[0], out shard) || !int.TryParse(p[1], out shards) || shards < 1 || shard < 0 || shard >= shards)
                return UsageError("--shard must be i/n");
        }
        if (!LoadData(out var world, out _)) return 1;
        SimRules rules = world!.Rules;
        var pairs = new List<(string A, string B)>();
        try
        {
            if (flags.TryGetValue("a", out string? a) && flags.TryGetValue("b", out string? b)) pairs.Add((a, b));
            else
            {
                List<string> units = flags.TryGetValue("units", out string? list)
                    ? list.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
                    : DuelMatrix.DefaultRoster(rules);
                for (int i = 0; i < units.Count; i++)
                    for (int j = i + 1; j < units.Count; j++)
                        if (mirror == 1 || DuelMatrix.FactionOfSpec(rules, units[i]) != DuelMatrix.FactionOfSpec(rules, units[j]))
                            pairs.Add((units[i], units[j]));
            }
            var rows = new List<DuelMatrix.Summary>();
            for (int k = shard; k < pairs.Count; k += shards)
            {
                var s = DuelMatrix.Play(rules, world.RulesHash, pairs[k].A, pairs[k].B, budget, seeds, ticks);
                rows.Add(s);
                Console.WriteLine($"| {s.A} | {s.B} | {s.MeanScore,5} | {s.WinsA}-{s.WinsB}-{s.Draws} | {s.MeanEndTick / 20}s | {s.SpentA} v {s.SpentB} |");
            }
            if (flags.TryGetValue("out", out string? outPath)) File.WriteAllText(outPath, DuelMatrix.Csv(rows));
        }
        catch (ArgumentException ex) { return UsageError(ex.Message); }
        return 0;
    }

    private static bool IsStructure(SimRules rules, string part)
    {
        int colon = part.IndexOf(':');
        return SimRules.IndexOf(rules.Buildings, colon < 0 ? part : part[..colon], t => t.Id) >= 0;
    }

    /// <summary>Spawns a side from a spec "id[:n][,id[:n]...]" (n defaults to <paramref name="defaultCount"/>); mobile groups stand in
    /// a 4-row block, a structure stands in front of the block with a power plant behind it.</summary>
    private static List<(EntityId Id, ActorKind Kind)> SpawnSpec(Simulation sim, SimRules rules, byte player, string spec, int defaultCount,
        int cx, int cy, int dir, out string? error)
    {
        error = null;
        var all = new List<(EntityId, ActorKind)>();
        int slot = 0, structures = 0;
        bool plantPlaced = false;
        // structures first, so the mobile block cannot sit on their cells
        var parts = new List<string>(spec.Split(',', StringSplitOptions.RemoveEmptyEntries));
        parts.Sort((x, y) => IsStructure(rules, y).CompareTo(IsStructure(rules, x)));
        foreach (string part in parts)
        {
            int colon = part.IndexOf(':');
            string id = colon < 0 ? part : part[..colon];
            int count = defaultCount;
            if (colon >= 0 && !int.TryParse(part[(colon + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out count)) { error = $"bad count in '{part}'"; return all; }
            int v = SimRules.IndexOf(rules.Vehicles, id, t => t.Id), inf = SimRules.IndexOf(rules.Infantry, id, t => t.Id), b = SimRules.IndexOf(rules.Buildings, id, t => t.Id);
            if (v < 0 && inf < 0 && b < 0) { error = $"unknown unit or structure '{id}'"; return all; }
            for (int i = 0; i < count; i++, slot++)
            {
                if (b >= 0)
                {
                    BuildingType bt = rules.Buildings[b];
                    EntityId bid = sim.PlaceBuilding(player, b, new CellCoord(cx - dir * 2, cy - 3 + structures++ * (bt.FootprintH + 1)));
                    if (bid == EntityId.None) { error = $"cannot place '{id}'"; return all; }
                    all.Add((bid, ActorKind.Building));
                    int plant = SimRules.IndexOf(rules.Buildings, "auth_power", x => x.Id);
                    if (!plantPlaced && plant >= 0) { plantPlaced = true; sim.PlaceBuilding(player, plant, new CellCoord(cx + dir * 6, cy - 6)); }
                }
                else if (inf >= 0)
                {
                    int cell = slot / InfantryStore.SubSlotCount;
                    all.Add((sim.SpawnInfantry(player, inf, new CellCoord(cx - dir * (cell / 6), cy - 3 + cell % 6), slot % InfantryStore.SubSlotCount), ActorKind.Infantry));
                }
                else all.Add((sim.SpawnVehicle(player, v, new CellCoord(cx - dir * (2 + slot / 6), cy - 3 + slot % 6)), ActorKind.Vehicle));
            }
        }
        return all;
    }

    /// <summary>Mobile actors plus the non-power structures of the side (the duel ends when this is 0).</summary>
    private static int Alive(Simulation sim, byte player)
    {
        int n = 0;
        for (int i = 1; i < sim.Units.Capacity; i++) if (sim.Units.Slots.IsIndexAlive(i) && sim.Units.Player[i] == player) n++;
        for (int i = 1; i < sim.Infantry.Capacity; i++) if (sim.Infantry.Slots.IsIndexAlive(i) && sim.Infantry.Player[i] == player) n++;
        for (int i = 1; i < sim.Buildings.Capacity; i++)
            if (sim.Buildings.Slots.IsIndexAlive(i) && sim.Buildings.Player[i] == player && sim.Setup.Rules.Buildings[sim.Buildings.TypeIndex[i]].PrimaryWeapon >= 0) n++;
        return n;
    }

    private static int Health(Simulation sim, byte player)
    {
        long h = 0;
        for (int i = 1; i < sim.Units.Capacity; i++) if (sim.Units.Slots.IsIndexAlive(i) && sim.Units.Player[i] == player) h += sim.Units.Health[i];
        for (int i = 1; i < sim.Infantry.Capacity; i++) if (sim.Infantry.Slots.IsIndexAlive(i) && sim.Infantry.Player[i] == player) h += sim.Infantry.Health[i];
        for (int i = 1; i < sim.Buildings.Capacity; i++)
            if (sim.Buildings.Slots.IsIndexAlive(i) && sim.Buildings.Player[i] == player && sim.Setup.Rules.Buildings[sim.Buildings.TypeIndex[i]].PrimaryWeapon >= 0) h += sim.Buildings.Health[i];
        return (int)h;
    }

    // ---- playing ------------------------------------------------------------------------------

    private sealed record World(Rts.Sim.Rules.SimRules Rules, ulong RulesHash, string RulesDir);

    private sealed class MatchTally
    {
        public int[] StartWins = new int[2];
        public int[] SlotWins = new int[2];
        public int Games, AWins, BWins, Draws, DrawsAAhead, DrawsBAhead;
        public int AdjWins, AdjLosses, AdjEven;   // S24 (M13-23): draws at the tick limit, adjudicated by score (A's view)
        public long Ticks, EndTickSum;
        public long AvgEndTick => Games == 0 ? 0 : EndTickSum / Games;
    }

    /// <summary>Same size and start positions, but all ground clear, flat, no overlays (isolates map features).</summary>
    private static MapData Flatten(MapData m)
    {
        int n = m.Width * m.Height;
        return new MapData(m.Name + "_flat", m.Theater, m.Width, m.Height, new ushort[n], new LandType[n], new byte[n],
            new OverlayKind[n], new byte[n], m.StartPositions);
    }

    /// <summary>
    /// The map a headless AI game is played on, and its landing markers (null = none). An Expedition side needs sea: north and south
    /// ocean edges (size class by cells: below 80 small, below 112 medium, else large), and the generator's landing markers go to the
    /// sim. <c>ai match</c> and <c>ai timeline</c> both build their map here, so a timeline traces the game a match plays (S18 DATA-TOOLS-02).
    /// </summary>
    internal static (MapData Map, IReadOnlyList<CellCoord>? Landing) BuildMatchMap(MapChoice? mapChoice, Faction factionA, Faction factionB, int size, int seed)
    {
        bool expedition = factionA == Faction.Expedition || factionB == Faction.Expedition;
        if (mapChoice is MapChoice mc)
        {
            // M12-12: biome generator at a chosen layout. Layout 2 has no ocean edges (the zoned generator ignores them), so an Expedition
            // side plays there without sea lanes; layout 1 keeps the M7-10 north + south ocean for Expedition.
            var gen = MapGenerator.GenerateWithMeta(mc.Params(size, 2, (ulong)seed, expedition ? OceanEdges.North | OceanEdges.South : OceanEdges.None));   // v5: layout 2 builds its sea behind the mains too
            return (gen.Map, expedition ? gen.Meta.Landing : null);
        }
        if (expedition)
        {
            var gen = MapGenerator.GenerateWithMeta(new MapGenParams(Biome.RustBelt, size < 80 ? MapSize.Small : size < 112 ? MapSize.Medium : MapSize.Large, 2, (ulong)seed, null, OceanEdges.North | OceanEdges.South));
            return (gen.Map, gen.Meta.Landing);
        }
        return (MapGenerator.Generate(size, (ulong)seed), null);
    }

    private static MatchTally PlayPair(World w, AiSide a, AiSide b, int seeds, int ticks, int size, string? recordDir, bool verbose, bool flat = false, string startMode = "alt", AiStartMode start = AiStartMode.Economy, int firstSeed = 1, MapChoice? mapChoice = null)
    {
        var tally = new MatchTally();
        if (recordDir is not null) Directory.CreateDirectory(recordDir);
        for (int s = firstSeed; s < firstSeed + seeds; s++)
        {
            // M7-10 / M12-12: the map `ai match` plays on (S18: `ai timeline` builds the very same one)
            (MapData map, IReadOnlyList<CellCoord>? landing) = BuildMatchMap(mapChoice, a.Faction, b.Faction, size, s);
            if (flat) map = Flatten(map);
            for (int g = 0; g < 2; g++)
            {
                if (_traceEvery > 0 && _traceGame > 0 && g + 1 != _traceGame) continue;
                bool aInSlot0 = g == 0;
                // Slot order (who acts first in a tick) must not ride along with the start corner: by default the
                // corners trade slots on even seeds ("alt"); "slot" = corner p for slot p; "swap" = corner 1-p.
                bool swapSlots = startMode == "swap" || (startMode == "alt" && s % 2 == 0);
                FileStream? replay = recordDir is null ? null
                    : File.Create(Path.Combine(recordDir, $"{a.FileLabel}_vs_{b.FileLabel}_seed{s}_g{g + 1}.rtsreplay"));
                AiGameResult r;
                var lbx = _extras ? new LeftBehindExtras(w.Rules) : null;
                if (_ledgerOn) { _ledger ??= new UnitLedger(w.Rules); _ledger.NewGame(); }
                MatchTrace? trace = _traceEvery > 0 ? new MatchTrace(w.Rules, _traceEvery) : null;
                // S24 (M13-23): the game's sim is kept for the end-state score; every game gets at least this observer
                Simulation? endSim = null;
                Action<Simulation, IAiPlayer, IAiPlayer, byte, byte>? obs = (sim, x, y, sa, sb) => endSim = sim;
                var marks = new int[2, 3];
                var firstRefinery = new[] { -1, -1 };      // M7-14: first tick the side owns a live refinery
                var tendersSunk = new int[2];              // M7-14: tenders that left the lane without paying
                var decayAt10 = new int[2];                // M7-14: shipment decay step at 10 minutes
                var tenderPrev = new List<(int Player, long Veh)>();
                var incomePrev = new int[2];
                var shipMarks = new int[2, 3];             // M7-14: shipment credits paid by 3/5/10 min
                bool expo = a.Faction == Faction.Expedition || b.Faction == Faction.Expedition;
                var gapCount = new int[2];
                StallWatch? stall = _frozenTicks > 0 ? new StallWatch() : null;
                if (trace is not null || lbx is not null || expo || _income || _ledgerOn || _gapsOn || _standing is not null || stall is not null)
                    obs = (sim, x, y, sa, sb) =>
                    {
                        endSim = sim;
                        stall?.Observe(sim);
                        _ledger?.Observe(sim, p => p == sa ? 0 : 1);
                        _ledger?.Watch(x, y);
                        if (_standing is not null && sim.Tick % 200 == 0)
                            for (int q = 0; q < 2; q++)
                                if ((q == 0 ? x : y) is RecruitAi ra)
                                {
                                    var v = ra.Standing();
                                    _standing.WriteLine($"{s},{g},{sim.Tick},{q},{v.Army},{v.EnemySeen},{sim.Funds(q == 0 ? sa : sb)},{v.Standing},{v.Peak},{v.Units},{v.Walls},{System.Numerics.BitOperations.PopCount(sim.Players.Upgrades[q == 0 ? sa : sb])}");
                                }
                        trace?.Observe(sim, x, y, sa, sb); lbx?.Observe(sim, x, y, sa, sb);
                        for (int q = 0; q < 2; q++)
                        {
                            byte pl = q == 0 ? sa : sb;
                            if (firstRefinery[q] < 0 && sim.Tick % 20 == 0)
                                for (int bi = 1; bi < sim.Buildings.Capacity; bi++)
                                    if (sim.Buildings.Slots.IsIndexAlive(bi) && sim.Buildings.Player[bi] == pl && sim.Buildings.Health[bi] > 0 && sim.Setup.Rules.Buildings[sim.Buildings.TypeIndex[bi]].Refinery) { firstRefinery[q] = sim.Tick; break; }
                            int inc = sim.StatsOf(pl).ShipmentIncome;
                            // a tender that was in the lane last tick and is gone now, with no payment this tick, was sunk
                            foreach (var (tp, tv) in tenderPrev)
                                if (tp == pl && inc == incomePrev[q] && !sim.Shipments.Tenders.Exists(t => t.Vehicle == tv)) tendersSunk[q]++;
                            incomePrev[q] = inc;
                        }
                        tenderPrev.Clear();
                        foreach (var t in sim.Shipments.Tenders) tenderPrev.Add((t.Player, t.Vehicle));
                        if (sim.Tick == 12000) for (int q = 0; q < 2; q++) decayAt10[q] = sim.Shipments.DecayStep[q == 0 ? sa : sb];
                        if (_gapsOn && sim.Tick == 12000) for (int q = 0; q < 2; q++) gapCount[q] = OneWideGaps(sim, w.Rules, q == 0 ? sa : sb);
                        int m = sim.Tick == 3600 ? 0 : sim.Tick == 6000 ? 1 : sim.Tick == 12000 ? 2 : -1;
                        if (m >= 0) for (int q = 0; q < 2; q++) { PlayerStats ps = sim.StatsOf((byte)(q == 0 ? sa : sb)); marks[q, m] = ps.CreditsHarvested + ps.ShipmentIncome; shipMarks[q, m] = ps.ShipmentIncome; }
                    };
                // M4-16: each game of the pair gets its own game seed (same map), so the two games are independent samples
                // rather than one mirrored game counted twice (docs/balance/m4_16_start_bias.md).
                using (replay) r = AiMatchRunner.Play(map, w.Rules, w.RulesHash, (ulong)(s * 16 + g), a, b, aInSlot0, ticks, replay,
                    BuildInfo.Version, replay is null ? null : RulesBundle.ReadDirectory(w.RulesDir), swapSlots, start,
                    obs, landing, mapLayout: mapChoice?.Layout ?? 0, mapBiome: mapChoice?.Biome);   // S51 D-353
                tally.Games++;
                tally.Ticks += r.EndTick;
                tally.EndTickSum += r.EndTick;
                if (r.Winner >= 0)
                {
                    int slot = r.Winner == 0 ? (aInSlot0 ? 0 : 1) : (aInSlot0 ? 1 : 0);
                    tally.StartWins[swapSlots ? 1 - slot : slot]++;
                    tally.SlotWins[slot]++;
                }
                if (r.Winner == 0) tally.AWins++;
                else if (r.Winner == 1) tally.BWins++;
                else
                {
                    tally.Draws++;
                    if (r.ValueA > r.ValueB) tally.DrawsAAhead++;
                    else if (r.ValueB > r.ValueA) tally.DrawsBAhead++;
                }
                int slotOfA = aInSlot0 ? 0 : 1;
                // S24 (M13-23, D-242): a draw at the tick limit gets a score adjudication; it stays a draw in the W-L-D columns
                string adjNote = "";
                if (r.Winner == -1 && r.EndTick >= ticks && endSim is not null)
                {
                    long scoreA = MatchAdjudication.ScoreOf(endSim, (byte)slotOfA, w.Rules).Total;
                    long scoreB = MatchAdjudication.ScoreOf(endSim, (byte)(1 - slotOfA), w.Rules).Total;
                    int adj = MatchAdjudication.Adjudicate(scoreA, scoreB);
                    if (adj == 0) tally.AdjWins++; else if (adj == 1) tally.AdjLosses++; else tally.AdjEven++;
                    adjNote = $" adj={MatchAdjudication.Label(adj)} score={scoreA}/{scoreB}";
                }
                if (lbx is not null)
                    for (int side = 0; side < 2; side++)
                    {
                        var e = lbx.Of(side == 0 ? slotOfA : 1 - slotOfA);
                        _extraSum[side, 0] += e.Hauler ? 1 : 0; _extraSum[side, 1] += e.Orders; _extraSum[side, 2] += e.Drained; _extraSum[side, 3] += e.Storms;
                    }
                if (verbose)
                {
                    string result = r.Winner == 0 ? "A wins" : r.Winner == 1 ? "B wins" : "draw";
                    Console.WriteLine($"seed {s} game {g + 1} (A in slot {(aInSlot0 ? 0 : 1)}, A at start {(aInSlot0 != swapSlots ? 0 : 1)}): {result} at tick {r.EndTick} (health A {r.ValueA}, B {r.ValueB}){adjNote}");
                    if (start == AiStartMode.Economy)
                        Console.WriteLine($"    A: {Stats(r.StatsA)} | B: {Stats(r.StatsB)}");
                    if (_gapsOn) Console.WriteLine($"    gaps at 12000 (1-wide passable cells between own buildings): A {gapCount[0]} | B {gapCount[1]}");
                    if (stall is not null && endSim is not null)
                    {
                        bool frozen = r.Winner == -1 && stall.Quiet(endSim.Tick) >= _frozenTicks;
                        if (frozen) _frozenDraws++;
                        if (stall.Longest >= _frozenTicks || frozen)
                        {
                            Console.WriteLine($"    stall: longest quiet {stall.Longest} ticks from t{stall.LongestFrom}{(frozen ? $", FROZEN since t{endSim.Tick - stall.Quiet(endSim.Tick)}" : "")}");
                            for (int q = 0; q < 2; q++) Console.WriteLine($"      {(q == 0 ? "A" : "B")} now: {EconDiag.Line(endSim, w.Rules, (byte)(q == 0 ? slotOfA : 1 - slotOfA), endSim.Setup.Map.StartPositions[0])}");
                            for (int q = 0; q < 2; q++) Console.WriteLine($"      {(q == 0 ? "A" : "B")} now: {EconDiag.Where(endSim, w.Rules, (byte)(q == 0 ? slotOfA : 1 - slotOfA))}");
                        }
                    }
                    // M-28 (s66): opt-in end-of-game state hash, to prove a sim speed-up changes nothing
                    if (endSim is not null && Environment.GetEnvironmentVariable("RTS_MATCH_HASH") == "1")
                        Console.WriteLine($"    end state: tick {endSim.Tick} hash 0x{endSim.ComputeStateHash():x16}");
                    if (expo || _income)
                        Console.WriteLine($"    income at 3/5/10 min (harvested + shipments): A {marks[0, 0]}/{marks[0, 1]}/{marks[0, 2]} | B {marks[1, 0]}/{marks[1, 1]}/{marks[1, 2]}");
                    if (expo)
                    {
                        Console.WriteLine($"    econ: first refinery tick A {firstRefinery[0]} B {firstRefinery[1]} | tenders sunk A {tendersSunk[0]} B {tendersSunk[1]} | decay step at 10 min A {decayAt10[0]} B {decayAt10[1]} | shipments 3/5/10 A {shipMarks[0, 0]}/{shipMarks[0, 1]}/{shipMarks[0, 2]} B {shipMarks[1, 0]}/{shipMarks[1, 1]}/{shipMarks[1, 2]}");
                    }
                    if (lbx is not null)
                        Console.WriteLine($"    LB extras A: {lbx.Line(slotOfA)} | B: {lbx.Line(1 - slotOfA)}");
                }
            }
        }
        return tally;
    }

    private static int _traceEvery, _traceGame;
    private static bool _extras, _income, _ledgerOn, _econ, _gapsOn;

    /// <summary>A-11: counts cells that are not under any building whose two opposite neighbours (N+S or E+W) are both cells of this player's buildings.</summary>
    private static int OneWideGaps(Simulation sim, SimRules rules, byte player)
    {
        int mw = sim.Setup.Map.Width, mh = sim.Setup.Map.Height;
        var own = new bool[mw * mh]; var any = new bool[mw * mh];
        for (int i = 1; i < sim.Buildings.Capacity; i++)
        {
            if (!sim.Buildings.Slots.IsIndexAlive(i) || sim.Buildings.Health[i] <= 0) continue;
            BuildingType t = rules.Buildings[sim.Buildings.TypeIndex[i]];
            CellCoord c = sim.Buildings.Cell[i];
            for (int y = c.Y; y < c.Y + t.FootprintH && y < mh; y++)
                for (int x = c.X; x < c.X + t.FootprintW && x < mw; x++) { any[y * mw + x] = true; if (sim.Buildings.Player[i] == player) own[y * mw + x] = true; }
        }
        int n = 0;
        for (int y = 1; y < mh - 1; y++)
            for (int x = 1; x < mw - 1; x++)
                if (!any[y * mw + x] && ((own[(y - 1) * mw + x] && own[(y + 1) * mw + x]) || (own[y * mw + x - 1] && own[y * mw + x + 1]))) n++;
        return n;
    }
    private static int _frozenTicks, _frozenDraws;

    /// <summary>S73: the longest time with the same set of living units and structures (nothing bought, built, sold or lost).</summary>
    private sealed class StallWatch
    {
        private const int Every = 100;
        private long _sig;
        private int _since;
        public int Longest { get; private set; }
        public int LongestFrom { get; private set; }
        public int Quiet(int tick) => tick - _since;

        public void Observe(Simulation sim)
        {
            if (sim.Tick % Every != 0) return;
            long sig = 17;
            for (int i = 1; i < sim.Units.Capacity; i++)
                if (sim.Units.Slots.IsIndexAlive(i)) sig = sig * 31 + (i * 4 + 1) * 1009L + sim.Units.Slots.GenerationOf(i);
            for (int i = 1; i < sim.Infantry.Capacity; i++)
                if (sim.Infantry.Slots.IsIndexAlive(i)) sig = sig * 31 + (i * 4 + 2) * 1009L + sim.Infantry.Slots.GenerationOf(i);
            for (int i = 1; i < sim.Buildings.Capacity; i++)
                if (sim.Buildings.Slots.IsIndexAlive(i)) sig = sig * 31 + (i * 4 + 3) * 1009L + sim.Buildings.Slots.GenerationOf(i);
            if (sig != _sig) { _sig = sig; _since = sim.Tick; }
            else if (sim.Tick - _since > Longest) { Longest = sim.Tick - _since; LongestFrom = _since; }
        }
    }

    private static UnitLedger? _ledger;
    private static StreamWriter? _standing;   // S74: --standing <file>: seed, game, tick, side, army, enemy army seen, funds, structures, most structures, units, wall pieces, upgrades
    private static long[,] _extraSum = new long[2, 4];

    /// <summary>M4-16 round 3: per-side diagnostic lines for one game (tier, army count and value, scrapers, cash, income, structures, waves).</summary>
    private sealed class MatchTrace(SimRules rules, int every)
    {
        private readonly long[] _income = new long[2];
        private readonly int[] _prev = new int[2], _waves = new int[2], _tier = new int[2];
        private readonly HashSet<string>[] _seen = [new(), new()];
        private bool _init;
        private readonly CellCoord[] _home = new CellCoord[2];

        public void Observe(Simulation sim, IAiPlayer ai0, IAiPlayer ai1, byte slotA, byte slotB)
        {
            if (!_init)
            {
                _init = true; _prev[0] = sim.Funds(0); _prev[1] = sim.Funds(1);
                for (int p0 = 0; p0 < 2; p0++)
                    for (int i = 1; i < sim.Buildings.Capacity; i++)
                        if (sim.Buildings.Slots.IsIndexAlive(i) && sim.Buildings.Player[i] == p0) { _home[p0] = sim.Buildings.Cell[i]; break; }
            }
            var ais = new IAiPlayer[2];
            ais[slotA] = ai0; ais[slotB] = ai1;
            for (int p = 0; p < 2; p++)
            {
                int f = sim.Funds((byte)p);
                if (f > _prev[p]) _income[p] += f - _prev[p];
                _prev[p] = f;
                if (ais[p] is RecruitAi r && r.Waves != _waves[p])
                {
                    _waves[p] = r.Waves;
                    Console.WriteLine($"  t{sim.Tick} P{p}{(p == slotA ? "(A)" : "(B)")} WAVE #{r.Waves}: army {ArmyOf(sim, p, out int val)} units value {val}; enemy army {ArmyOf(sim, 1 - p, out int ev)} value {ev}");
                }
                if (sim.TierOf((byte)p) != _tier[p]) { _tier[p] = sim.TierOf((byte)p); Console.WriteLine($"  t{sim.Tick} P{p}{(p == slotA ? "(A)" : "(B)")} reaches tier {_tier[p]} (cash {f})"); }
                for (int i = 1; i < sim.Buildings.Capacity; i++)
                    if (sim.Buildings.Slots.IsIndexAlive(i) && sim.Buildings.Player[i] == p && _seen[p].Add(rules.Buildings[sim.Buildings.TypeIndex[i]].Id))
                        Console.WriteLine($"  t{sim.Tick} P{p}{(p == slotA ? "(A)" : "(B)")} first {rules.Buildings[sim.Buildings.TypeIndex[i]].Id} (cost {rules.Buildings[sim.Buildings.TypeIndex[i]].Cost}, cash {f})");
            }
            if (sim.Tick % every != 0) return;
            for (int p = 0; p < 2; p++)
            {
                int n = ArmyOf(sim, p, out int val), harv = 0, b = 0;
                for (int i = 1; i < sim.Units.Capacity; i++)
                    if (sim.Units.Slots.IsIndexAlive(i) && sim.Units.Player[i] == p && rules.Vehicles[sim.Units.TypeIndex[i]].HarvestCapacity > 0) harv++;
                for (int i = 1; i < sim.Buildings.Capacity; i++)
                    if (sim.Buildings.Slots.IsIndexAlive(i) && sim.Buildings.Player[i] == p) b++;
                string ai = ais[p] is RecruitAi r ? $"waves {r.Waves} up {r.UpgradesOrdered} sold {r.StructuresSold} [{r.MilitaryDebug}]{(r.ExpeditionSite.Length > 0 ? " " + r.ExpeditionSite : "")}" : "";
                Console.WriteLine($"t{sim.Tick} P{p}{(p == slotA ? "(A)" : "(B)")} tier {sim.TierOf((byte)p)} army {n} value {val} scrapers {harv} cash {sim.Funds((byte)p)} income {_income[p]} bldg {b} {ai}");
                if (_econ) Console.WriteLine($"    econ P{p}{(p == slotA ? "(A)" : "(B)")}: {EconDiag.Line(sim, rules, (byte)p, _home[p])}\n    where P{p}: {EconDiag.Where(sim, rules, (byte)p)}\n    {EconDiag.Harvesters(sim, rules, (byte)p)}\n{EconDiag.Grid(sim, rules, default, sim.Setup.Map.StartPositions[p].X - 8, sim.Setup.Map.StartPositions[p].X + 12, sim.Setup.Map.StartPositions[p].Y - 10, sim.Setup.Map.StartPositions[p].Y + 12)}");
            }
        }

        private int ArmyOf(Simulation sim, int p, out int value)
        {
            int n = 0; value = 0;
            for (int i = 1; i < sim.Units.Capacity; i++)
                if (sim.Units.Slots.IsIndexAlive(i) && sim.Units.Player[i] == p)
                {
                    VehicleType v = rules.Vehicles[sim.Units.TypeIndex[i]];
                    if (v.HarvestCapacity > 0) continue;
                    n++; value += v.Cost;
                }
            for (int i = 1; i < sim.Infantry.Capacity; i++)
                if (sim.Infantry.Slots.IsIndexAlive(i) && sim.Infantry.Player[i] == p) { n++; value += rules.Infantry[sim.Infantry.TypeIndex[i]].Cost; }
            return n;
        }
    }

    private static string Stats(AiSideStats s) =>
        $"structures {s.Structures}, units {s.Units}, funds min {s.CashMin} max {s.CashMax} end {s.CashEnd}";

    // ---- arguments ----------------------------------------------------------------------------

    /// <summary>M12-12: the biome and generator layout a match is played on (null = the synthetic <c>MapGenerator.Generate(size, seed)</c> map).</summary>
    internal readonly record struct MapChoice(Biome Biome, int Layout)
    {
        /// <summary>The biome's file-style name.</summary>
        public string BiomeName { get { Biome me = Biome; return BiomeNames.First(b => b.Biome == me).Name; } }

        /// <summary>Generator input for this choice; size class by cells (below 80 small, below 112 medium, else large).</summary>
        public MapGenParams Params(int size, int players, ulong seed, OceanEdges ocean = OceanEdges.None) =>
            new(Biome, size < 80 ? MapSize.Small : size < 112 ? MapSize.Medium : MapSize.Large, players, seed, null, ocean, Layout);
    }

    /// <summary>Reads --layout 1|2 and --biome; null when neither is given (layout 1 and rust_belt fill in whichever is missing).</summary>
    internal static bool ParseMapChoice(Dictionary<string, string> flags, out MapChoice? choice, out string? error)
    {
        choice = null; error = null;
        if (!flags.ContainsKey("layout") && !flags.ContainsKey("biome")) return true;
        int layout = MapGenerator.CurrentLayout;
        if (flags.TryGetValue("layout", out string? la) && (!int.TryParse(la, NumberStyles.None, CultureInfo.InvariantCulture, out layout) || layout is not (1 or 2)))
        { error = "--layout must be 1 or 2"; return false; }
        Biome biome = Biome.RustBelt;
        if (flags.TryGetValue("biome", out string? ba))
        {
            int at = Array.FindIndex(BiomeNames, b => b.Name == ba);
            if (at < 0) { error = "--biome must be rust_belt, glass_coast, mountains or ash_plains"; return false; }
            biome = BiomeNames[at].Biome;
        }
        choice = new MapChoice(biome, layout);
        return true;
    }

    private static bool LoadData(out World? world, out IReadOnlyList<DifficultyProfile>? tiers)
    {
        world = null; tiers = null;
        var rules = MatchSetup.LoadRules(null, out string rulesDir);
        if (rules is null) return false;
        try { tiers = DifficultyLoader.Load(DifficultyLoader.PathBesideRules(rulesDir)); }
        catch (RulesException ex)
        {
            foreach (RulesProblem p in ex.Problems) Console.Error.WriteLine($"{p.File}: {p.Key}: {p.Message}");
            return false;
        }
        world = new World(rules.Sim, rules.RulesHash, rulesDir);
        return true;
    }

    private static bool Common(Dictionary<string, string> flags, int defaultSeeds, out int seeds, out int ticks, out int size, out string? error)
    {
        error = null; ticks = 30000; size = 64;
        if (!Int(flags, "seeds", defaultSeeds, out seeds) || seeds < 1) { error = "--seeds must be a positive integer"; return false; }
        if (!Int(flags, "ticks", 30000, out ticks) || ticks < 1) { error = "--ticks must be a positive integer"; return false; }
        if (!Int(flags, "size", 64, out size) || size < MapGenerator.MinSize || size > Rts.Sim.Core.SimConstants.MaxMapCells)
        { error = $"--size must be {MapGenerator.MinSize}..{Rts.Sim.Core.SimConstants.MaxMapCells}"; return false; }
        return true;
    }

    private static bool Int(Dictionary<string, string> flags, string name, int fallback, out int value)
    {
        value = fallback;
        return !flags.TryGetValue(name, out string? text) || int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    private static bool ParseSide(string text, IReadOnlyList<DifficultyProfile> tiers, out AiSide? side, out string? error)
    {
        side = null; error = null;
        int colon = text.IndexOf(':');
        string id = colon < 0 ? text : text[..colon];
        if (!AiRegistry.Contains(id)) { error = $"unknown AI '{id}' (known: {string.Join(", ", AiRegistry.Ids)})"; return false; }
        DifficultyProfile? profile = null;
        if (colon < 0) profile = tiers[DefaultTier - 1];
        else
        {
            string t = text[(colon + 1)..];
            if (int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out int n) && n >= 1 && n <= tiers.Count) profile = tiers[n - 1];
            else foreach (DifficultyProfile p in tiers) if (p.Id == t) profile = p;
        }
        if (profile is null) { error = $"unknown tier in '{text}'"; return false; }
        side = new AiSide(id, profile);
        return true;
    }

    private static bool ParseTiers(string text, out List<int>? tiers, out string? error)
    {
        tiers = new List<int>(); error = null;
        foreach (string part in text.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            int dash = part.IndexOf('-');
            int lo, hi;
            bool ok;
            if (dash < 0) { ok = int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out lo); hi = lo; }
            else
            {
                ok = int.TryParse(part[..dash], NumberStyles.None, CultureInfo.InvariantCulture, out lo);
                ok &= int.TryParse(part[(dash + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out hi);
            }
            if (!ok || lo < 1 || hi > 5 || lo > hi) { error = $"bad --tiers '{text}' (use e.g. 1-5 or 2,4)"; tiers = null; return false; }
            for (int t = lo; t <= hi; t++) if (!tiers.Contains(t)) tiers.Add(t);
        }
        if (tiers.Count == 0) { error = "--tiers is empty"; tiers = null; return false; }
        tiers.Sort();
        return true;
    }

    // ---- output -------------------------------------------------------------------------------

    private static string Pct(int part, int total) =>
        total == 0 ? "-" : (part * 100 / total).ToString(CultureInfo.InvariantCulture) + "%";

    private static void PrintSpeed(long ticks, Stopwatch clock)
    {
        double seconds = Math.Max(clock.Elapsed.TotalSeconds, 1e-9);
        Console.WriteLine($"simulated {ticks} ticks in {seconds:0.00}s ({(long)(ticks / seconds)} ticks/second)");
    }

    private static int WriteOut(Dictionary<string, string> flags, string text)
    {
        if (!flags.TryGetValue("out", out string? path)) return 0;
        try
        {
            string? dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path, text);
            Console.WriteLine($"wrote {path}");
            return 0;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"error: {e.Message}");
            return 1;
        }
    }

    private static int UsageError(string message)
    {
        Console.Error.WriteLine($"error: {message}");
        Console.Error.WriteLine(Usage);
        return 2;
    }
}
