// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Campaign;

namespace Rts.Game.Tests.S55;

/// <summary>C-04-03 (D-364): the co-op progress file sits beside the solo one, uses its format, and a co-op win never touches the solo file.</summary>
public sealed class Coop03ProgressTests
{
    [Fact]
    public void The_co_op_path_is_beside_the_solo_path_and_has_its_own_name()
    {
        Assert.Equal(Path.GetDirectoryName(CampaignProgress.DefaultPath("authority")), Path.GetDirectoryName(CampaignProgress.CoopPathFor("authority")));
        Assert.Equal("campaign_coop_authority.toml", Path.GetFileName(CampaignProgress.CoopPathFor("authority")));
        Assert.Equal("campaign_authority.toml", Path.GetFileName(CampaignProgress.DefaultPath("authority")));
        Assert.NotEqual(CampaignProgress.CoopPathFor("directorate"), CampaignProgress.DefaultPath("directorate"));
    }

    [Fact]
    public void A_co_op_file_round_trips_in_the_progress_format_with_choices()
    {
        using var m = new Coop03Machines();
        string path = Path.Combine(m.Root, "x", "campaign_coop_authority.toml");
        CampaignProgress p = Coop03Machines.Done("authority", ["auth_01", "auth_02"], ["auth_tank"], new Dictionary<string, string> { ["auth_08"] = "auth_08b" });
        Assert.True(p.Save(path));
        CampaignProgress back = CampaignProgress.Load("authority", path);
        Assert.Equal(p.Completed, back.Completed);
        Assert.Equal(p.Difficulty, back.Difficulty);
        Assert.Equal(p.TechSet, back.TechSet);
        Assert.Equal("auth_08b", back.ChoiceOf("auth_08"));
        Assert.Equal(p.ToToml(), back.ToToml());
    }

    [Fact]
    public void The_co_op_service_reads_and_writes_the_co_op_files_and_leaves_the_solo_files_alone()
    {
        using var m = new Coop03Machines();
        CampaignService coop = m.Coop(0);
        Assert.True(coop.IsCoop);
        Assert.Equal(m.CoopFile(0, "authority"), coop.ProgressPath("authority"));
        Assert.Equal(m.SoloFile(0, "authority"), m.Solo(0).ProgressPath("authority"));

        // a solo file the co-op service must neither read nor change
        Coop03Machines.Done("authority", ["auth_01", "auth_02", "auth_03"], []).Save(m.SoloFile(0, "authority"));
        string soloBefore = File.ReadAllText(m.SoloFile(0, "authority"));
        Assert.Empty(coop.Progress("authority").Completed);

        CampaignProgress after = coop.RecordWin("authority", "auth_01", 4);
        Assert.True(after.IsCompleted("auth_01"));
        Assert.Equal(4, after.Difficulty["auth_01"]);
        Assert.True(File.Exists(m.CoopFile(0, "authority")));
        Assert.Equal(soloBefore, File.ReadAllText(m.SoloFile(0, "authority")));
        Assert.Equal(3, m.Solo(0).Progress("authority").Completed.Count);
        Assert.Equal(new[] { "auth_01" }, coop.Progress("authority").Completed);
    }
}
