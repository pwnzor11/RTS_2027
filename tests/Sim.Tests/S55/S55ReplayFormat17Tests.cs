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
    }

    [Fact]
    public void Bad_tier_is_refused_on_write()
    {
        Assert.Throws<ArgumentException>(() => ReplayMission.Write(new BinaryWriter(new MemoryStream()), new ReplayMission("a", 1, 0)));
    }
}
