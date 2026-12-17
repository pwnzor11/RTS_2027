// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Archive;
using Rts.Game.Campaign;
using Rts.Game.Host;
using Rts.Game.Sandbox;
using Rts.Game.Tests.S18;
using Rts.Game.Tests.Saves;
using Rts.Scripting;

namespace Rts.Game.Tests.Campaign;

/// <summary>
/// PT-5 (playtest #5): an old save of a choice option that was not taken (the other option was won since) must not crash. Such a mission
/// starts unrecorded: it plays, and its result is not written to the campaign progress file.
/// </summary>
public sealed class PT05UntakenOptionTests
{
    private static CampaignService Service(SaveTestSupport t) =>
        new(Path.GetFullPath(Path.Combine(t.RulesDir, "..")), Path.Combine(t.Folder, "profile"), new ArchiveProgress(), Path.Combine(t.Folder, "archive.toml"));

    [Fact]
    public void An_untaken_option_starts_unrecorded_and_its_win_is_not_recorded()
    {
        using var t = new SaveTestSupport();
        CampaignService svc = Service(t);
        svc.RecordWin("authority", "auth_08b", 3);   // the other option is won: auth_08 is now not taken
        CampaignProgress before = svc.Progress("authority");
        Assert.Equal("auth_08b", before.ChoiceOf("auth_08"));
        Assert.True(svc.IsUntaken("authority", "auth_08"));
        Assert.False(svc.IsUntaken("authority", "auth_08b"));

        // The normal start still refuses it (the game screen uses StartUnrecorded for it instead).
        Assert.Throws<InvalidOperationException>(() => svc.Start(t.RulesDir, "authority", "auth_08", 3));

        CampaignStart start = svc.StartUnrecorded(t.RulesDir, "authority", "auth_08", 3);
        Assert.Equal("auth_08", start.Game.Def.Id);
        var host = new SimHost(start.Game.Sim);
        host.StepTicks(2);
        CampaignTestKit.ForceWin(start.Game.Host, start.Game.Sim);
        Assert.Equal(MissionOutcome.Won, start.Game.Host.Outcome);

        // The recording path refuses it, so the flow records nothing: the progress file is unchanged.
        Assert.Throws<InvalidOperationException>(() => svc.RecordWin("authority", "auth_08", 3));
        CampaignProgress after = svc.Progress("authority");
        Assert.Equal("auth_08b", after.ChoiceOf("auth_08"));
        Assert.False(after.IsCompleted("auth_08"));
    }

    [Fact]
    public void StartUnrecorded_only_takes_an_untaken_option()
    {
        using var t = new SaveTestSupport();
        CampaignService svc = Service(t);
        Assert.Throws<InvalidOperationException>(() => svc.StartUnrecorded(t.RulesDir, "authority", "auth_08", 3));   // nothing won yet
        Assert.Throws<InvalidOperationException>(() => svc.StartUnrecorded(t.RulesDir, "authority", "auth_09", 3));   // locked, not untaken
    }
}
