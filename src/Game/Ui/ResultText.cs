// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Ui;

/// <summary>S58 U-13 (modern): the plain text the game-over "Copy result" row puts on the clipboard: the headline, then the final table, one line each. Pure.</summary>
public static class ResultText
{
    /// <summary>The text to copy: <paramref name="headline"/> ("Victory", "Defeat", "Team 2 wins") and the table lines under it.</summary>
    public static string Build(string headline, IReadOnlyList<string> tableLines) =>
        tableLines.Count == 0 ? headline : headline + "\n" + string.Join("\n", tableLines);
}
