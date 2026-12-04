// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Collections.Generic;

namespace Rts.Game.Ui;

/// <summary>
/// S59 U-13: a "try an easier tier" line on the game-over table after a skirmish defeat. Shown only when the AI tier the match used is above
/// the lowest one (tier 1). It only adds a line of text; nothing else changes. Pure.
/// </summary>
public static class EasierTierHint
{
    /// <summary>The line added to the table.</summary>
    public const string Text = "Tip: a lower AI tier is easier. Try one in Skirmish setup.";

    /// <summary>True when the hint applies: the local player lost and the AI tier has a lower tier to try.</summary>
    /// <param name="defeat">True when the game-over headline is "Defeat".</param>
    /// <param name="aiTier">The AI tier of the skirmish (1 is the lowest).</param>
    public static bool Shown(bool defeat, int aiTier) => defeat && aiTier > 1;

    /// <summary>The table with the hint as its last line when <paramref name="shown"/>; the table itself otherwise (null stays null).</summary>
    public static IReadOnlyList<string>? Lines(IReadOnlyList<string>? table, bool shown)
    {
        if (!shown) return table;
        var list = table is null ? new List<string>() : new List<string>(table);
        list.Add(Text);
        return list;
    }
}
