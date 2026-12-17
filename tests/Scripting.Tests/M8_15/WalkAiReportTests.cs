// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;

namespace Rts.Scripting.Tests.M8_15;

/// <summary>
/// D-420 / PT-P4: a measuring tool, not a test of the game. It does nothing unless <c>RTS_WALKS_REPORT</c> names an output file; then it
/// walks every mission at tiers 1-5 with the computer player (ignoring <see cref="CampaignWalks.AiFailures"/>) and writes one markdown
/// table: mission, tier, result, end time, objectives at the end. <c>RTS_WALKS_ONLY</c> (comma list of mission ids) and
/// <c>RTS_WALKS_TIERS</c> (e.g. "1,2,3") narrow the run; <c>RTS_WALKS_JOBS</c> sets the parallel walks (default 2).
/// </summary>
public sealed class WalkAiReportTests
{
    [Fact]
    public void WriteWalkReport()
    {
        string? path = Environment.GetEnvironmentVariable("RTS_WALKS_REPORT");
        if (string.IsNullOrWhiteSpace(path)) return;
        string[]? only = Environment.GetEnvironmentVariable("RTS_WALKS_ONLY")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        int[] tiers = (Environment.GetEnvironmentVariable("RTS_WALKS_TIERS") ?? "1,2,3,4,5").Split(',').Select(int.Parse).ToArray();
        int jobs = int.Parse(Environment.GetEnvironmentVariable("RTS_WALKS_JOBS") ?? "2");
        var cases = CampaignWalks.AllMissions.Where(id => only is null || only.Contains(id))
            .SelectMany(id => tiers.Select(t => (id, t))).ToList();
        var rows = new ConcurrentDictionary<(string, int), string>();
        var results = new ConcurrentDictionary<(string, int), WalkResult>();
        var total = Stopwatch.StartNew();
        Parallel.ForEach(cases, new ParallelOptions { MaxDegreeOfParallelism = jobs }, c =>
        {
            var sw = Stopwatch.StartNew();
            WalkResult r;
            try { r = CampaignWalks.PlayWithAi(c.id, c.t); }
            catch (Exception e)
            {
                rows[c] = $"| {c.id} | {c.t} | walk threw | - | {e.GetType().Name}: {e.Message.ReplaceLineEndings(" ")} |";
                return;
            }

            results[c] = r;
            string verdict = CampaignWalks.Verdict(r);
            if (r.Errors.Count > 0) verdict += " + script errors";
            string objectives = r.Objectives;
            if (r.Failure is not null) objectives += " (" + r.Failure.Split(": tick")[0] + ")";
            rows[c] = $"| {c.id} | {c.t} | {verdict} | {r.Tick} ({BalanceTableTests.Clock(r.Tick)}) | limit {CampaignWalks.TickLimit(c.id)}; {objectives} |";
            Console.WriteLine($"WALK {c.id} t{c.t} {verdict} tick {r.Tick} {sw.ElapsedMilliseconds} ms");
        });
        var sb = new StringBuilder();
        sb.AppendLine("| mission | tier | result | end tick (time) | design limit; objectives at the end |");
        sb.AppendLine("|---|---|---|---|---|");
        foreach (var c in cases) sb.AppendLine(rows[c]);
        sb.AppendLine().AppendLine($"Total {total.Elapsed.TotalMinutes:F1} min.");
        File.WriteAllText(path, sb.ToString());
    }
}
