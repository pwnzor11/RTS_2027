// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Lan.Lobby;

namespace Rts.Game.Tests.Lan;

/// <summary>S67 PT-85: the wording of the LAN lobby leave line.</summary>
public sealed class LobbyTextWordingTests
{
    [Theory]
    [InlineData("Player 2", "", "Player 2 left.")]
    [InlineData("Player 2", "left", "Player 2 left.")]
    [InlineData("Player 2", "removed", "Player 2 left.")]
    [InlineData("Player 2", "lost the connection", "Player 2 left (lost the connection).")]
    public void Leave_lines_do_not_repeat_the_word_left(string name, string reason, string expected)
    {
        Assert.Equal(expected, LobbyText.LeftLine(name, reason));
    }
}

/// <summary>S67 PT-87: a LAN map is named through the display-name table.</summary>
public sealed class LobbyMapLabelTests
{
    [Fact]
    public void A_curated_map_shows_its_display_name_not_its_file_stem()
    {
        var map = new LobbyMap("rustbelt_m2.map.toml", 0, null);
        Assert.Equal("Rustbelt", LobbyText.MapLabel(map));
    }
}
