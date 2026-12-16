// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Saves;

namespace Rts.Game.Tests.S65;

/// <summary>S65 (D-404): mid-mission saves and replays only work in the build that made them, with a clear message otherwise.</summary>
public sealed class BuildMismatchTests
{
    [Fact]
    public void The_same_build_or_an_unstamped_build_loads()
    {
        Assert.Null(GameLoader.BuildMismatchMessage("1.0.0+abc1234", "1.0.0+abc1234", "save"));
        Assert.Null(GameLoader.BuildMismatchMessage("dev", "1.0.0+abc1234", "save"));
        Assert.Null(GameLoader.BuildMismatchMessage("", "1.0.0+abc1234", "replay"));
        Assert.Null(GameLoader.BuildMismatchMessage("1.0.0+abc1234", "dev", "replay"));
    }

    [Fact]
    public void Another_build_is_refused_with_both_versions_and_what_to_do()
    {
        string save = GameLoader.BuildMismatchMessage("1.0.0+abc1234", "1.0.1+def5678", "save")!;
        Assert.Contains("1.0.0+abc1234", save);
        Assert.Contains("1.0.1+def5678", save);
        Assert.Contains("campaign progress is kept", save);
        string replay = GameLoader.BuildMismatchMessage("1.0.0+abc1234", "1.0.0+def5678", "replay")!;
        Assert.StartsWith("This replay was made with version 1.0.0+abc1234", replay);
    }
}
