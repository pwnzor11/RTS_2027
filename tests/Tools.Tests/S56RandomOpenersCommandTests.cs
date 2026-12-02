// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Rules;

namespace Rts.Tools.Tests.S56;

/// <summary>S56 A-09: `ai commander --random-openers`, the random-opener control for the model's swap test.</summary>
public class S56RandomOpenersCommandTests
{
    private static OpenerDef Opener(string id) => new(id, Faction.Authority, id + " title", id + " summary", new[] { "auth_conyard" }, 1000, 400, 400, 200);

    private static readonly OpenerCatalog Catalog = new(new[] { Opener("a"), Opener("b"), Opener("c") });

    private static string FreshDir() => Path.Combine(Path.GetTempPath(), "rts_random_openers_" + Guid.NewGuid().ToString("N"));

    private static string[] Args(string outDir, int seed, params string[] extra) =>
        new[] { "--random-openers", "--a", "skirmisher", "--b", "skirmisher", "--ticks", "200", "--seed", seed.ToString(), "--out", outDir }.Concat(extra).ToArray();

    [Fact]
    public void NeedsNoKeyOrProviderAndLogsOnePlanThatIsSeedDeterministic()
    {
        string a = FreshDir(), b = FreshDir();
        try
        {
            Func<string, OpenerCatalog> load = _ => Catalog;
            Assert.Equal(0, CommanderMatchCommand.RunWith(Args(a, 4), _ => null, (_, _) => throw new InvalidOperationException("no provider"), load));
            Assert.Equal(0, CommanderMatchCommand.RunWith(Args(b, 4), _ => null, (_, _) => throw new InvalidOperationException("no provider"), load));
            string log = File.ReadAllText(Path.Combine(a, "directives.log"));
            Assert.Single(log.Split('\n', StringSplitOptions.RemoveEmptyEntries));
            Assert.Contains("random plan opener=", log);
            Assert.Equal(log, File.ReadAllText(Path.Combine(b, "directives.log")));
            Assert.Contains("--random-openers", File.ReadAllText(Path.Combine(a, "summary.md")));
        }
        finally
        {
            if (Directory.Exists(a)) Directory.Delete(a, true);
            if (Directory.Exists(b)) Directory.Delete(b, true);
        }
    }

    [Fact]
    public void EmptyCatalogIsAnError()
    {
        string dir = FreshDir();
        try { Assert.Equal(1, CommanderMatchCommand.RunWith(Args(dir, 1), _ => null, (_, _) => null, _ => OpenerCatalog.Empty)); }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void RandomOnlyStillNeedsRandomDirectives()
    {
        string dir = FreshDir();
        try { Assert.Equal(2, CommanderMatchCommand.RunWith(Args(dir, 1, "--random-only", "posture"), _ => null, (_, _) => null, _ => Catalog)); }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}
