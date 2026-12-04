// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Rts.Game.Ui;
using Rts.Game.Ui.Sidebar;

namespace Rts.Game.Tests.S59;

/// <summary>S59 U-13: Big sidebar cameos (bigger icons, fewer per row) and the High-contrast HUD colours.</summary>
public sealed class S59QolCameoContrastTests
{
    [Fact]
    public void Big_cameos_have_a_wider_minimum_and_the_default_is_unchanged()
    {
        Assert.Equal(56, CameoZoom.MinWidthUnits(false));
        Assert.True(CameoZoom.MinWidthUnits(true) > CameoZoom.MinWidthUnits(false));
    }

    [Fact]
    public void Big_cameos_are_no_smaller_and_never_fit_more_columns()
    {
        SidebarLayout normal = SidebarLayout.Compute(1280, 720, 1f);
        SidebarLayout big = SidebarLayout.Compute(1280, 720, 1f, bigCameos: true);
        Assert.True(big.CameoSize.X >= normal.CameoSize.X);
        Assert.True(big.Columns <= normal.Columns);
        Assert.True(big.Columns >= 1);
    }

    [Fact]
    public void High_contrast_panels_are_darker_and_the_text_is_white()
    {
        Assert.True(HudContrast.PanelFor(true).A > HudContrast.PanelFor(false).A);
        Assert.Equal(HudContrast.NormalPanel, HudContrast.PanelFor(false));
        Assert.Equal(Color.White, HudContrast.TextFor(true));
        Assert.Equal(HudContrast.NormalText, HudContrast.TextFor(false));
    }

    [Fact]
    public void The_HUD_contrast_switch_is_off_by_default()
    {
        Assert.False(Hud.HighContrast);
    }
}
