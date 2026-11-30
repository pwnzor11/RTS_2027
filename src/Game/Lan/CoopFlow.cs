// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Archive;
using Rts.Game.Campaign;
using Rts.Game.Sandbox;
using Rts.Game.Screens;
using Rts.Scripting;

namespace Rts.Game.Lan;

/// <summary>
/// C-04-03 (D-364, design 24 §3.5, §3.10): the co-op campaign wiring on every peer. A co-op win is recorded in THIS machine's own co-op file
/// (<c>campaign_coop_&lt;faction&gt;.toml</c>), with the medals and Archive unlocks a solo win gives, through the same
/// <see cref="CampaignFlow"/> code as a solo win. The solo campaign files are never read or written by a co-op match.
/// </summary>
public static class CoopFlow
{
    /// <summary>The campaign service on this machine's co-op files.</summary>
    internal static CampaignService Service(GameServices s) => new(CampaignFlow.DataDir(s), coop: true);

    /// <summary>
    /// Records the won mission of a running co-op match (<paramref name="session"/> must be a mission match whose script has won) in the
    /// co-op file of <paramref name="svc"/> and builds the debrief model. Tier, mission and faction come from the host's setup, so every
    /// peer records the same win.
    /// </summary>
    public static CampaignWinOutcome RecordWin(LanSession session, CampaignService svc, string profilePath, ArchiveCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(session);
        Lobby.MissionSetupData setup = session.MissionSetup ?? throw new InvalidOperationException("not a mission match");
        Rts.Game.Sandbox.MissionGame m = session.Mission!;
        return CampaignFlow.RecordWinAndBuildDebrief(svc, setup.Faction, setup.MissionId, setup.Tier, m.Def, session.MissionScript!, session.Source.Sim,
            m.HumanPlayer, profilePath, catalog, tolerateUnrecordable: true);
    }

    /// <summary>
    /// The game-over hook of a co-op mission screen: on a win (not for a spectator) records it in this machine's co-op file and returns the
    /// debrief; null otherwise (a loss uses the LAN game-over menu).
    /// </summary>
    internal static Func<IScreen?> WinHook(GameServices s, LanSession session) => () =>
    {
        if (session.IsSpectator || !session.IsMission || !session.LocalWon) return null;
        CampaignService svc = Service(s);
        CampaignWinOutcome outcome = RecordWin(session, svc, Profile.ProfileRecorder.PathFor(s), CampaignFlow.LoadCatalog(s));
        return CampaignFlow.DebriefFor(s, svc, session.MissionSetup!.Faction, outcome);
    };

    /// <summary>
    /// C-04-04 (D-364, design 24 §3.8): the campaign wiring of a mission loaded from a "Continue alone" save (<see cref="Rts.Game.Saves.GameSaveHeader.Coop"/>):
    /// the win hook records in THIS machine's co-op file (never the solo one) and shows the debrief; Restart starts the mission again through the co-op
    /// campaign, or as a plain mission when this machine's co-op file does not offer it. Null when the mission is not part of a campaign.
    /// </summary>
    internal static (Func<GameScreen> Restart, Func<IScreen?> GameOver)? Resume(GameServices s, MissionGame game)
    {
        CampaignService svc = Service(s);
        if (svc.CampaignMissionOf(game.Host) is not { } link) return null;
        GameScreen Restart()
        {
            try { return CampaignFlow.CreateMission(s, svc, link.Faction, link.MissionId, link.Tier); }
            catch (InvalidOperationException) { return GameScreen.CreateMission(s, link.MissionId); }   // not open in this machine's co-op file
        }

        Func<IScreen?> gameOver = () =>
        {
            if (game.Host.Outcome != MissionOutcome.Won) return null;
            CampaignWinOutcome outcome = RecordContinuedWin(svc, game, Profile.ProfileRecorder.PathFor(s), CampaignFlow.LoadCatalog(s))!;
            return CampaignFlow.DebriefFor(s, svc, link.Faction, outcome);
        };
        return (Restart, gameOver);
    }

    /// <summary>
    /// C-04-04: records the win of a mission continued alone from a co-op linked save in the co-op file of <paramref name="svc"/> (which must be a co-op
    /// service), with the medals in <paramref name="profilePath"/>. Null when the mission is not part of a campaign.
    /// </summary>
    public static CampaignWinOutcome? RecordContinuedWin(CampaignService svc, MissionGame game, string profilePath, ArchiveCatalog catalog)
    {
        if (!svc.IsCoop) throw new ArgumentException("not a co-op campaign service", nameof(svc));
        if (svc.CampaignMissionOf(game.Host) is not { } link) return null;
        return CampaignFlow.RecordWinAndBuildDebrief(svc, link.Faction, link.MissionId, link.Tier, game.Def, game.Host, game.Sim,
            MissionGame.LocalPlayer, profilePath, catalog, tolerateUnrecordable: true);
    }

    /// <summary>
    /// C-04-04: the briefing of a restarted co-op mission (Retry) for <paramref name="setup"/>, or a notice when it cannot be built here (the others
    /// are told and the transport closed, as the lobby does for a failed start).
    /// </summary>
    internal static IScreen BriefingFor(GameServices s, LanMatchSetup setup)
    {
        try { return new BriefingScreen(s, new CoopBriefing(setup)); }
        catch (Exception ex) when (ex is InvalidDataException or IOException or InvalidOperationException or Rts.Data.RulesException
            or ArgumentException or UnauthorizedAccessException)
        {
            LanMatch.Abandon(setup);
            return new NoticeScreen(s, Lobby.LobbyText.StartFailedTitle, ex.Message);
        }
    }
}
