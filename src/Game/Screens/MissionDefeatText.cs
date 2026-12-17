// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System;
using System.Collections.Generic;
using System.Linq;
using Rts.Scripting;

namespace Rts.Game.Screens;

/// <summary>
/// S67 PT-104: the lines shown on a lost mission's end screen. They say why the mission was lost (a failed objective, else the
/// last mission message) instead of the skirmish score table.
/// </summary>
public static class MissionDefeatText
{
    /// <summary>The line shown when a lost mission has nothing else to say.</summary>
    public const string NoReason = "The mission was lost.";

    /// <summary>The lines for the end screen of a lost mission, from its objectives and messages (in play order).</summary>
    public static IReadOnlyList<string> Lines(IEnumerable<MissionObjective> objectives, IEnumerable<MissionMessage> messages)
    {
        ArgumentNullException.ThrowIfNull(objectives);
        ArgumentNullException.ThrowIfNull(messages);
        var lines = new List<string>();
        foreach (MissionObjective o in objectives.Where(static o => o.Status == ObjectiveStatus.Failed && !o.Hidden))
            lines.Add("Failed: " + o.Text);
        if (lines.Count == 0 && messages.LastOrDefault() is { } last && !string.IsNullOrWhiteSpace(last.Text))
            lines.Add(last.Text.Trim());
        if (lines.Count == 0) lines.Add(NoReason);
        return lines;
    }
}
