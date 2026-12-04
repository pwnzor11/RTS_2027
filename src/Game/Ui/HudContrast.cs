// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;

namespace Rts.Game.Ui;

/// <summary>
/// S59 U-13: the High-contrast HUD setting. Off, the HUD panels keep their look (a see-through black panel, gold text). On, the panel is
/// nearly solid black and the text is white, so the lines read over a bright map. Only colours change; sizes and positions do not. Pure.
/// </summary>
public static class HudContrast
{
    /// <summary>The panel background with the setting off (as before S59).</summary>
    public static readonly Color NormalPanel = new(0, 0, 0, 170);

    /// <summary>The panel background with the setting on: nearly opaque.</summary>
    public static readonly Color HighPanel = new(0, 0, 0, 235);

    /// <summary>The text colour with the setting off (as before S59).</summary>
    public static readonly Color NormalText = new(0xD8, 0xC8, 0x8A);

    /// <summary>The text colour with the setting on: white.</summary>
    public static readonly Color HighText = new(0xFF, 0xFF, 0xFF);

    /// <summary>The panel background for a setting value.</summary>
    public static Color PanelFor(bool highContrast) => highContrast ? HighPanel : NormalPanel;

    /// <summary>The text colour for a setting value.</summary>
    public static Color TextFor(bool highContrast) => highContrast ? HighText : NormalText;
}
