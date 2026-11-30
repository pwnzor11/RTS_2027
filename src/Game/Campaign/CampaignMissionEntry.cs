// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Campaign;

/// <summary>One row of the mission-select list.</summary>
/// <param name="Id">Mission id.</param>
/// <param name="State">Completed, next or locked.</param>
/// <param name="Exists">False while the mission folder is still a placeholder (no data/missions/&lt;id&gt;), so it cannot be started.</param>
/// <param name="Alternative">C-03: option B when the row is a choice slot, else null. <paramref name="State"/> is then the slot's state (Completed when either option is won).</param>
/// <param name="Won">C-03: the mission won in a decided slot, else null.</param>
public sealed record CampaignMissionEntry(string Id, CampaignMissionState State, bool Exists, string? Alternative = null, string? Won = null);
