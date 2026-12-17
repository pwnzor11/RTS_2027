// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework.Input;

namespace Rts.Game.Controls;

/// <summary>Player-facing names for keyboard keys.</summary>
public static class KeyNames
{
    /// <summary>M16 U-06: the chord as shown on screen, for example <c>Alt+1</c> or <c>Num 7</c>.</summary>
    public static string Of(KeyChord chord) => chord.Alt ? "Alt+" + Of(chord.Key) : Of(chord.Key);

    /// <summary>The key as shown on screen: a word for punctuation ("Period" for OemPeriod, S67 PT-106) and <c>1</c> for D1.</summary>
    public static string Of(Keys key) => key switch
    {
        Keys.Decimal => "Num .",
        Keys.Add => "Num +",
        Keys.OemPeriod => "Period",
        Keys.OemComma => "Comma",
        Keys.OemMinus => "Minus",
        Keys.OemPlus => "Equals",
        Keys.OemQuestion => "Slash",
        Keys.OemSemicolon => "Semicolon",
        Keys.OemQuotes => "Quote",
        Keys.OemTilde => "Tilde",
        Keys.OemOpenBrackets => "Left bracket",
        Keys.OemCloseBrackets => "Right bracket",
        Keys.OemPipe => "Backslash",
        Keys.Space => "Space",
        >= Keys.D0 and <= Keys.D9 => ((int)key - (int)Keys.D0).ToString(System.Globalization.CultureInfo.InvariantCulture),
        >= Keys.NumPad0 and <= Keys.NumPad9 => "Num " + ((int)key - (int)Keys.NumPad0).ToString(System.Globalization.CultureInfo.InvariantCulture),
        Keys.PageUp => "Page Up",
        Keys.PageDown => "Page Down",
        _ => key.ToString(),
    };
}
