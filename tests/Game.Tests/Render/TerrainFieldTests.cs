// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Render;
using Rts.Sim.Map;
using Rts.Sim.Rules;
using Rts.Sim.Economy;
using Xunit;

namespace Rts.Game.Tests.Render;

/// <summary>S71: resource fields drawn into the ground (TerrainField): no square borders, thinner as they are mined, and safe to repaint cell by cell.</summary>
public class TerrainFieldTests
{
    public static IEnumerable<object[]> Theaters() => new[] { "rustbelt", "glasscoast", "mountains", "ashplains" }.Select(t => new object[] { t });

    private const int N = 12;

    private static CellGrid Field(OverlayKind kind, int density, int holeAt = -1, int holeDensity = 0)
    {
        var land = new LandType[N * N];
        var over = new OverlayKind[N * N];
        var dens = new byte[N * N];
        for (int y = 3; y < 9; y++)
            for (int x = 3; x < 9; x++)
            {
                int k = y * N + x;
                land[k] = LandType.Ash;
                over[k] = kind;
                dens[k] = (byte)density;
                if (k != holeAt) continue;
                dens[k] = (byte)holeDensity;
                if (holeDensity == 0) over[k] = OverlayKind.None;
            }

        return new CellGrid(N, N, land, over, dens);
    }

    [Theory]
    [MemberData(nameof(Theaters))]
    public void ShippedPalettesDrawFieldsIntoTheGround(string theater) => Assert.True(TerrainPalette.Load(theater).Style.FieldGround);

    [Theory]
    [MemberData(nameof(Theaters))]
    public void AMinedCellChangesOnlyItselfAndItsEightNeighbours(string theater)
    {
        TerrainPalette p = TerrainPalette.Load(theater);
        int s = p.TexelCells;
        foreach (OverlayKind kind in new[] { OverlayKind.Ashfall, OverlayKind.Pitchblende })
            foreach (int cell in new[] { 3 * N + 3, 5 * N + 6, 8 * N + 5 })
                foreach (int left in new[] { 0, 1, 7 })
                {
                    CellGrid before = Field(kind, 12), after = Field(kind, 12, cell, left);
                    TerrainBake.Result a = TerrainBake.Bake(before, p), b = TerrainBake.Bake(after, p);
                    List<int> repaint = CellGrid.RepaintSet(N, N, new[] { cell });
                    for (int i = 0; i < a.Rgba.Length; i++)
                    {
                        if (a.Rgba[i] == b.Rgba[i]) continue;
                        int k = i / 4 / a.Width / s * N + i / 4 % a.Width / s;
                        Assert.True(repaint.Contains(k), $"{theater} {kind}: mining cell {cell} changed cell {k}, which the renderer does not repaint");
                    }

                    byte[] one = TerrainBake.PaintCell(p, after, cell % N, cell / N);
                    for (int y = 0; y < s; y++)
                        for (int x = 0; x < s * 4; x++)
                            Assert.Equal(b.Rgba[((cell / N * s + y) * b.Width + cell % N * s) * 4 + x], one[y * s * 4 + x]);
                }
    }

    [Theory]
    [MemberData(nameof(Theaters))]
    public void TheBorderIsNotTheCellGrid(string theater)
    {
        // The square look had a dark line on every border texel. Now ore dust and lumps cross the border cells' edge, and bare ground reaches in.
        TerrainPalette p = TerrainPalette.Load(theater);
        int s = p.TexelCells;
        TerrainBake.Result with = TerrainBake.Bake(Field(OverlayKind.Ashfall, 8), p), bare = TerrainBake.Bake(new CellGrid(N, N, new LandType[N * N], new OverlayKind[N * N], new byte[N * N]), p);
        int outside = 0, inside = 0;
        for (int i = 3 * s; i < 9 * s; i++)
        {
            if (Differs(with, bare, i, 3 * s - 3)) outside++;    // three texels north of the field's cells
            if (!Differs(with, bare, i, 3 * s + 1)) inside++;    // the field cells' second row
        }

        Assert.True(outside > s / 4 && outside < 6 * s, $"{theater}: {outside} of {6 * s} texels just outside show ore");
        Assert.True(inside < 6 * s, $"{theater}: the field starts at its cells");
    }

    [Theory]
    [MemberData(nameof(Theaters))]
    public void AFieldShowsLessOreAsItIsMined(string theater)
    {
        TerrainPalette p = TerrainPalette.Load(theater);
        foreach (OverlayKind kind in new[] { OverlayKind.Ashfall, OverlayKind.Pitchblende })
        {
            int last = int.MaxValue;
            foreach (int d in new[] { EconomyState.MaxDensity, 7, 3, 1 })
            {
                int ore = Ore(TerrainBake.Bake(Field(kind, d), p), kind, p);
                Assert.True(ore < last, $"{theater} {kind}: density {d} shows {ore}, a richer field {last}");
                Assert.True(ore > 0, $"{theater} {kind}: density {d} is still visible");
                last = ore;
            }
        }
    }

    [Fact]
    public void WaterAndCliffsBesideAFieldStayClean()
    {
        TerrainPalette p = TerrainPalette.Load("rustbelt");
        CellGrid g = Field(OverlayKind.Ashfall, 12);
        CellGrid dry = new(N, N, (LandType[])g.Land.Clone(), new OverlayKind[N * N], new byte[N * N]);
        for (int y = 0; y < N; y++) g.Land[y * N + 2] = dry.Land[y * N + 2] = y < 6 ? LandType.Water : LandType.Cliff;
        for (int y = 0; y < N; y++) Assert.Equal(TerrainBake.PaintCell(p, dry, 2, y), TerrainBake.PaintCell(p, g, 2, y));
    }

    private static bool Differs(TerrainBake.Result a, TerrainBake.Result b, int x, int y)
    {
        int o = (y * a.Width + x) * 4;
        return Math.Abs(a.Rgba[o] - b.Rgba[o]) + Math.Abs(a.Rgba[o + 1] - b.Rgba[o + 1]) + Math.Abs(a.Rgba[o + 2] - b.Rgba[o + 2]) > 60;
    }

    /// <summary>Texels closer to one of the ore's own colours than to anything the soil gives.</summary>
    private static int Ore(TerrainBake.Result r, OverlayKind kind, TerrainPalette p)
    {
        int n = 0;
        for (int o = 0; o < r.Rgba.Length; o += 4)
        {
            int red = r.Rgba[o], green = r.Rgba[o + 1], blue = r.Rgba[o + 2];
            if (kind == OverlayKind.Ashfall ? red > green * 7 / 4 && red > 70 : green > red * 7 / 4 && green > 60 && green > blue * 11 / 10) n++;
        }

        return n;
    }
}
