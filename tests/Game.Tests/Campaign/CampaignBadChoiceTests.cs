// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Game.Archive;
using Rts.Game.Campaign;

namespace Rts.Game.Tests.Campaign;

/// <summary>S67 PT-83: a progress [choice] entry naming no option of its slot is dropped, so the slot is not locked.</summary>
public sealed class CampaignBadChoiceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rts_pt83_" + Guid.NewGuid().ToString("N"));

    public CampaignBadChoiceTests() => Directory.CreateDirectory(Path.Combine(_dir, "profile"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    private static string DataDir => Path.GetFullPath(Path.Combine(RulesLocator.FindRulesDir(AppContext.BaseDirectory)!, ".."));

    [Fact]
    public void An_unknown_choice_id_is_dropped_and_the_slot_stays_open()
    {
        File.WriteAllText(Path.Combine(_dir, "profile", "campaign_authority.toml"),
            "version = 1\nfaction = \"authority\"\ncompleted = []\n[choice]\nauth_08 = \"auth_99\"\n");
        var service = new CampaignService(DataDir, Path.Combine(_dir, "profile"), new ArchiveProgress(), Path.Combine(_dir, "archive.toml"));

        CampaignProgress p = service.Progress("authority");
        Assert.Null(p.ChoiceOf("auth_08"));
        Assert.NotEqual(CampaignMissionState.NotTaken, service.StateOf("authority", "auth_08", p));
        Assert.NotEqual(CampaignMissionState.NotTaken, service.StateOf("authority", "auth_08b", p));
    }
}
