// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Screens.Editor;
using Rts.Game.Ui;
using Xunit;

namespace Rts.Game.Tests.Editor;

// S67 PT-102: the map editor's tool column is narrow at 1280x720 and its captions must fit inside it.
public sealed class MapEditorTextFitTests
{
    [Fact]
    public void Every_symmetry_caption_fits_the_tool_column_at_1280x720()
    {
        const int scale = 1;
        EditorLayout layout = EditorLayout.Compute(1280, 720, scale);
        // EditorWidgets.Add sizes a button as its text plus 6 scale units, inside a column that keeps 2 gaps of 2 units at each side.
        int room = layout.Tools.Width - 4 * scale;

        foreach (string label in MapEditorScreen.SymmetryLabels)
            Assert.True(BitmapFont.Measure(label, scale) + 6 * scale <= room, $"\"{label}\" is wider than the tool column");
    }

    [Fact]
    public void The_diagonal_symmetry_caption_is_not_the_old_cut_off_text()
    {
        Assert.Contains("Diagonal", MapEditorScreen.SymmetryLabels);
        Assert.DoesNotContain("Mirror diag", MapEditorScreen.SymmetryLabels);
    }
}
