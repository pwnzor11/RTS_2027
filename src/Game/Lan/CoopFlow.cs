// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Archive;
using Rts.Game.Campaign;
using Rts.Game.Screens;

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
}
