// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Campaign;

namespace Rts.Game.Screens;

/// <summary>
/// What a recorded campaign win gives the screens (the solo win hook and, from C-04-03, the co-op one): the debrief model, whether it is the
/// faction's last mission, whether the progress file was written, and the progress after the win.
/// </summary>
/// <param name="Model">The debrief content.</param>
/// <param name="Final">True when this was the last mission of the faction's campaign (the ending follows).</param>
/// <param name="Saved">False when the progress file could not be written, or the win could not be recorded in this file at all.</param>
/// <param name="After">The progress after the win (unchanged when it could not be recorded).</param>
/// <param name="OtherOption">C-04-05 (Q-C04-b): true when <paramref name="Saved"/> is false because this co-op file took the other option of the mission's C-03 slot.</param>
public sealed record CampaignWinOutcome(DebriefModel Model, bool Final, bool Saved, CampaignProgress After, bool OtherOption = false);
