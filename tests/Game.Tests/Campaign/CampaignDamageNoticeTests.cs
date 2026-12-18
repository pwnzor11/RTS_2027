// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Campaign;
using Rts.Game.Screens;

namespace Rts.Game.Tests.Campaign;

/// <summary>S67 PT-82: a damaged campaign progress file gives one plain notice, not a repeated technical one.</summary>
public sealed class CampaignDamageNoticeTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "rts_pt82_" + Guid.NewGuid().ToString("N"));
    private readonly string? _previous = Environment.GetEnvironmentVariable(Rts.Game.UserDirs.OverrideVariable);

    public CampaignDamageNoticeTests()
    {
        Directory.CreateDirectory(_root);
        Environment.SetEnvironmentVariable(Rts.Game.UserDirs.OverrideVariable, _root);
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(Rts.Game.UserDirs.OverrideVariable, _previous);
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void A_file_set_aside_gives_one_plain_notice_then_none()
    {
        File.WriteAllText(CampaignProgress.DefaultPath("expedition"), "this is not toml at all [[[");
        IReadOnlyList<string> first = MainMenuScreen.CampaignNotices();
        string notice = Assert.Single(first, n => n.Contains("Overseas Expedition"));
        Assert.Contains("set aside", notice);
        Assert.DoesNotContain("InvalidData", string.Join("\n", first));
        Assert.DoesNotContain(MainMenuScreen.CampaignNotices(), n => n.Contains("Overseas Expedition"));
    }
}
