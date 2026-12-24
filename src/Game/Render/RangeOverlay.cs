// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rts.Game.Controls;
using Rts.Game.Sandbox;
using Rts.Game.Ui;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Rules;

namespace Rts.Game.Render;

/// <summary>
/// F10 in the sandbox, the Range rings key (L) in play (M13-15): the weapon range of each selected unit as a circle, and its minimum range as a red circle when it has one.
/// Ranges are in leptons; 256 leptons are one 64 px cell at zoom 1.
/// </summary>
public static class RangeOverlay
{
    private const int LinePx = 2;
    private const int Segments = 96;
    private static readonly Color RangeColour = new(0x9F, 0xE0, 0xFF);
    private static readonly Color DetectionColour = new(0xA8, 0xFF, 0x9A);
    private static readonly Color MinRangeColour = new(0xFF, 0x60, 0x60);

    /// <summary>Draws the range circles of the selected units that have a weapon.</summary>
    public static void Draw(SpriteBatch batch, Texture2D pixel, SceneFrame frame, Camera camera)
    {
        if (frame.Sim is null) return;
        foreach (UnitKey key in frame.Selection.Units)
        {
            IReadOnlyList<WeaponType> weapons = WeaponsOf(frame.Sim, key);
            if (weapons.Count == 0 || !frame.TryFind(key, out Vector2 world)) continue;

            Vector2 centre = camera.ScreenFromWorld(world);
            for (int slot = 0; slot < weapons.Count; slot++)   // S44 (M-04): one ring per weapon slot, tinted by slot
            {
                WeaponType weapon = weapons[slot];
                Shapes.Circle(batch, pixel, centre, LeptonsToScreen(weapon.Range, camera), SlotColour(slot), LinePx, Segments);
                if (weapon.MinRange > 0)
                {
                    Shapes.Circle(batch, pixel, centre, LeptonsToScreen(weapon.MinRange, camera), MinRangeColour, LinePx, Segments);
                }
            }
        }
    }

    /// <summary>S44 (M-04): the ring colour of weapon slot <paramref name="slot"/> (0 keeps the classic blue; the others are distinct).</summary>
    public static Color SlotColour(int slot) => slot switch { 0 => RangeColour, 1 => new Color(0xFF, 0xD8, 0x6A), _ => new Color(0xA8, 0xFF, 0x9A) };

    /// <summary>
    /// S44 (M-04): the weapons of a vehicle type that get a range ring, in slot order (primary, secondary, tertiary), skipping empty slots and
    /// weapons with no range. One entry for every one-weapon unit, so their overlay does not change.
    /// </summary>
    public static IReadOnlyList<WeaponType> VehicleRings(SimRules rules, int typeIndex) =>
        WeaponSlots.OfVehicle(rules, typeIndex).Where(w => rules.Weapons[w].Range > 0).Select(w => rules.Weapons[w]).ToList();

    /// <summary>
    /// M13-15: the weapon range and minimum range in leptons of a building type's primary weapon (a defence), or null when it has none.
    /// </summary>
    public static (int Range, int MinRange)? BuildingRange(SimRules rules, int typeIndex)
    {
        if ((uint)typeIndex >= (uint)rules.Buildings.Count) return null;
        int weapon = rules.Buildings[typeIndex].PrimaryWeapon;
        if (weapon < 0 || weapon >= rules.Weapons.Count || rules.Weapons[weapon].Range <= 0) return null;
        return (rules.Weapons[weapon].Range, rules.Weapons[weapon].MinRange);
    }

    /// <summary>M13-15: draws the range circles of one building (a selected defence), centred on its footprint.</summary>
    public static void DrawBuilding(SpriteBatch batch, Texture2D pixel, Camera camera, SimRules rules, BuildingView building)
    {
        DrawDetection(batch, pixel, camera, rules, building.TypeIndex, building.Cell.X, building.Cell.Y);
        if (BuildingRange(rules, building.TypeIndex) is not { } r) return;
        Vector2 centre = camera.ScreenFromWorld(new Vector2((building.Cell.X + building.FootprintW / 2f) * Camera.CellPx, (building.Cell.Y + building.FootprintH / 2f) * Camera.CellPx));
        Shapes.Circle(batch, pixel, centre, LeptonsToScreen(r.Range, camera), RangeColour, LinePx, Segments);
        if (r.MinRange > 0) Shapes.Circle(batch, pixel, centre, LeptonsToScreen(r.MinRange, camera), MinRangeColour, LinePx, Segments);
    }

    /// <summary>
    /// S47 cnc#28: the range circles of the building type you are about to place, centred on the ghost footprint whose top-left cell is
    /// (<paramref name="cellX"/>, <paramref name="cellY"/>). Draws nothing for a type without a weapon.
    /// </summary>
    public static void DrawPlacement(SpriteBatch batch, Texture2D pixel, Camera camera, SimRules rules, int typeIndex, int cellX, int cellY)
    {
        if (typeIndex < 0 || typeIndex >= rules.Buildings.Count) return;
        BuildingType bt = rules.Buildings[typeIndex];
        DrawDetection(batch, pixel, camera, rules, typeIndex, cellX, cellY);
        if (BuildingRange(rules, typeIndex) is not { } r) return;
        Vector2 centre = camera.ScreenFromWorld(new Vector2((cellX + bt.FootprintW / 2f) * Camera.CellPx, (cellY + bt.FootprintH / 2f) * Camera.CellPx));
        Shapes.Circle(batch, pixel, centre, LeptonsToScreen(r.Range, camera), RangeColour, LinePx, Segments);
        if (r.MinRange > 0) Shapes.Circle(batch, pixel, centre, LeptonsToScreen(r.MinRange, camera), MinRangeColour, LinePx, Segments);
    }

    /// <summary>s71 (M22): how many cells a building type hears hidden enemies (the largest of sonar, seismic and stealth radius), 0 for none.</summary>
    public static int DetectionCells(SimRules rules, int typeIndex) => (uint)typeIndex >= (uint)rules.Buildings.Count ? 0
        : Math.Max(rules.Buildings[typeIndex].SonarRadius, Math.Max(rules.Buildings[typeIndex].SeismicRadius, rules.Buildings[typeIndex].StealthRadius));

    /// <summary>s71 (M22): a dashed square, because detection counts whole cells in both directions and not a circle.</summary>
    private static void DrawDetection(SpriteBatch batch, Texture2D pixel, Camera camera, SimRules rules, int typeIndex, int cellX, int cellY)
    {
        int cells = DetectionCells(rules, typeIndex);
        if (cells <= 0) return;
        BuildingType bt = rules.Buildings[typeIndex];
        Vector2 a = camera.ScreenFromWorld(new Vector2(cellX - cells, cellY - cells) * Camera.CellPx);
        Vector2 b = camera.ScreenFromWorld(new Vector2(cellX + bt.FootprintW + cells, cellY + bt.FootprintH + cells) * Camera.CellPx);
        Shapes.DashedOutline(batch, pixel, new Rectangle((int)a.X, (int)a.Y, (int)(b.X - a.X), (int)(b.Y - a.Y)), DetectionColour, LinePx, 8, 6);
    }

    private static float LeptonsToScreen(int leptons, Camera camera) =>
        leptons * Camera.CellPx / (float)SimConstants.LeptonsPerCell * camera.Zoom;

    private static IReadOnlyList<WeaponType> WeaponsOf(Simulation sim, UnitKey key)
    {
        SimRules rules = sim.Setup.Rules;
        if (key.Kind == ActorKind.Vehicle)
        {
            if (!sim.Units.Slots.IsAlive(key.Id)) return Array.Empty<WeaponType>();
            return VehicleRings(rules, sim.Units.TypeIndex[key.Id.Index]);
        }
        if (!sim.Infantry.Slots.IsAlive(key.Id)) return Array.Empty<WeaponType>();
        int weapon = rules.Infantry[sim.Infantry.TypeIndex[key.Id.Index]].PrimaryWeapon;
        return weapon >= 0 && weapon < rules.Weapons.Count ? new[] { rules.Weapons[weapon] } : Array.Empty<WeaponType>();
    }
}
