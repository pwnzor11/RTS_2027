// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Reflection;
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S67;

/// <summary>S67 (D-419): what a script places is held for the built-in AI until AI.Release (or AI.Wave, for units) hands it over.</summary>
public sealed class HeldActorsTests
{
    private const string Lua = @"
function OnInit()
  Actor.Create('auth_rifleman', 1, { x = 20, y = 20 }, 'g1')
  Actor.CreateGroup({ 'auth_rifleman', 'auth_rifleman' }, 1, { x = 24, y = 20 }, { tagPrefix = 'sq' })
  Actor.Create('auth_rifleman', 1, { x = 28, y = 20 }, 'w1')
  Trigger.AfterDelay(10, Rel)
  Trigger.AfterDelay(20, RelOne)
  Trigger.AfterDelay(30, Wav)
end
function Rel() AI.Release('sq') end
function RelOne() AI.Release('g1') end
function Wav() AI.Wave(1, 'w', 'z') end
";

    private static ActorRef Tag(MissionHost host, string tag) =>
        ((List<KeyValuePair<string, ActorRef>>)typeof(MissionHost).GetField("_tags", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(host)!).First(k => k.Key == tag).Value;

    private static bool Held(MissionHost host, string tag) => host.IsHeld(Tag(host, tag).Kind, Tag(host, tag).Id);

    [Fact]
    public void Everything_the_script_places_is_held_until_released_or_waved()
    {
        var (sim, host) = TestData.Tiny(Lua);
        TestData.Run(sim, 5);
        Assert.Empty(host.Errors);
        foreach (string t in new[] { "g1", "sq1", "sq2", "w1" }) Assert.True(Held(host, t), t);
        TestData.Run(sim, 10);   // AI.Release('sq'): a prefix releases the whole group
        Assert.False(Held(host, "sq1")); Assert.False(Held(host, "sq2"));
        Assert.True(Held(host, "g1")); Assert.True(Held(host, "w1"));
        TestData.Run(sim, 10);   // AI.Release('g1'): an exact tag
        Assert.False(Held(host, "g1")); Assert.True(Held(host, "w1"));
        TestData.Run(sim, 10);   // AI.Wave(1, ...): "the army the AI has" takes the slot's script units
        Assert.False(Held(host, "w1"));
        Assert.Empty(host.Errors);
    }

    [Fact]
    public void Released_actors_stay_released_after_a_save_and_load_and_the_release_is_hashed()
    {
        var (simA, hostA) = TestData.Tiny(Lua);
        TestData.Run(simA, 5);
        ulong held = simA.ComputeStateHash();
        TestData.Run(simA, 10);
        Assert.NotEqual(held, simA.ComputeStateHash());
        using var ms = new MemoryStream();
        simA.Save(ms);
        ms.Position = 0;
        var loadedHost = new MissionHost(hostA.Def, Lua);
        var loaded = Simulation.Load(ms, MissionSession.MakeSetup(hostA.Def, Rts.Data.MapFile.Load(Path.Combine(TestData.DataDir, "maps", hostA.Def.MapFile)),
            Rts.Data.RulesLoader.Load(Path.Combine(TestData.DataDir, "rules")), loadedHost));
        Assert.Equal(simA.ComputeStateHash(), loaded.ComputeStateHash());
        Assert.False(Held(loadedHost, "sq1"));
        Assert.True(Held(loadedHost, "g1"));
        Assert.True(Held(loadedHost, "w1"));
    }
}
