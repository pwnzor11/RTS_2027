// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Archive;
using Rts.Game.Campaign;
using Rts.Scripting;
using Rts.Game.Sandbox;

namespace Rts.Game.Screens;

/// <summary>Wiring shared by the campaign screens (plan 3.4): the service, starting a mission, and what happens after a win.</summary>
internal static class CampaignFlow
{
    /// <summary>The data folder beside the rules folder.</summary>
    public static string DataDir(GameServices s) => Path.GetFullPath(Path.Combine(s.RulesDir, ".."));

    /// <summary>A campaign service on the player's profile.</summary>
    public static CampaignService Service(GameServices s) => new(DataDir(s));

    /// <summary>PT-5: the notice a mission gets when its choice option was not taken in this campaign (it plays, but the result is not recorded).</summary>
    public const string UntakenNotice = "This option was not taken in your campaign. The result will not be recorded.";

    /// <summary>Builds the game screen of a campaign mission: starts it through the service, and on a win records it and shows the debrief.
    /// PT-5: an option that was not taken (the other option of its choice was won) plays unrecorded, with <see cref="UntakenNotice"/>.</summary>
    public static GameScreen CreateMission(GameServices s, CampaignService svc, string faction, string missionId, int tier)
    {
        bool untaken = svc.IsUntaken(faction, missionId);
        CampaignStart start = untaken ? svc.StartUnrecorded(s.RulesDir, faction, missionId, tier) : svc.Start(s.RulesDir, faction, missionId, tier);
        GameScreen screen = GameScreen.CreateCampaignMission(s, start.Game, () => CreateMission(s, svc, faction, missionId, tier), WinScreen(s, svc, faction, missionId, tier, start.Game));
        if (untaken) screen.ShowNotice(UntakenNotice);
        return screen;
    }

    /// <summary>The game-over hook of a campaign mission: on a win, records it and returns the debrief; on a loss, null (the normal Retry / Quit menu).</summary>
    private static Func<IScreen?> WinScreen(GameServices s, CampaignService svc, string faction, string missionId, int tier, MissionGame game) => () =>
    {
        if (game.Host.Outcome != MissionOutcome.Won) return null;   // a loss uses the normal Retry / Quit menu
        CampaignWinOutcome outcome = RecordWinAndBuildDebrief(svc, faction, missionId, tier, game.Def, game.Host, game.Sim, MissionGame.LocalPlayer,
            Profile.ProfileRecorder.PathFor(s), LoadCatalog(s));
        return DebriefFor(s, svc, faction, outcome);
    };

    /// <summary>
    /// Records a won mission through <paramref name="svc"/> (its progress file, the Archive), records the medals in <paramref name="profilePath"/>
    /// (M10-19: Completed always; No losses when no own unit died; Par time when won within the mission's par, D-289) and builds the debrief model.
    /// With <paramref name="tolerateUnrecordable"/> (co-op only), a mission that <paramref name="svc"/> cannot record (not in the campaign, or the other option of a choice was taken in this file) is not
    /// written: the model then shows the run against the unchanged progress and <see cref="WinOutcome.Saved"/> is false.
    /// </summary>
    internal static CampaignWinOutcome RecordWinAndBuildDebrief(CampaignService svc, string faction, string missionId, int tier, MissionDef def, MissionHost host,
        Rts.Sim.Simulation sim, byte human, string profilePath, ArchiveCatalog catalog, bool tolerateUnrecordable = false)
    {
        CampaignProgress before = svc.Progress(faction);
        CampaignProgress after;
        bool saved;
        bool otherOption = false;
        bool untaken = !tolerateUnrecordable && svc.IsUntaken(faction, missionId);   // PT-5 (co-op keeps its own notice): a not-taken option plays unrecorded, with no notice after the debrief
        try
        {
            if (untaken) { after = before; saved = true; }
            else
            {
                after = svc.RecordWin(faction, missionId, tier);
                saved = svc.LastWinSaved;   // S18 GS-05: a failed progress write is told after the debrief
            }
        }
        catch (InvalidOperationException) when (tolerateUnrecordable)   // C-04-03: a guest's own co-op file may not list the host's mission or may have taken the other option
        {
            after = before;
            saved = false;
            otherOption = svc.Campaign(faction).SlotOf(missionId) is { Alternative: not null } slot && before.ChoiceOf(slot.Id) is { } won && won != missionId;   // C-04-05
        }

        bool final = !untaken && MissionSelectModel.IsFinal(svc, faction, missionId);
        IReadOnlyList<string> medals = Profile.ProfileRecorder.RecordMissionWin(profilePath, missionId, sim.Tick, sim.StatsOf(human).UnitsLost, def.ParSeconds);
        var model = DebriefModel.Build(def.Title, missionId, sim.Tick, host.Objectives, before, after, tier, final, catalog, medals);
        return new CampaignWinOutcome(model, final, saved, after, otherOption);
    }

    internal static DebriefScreen DebriefFor(GameServices s, CampaignService svc, string faction, CampaignWinOutcome o) =>
        new(s, o.Model, () => AfterWin(s, svc, faction, o.Final, o.Saved, o.OtherOption));

    /// <summary>
    /// S18 MIS-02 / GS-02: the campaign wiring of a mission restored from a save: Restart through the campaign (same tier, the campaign tech) and the
    /// win hook (RecordWin, debrief, unlocks, ending). The tutorial restarts as the tutorial with the normal end menu. Null for any other mission.
    /// </summary>
    public static (Func<GameScreen> Restart, Func<IScreen?> GameOver)? Resume(GameServices s, MissionGame game)
    {
        if (game.Def.Id == TutorialId) return (() => CreateTutorial(s), static () => null);
        CampaignService svc = Service(s);
        if (svc.CampaignMissionOf(game.Host) is not { } link) return null;
        return (() => CreateMission(s, svc, link.Faction, link.MissionId, link.Tier), WinScreen(s, svc, link.Faction, link.MissionId, link.Tier, game));
    }

    /// <summary>PT-5: true when a save of this campaign mission is an untaken option, so it loads with <see cref="UntakenNotice"/>.</summary>
    public static bool IsUntakenSave(GameServices s, MissionGame game) =>
        CampaignMissionOf(s, game) is { } link && Service(s).IsUntaken(link.Faction, link.MissionId);

    private static CampaignMissionRef? CampaignMissionOf(GameServices s, MissionGame game) =>
        game.Def.Id == TutorialId ? null : Service(s).CampaignMissionOf(game.Host);

    /// <summary>Folder name of the shared tutorial (M8-09) under data/missions. It is not part of any faction's campaign.</summary>
    public const string TutorialId = "tut_01";

    /// <summary>The tutorial mission at tier 1 (M8-09). No campaign progress is recorded; the end uses the normal game-over menu.</summary>
    public static GameScreen CreateTutorial(GameServices s)
    {
        MissionGame game = MissionGame.Create(s.RulesDir, TutorialId, 1);
        game.Host.SetDifficulty(1);
        return GameScreen.CreateCampaignMission(s, game, () => CreateTutorial(s), () => null);
    }

    /// <summary>The Archive catalog (empty when it cannot be read).</summary>
    public static ArchiveCatalog LoadCatalog(GameServices s)
    {
        try { return ArchiveCatalog.Load(ArchiveCatalog.DirectoryFor(s.RulesDir)); }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException) { return ArchiveCatalog.Empty; }
    }

    /// <summary>The ending for a faction, or null when the campaign names none or the file is missing or unreadable.</summary>
    public static EndingDef? LoadEnding(GameServices s, CampaignService svc, string faction)
    {
        string stem = svc.Campaign(faction).Ending;
        if (stem.Length == 0) return null;
        try { return EndingDef.Load(Path.Combine(DataDir(s), "campaigns", stem + ".toml")); }
        catch (InvalidDataException) { return null; }
    }

    /// <summary>Leaves the debrief: back to the mission select (refreshed), then the ending when the faction's last mission was won.</summary>
    public static void AfterWin(GameServices s, CampaignService svc, string faction, bool final, bool saved = true, bool otherOption = false) => s.Screens.Post(() =>
    {
        AfterWinScreens(s, svc, faction, final);
        if (otherOption) s.Screens.Push(new NoticeScreen(s, Rts.Game.Lan.CoopText.OtherOptionTitle, Rts.Game.Lan.CoopText.OtherOptionNotice));   // C-04-05 (Q-C04-b)
        else if (!saved) s.Screens.Push(new NoticeScreen(s, ProgressNotSavedTitle, ProgressNotSavedText));
    });

    // S18 GS-05: shown when RecordWin could not write the campaign progress file.
    private const string ProgressNotSavedTitle = "Progress not saved";
    private const string ProgressNotSavedText = "This win could not be saved. Check that your disk has free space.";

    private static void AfterWinScreens(GameServices s, CampaignService svc, string faction, bool final)
    {
        if (!s.Screens.Screens.Any(x => x is MissionSelectScreen))
        {
            // S18 MIS-02: a mission loaded from a save has no mission select under it: back to the main menu, then the ending if it was the last.
            s.Screens.ReplaceAll(new MainMenuScreen(s));
            if (final && LoadEnding(s, svc, faction) is { } end)
            {
                s.Screens.Push(new CreditsScreen(s));   // M10-20: the credits roll after the ending slides
                s.Screens.Push(new EndingScreen(s, new EndingModel(end, svc.Progress(faction)), Path.Combine(DataDir(s), "images", "endings")));
            }

            return;
        }

        while (s.Screens.Top is not MissionSelectScreen) s.Screens.Pop();   // debrief, game, briefing
        ((MissionSelectScreen)s.Screens.Top).Refresh();
        foreach (CampaignScreen c in s.Screens.Screens.OfType<CampaignScreen>()) c.Refresh();   // S18 GS-04: newly opened factions, counts
        if (final && LoadEnding(s, svc, faction) is { } ending)
        {
            s.Screens.Push(new CreditsScreen(s));   // M10-20: the credits roll after the ending slides
            s.Screens.Push(new EndingScreen(s, new EndingModel(ending, svc.Progress(faction)), Path.Combine(DataDir(s), "images", "endings")));
        }
    }
}
