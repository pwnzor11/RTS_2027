// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Lan.Lobby;

/// <summary>
/// C-04-03 (D-364, design 24 §3.11): what the host chose in the lobby's "Co-op campaign" mode, as every peer sees it. The host decides all of
/// it from ITS co-op progress file; a guest only displays it and never reads its own files for the start (the Start blob carries the rest).
/// </summary>
/// <param name="Faction">Campaign faction id ("authority", "directorate", "left_behind", "expedition").</param>
/// <param name="MissionId">The mission folder name (for a C-03 choice slot, the option the host picked; for an open C-03 slot the choice view shows both options).</param>
/// <param name="Tier">Difficulty tier 1..5 (the solo picker; the lobby hints "Two commanders: try one tier up").</param>
/// <param name="Prefer">C-04-05 (Q-111 b): the option of a C-03 slot the guest would rather play ("" = none); the host decides and sees it.</param>
/// <param name="ChoiceOpen">C-04-05: true while <paramref name="MissionId"/> is one option of a C-03 slot that is still open in the host's co-op file; false for a decided slot and for every other mission.</param>
public sealed record CoopLobby(string Faction, string MissionId, int Tier, string Prefer = "", bool ChoiceOpen = false)
{
    /// <summary>The hint shown beside the tier (design 24 §3.7 option 1: no automatic change).</summary>
    public const string TierHint = "Two commanders: try one tier up";

    /// <summary>The default tier of a mission never won (the briefing's default).</summary>
    public const int DefaultTier = 3;

    /// <summary>True when the ids are safe to carry and the tier is in range.</summary>
    public bool IsValid => MissionSetupData.IsSafeId(Faction) && MissionSetupData.IsSafeId(MissionId) && Tier is >= 1 and <= 5
        && (Prefer.Length == 0 || (ChoiceOpen && MissionSetupData.IsSafeId(Prefer)));
}
