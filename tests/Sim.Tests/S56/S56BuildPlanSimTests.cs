// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Replay;
using Rts.Sim.Tests.Determinism;
using Xunit;

namespace Rts.Sim.Tests.S56;

/// <summary>S56 A-09 (design 23): the "build_plan" part, the BuildPlan command and PlayerView.BuildPlan.</summary>
public class S56BuildPlanSimTests
{
    private static ushort _seq;

    private static Simulation Warm()
    {
        var sim = ScriptedGame.NewSim(ScriptedGame.Setup());
        for (int i = 0; i < 3; i++) sim.Step(Array.Empty<Command>());
        return sim;
    }

    private static void Pick(Simulation sim, byte player, int opener, BuildTempo tempo) =>
        sim.Step(new[] { BuildPlanCodec.ToCommand(sim.Tick, player, ++_seq, opener, tempo) });

    [Fact]
    public void Apply_StoresPlanForThatPlayerOnly()
    {
        var sim = Warm();
        Assert.False(sim.ViewFor(0).BuildPlan.IsSet);
        int tick = sim.Tick;
        Pick(sim, 0, 3, BuildTempo.Fast);
        Assert.Equal(new BuildPlan(3, BuildTempo.Fast, tick, 1), sim.ViewFor(0).BuildPlan);
        Assert.Equal(BuildPlan.None, sim.ViewFor(1).BuildPlan);
    }

    [Fact]
    public void RePick_AcceptedOnce_ThirdDropped()
    {
        var sim = Warm();
        Pick(sim, 0, 1, BuildTempo.Slow);
        for (int i = 0; i < 5; i++) sim.Step(Array.Empty<Command>());
        int tick = sim.Tick;
        Pick(sim, 0, 2, BuildTempo.Normal);
        Assert.Equal(new BuildPlan(2, BuildTempo.Normal, tick, 2), sim.ViewFor(0).BuildPlan);
        ulong hash = sim.ComputeStateHash();
        Pick(sim, 0, 4, BuildTempo.Fast);
        Assert.Equal(new BuildPlan(2, BuildTempo.Normal, tick, 2), sim.ViewFor(0).BuildPlan);
        Assert.NotEqual(0UL, hash);
    }

    [Fact]
    public void BadTempo_IsDropped()
    {
        var sim = Warm();
        sim.Step(new[] { new Command(sim.Tick, 0, 1, CommandKind.BuildPlan, default, default, default, 5 | 3 << 8, 0) });
        Assert.False(sim.ViewFor(0).BuildPlan.IsSet);
        Pick(sim, 0, 5, BuildTempo.Fast);
        Assert.Equal(1, sim.ViewFor(0).BuildPlan.Picks);   // the bad one did not use a pick
    }

    [Fact]
    public void SaveLoad_RoundTrips()
    {
        var sim = Warm();
        Pick(sim, 1, 2, BuildTempo.Slow);
        Pick(sim, 0, 1, BuildTempo.Fast);
        Pick(sim, 0, 3, BuildTempo.Normal);
        var ms = new MemoryStream();
        sim.Save(ms);
        ms.Position = 0;
        var loaded = Simulation.Load(ms, sim.Setup);
        for (byte p = 0; p < 2; p++) Assert.Equal(sim.ViewFor(p).BuildPlan, loaded.ViewFor(p).BuildPlan);
        Assert.Equal(sim.ComputeStateHash(), loaded.ComputeStateHash());
        for (int i = 0; i < 20; i++) { sim.Step(Array.Empty<Command>()); loaded.Step(Array.Empty<Command>()); }
        Assert.Equal(sim.ComputeStateHash(), loaded.ComputeStateHash());
        Assert.Equal(17, Rts.Sim.Serialization.SimWriter.SaveVersion);
    }

    [Fact]
    public void Plan_MovesOnlyItsPart_AndIsLast()
    {
        var a = Warm();
        var b = Warm();
        Pick(a, 0, 2, BuildTempo.Fast);
        b.Step(Array.Empty<Command>());
        var diff = a.ComputeSubHashes().Zip(b.ComputeSubHashes()).Where(p => p.First.Hash != p.Second.Hash).Select(p => p.First.Part).ToArray();
        Assert.Equal(new[] { "build_plan" }, diff);
        Assert.Equal("build_plan", a.StateParts[^1].Name);
    }

    [Fact]
    public void Replay_RecordsAndReplaysThePick()
    {
        var setup = ScriptedGame.Setup();
        var sim = ScriptedGame.NewSim(setup);
        var ms = new MemoryStream();
        var rec = new ReplayWriter(ms, sim, "b", Array.Empty<(string, string)>());
        var cmd = BuildPlanCodec.ToCommand(0, 0, 1, 4, BuildTempo.Slow);
        rec.RecordCommand(cmd);
        sim.Step(new[] { cmd });
        for (int i = 0; i < 10; i++) sim.Step(Array.Empty<Command>());
        rec.RecordHash(sim);
        rec.Finish();
        var data = ReplayReader.Read(new MemoryStream(ms.ToArray()));
        var all = data.Records.Where(r => r.Type == ReplayWriter.TypeCommand).Select(r => r.Command).ToList();
        Assert.Contains(all, c => c.Kind == CommandKind.BuildPlan && c.Arg == cmd.Arg);
        var again = ScriptedGame.NewSim(setup);
        again.Step(new[] { all.First(c => c.Kind == CommandKind.BuildPlan) });
        for (int i = 0; i < 10; i++) again.Step(Array.Empty<Command>());
        Assert.Equal(sim.ComputeStateHash(), again.ComputeStateHash());
        Assert.Equal(new BuildPlan(4, BuildTempo.Slow, 0, 1), again.ViewFor(0).BuildPlan);
    }
}
