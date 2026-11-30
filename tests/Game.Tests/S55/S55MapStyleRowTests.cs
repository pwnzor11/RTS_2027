// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Game.Audio;
using Rts.Game.Screens;

namespace Rts.Game.Tests.S55;

/// <summary>S55 M16-A-06: the skirmish setup's "Map style" row (Classic = layout 1, Zoned = layout 2) for generated maps.</summary>
[Collection("UiStatics")]
public sealed class S55MapStyleRowTests
{
    private static readonly string RulesDir = RulesLocator.FindRulesDir(AppContext.BaseDirectory) ?? throw new InvalidOperationException("data/rules not found");

    private static SkirmishSetupScreen Screen(MapChoice? preselect = null)
    {
        var s = new GameServices(null!, null!, null!, RulesDir, NullAudio.Instance, new Settings(), new ScreenStack(), () => { });
        return new SkirmishSetupScreen(s, MapPicker.List(RulesDir), preselect, null);
    }

    private static MapChoice Generated(int layout) =>
        new(null, new MapGenParams(Biome.RustBelt, MapSize.Small, 2, 7, null, OceanEdges.None, layout, false));

    [Fact]
    public void The_row_reads_Classic_or_Zoned_and_cycles_between_them()
    {
        Assert.Equal("Map style: Classic", SkirmishSetupScreen.MapStyleLabel(MapGenerator.CurrentLayout));
        Assert.Equal("Map style: Zoned", SkirmishSetupScreen.MapStyleLabel(MapGenerator.ZonedLayout));
        SkirmishSetupScreen screen = Screen(Generated(MapGenerator.CurrentLayout));
        Assert.True(screen.HasMapStyleRow);
        Assert.Equal(1, screen.MapStyle);
        screen.StepMapStyle(1);
        Assert.Equal(2, screen.MapStyle);
        screen.StepMapStyle(1);
        Assert.Equal(1, screen.MapStyle);
        screen.StepMapStyle(-1);
        Assert.Equal(2, screen.MapStyle);
        screen.StepMapStyle(-1);
        Assert.Equal(1, screen.MapStyle);
    }

    [Fact]
    public void The_generated_map_params_carry_the_chosen_layout()
    {
        SkirmishSetupScreen screen = Screen(Generated(MapGenerator.CurrentLayout));
        Assert.Equal(1, screen.Current.Map.Generated!.Layout);
        screen.StepMapStyle(1);
        Assert.Equal(MapGenerator.ZonedLayout, screen.Current.Map.Generated!.Layout);
        screen.StepMapStyle(1);
        Assert.Equal(MapGenerator.CurrentLayout, screen.Current.Map.Generated!.Layout);
    }

    [Fact]
    public void A_saved_setups_layout_is_kept()
    {
        SkirmishSetupScreen screen = Screen(Generated(MapGenerator.ZonedLayout));
        Assert.Equal(2, screen.MapStyle);
        Assert.Equal(MapGenerator.ZonedLayout, screen.Current.Map.Generated!.Layout);
    }

    [Fact]
    public void Zoned_defaults_four_players_to_two_against_two_and_Classic_goes_back_to_one_team_each()
    {
        SkirmishSetupScreen screen = Screen(Generated(MapGenerator.CurrentLayout));
        screen.StepSlotCount(2);
        screen.StepMapStyle(1);
        Assert.Equal(new[] { 0, 0, 1, 1 }, screen.Current.Slots.Select(x => x.Team));
        screen.StepMapStyle(1);
        Assert.Equal(new[] { 0, 1, 2, 3 }, screen.Current.Slots.Select(x => x.Team));
    }

    [Fact]
    public void A_hand_made_map_hides_the_row()
    {
        MapEntry made = MapPicker.List(RulesDir).First(m => !m.IsGenerated);
        SkirmishSetupScreen screen = Screen(new MapChoice(made.File, null));
        Assert.False(screen.HasMapStyleRow);
        Assert.Null(screen.Current.Map.Generated);
    }

    [Fact]
    public void The_hint_says_what_Zoned_gives()
    {
        Assert.Equal("Zoned: lanes, chokepoints and a main field per player; 4-player games default to 2 v 2.", SkirmishSetupScreen.MapStyleHint(MapGenerator.ZonedLayout));
    }
}
