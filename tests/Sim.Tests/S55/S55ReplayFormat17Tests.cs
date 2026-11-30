// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Replay;

namespace Rts.Sim.Tests;

/// <summary>T-14 (D-360): replay format 17; skirmish replays carry no mission part, version 16 is refused (D-220).</summary>
public sealed class S55ReplayFormat17Tests
{
    [Fact]
    public void Versions_are_17()
    {
        Assert.Equal(17, ReplayWriter.Version);
        Assert.Equal(17, ReplayWriter.OldestReadableVersion);
    }

    [Fact]
    public void Mission_record_equality_compares_tier_and_choices()
    {
        Assert.Equal(new ReplayMission("a", 1, 5, ["x"]), new ReplayMission("a", 1, 5, ["x"]));
        Assert.NotEqual(new ReplayMission("a", 1, 5, ["x"]), new ReplayMission("a", 1, 4, ["x"]));
        Assert.NotEqual(new ReplayMission("a", 1, 5, ["x"]), new ReplayMission("a", 1, 5));
        Assert.NotEqual(new ReplayMission("a", 1, 5, null, ["t"]), new ReplayMission("a", 1, 5));
        Assert.Equal(new ReplayMission("a", 1, 5, null, ["t"]), new ReplayMission("a", 1, 5, null, ["t"]));
    }

    [Fact]
    public void Start_tech_round_trips_in_order_and_null_stays_null()
    {
        foreach (string[]? tech in new string[]?[] { null, [], ["b", "a"] })
        {
            var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true)) ReplayMission.Write(w, new ReplayMission("m", 9, 4, ["c"], tech));
            ms.Position = 0;
            ReplayMission got = ReplayMission.Read(new BinaryReader(ms))!;
            Assert.Equal(tech, got.StartTech);
        }
    }

    [Fact]
    public void Bad_tier_is_refused_on_write()
    {
        Assert.Throws<ArgumentException>(() => ReplayMission.Write(new BinaryWriter(new MemoryStream()), new ReplayMission("a", 1, 0)));
    }
}
