// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim;
using Rts.Sim.Core;

namespace Rts.Scripting.Tests.S54;

/// <summary>S54 C-03 (D-359): the campaign choices reach the mission host, its saved state and the script's <c>Mission.Chose(id)</c>.</summary>
public sealed class S54ChoicesTests
{
    private const string Lua = "function OnInit() state.a = Mission.Chose('exp_11b'); state.b = Mission.Chose('dir_08'); state.c = Mission.Chose('exp_11') end";

    private static byte[] Bytes(MissionHost host)
    {
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true)) host.State.Write(w);
        return ms.ToArray();
    }

    [Fact]
    public void Lua_sees_exactly_the_chosen_ids()
    {
        var (sim, host) = TestData.Tiny(Lua);
        host.SetCampaignChoices(new[] { "exp_11b", "dir_08" });
        TestData.Run(sim, 2);
        Assert.Empty(host.Errors);
        Assert.Equal("true", TestAccess.StateValue(host, "a"));
        Assert.Equal("true", TestAccess.StateValue(host, "b"));
        Assert.Equal("false", TestAccess.StateValue(host, "c"));   // the other option of the slot was not taken
    }

    [Fact]
    public void A_mission_outside_a_campaign_has_no_choices_and_writes_the_old_state_bytes()
    {
        var (sim, host) = TestData.Tiny(Lua);
        TestData.Run(sim, 2);
        Assert.Equal("false", TestAccess.StateValue(host, "a"));
        Assert.Equal(1, BitConverter.ToInt32(Bytes(host), 0));   // base layout, as before S54

        var (sim2, host2) = TestData.Tiny(Lua);
        host2.SetCampaignChoices(Array.Empty<string>());
        TestData.Run(sim2, 2);
        Assert.Equal(Bytes(host), Bytes(host2));
        Assert.Equal(sim.ComputeStateHash(), sim2.ComputeStateHash());
    }

    [Fact]
    public void Choices_are_sorted_and_distinct_so_the_given_order_does_not_change_the_bytes()
    {
        var (simA, hostA) = TestData.Tiny(Lua);
        hostA.SetCampaignChoices(new[] { "exp_11b", "dir_08", "exp_11b" });
        TestData.Run(simA, 2);
        var (simB, hostB) = TestData.Tiny(Lua);
        hostB.SetCampaignChoices(new[] { "dir_08", "exp_11b" });
        TestData.Run(simB, 2);
        Assert.Equal(new[] { "dir_08", "exp_11b" }, hostA.CampaignChoices);
        Assert.Equal(6, BitConverter.ToInt32(Bytes(hostA), 0));
        Assert.Equal(Bytes(hostA), Bytes(hostB));
        Assert.Equal(simA.ComputeStateHash(), simB.ComputeStateHash());
    }

    [Fact]
    public void Choices_round_trip_through_a_save_and_the_loaded_script_still_sees_them()
    {
        var (sim, host) = TestData.Tiny(Lua + "\nfunction Later() state.d = Mission.Chose('exp_11b') end");
        host.SetCampaignChoices(new[] { "exp_11b", "dir_08" });
        TestData.Run(sim, 2);

        using var ms = new MemoryStream();
        sim.Save(ms);
        ms.Position = 0;
        var loadedHost = new MissionHost(host.Def, Lua + "\nfunction Later() state.d = Mission.Chose('exp_11b') end");
        var loaded = Simulation.Load(ms, MissionSession.MakeSetup(host.Def, Rts.Data.MapFile.Load(Path.Combine(TestData.DataDir, "maps", host.Def.MapFile)),
            Rts.Data.RulesLoader.Load(Path.Combine(TestData.DataDir, "rules")), loadedHost));
        Assert.Equal(sim.ComputeStateHash(), loaded.ComputeStateHash());
        Assert.Equal(new[] { "dir_08", "exp_11b" }, loadedHost.CampaignChoices);
        Assert.Equal(Bytes(host), Bytes(loadedHost));
    }

    [Fact]
    public void A_state_without_choices_still_reads_after_the_change_and_clears_stale_choices()
    {
        var (sim, host) = TestData.Tiny(Lua);
        host.SetDifficulty(5);   // a version-3 state
        TestData.Run(sim, 2);
        Assert.Equal(3, BitConverter.ToInt32(Bytes(host), 0));
        byte[] old = Bytes(host);
        host.SetCampaignChoices(new[] { "exp_11b" });
        using (var r = new BinaryReader(new MemoryStream(old))) host.State.Read(r);
        Assert.Empty(host.CampaignChoices);
        Assert.Equal(5, host.DifficultyTier);
    }

    [Fact]
    public void Mission_chose_rejects_a_missing_argument()
    {
        var (sim, host) = TestData.Tiny("function OnInit() Mission.Chose() end");
        TestData.Run(sim, 1);
        Assert.Contains(host.Errors, e => e.Contains("Mission.Chose"));
    }
}
