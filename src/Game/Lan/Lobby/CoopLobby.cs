// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Lan.Lobby;

/// <summary>
/// C-04-03 (D-364, design 24 §3.11): what the host chose in the lobby's "Co-op campaign" mode, as every peer sees it. The host decides all of
/// it from ITS co-op progress file; a guest only displays it and never reads its own files for the start (the Start blob carries the rest).
/// </summary>
/// <param name="Faction">Campaign faction id ("authority", "directorate", "left_behind", "expedition").</param>
/// <param name="MissionId">The mission folder name (for a C-03 choice slot, the option the host picked; the choice view itself is PENDING C-04-05).</param>
/// <param name="Tier">Difficulty tier 1..5 (the solo picker; the lobby hints "Two commanders: try one tier up").</param>
public sealed record CoopLobby(string Faction, string MissionId, int Tier)
{
    /// <summary>The hint shown beside the tier (design 24 §3.7 option 1: no automatic change).</summary>
    public const string TierHint = "Two commanders: try one tier up";

    /// <summary>The default tier of a mission never won (the briefing's default).</summary>
    public const int DefaultTier = 3;

    /// <summary>True when the ids are safe to carry and the tier is in range.</summary>
    public bool IsValid => MissionSetupData.IsSafeId(Faction) && MissionSetupData.IsSafeId(MissionId) && Tier is >= 1 and <= 5;
}
