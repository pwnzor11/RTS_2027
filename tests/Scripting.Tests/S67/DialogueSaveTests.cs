// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim;

namespace Rts.Scripting.Tests.S67;

/// <summary>S67 PT-72: the dialogue queue and the line on screen are saved with the mission state, and a loaded game resumes them.</summary>
public sealed class DialogueSaveTests
{
    private const string Lua = "function OnInit() Dialogue.Say('strand', 'strand_stern', 'm1.warning'); Dialogue.Say('strand', 'strand_stern', 'm1.line2') end";

    [Fact]
    public void Queued_lines_and_the_line_on_screen_survive_a_save_and_load()
    {
        var (sim, host) = M85Mission.Build(Lua, M85Mission.Sample());
        TestData.Run(sim, 3);
        Assert.Equal(2, host.Dialogue.Count);
        Assert.Equal("m1.warning", host.CurrentDialogue!.Key);

        using var ms = new MemoryStream();
        sim.Save(ms);
        ms.Position = 0;
        var loadedHost = new MissionHost(host.Def, Lua);
        var loaded = Simulation.Load(ms, MissionSession.MakeSetup(host.Def, MapFile.Load(Path.Combine(TestData.DataDir, "maps", host.Def.MapFile)),
            RulesLoader.Load(Path.Combine(TestData.DataDir, "rules")), loadedHost));

        Assert.Equal(sim.ComputeStateHash(), loaded.ComputeStateHash());
        Assert.Equal(host.Dialogue.Select(d => (d.Seq, d.Key, d.Text)), loadedHost.Dialogue.Select(d => (d.Seq, d.Key, d.Text)));
        Assert.Equal("Commander, the convoy is late.", loadedHost.CurrentDialogue!.Text);
    }

    [Fact]
    public void A_loaded_game_goes_on_to_the_second_line_without_replaying_the_first()
    {
        var (sim, host) = M85Mission.Build(Lua, M85Mission.Sample());
        TestData.Run(sim, 3);
        using var ms = new MemoryStream();
        sim.Save(ms);
        ms.Position = 0;
        var loadedHost = new MissionHost(host.Def, Lua);
        var loaded = Simulation.Load(ms, MissionSession.MakeSetup(host.Def, MapFile.Load(Path.Combine(TestData.DataDir, "maps", host.Def.MapFile)),
            RulesLoader.Load(Path.Combine(TestData.DataDir, "rules")), loadedHost));

        var shown = new List<string>();
        for (int i = 0; i < 300; i++)
        {
            TestData.Run(loaded, 1);
            string? key = loadedHost.CurrentDialogue?.Key;
            if (key is not null && (shown.Count == 0 || shown[^1] != key)) shown.Add(key);
        }
        Assert.Equal(new[] { "m1.warning", "m1.line2" }, shown);   // the line on screen at the save, then the next one once
    }
}
