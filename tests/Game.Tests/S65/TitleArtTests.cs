// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Menu;

namespace Rts.Game.Tests.S65;

/// <summary>S65 (D-402): the main menu's block-letter title has a glyph for every character of the game's name (the s65 window test showed
/// "0 RS T R" when the name changed and the glyphs did not).</summary>
public sealed class TitleArtTests
{
    [Fact]
    public void Every_character_of_the_menu_title_has_a_glyph()
    {
        Assert.All(LobbyMenuView.Title, c => Assert.True(TitleArt.CanDraw(c), $"no title glyph for '{c}'"));
    }
}
