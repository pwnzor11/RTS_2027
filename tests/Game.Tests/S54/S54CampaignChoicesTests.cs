// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Archive;
using Rts.Game.Campaign;
using Rts.Game.Host;
using Rts.Game.Sandbox;
using Rts.Game.Saves;
using Rts.Game.Tests.Saves;

namespace Rts.Game.Tests.S54;

/// <summary>S54 C-03 (D-359): the campaign start hands the decided choices (the won id of every slot) to the mission host; a save keeps them.</summary>
public sealed class S54CampaignChoicesTests
{
    private static string DataDir(SaveTestSupport t) => Path.GetFullPath(Path.Combine(t.RulesDir, ".."));

    private static CampaignService Service(SaveTestSupport t) =>
        new(DataDir(t), Path.Combine(t.Folder, "profile"), new ArchiveProgress(), Path.Combine(t.Folder, "archive.toml"));

    [Fact]
    public void A_campaign_start_without_a_decided_slot_passes_no_choices()
    {
        using var t = new SaveTestSupport();
        CampaignStart start = Service(t).Start(t.RulesDir, "authority", "auth_01", 3);
        Assert.Empty(start.Game.Host.CampaignChoices);
    }

    [Fact]
    public void A_campaign_start_passes_the_won_id_of_each_decided_slot_and_a_save_keeps_it()
    {
        using var t = new SaveTestSupport();
        CampaignService svc = Service(t);
        svc.RecordWin("authority", "auth_08b", 3);   // slot auth_08 decided as option B
        CampaignStart start = svc.Start(t.RulesDir, "authority", "auth_08b", 3);
        Assert.Equal(new[] { "auth_08b" }, start.Game.Host.CampaignChoices);

        var host = new SimHost(start.Game.Sim);
        host.StepTicks(40);
        string path = GameSaver.Save(t.Catalog, start.Game.SaveTemplate(), host, t.RulesDir, "choices");
        MissionGame loaded = MissionGame.FromSave(GameLoader.Load(path, t.RulesDir));
        Assert.Equal(new[] { "auth_08b" }, loaded.Host.CampaignChoices);
    }

    [Fact]
    public void A_skirmish_style_mission_game_and_the_tutorial_pass_no_choices()
    {
        using var t = new SaveTestSupport();
        Assert.Empty(MissionGame.Create(t.RulesDir, "tut_01", 1).Host.CampaignChoices);
    }
}
