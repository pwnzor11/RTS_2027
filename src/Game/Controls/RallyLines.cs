// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Rts.Game.Render;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Controls;

/// <summary>
/// S57 U-13 (QOL-10 follow-up): the rally flags of all your production buildings (Settings > Play options > Show all rally points). The selected
/// building already draws its own flag, so it is left out. Pure: the screen draws what this lists.
/// </summary>
public static class RallyLines
{
    /// <summary>One flag to draw: the building's centre (zoom-1 world pixels) and the rally cell its line runs to.</summary>
    public readonly record struct Flag(Vector2 From, CellCoord Rally);

    /// <summary>The flags of <paramref name="me"/>'s finished production buildings that have a rally point, other than <paramref name="selected"/>.</summary>
    /// <param name="buildings">The snapshot's buildings.</param>
    /// <param name="me">The local player.</param>
    /// <param name="selected">The selected building, drawn elsewhere (<see cref="EntityId.None"/> for none).</param>
    /// <param name="producesOf">The category a building type produces, or null.</param>
    /// <param name="rallyOf">The rally cell of a category's lane, or null when none is set.</param>
    public static IReadOnlyList<Flag> Flags(IReadOnlyList<BuildingView> buildings, byte me, EntityId selected,
        Func<int, ProductionCategory?> producesOf, Func<ProductionCategory, CellCoord?> rallyOf)
    {
        var flags = new List<Flag>();
        foreach (BuildingView b in buildings)
        {
            if (b.Ghost || b.Player != me || b.Id == selected) continue;
            if (producesOf(b.TypeIndex) is not { } lane || rallyOf(lane) is not { } rally) continue;
            flags.Add(new Flag(new Vector2((b.Cell.X + b.FootprintW / 2f) * Camera.CellPx, (b.Cell.Y + b.FootprintH / 2f) * Camera.CellPx), rally));
        }

        return flags;
    }
}
