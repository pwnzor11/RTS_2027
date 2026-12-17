// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Tools;

namespace Rts.Tools.Tests;

/// <summary>S67 PT-81: the Tools usage text lists every map and lan command the program runs.</summary>
public sealed class Pt81UsageTests
{
    [Fact]
    public void Help_lists_every_map_and_lan_command()
    {
        var sw = new StringWriter();
        TextWriter old = Console.Out;
        try
        {
            Console.SetOut(sw);
            Assert.Equal(0, Cli.Run(new[] { "help" }));
        }
        finally { Console.SetOut(old); }
        string text = sw.ToString();
        foreach (string cmd in new[] { "map new", "map gen", "map validate", "map info", "map stamp", "map econ", "map ascii", "map report", "map render",
                                       "lan soak", "lan host", "lan join" })
            Assert.Contains("Tools " + cmd, text);
    }
}
