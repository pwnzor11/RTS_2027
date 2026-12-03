// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Rts.AI;
using Rts.Data;
using Rts.Llm;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Replay;
using Rts.Sim.Rules;

namespace Rts.Tools;

/// <summary>
/// `ai commander` (M5-11): one headless AI-vs-AI game in which side A is an LLM commander, set up the way a skirmish slot with a
/// commander plays (standard AI plus LLM directives, <see cref="Commander"/>). The API key comes only from the environment
/// (OPENAI_API_KEY or ANTHROPIC_API_KEY), never from a flag or a file, and is never written to the output. Output in the --out folder:
/// a replay, <c>directives.log</c> (one line per decision) and <c>summary.md</c>. Pacing: the game waits for each reply before it goes on,
/// so a slow network pauses game time instead of making the reply stale. Exit codes: 0 ok, 1 data or I/O error, 2 bad arguments or no key.
/// </summary>
public static class CommanderMatchCommand
{
    private const string Usage =
        "usage: ai commander --a <aiId>[:<tier>] --b <aiId>[:<tier>] --provider openai|anthropic [--model <name>] [--seed 1] [--ticks 30000] [--size 64] [--out ./commander_run] [--faction-a authority|directorate|left_behind|expedition] [--faction-b ...]\n" +
        "       (S57 A-09: --faction-a / --faction-b choose the commander\'s faction and the opponent\'s, default authority for both; an Expedition side gets the ocean map as in `ai match`)\n" +
        "       the key is read from OPENAI_API_KEY (openai) or ANTHROPIC_API_KEY (anthropic), never from a flag. --model defaults to the provider's default model.\n" +
        "       ai commander --random-directives --a <aiId>[:<tier>] --b <aiId>[:<tier>] [--seed 1] [--random-counters] [--random-only posture,focus,...] ...   (S24: seeded random directives and orders, no model, no key; S36: --random-only keeps only the listed fields, the rest plain, same random stream)\n" +
        "       ai commander --random-openers --a <aiId>[:<tier>] --b <aiId>[:<tier>] [--seed 1] [--swap 0|1] ...   (S56 A-09: the random-opener control: a seeded random opener and tempo from the same menu at tick 0, one re-pick on the model's rule, no model, no key, no directives; add --random-directives to make the directives random too)\n" +
        "       ai commander --random-directives --random-only none --habits homecell,hold,aistrong,economy|all [--habit-permille 1000|sonnet] ...   (S58: Sonnet's habits as a seeded control, applied after --random-only; 'sonnet' = each habit at Sonnet's own rate)";

    private static readonly string[] Options = ["a", "b", "provider", "model", "seed", "ticks", "size", "out", "swap", "random-only", "faction-a", "faction-b", "habits", "habit-permille"];
    private const int DefaultTier = 2;
    private const int WinCheckInterval = 4;

    // Names as ReplyParser reads them, so a directive in the log uses the words the model was asked for.
    private static readonly string[] PostureNames = ["turtle", "balanced", "aggressive", "allin"];
    private static readonly string[] FocusNames = ["economy", "tech", "army", "air", "superweapon"];
    private static readonly string[] MixNames = ["auto", "infantry", "vehicles", "antiair", "antistructure", "antiarmour", "antiinfantry"];
    private static readonly string[] OrderNames = ["clear", "attack", "hold", "raid", "expand", "tech", "reserve"];

    /// <summary>Runs `ai commander` (args are the options after the word "commander").</summary>
    public static int Run(string[] args) =>
        RunWith(args, name => Environment.GetEnvironmentVariable(name), (cfg, key) => ProviderFactory.Create(cfg, key));

    /// <summary>The command with its environment and provider injected (tests use a fake provider and a fake environment).</summary>
    internal static int RunWith(string[] args, Func<string, string?> env, Func<LlmConfig, string, IChatProvider?> makeProvider,
        Func<string, OpenerCatalog>? loadOpeners = null)
    {
        // S24 (M5-12): a bare switch, so it is taken out before the --name value parser sees it
        bool randomDirectives = args.Contains("--random-directives", StringComparer.Ordinal);
        bool randomCounters = args.Contains("--random-counters", StringComparer.Ordinal);   // S47 (M16-A-08): also random counter-building holds
        bool randomOpeners = args.Contains("--random-openers", StringComparer.Ordinal);   // S56 A-09: the random-opener control
        bool randomMode = randomDirectives || randomOpeners;   // no model, no key
        args = args.Where(a => a != "--random-directives" && a != "--random-counters" && a != "--random-openers").ToArray();
        if (randomCounters && !randomDirectives) return UsageError("--random-counters needs --random-directives");
        if (!MatchSetup.TryParse(args, Options, out var flags, out var positional, out string? error) || positional.Count > 0)
            return UsageError(error ?? $"unexpected argument '{positional[0]}'");
        if (!flags.TryGetValue("a", out string? aArg) || !flags.TryGetValue("b", out string? bArg)) return UsageError("--a and --b are required");

        LlmProviderKind kind = LlmProviderKind.None;
        string keyVar = "";
        string providerLabel = randomDirectives ? "none (random directives, seeded)" : "none (random openers, seeded)";
        if (!randomMode)
        {
            if (!flags.TryGetValue("provider", out string? providerArg)) return UsageError("--provider is required (openai or anthropic)");
            switch (providerArg.Trim().ToLowerInvariant())
            {
                case "openai": kind = LlmProviderKind.OpenAiCompatible; keyVar = "OPENAI_API_KEY"; break;
                case "anthropic": kind = LlmProviderKind.Anthropic; keyVar = "ANTHROPIC_API_KEY"; break;
                default: return UsageError("--provider must be openai or anthropic");
            }
            providerLabel = providerArg.Trim();
        }
        if (!Int(flags, "seed", 1, out int seed) || seed < 1) return UsageError("--seed must be a positive integer");
        if (!Int(flags, "ticks", 30000, out int ticks) || ticks < 1) return UsageError("--ticks must be a positive integer");
        if (!Int(flags, "swap", 0, out int swap) || swap > 1) return UsageError("--swap must be 0 or 1");
        if (!Int(flags, "size", 64, out int size) || size < MapGenerator.MinSize || size > SimConstants.MaxMapCells)
            return UsageError($"--size must be {MapGenerator.MinSize}..{SimConstants.MaxMapCells}");
        string outDir = flags.TryGetValue("out", out string? outArg) ? outArg : "commander_run";

        // The key is checked before anything else runs; a missing key ends the command here. Random mode needs no key.
        string key = randomMode ? "" : (env(keyVar) ?? "").Trim();
        if (!randomMode && key.Length == 0)
        {
            Console.Error.WriteLine($"error: {keyVar} is not set. In this window only, set it with: $env:{keyVar} = \"<your key>\"");
            return 2;
        }

        string model = "none";
        LlmConfig? cfg = null;
        if (!randomMode)
        {
            ProviderDefaults defaults = ProviderDefaults.Load(Path.Combine(AppContext.BaseDirectory, "data", "llm", "providers.toml"));
            model = flags.TryGetValue("model", out string? modelArg) && modelArg.Trim().Length > 0 ? modelArg.Trim() : defaults.ModelFor(kind);
            if (model.Length == 0) return UsageError("--model is required (any chat model your account has)");
            cfg = defaults.Resolve(kind, "", model);
        }

        RuleSet? rules = MatchSetup.LoadRules(null, out string rulesDir);
        if (rules is null) return 1;
        IReadOnlyList<DifficultyProfile> tiers;
        try { tiers = DifficultyLoader.Load(DifficultyLoader.PathBesideRules(rulesDir)); }
        catch (RulesException ex)
        {
            foreach (RulesProblem p in ex.Problems) Console.Error.WriteLine($"{p.File}: {p.Key}: {p.Message}");
            return 1;
        }
        if (!ParseSide(aArg, tiers, out AiSide? a, out error)) return UsageError(error!);
        if (!ParseSide(bArg, tiers, out AiSide? b, out error)) return UsageError(error!);

        // S57 A-09: the factions, parsed as `ai match` does; absent = Authority, which keeps the earlier games byte-identical
        if (flags.TryGetValue("faction-a", out string? fa) && !(Enum.TryParse(fa.Replace("_", ""), true, out Faction facA) && IsPlayable(facA) && (a = a! with { Faction = facA }) is not null))
            return UsageError("--faction-a must be authority, directorate, left_behind or expedition");
        if (flags.TryGetValue("faction-b", out string? fb) && !(Enum.TryParse(fb.Replace("_", ""), true, out Faction facB) && IsPlayable(facB) && (b = b! with { Faction = facB }) is not null))
            return UsageError("--faction-b must be authority, directorate, left_behind or expedition");

        IChatProvider? provider = randomMode ? null : makeProvider(cfg!, key);
        if (!randomMode && provider is null)
        {
            Console.Error.WriteLine("error: could not create the provider");
            return 1;
        }
        CallRecorder? recorder = provider is null ? null : new CallRecorder(provider);
        RandomFields keep = RandomFields.All;
        if (flags.TryGetValue("random-only", out string? onlyArg) && (!randomDirectives || !RandomFieldsOf.TryParse(onlyArg, out keep)))
            return UsageError("--random-only needs --random-directives and a comma list of posture, focus, mix, strong, expand, cell, directive, orders, clear, attack, hold, raid, expandto, tech, reserve, all, none");

        Habits habits = Habits.None;
        if (flags.TryGetValue("habits", out string? habitArg) && (!randomDirectives || !HabitsOf.TryParse(habitArg, out habits)))
            return UsageError("--habits needs --random-directives and a comma list of homecell, hold, aistrong, economy, all, none");
        int habitPermille = 1000;
        bool sonnetRates = false;
        if (flags.TryGetValue("habit-permille", out string? hpArg))
        {
            if (hpArg == "sonnet") sonnetRates = true;
            else if (!int.TryParse(hpArg, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out habitPermille) || habitPermille > 1000)
                return UsageError("--habit-permille needs 0..1000 or 'sonnet'");
        }

        // Side A is the commander's slot 0 with its persona and faction name, as the game gives a commander slot.
        string faction = a!.Faction.ToString();   // the name the game passes (Faction.ToString(), e.g. "LeftBehind")
        OpenerCatalog openers;
        try { openers = (loadOpeners ?? (dir => OpenerCatalog.Load(dir)))(Path.GetDirectoryName(DifficultyLoader.PathBesideRules(rulesDir))!); }
        catch (RulesException ex)
        {
            foreach (RulesProblem p in ex.Problems) Console.Error.WriteLine($"{p.File}: {p.Key}: {p.Message}");
            return 1;
        }
        if (randomOpeners && openers.For(a.Faction).Count == 0)
        {
            Console.Error.WriteLine($"error: --random-openers needs openers for {faction} in data/ai/{OpenerCatalog.FileName}; there are none");
            return 1;
        }
        RandomCommanderSource? random = randomMode
            ? new RandomCommanderSource((ulong)seed, size)
            {
                Keep = keep, Counters = randomCounters, Openers = randomOpeners ? openers : null, OpenerFaction = a.Faction,
                OpenersOnly = randomOpeners && !randomDirectives, Habits = habits, HabitPermille = habitPermille, SonnetRates = sonnetRates,
            }
            : null;
        IReadOnlyList<CommanderPersona> personas = PersonaCatalog.Load(Path.Combine(AppContext.BaseDirectory, "data", "llm", "personas.toml"));
        using Commander? commander = recorder is null ? null
            : new Commander(0, recorder, PersonaCatalog.Pick(personas, faction, 0), faction, 0, true, new CommanderChatLog(), 0, openers);

        string fullOut;
        try
        {
            Directory.CreateDirectory(outDir);
            fullOut = Path.GetFullPath(outDir);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Console.Error.WriteLine($"error: cannot create {outDir}: {e.Message}");
            return 1;
        }

        string replayName = $"commander_seed{seed}{(swap == 1 ? "_swap" : "")}.rtsreplay";
        try
        {
            using var replayStream = File.Create(Path.Combine(fullOut, replayName));
            using var log = new StreamWriter(Path.Combine(fullOut, "directives.log"), false, new UTF8Encoding(false)) { AutoFlush = true };
            return Play(new PlayPlan(a!, b!, seed, ticks, size, rules, rulesDir, cfg, providerLabel, model, fullOut, replayName, swap == 1, randomMode),
                commander, recorder, random, replayStream, log, key);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"error: {e.Message}");
            return 1;
        }
    }

    private static bool IsPlayable(Faction f) => f is Faction.Authority or Faction.Directorate or Faction.LeftBehind or Faction.Expedition;

    private sealed record PlayPlan(AiSide A, AiSide B, int Seed, int Ticks, int Size, RuleSet Rules, string RulesDir, LlmConfig? Config,
        string Provider, string Model, string OutDir, string ReplayName, bool Swap, bool Random);

    /// <param name="commander">The LLM commander, or null in random mode.</param>
    /// <param name="recorder">The recording wrapper of the commander's provider, or null in random mode.</param>
    /// <param name="random">The seeded random stand-in for the commander, or null in model mode.</param>
    private static int Play(PlayPlan p, Commander? commander, CallRecorder? recorder, RandomCommanderSource? random, Stream replayStream,
        StreamWriter log, string key)
    {
        // Redacts the key from everything written, as a second guard on top of the providers' own error texts.
        string Redact(string s) => key.Length == 0 ? s : s.Replace(key, "[redacted]", StringComparison.Ordinal);

        // S57 A-09: both Authority (the default) is the earlier game exactly; any other faction goes in through SimSetup.Factions and, for
        // Expedition, the ocean map, the way `ai timeline` sets it up.
        bool mixed = p.A.Faction != Faction.Authority || p.B.Faction != Faction.Authority;
        IReadOnlyList<CellCoord>? landing = null;
        MapData map;
        if (mixed) (map, landing) = AiCommands.BuildMatchMap(null, p.A.Faction, p.B.Faction, p.Size, p.Seed);
        else map = MapGenerator.Generate(p.Size, (ulong)p.Seed);
        if (p.Swap)   // the commander side (slot 0) starts at the other corner, as `ai timeline --swap 1` does
        {
            var st = new List<CellCoord>(map.StartPositions); st.Reverse();
            map = new MapData(map.Name, map.Theater, map.Width, map.Height, map.Template.ToArray(), map.Land.ToArray(), map.HeightLevel.ToArray(),
                map.Overlay.ToArray(), map.Density.ToArray(), st);
        }
        SimSetup setup = MatchSetup.MakeSetup((ulong)p.Seed, map, p.Rules, MatchSetup.Players);
        if (mixed) setup = setup with { Factions = [p.A.Faction, p.B.Faction], LandingMarkers = landing ?? Array.Empty<CellCoord>() };
        var sim = new Simulation(setup);
        SkirmishStart.Apply(sim);

        if (!AiRegistry.TryCreate(p.A.AiId, p.A.Profile, out IAiPlayer? aiA) || !AiRegistry.TryCreate(p.B.AiId, p.B.Profile, out IAiPlayer? aiB))
        {
            Console.Error.WriteLine("error: unknown AI");
            return 2;
        }
        var driver = new AiDriver((ulong)p.Seed);
        driver.Add(0, aiA!, p.A.Profile);
        driver.Add(1, aiB!, p.B.Profile);
        driver.SetDirectiveSource(0, random is not null ? random : commander);
        // Orders go in with the same delay as the directive the driver issues for this slot.
        int orderDelay = Math.Max(1, driver.CommandDelayOverride ?? p.A.Profile.CommandDelayTicks);
        ushort orderSequence = DirectiveCommands.OrderSequenceBase;
        string speaker = random is not null ? (random.OpenersOnly ? "random openers" : "random directives") : commander!.Speaker;

        var replay = new ReplayWriter(replayStream, sim, BuildInfo.Version, RulesBundle.ReadDirectory(p.RulesDir));
        var pending = new List<Command>();
        int fresh = 0, winner = -1, callsSeen = 0, withDirective = 0, errors = 0;
        for (int t = 0; t < p.Ticks; t++)
        {
            driver.Collect(sim, pending);
            if (random?.TakeDecision() is { } decided)
                log.WriteLine(Redact($"tick={sim.Tick} random {Describe(decided)}"));
            // S24 (M5-12): the standing orders of this tick become order commands (none when the reply carried none)
            IReadOnlyList<OrderDraft> orders = commander is not null ? commander.TakeOrders() : random!.TakeOrders();
            if (orders.Count > 0)
                new CommanderReply(null, null, orders).AddOrderCommands(pending, sim.Tick + orderDelay, 0, ref orderSequence);
            // S56 A-09: the build plan (the model's pick, or the control's random pick) goes in the same way
            bool planSent = commander is not null
                ? commander.TakePlanCommand(sim.Tick + orderDelay, 0, ref orderSequence, pending)
                : random!.TakePlanCommand(sim.Tick + orderDelay, 0, ref orderSequence, pending);
            if (planSent && random?.LastPlan is { } rp)
                log.WriteLine(Redact($"tick={sim.Tick} random plan opener={rp.OpenerId} tempo={rp.Tempo.ToString().ToLowerInvariant()}"));
            if (commander is not null && commander.CallsMade > callsSeen)
            {
                // A request started on this tick: wait for its reply so the game does not run past the 600-tick reply window.
                callsSeen = commander.CallsMade;
                CallRecord call = recorder!.WaitForReply();
                double ms = call.LatencyMs;
                if (!call.Result.Ok)
                {
                    errors++;
                    log.WriteLine(Redact($"tick={sim.Tick} error latency_ms={ms:0} reason: {(call.Result.Error ?? "unknown").ReplaceLineEndings(" ")}"));
                }
                else
                {
                    CommanderReply reply = ReplyParser.Parse(call.Result.Text);
                    if (reply.Directive is not null) withDirective++;
                    string say = reply.Say is { } s ? $" say=\"{s.ReplaceLineEndings(" ")}\"" : "";
                    log.WriteLine(Redact($"tick={sim.Tick} ok latency_ms={ms:0} {Describe(reply)}{say}"));
                }
            }

            for (; fresh < pending.Count; fresh++) replay.RecordCommand(pending[fresh]);
            sim.Step(pending);
            pending.RemoveAll(c => c.ExecTick < sim.Tick);
            fresh = pending.Count;
            if (sim.Tick % SimConstants.HashIntervalTicks == 0) replay.RecordHash(sim);
            if (sim.Tick % WinCheckInterval != 0) continue;
            bool aliveA = !sim.Players.Defeated[0], aliveB = !sim.Players.Defeated[1];
            if (aliveA && aliveB) continue;
            winner = aliveA ? 0 : aliveB ? 1 : -1;
            break;
        }
        replay.Finish();

        string winnerText = winner == 0 ? "A (commander side)" : winner == 1 ? "B (standard AI)" : "none (draw at the tick limit)";
        var md = new StringBuilder();
        md.AppendLine("# Commander match");
        md.AppendLine();
        md.AppendLine($"- Side A (LLM commander {speaker}): {p.A.Label}, faction {p.A.Faction}");
        md.AppendLine($"- Side B (standard AI): {p.B.Label}, faction {p.B.Faction}");
        md.AppendLine($"- Provider: {p.Provider}, model: {p.Model}");
        if (p.Random && random!.OpenersOnly) md.AppendLine("- Mode: --random-openers (the random-opener control: seeded random opener and tempo from the faction's menu at tick 0, one re-pick on the model's rule; no model calls, no directives)");
        else if (p.Random) md.AppendLine($"- Mode: --random-directives (seeded random directives and orders, same call schedule; no model calls); fields kept: {random!.Keep}; habits: {random.Habits}{(random.Habits == Habits.None ? "" : random.SonnetRates ? " (Sonnet's rates)" : $" ({random.HabitPermille}/1000)")}; counter holds: {(random.Counters ? "on (--random-counters)" : "off")}" + (random.Openers is not null ? "; random openers: on (--random-openers)" : ""));
        md.AppendLine($"- Seed {p.Seed}, map {p.Size} cells, tick limit {p.Ticks}, starts {(p.Swap ? "swapped (commander at start 1)" : "normal (commander at start 0)")}");
        md.AppendLine($"- Winner: {winnerText}");
        md.AppendLine($"- Ended at tick {sim.Tick} ({sim.Tick / 20} s of game time)");
        md.AppendLine($"- LLM calls: {callsSeen}; replies with a directive: {withDirective}; errors: {errors}");
        if (recorder is not null) md.AppendLine($"- Tokens: input {recorder.InputTokens}; output {recorder.OutputTokens}");
        md.AppendLine($"- Files: {p.ReplayName} (replay), directives.log (one line per decision)");
        File.WriteAllText(Path.Combine(p.OutDir, "summary.md"), Redact(md.ToString()), new UTF8Encoding(false));

        Console.WriteLine($"wrote {p.OutDir}");
        Console.WriteLine($"winner: {winnerText}; ticks {sim.Tick}; LLM calls {callsSeen}; errors {errors}" +
            (recorder is null ? "" : $"; tokens in {recorder.InputTokens} out {recorder.OutputTokens}"));
        return 0;
    }

    private static string Describe(CommanderReply reply)
    {
        string head;
        if (reply.Directive is not { } d) head = "directive: none (last one kept)";
        else
        {
            string target = d.TargetPlayer == 255 ? "ai" : $"slot{d.TargetPlayer}";
            string cell = d.FocusX < 0 || d.FocusY < 0 ? "none" : $"{d.FocusX},{d.FocusY}";
            head = $"directive: posture={Name(PostureNames, d.Posture)} focus={Name(FocusNames, d.Focus)} target={target} " +
                   $"mix={Name(MixNames, d.Mix)} strong={(d.StrongMix ? "yes" : "no")} expand={(d.Expand ? "yes" : "no")} cell={cell}";
        }
        if (reply.Plan is { } plan) head += $" plan: opener={plan.OpenerId} tempo={plan.Tempo.ToString().ToLowerInvariant()}";
        if (reply.OrderList.Count == 0) return head;
        return head + " orders: " + string.Join("; ", reply.OrderList.Select(o =>
            $"slot{o.Slot}={OrderNames[(int)o.Kind]} cell={(o.CellX < 0 ? "none" : $"{o.CellX},{o.CellY}")} amount={o.Amount} minute={o.Minute}"));
    }

    private static string Name(string[] names, byte index) => index < names.Length ? names[index] : "?";

    /// <summary>Holds one provider call's result and how long it took. Written by the call's thread, read by the game thread after the wait.</summary>
    private sealed record CallRecord(ChatResult Result, double LatencyMs);

    /// <summary>
    /// Wraps the real provider: times each call and lets the game loop wait for the reply of the call that just started. Calls are
    /// one at a time (the commander never has two in flight), so the wait always matches the call it follows.
    /// </summary>
    private sealed class CallRecorder : IChatProvider
    {
        private readonly IChatProvider _inner;
        private readonly SemaphoreSlim _finished = new(0);
        private CallRecord? _last;

        public CallRecorder(IChatProvider inner) => _inner = inner;

        /// <summary>S56: tokens the provider reported over the whole game (input, output), for the run's cost.</summary>
        public long InputTokens { get; private set; }
        public long OutputTokens { get; private set; }

        public string Name => _inner.Name;

        public async Task<ChatResult> CompleteAsync(ChatRequest request, CancellationToken ct)
        {
            var clock = Stopwatch.StartNew();
            ChatResult result = new(false, "", "request failed", 0, 0);
            try
            {
                result = await _inner.CompleteAsync(request, ct).ConfigureAwait(false);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // keep the failed result; the reason never carries the key or headers
            }
            finally
            {
                InputTokens += result.InputTokens;
                OutputTokens += result.OutputTokens;
                _last = new CallRecord(result, clock.Elapsed.TotalMilliseconds);
                _finished.Release();
            }
            return result;
        }

        /// <summary>Blocks until the call in progress has finished, then returns its record.</summary>
        public CallRecord WaitForReply()
        {
            _finished.Wait();
            return _last!;
        }
    }

    // ---- arguments (same rules as `ai match`) -------------------------------------------------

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

    private static int UsageError(string message)
    {
        Console.Error.WriteLine($"error: {message}");
        Console.Error.WriteLine(Usage);
        return 2;
    }
}
