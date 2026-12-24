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

// S67 PT-109: a map name typed in the editor is stored in the same safe form as its file name.
public sealed class MapEditorStoredNameTests
{
    [Theory]
    [InlineData("Bad/Name?", "badname")]
    [InlineData("My Map", "my_map")]
    [InlineData("a\\b:c*d", "abcd")]
    [InlineData("///", "map")]
    public void A_typed_map_name_is_stored_in_its_safe_file_stem_form(string typed, string stored)
        => Assert.Equal(stored, MapEditorScreen.StoredMapName(typed));
}

// S73 PT-102: the validation header wraps inside the issues panel like the rows under it, and is not cut.
public sealed class MapEditorValidationHeaderTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(3.2f)]   // the largest scale 1280x720 holds (200 % setting, clamped to 1.6)
    public void A_long_validation_header_wraps_inside_the_issues_panel(float units)
    {
        UiUnit scale = new(units);
        EditorLayout layout = EditorLayout.Compute(1280, 720, scale);
        int room = layout.Issues.Width - scale * 4;
        const string summary = "120 error(s), 345 warning(s)";

        IReadOnlyList<string> lines = MapEditorScreen.ValidationHeaderLines(summary, room, scale);

        Assert.InRange(lines.Count, 1, MapEditorScreen.MaxHeaderLines);
        Assert.All(lines, l => Assert.True(BitmapFont.Measure(l, scale) <= room, $"\"{l}\" is wider than the issues panel"));
    }

    [Fact]
    public void A_short_header_stays_on_one_line_and_is_not_cut()
    {
        IReadOnlyList<string> lines = MapEditorScreen.ValidationHeaderLines("No issues", 500, 1);

        Assert.Equal(new[] { "Validation: No issues" }, lines);
    }
}
