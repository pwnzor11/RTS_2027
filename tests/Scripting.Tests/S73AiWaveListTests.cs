// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim;

namespace Rts.Scripting.Tests;

/// <summary>S73 (M23-06): the mission keeps every AI.Wave call, not only the latest zone.</summary>
public class S73AiWaveListTests
{
    private static (Simulation Sim, MissionHost Host) Run(string body)
    {
        var (sim, host) = TestData.Tiny("function OnInit() " + body + " end");
        TestData.Run(sim, 2);
        return (sim, host);
    }

    private static MissionHost Reload(Simulation sim, MissionHost host, string body)
    {
        using var ms = new MemoryStream();
        sim.Save(ms);
        ms.Position = 0;
        var loaded = new MissionHost(host.Def, "function OnInit() " + body + " end");
        Simulation.Load(ms, MissionSession.MakeSetup(host.Def, MapFile.Load(Path.Combine(TestData.DataDir, "maps", host.Def.MapFile)),
            RulesLoader.Load(Path.Combine(TestData.DataDir, "rules")), loaded));
        return loaded;
    }

    [Theory]
    [InlineData("AI.Wave(1, 'a', 'z'); AI.Wave(1, 'b', 'z'); AI.Wave(1, 'c', 'z')", 3)]
    [InlineData("AI.Wave(1, 'a', 'z')", 1)]
    [InlineData("AI.Wave(1, 'a', 'z'); AI.Clear(1)", 0)]
    [InlineData("AI.Wave(1, 'a', 'z'); AI.Clear(1); AI.Wave(1, 'b', 'z')", 1)]
    public void The_calls_are_kept_in_order_and_survive_a_save(string body, int count)
    {
        var (sim, host) = Run(body);
        Assert.Empty(host.Errors);
        Assert.Equal(count, host.AiWavesOf(1).Count);
        Assert.Equal(host.AiWavesOf(1).Select(w => w.Seq).OrderBy(s => s), host.AiWavesOf(1).Select(w => w.Seq));
        Assert.Equal(host.AiWavesOf(1), Reload(sim, host, body).AiWavesOf(1));
    }

    [Fact]
    public void The_list_is_bounded()
    {
        var (_, ok) = Run("for i = 1, 16 do AI.Wave(1, 'a', 'z') end");
        Assert.Empty(ok.Errors);
        var (_, over) = Run("for i = 1, 17 do AI.Wave(1, 'a', 'z') end");
        Assert.Contains("more than 16 AI.Wave calls", Assert.Single(over.Errors));
    }
}
