// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Replay;

namespace Rts.Scripting.Tests;

/// <summary>T-14 (D-360): a mission replay carries the tier and the C-03 choices, so it replays the game that was played.</summary>
public sealed class S55MissionReplayTierTests
{
    private const int Ticks = 400;

    private static (byte[] Bytes, MissionSession Session, List<ulong> Hashes) Record(string id, int tier, string[] choices)
    {
        MissionSession m = MissionSession.Create(TestData.DataDir, id);
        m.Host.SetDifficulty(tier);
        if (choices.Length > 0) m.Host.SetCampaignChoices(choices);
        var ms = new MemoryStream();
        var rec = new ReplayWriter(ms, m.Sim, "test-build", RulesBundle.ReadDirectory(Path.Combine(TestData.DataDir, "rules")), MissionReplay.RefFor(m));
        var hashes = new List<ulong>();
        for (int i = 0; i < Ticks; i++)
        {
            m.Sim.Step([]);
            hashes.Add(m.Sim.ComputeStateHash());
            if (m.Sim.Tick % SimConstants.HashIntervalTicks == 0) rec.RecordHash(m.Sim);
        }
        rec.Finish();
        return (ms.ToArray(), m, hashes);
    }

    [Fact]
    public void Header_round_trips_tier_and_sorted_choices()
    {
        (byte[] bytes, MissionSession _, List<ulong> _) = Record("auth_02", 5, []);
        ReplayData d = ReplayReader.Read(new MemoryStream(bytes));
        Assert.Equal(18, d.Version);   // S56: replay format 18 (build_plan part)
        Assert.Equal(5, d.Mission!.Tier);
        Assert.Empty(d.Mission.Choices);

        var ms = new MemoryStream();
        var sim = MissionSession.Create(TestData.DataDir, "auth_01").Sim;
        _ = new ReplayWriter(ms, sim, "b", RulesBundle.ReadDirectory(Path.Combine(TestData.DataDir, "rules")), new ReplayMission("auth_01", 7, 2, ["z_b", "a_a"]));
        ReplayData d2 = ReplayReader.Read(new MemoryStream(ms.ToArray()));
        Assert.Equal(2, d2.Mission!.Tier);
        Assert.Equal(["a_a", "z_b"], d2.Mission.Choices);
    }

    [Fact]
    public void Tier5_replay_with_a_choice_plays_back_with_the_same_tier_choices_and_hashes()
    {
        (byte[] bytes, MissionSession m, List<ulong> _) = Record("exp_12", 5, ["exp_11b"]);
        Assert.Equal(5, m.Host.DifficultyTier);
        ReplayData data = ReplayReader.Read(new MemoryStream(bytes));
        Assert.Equal(5, data.Mission!.Tier);
        Assert.Equal(["exp_11b"], data.Mission.Choices);

        ReplayResult r = MissionReplay.Play(data, TestData.DataDir, out MissionHost host);
        Assert.Equal(-1, r.FirstMismatchTick);
        Assert.Equal(5, host.DifficultyTier);
        Assert.Equal(["exp_11b"], host.CampaignChoices);
        Assert.Equal(m.Sim.ComputeStateHash(), r.FinalHash);
    }

    [Fact]
    public void Replay_without_the_choice_differs_from_the_one_with_it()
    {
        // Proves the header matters: the same mission at the default tier with no choice has another state.
        (byte[] _, MissionSession a, List<ulong> ha) = Record("exp_12", 5, ["exp_11b"]);
        (byte[] _, MissionSession b, List<ulong> hb) = Record("exp_12", 3, []);
        Assert.NotEqual(a.Sim.ComputeStateHash(), b.Sim.ComputeStateHash());
        Assert.NotEqual(ha, hb);
    }
}
