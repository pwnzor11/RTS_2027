// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim.Rules;

namespace Rts.Tools.Tests.S57;

/// <summary>S57 A-09: `ai commander --faction-a / --faction-b` choose the commander's faction and the opponent's.</summary>
public class S57CommanderFactionTests
{
    private static OpenerDef Opener(string id, Faction f) => new(id, f, id + " title", id + " summary", new[] { "auth_conyard" }, 1000, 400, 400, 200);

    private static string FreshDir() => Path.Combine(Path.GetTempPath(), "rts_cmdfac_" + Guid.NewGuid().ToString("N"));

    private static string[] Args(string outDir, params string[] extra) =>
        new[] { "--random-openers", "--a", "skirmisher", "--b", "skirmisher", "--ticks", "100", "--size", "64", "--seed", "3", "--out", outDir }.Concat(extra).ToArray();

    private static int Run(string[] args, OpenerCatalog catalog) =>
        CommanderMatchCommand.RunWith(args, _ => null, (_, _) => throw new InvalidOperationException("no provider"), _ => catalog);

    private static T WithDir<T>(Func<string, T> body)
    {
        string dir = FreshDir();
        try { return body(dir); }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void DefaultIsAuthorityForBothSides()
    {
        WithDir(dir =>
        {
            var catalog = new OpenerCatalog(new[] { Opener("a", Faction.Authority), Opener("d", Faction.Directorate) });
            Assert.Equal(0, Run(Args(dir), catalog));
            string md = File.ReadAllText(Path.Combine(dir, "summary.md"));
            Assert.Contains("faction Authority", md.Split('\n')[2]);
            Assert.Contains("opener=a ", File.ReadAllText(Path.Combine(dir, "directives.log")));
            return 0;
        });
    }

    [Fact]
    public void DirectorateCommanderPicksADirectorateOpener()
    {
        WithDir(dir =>
        {
            var catalog = new OpenerCatalog(new[] { Opener("d1", Faction.Directorate), Opener("d2", Faction.Directorate) });
            Assert.Equal(0, Run(Args(dir, "--faction-a", "directorate"), catalog));
            string log = File.ReadAllText(Path.Combine(dir, "directives.log"));
            Assert.Matches("opener=d[12] ", log);
            string md = File.ReadAllText(Path.Combine(dir, "summary.md"));
            Assert.Contains("faction Directorate", md);
            Assert.Contains("faction Authority", md);   // side B keeps its default
            return 0;
        });
    }

    [Fact]
    public void ExpeditionWithoutOpenersIsAnErrorNamingTheFaction()
    {
        WithDir(dir =>
        {
            var catalog = new OpenerCatalog(new[] { Opener("a", Faction.Authority) });
            var err = new StringWriter();
            TextWriter old = Console.Error;
            Console.SetError(err);
            try { Assert.Equal(1, Run(Args(dir, "--faction-a", "expedition"), catalog)); }
            finally { Console.SetError(old); }
            Assert.Contains("Expedition", err.ToString());
            return 0;
        });
    }

    [Theory]
    [InlineData("--faction-a", "orcs")]
    [InlineData("--faction-b", "neutral")]
    public void BadFactionIsAUsageError(string flag, string value)
    {
        WithDir(dir =>
        {
            var catalog = new OpenerCatalog(new[] { Opener("a", Faction.Authority) });
            Assert.Equal(2, Run(Args(dir, flag, value), catalog));
            return 0;
        });
    }
}
