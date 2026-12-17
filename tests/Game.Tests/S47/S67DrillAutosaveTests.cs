// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Reflection;
using Rts.Game.Audio;
using Rts.Game.Host;
using Rts.Game.Saves;
using Rts.Game.Screens;
using Rts.Game.Sandbox;
using Rts.Game.Tests.S18;
using Rts.Game.Tests.Saves;

namespace Rts.Game.Tests.S47;

/// <summary>PT-92 (playtest #92): a drill writes no autosave, and a finished game leaves no autosave for Continue to reopen from 0:00. Manual saves are kept.</summary>
public sealed class S67DrillAutosaveTests
{
    private static GameServices Services(SaveTestSupport t) =>
        new(null!, null!, null!, t.RulesDir, NullAudio.Instance, new Settings(), new ScreenStack(), () => { }) { SaveRoot = Path.Combine(t.Folder, "saves") };

    private static void Call(object target, string method) =>
        target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(target, Array.Empty<object>());

    private static string[] CampaignSaves(SaveTestSupport t)
    {
        string dir = Path.Combine(t.Folder, "saves", "campaign");
        return Directory.Exists(dir) ? Directory.GetFiles(dir, "*.rtss") : Array.Empty<string>();
    }

    private static bool IsAutosave(string file) => Path.GetFileNameWithoutExtension(file).StartsWith("autosave", StringComparison.Ordinal);

    [Fact]
    public void A_drill_writes_no_autosave()
    {
        using var t = new SaveTestSupport();
        GameServices s = Services(t);
        MissionGame drill = MissionGame.Create(t.RulesDir, "drill_raid", 3);
        GameScreen screen = GameScreen.CreateCampaignMission(s, drill, () => throw new InvalidOperationException("not used"), () => null);
        Call(screen, "TickAutosave");
        Assert.DoesNotContain(CampaignSaves(t), _ => true);
    }

    [Fact]
    public void A_campaign_mission_autosaves_and_a_finished_game_removes_its_autosave_but_not_manual_saves()
    {
        using var t = new SaveTestSupport();
        GameServices s = Services(t);
        MissionGame mission = MissionGame.Create(t.RulesDir, "auth_01", 1);
        GameScreen screen = GameScreen.CreateCampaignMission(s, mission, () => throw new InvalidOperationException("not used"), () => null);
        var manual = new SimHost(mission.Sim);
        string keep = GameSaver.Save(t.Catalog, mission.SaveTemplate(), manual, t.RulesDir, "my save");

        Call(screen, "TickAutosave");
        Assert.Single(CampaignSaves(t), f => IsAutosave(f));

        Call(screen, "RemoveFinishedAutosaves");
        Assert.DoesNotContain(CampaignSaves(t), f => IsAutosave(f));
        Assert.True(File.Exists(keep));   // a manual save is never removed
    }
}
