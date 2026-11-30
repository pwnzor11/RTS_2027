// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Campaign;

namespace Rts.Game.Lan.Lobby;

/// <summary>C-04-03: what the host's lobby needs for co-op mode: the data folder and a campaign service on the host's co-op files.</summary>
/// <param name="DataDir">The data folder (campaigns, missions).</param>
/// <param name="Service">A <see cref="CampaignService"/> created with <c>coop: true</c>: the host's co-op progress decides what is open.</param>
public sealed record CoopHostContext(string DataDir, CampaignService Service);
