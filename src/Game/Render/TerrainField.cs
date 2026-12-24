// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace Rts.Game.Render;

using Rgb = TerrainPalette.Rgb;

/// <summary>
/// S71: resource fields as part of the ground (<c>[field] ground = true</c> in a palette that also has a detail level). The field is one
/// continuous shape, not a row of cells: richness is interpolated between cell centres and its border is bent by noise, so soil, stain,
/// gravel and rock thin out over about half a cell on each side. Ashfall is a crust of slag gravel and lumps in scorched soil; pitchblende is dark rock
/// split by glowing seams with crystals growing along them. Poorer cells show fewer and smaller lumps and more bare ground.
/// </summary>
/// <remarks>
/// Pure integer maths. A texel reads only the 3x3 cells around its own: the warp is at most 0.4 cell and a lump at most half a cell away, and
/// both are interpolated from the four nearest cell centres. So the renderer's repaint of a changed cell and its eight neighbours stays enough.
/// </remarks>
public static class TerrainField
{
    private static readonly Rgb Black = new(0, 0, 0), White = new(255, 255, 255);

    /// <summary>What the four cell centres around a point say, weights 0..1024.</summary>
    private struct Near
    {
        /// <summary>Weight of ashfall cells, pitchblende cells, mined-out ash ground and open cells (water, shallows and cliffs count for nothing).</summary>
        public int Ash, Pitch, Spent, Open;

        /// <summary>Density (0..255) times weight.</summary>
        public int AshRich, PitchRich;

        public readonly int Ore => Ash + Pitch;

        public readonly int Field => Ash + Pitch + Spent;
    }

    private static bool Soft(LandType l) => l is not (LandType.Water or LandType.Shallow or LandType.Cliff);

    /// <summary>True for a resource cell, and for the bare ash ground a mined-out field leaves (which is the ordinary ground in the ash biome).</summary>
    internal static bool IsFieldSoil(TerrainPalette palette, CellGrid map, int k) =>
        OverlayKinds.IsResource(map.Overlay[k]) || (map.Land[k] == LandType.Ash && palette.Style.Kit != TerrainPalette.DetailKit.Ash);

    /// <summary>True when the cell or one of its eight neighbours has field soil and the cell can carry soil.</summary>
    public static bool Touches(TerrainPalette palette, CellGrid map, int cx, int cy)
    {
        int w = map.Width, h = map.Height;
        if (!Soft(map.Land[cy * w + cx])) return false;
        for (int y = Math.Max(0, cy - 1); y <= Math.Min(h - 1, cy + 1); y++)
            for (int x = Math.Max(0, cx - 1); x <= Math.Min(w - 1, cx + 1); x++)
                if (IsFieldSoil(palette, map, y * w + x)) return true;
        return false;
    }

    private static int Corner(int x, int s, out int f)
    {
        int v = (x * 256 + 128) / s - 128 + 1024;   // + 4 cells so the shift never sees a negative
        int t = v & 255;
        f = t * t * (768 - 2 * t) >> 16;
        return (v >> 8) - 4;
    }

    private static Near Look(TerrainPalette palette, CellGrid map, int x, int y)
    {
        int s = palette.TexelCells, w = map.Width, h = map.Height;
        int gx = Corner(x, s, out int fx), gy = Corner(y, s, out int fy);
        Near n = default;
        for (int j = 0; j < 2; j++)
            for (int i = 0; i < 2; i++)
            {
                int wt = (i == 0 ? 256 - fx : fx) * (j == 0 ? 256 - fy : fy) >> 6;
                if (wt == 0) continue;
                int k = Math.Clamp(gy + j, 0, h - 1) * w + Math.Clamp(gx + i, 0, w - 1);
                OverlayKind o = map.Overlay[k];
                if (o == OverlayKind.Ashfall) { n.Ash += wt; n.AshRich += wt * palette.NormalDensity(map.Density[k]); }
                else if (o == OverlayKind.Pitchblende) { n.Pitch += wt; n.PitchRich += wt * palette.NormalDensity(map.Density[k]); }
                else if (IsFieldSoil(palette, map, k)) n.Spent += wt;
                else if (Soft(map.Land[k])) n.Open += wt;
            }

        return n;
    }

    /// <summary>The textured ground of either the resource cells or the open cells around a point, mixed by their weights.</summary>
    private static bool Soil(TerrainPalette palette, CellGrid map, int x, int y, int tx, int ty, bool field, out Rgb col)
    {
        int s = palette.TexelCells, w = map.Width, h = map.Height;
        int gx = Corner(x, s, out int fx), gy = Corner(y, s, out int fy), sum = 0;
        col = default;
        for (int j = 0; j < 2; j++)
            for (int i = 0; i < 2; i++)
            {
                int wt = (i == 0 ? 256 - fx : fx) * (j == 0 ? 256 - fy : fy) >> 6;
                if (wt == 0) continue;
                int k = Math.Clamp(gy + j, 0, h - 1) * w + Math.Clamp(gx + i, 0, w - 1);
                if (!Soft(map.Land[k]) || IsFieldSoil(palette, map, k) != field) continue;
                Rgb g = TerrainBake.GroundShade(palette, map.Land[k], tx, ty, !field);
                sum += wt;
                col = sum == wt ? g : TerrainBake.Mix(col, g, wt * 1000 / sum);
            }

        return sum > 0;
    }

    /// <summary>The colour of a texel in or next to a field. <paramref name="outside"/> is the finished ground of a non-resource cell (blended with its other neighbours).</summary>
    public static Rgb Paint(TerrainPalette palette, CellGrid map, int cx, int cy, int tx, int ty, Rgb outside)
    {
        int s = palette.TexelCells, q = Math.Max(1, s / 16);
        TerrainPalette.TerrainStyle st = palette.Style;
        TerrainPalette.FieldLook ash = st.Ashfall!, pitch = st.Pitchblende!;
        bool own = IsFieldSoil(palette, map, cy * map.Width + cx);

        // The bent position: slow lobes plus a finer ragged edge, 0.4 cell at most.
        int p1 = Math.Max(4, s * 5 / 4), p2 = Math.Max(2, s * 3 / 8);
        int Bend(uint salt) => Math.Clamp((TerrainDetail.Vn(tx, ty, p1, p1, salt) - 512) * 13 + (TerrainDetail.Vn(tx, ty, p2, p2, salt + 1) - 512) * 6, -5120, 5120) * s * 2 / (5 * 5120);
        int wx = Bend(200u), wy = Bend(202u);
        Near n = Look(palette, map, tx + wx, ty + wy);

        int total = n.Field + n.Open;
        int f = total == 0 ? (own ? 1000 : 0) : n.Field * 1000 / total;
        int grain = TerrainDetail.Vn(tx, ty, Math.Max(2, s / 4), Math.Max(2, s / 4), 204u) - 512;
        int mottle = TerrainDetail.Fbm(tx, ty, s, 205u);   // 0..1023
        int lobe = Math.Clamp((TerrainDetail.Vn(tx, ty, s * 5 / 4, s * 5 / 4, 207u) - 512) * 5 / 4, -420, 420);   // moves the border in and out by up to a third of a cell
        int body = Math.Clamp((f + grain / 3 + lobe - 420) * 1000 / 620, 0, 1000);   // how much of the soil is field soil: patchy inside, gone past the border
        body = body * Math.Clamp(560 + (mottle - 440) * 5 / 2, 330, 940) / 1000;
        if (n.Field > 0) body = body * (620 + (n.AshRich + n.PitchRich) / n.Field * 380 / 255) / 1000;   // a nearly mined-out field fades back into the ground

        Rgb col = outside;
        if (own && !Soil(palette, map, tx + wx, ty + wy, tx, ty, false, out col))
            col = TerrainBake.GroundShade(palette, st.Kit == TerrainPalette.DetailKit.Ash ? LandType.Ash : LandType.Clear, tx, ty, false);   // deep inside: the biome's open ground
        if (body > 0 && Soil(palette, map, tx + wx, ty + wy, tx, ty, true, out Rgb bed)) col = TerrainBake.Mix(col, TerrainBake.Mix(bed, ash.Shade, 220), body);

        int ashPart = n.Field == 0 ? 0 : n.Ash * 1000 / n.Field, pitchPart = n.Field == 0 ? 0 : n.Pitch * 1000 / n.Field;
        int ashRich = n.Ash == 0 ? 0 : n.AshRich / n.Ash, pitchRich = n.Pitch == 0 ? 0 : n.PitchRich / n.Pitch;   // 0..255

        // Stain: the ore's dust worked into the soil, in patches, fading over the border. The ground's own texture stays visible through it.
        if (n.Ash > 0)
        {
            int a = Math.Clamp(f * 13 / 10 + lobe / 2, 0, 1000) * Math.Min(1000, f * 4) / 1000 * ashPart / 1000;
            int amt = a * (150 + ashRich * 330 / 255 + (mottle - 512) * 2 / 3) / 1000;
            if (amt > 0) col = TerrainBake.Mix(col, TerrainBake.Mix(ash.Shade, ash.Body, Math.Clamp((mottle - 380) * 3, 0, 800)), Math.Min(amt, 620));
        }

        if (n.Pitch > 0) col = PitchBed(col, pitch, palette.PitchGlint, tx, ty, s, f * pitchPart / 1000, pitchRich, mottle);

        // Loose grains: single texels, thinning out past the border.
        uint g = TerrainBake.Hash3((uint)(tx / q), (uint)(ty / q), 206u);
        bool slag = ashPart >= pitchPart;
        int dust = f * (ashPart + pitchPart + (1000 - ashPart - pitchPart) / 4) / 1000 * (60 + (slag ? ashRich * 150 / 255 : pitchRich * 40 / 255)) / 1000;
        if ((int)(g % 1000u) < dust)
        {
            TerrainPalette.FieldLook look = slag ? ash : pitch;
            uint v = g >> 12 & 7u;
            col = v < 3 ? TerrainBake.Mix(col, look.Shade, 700) : v < 6 ? TerrainBake.Mix(col, look.Body, 700) : TerrainBake.Mix(col, look.Light, 650);
        }

        col = Lumps(palette, map, col, tx, ty, s, Math.Max(3, s / 4), 210u, false);
        return Lumps(palette, map, col, tx, ty, s, Math.Max(4, s * 7 / 16), 220u, true);
    }

    /// <summary>Pitchblende ground: near-black rock in the soil, split by thin seams that glow.</summary>
    private static Rgb PitchBed(Rgb col, TerrainPalette.FieldLook look, Rgb glint, int tx, int ty, int s, int f, int rich, int mottle)
    {
        int rock = f * (330 + rich * 330 / 255 + (mottle - 512) * 3 / 4) / 1000;
        if (rock > 0) col = TerrainBake.Mix(col, look.Rim, Math.Min(rock, 760));

        int cp = Math.Max(5, s * 3 / 4);
        int ridge = Math.Abs(TerrainDetail.Vn(tx, ty, cp, cp, 230u) - 512);
        int open = Math.Clamp((TerrainDetail.Vn(tx, ty, Math.Max(3, s / 2), Math.Max(3, s / 2), 231u) - 470) * 4, 0, 1000);   // seams come and go
        int seam = f * (20 + rich * 30 / 255) / 1000 * open / 1000;
        if (ridge < seam) return TerrainBake.Mix(col, ridge * 3 < seam ? TerrainBake.Mix(look.Body, glint, 200) : look.Body, 640);
        int halo = f * (30 + rich * 120 / 255) / 1000;
        return ridge < halo ? TerrainBake.Mix(col, look.Shade, 480 * (halo - ridge) / halo) : col;   // the light it throws on the rock
    }

    /// <summary>
    /// One layer of lumps on a jittered lattice that ignores cell borders. A lump stands where its hash is below the richness at its own place, so
    /// a field thins out one stone at a time as it is mined. Light from the upper left, a contact shadow to the lower right.
    /// </summary>
    private static Rgb Lumps(TerrainPalette palette, CellGrid map, Rgb col, int tx, int ty, int s, int pitchPx, uint salt, bool big)
    {
        int gx = tx / pitchPx, gy = ty / pitchPx, w = map.Width, h = map.Height, half = s / 2;
        int shadow = 0;
        for (int j = 1; j >= -1; j--)   // the lump nearest the viewer wins
            for (int i = 1; i >= -1; i--)
            {
                int lx = gx + i, ly = gy + j;
                if (lx < 0 || ly < 0) continue;
                uint hv = TerrainBake.Hash3((uint)lx, (uint)ly, salt);
                int px = lx * pitchPx + (int)(hv & 0xFFu) * pitchPx / 256, py = ly * pitchPx + (int)(hv >> 8 & 0xFFu) * pitchPx / 256;
                int dx = tx - px, dy = ty - py;
                if (Math.Abs(dx) > half || Math.Abs(dy) > half || px >= w * s || py >= h * s) continue;
                if (!Soft(map.Land[py / s * w + px / s])) continue;

                Near n = Look(palette, map, px, py);
                if (n.Ore == 0) continue;
                bool crystal = (int)(hv >> 16 & 0x3FFu) * n.Ore / 1024 >= n.Ash;
                int rich = (crystal ? n.PitchRich : n.AshRich) / 1024;   // 0..255, already falling off across the border
                int chance = big ? rich * (crystal ? 620 : 520) / 255 : rich * (crystal ? 160 : 640) / 255 + (rich > 0 ? 60 : 0);
                int drift = TerrainDetail.Vn(px, py, s * 3 / 2, s * 3 / 2, 208u) + TerrainDetail.Vn(px, py, Math.Max(3, s * 5 / 8), Math.Max(3, s * 5 / 8), 209u);   // lumps gather in drifts
                chance = chance * Math.Clamp(drift - 420, 260, 1250) / 700;
                uint h2 = TerrainBake.Hash3((uint)lx, (uint)ly, salt + 1);
                if ((int)(h2 % 1000u) >= chance) continue;

                TerrainPalette.FieldLook look = crystal ? palette.Style.Pitchblende! : palette.Style.Ashfall!;
                int size = (big ? s * 16 / 100 : s * 8 / 100) * 16 + (int)(h2 >> 10 & 0xFu) * s / 16 + (big ? rich * s * 16 / (255 * 9) : 0);   // sixteenths of a texel
                if (crystal && big)
                {
                    if (Shard(ref col, look, palette.PitchGlint, dx, dy, size, h2, ref shadow)) return col;
                }
                else if (Stone(ref col, crystal ? look with { Body = look.Shade, Light = look.Body, Shade = look.Rim } : look, dx * 16, dy * 16, size, h2, ref shadow)) return col;
            }

        return shadow > 0 ? TerrainBake.Mix(col, Black, shadow) : col;
    }

    /// <summary>A lump of slag: an uneven eight-sided outline with a lit upper-left face, a top and a dark lower-right face.</summary>
    private static bool Stone(ref Rgb col, TerrainPalette.FieldLook look, int dx, int dy, int r, uint hv, ref int shadow)
    {
        int Reach(int x, int y)   // 256 = on the outline
        {
            int ax = Math.Abs(x) * (12 + (int)(hv >> 14 & 3u)) / 16, ay = Math.Abs(y) * (17 + (int)(hv >> 16 & 7u)) / 16;
            int d1 = Math.Max(ax, ay), d2 = (Math.Abs(x + y) * (9 + (int)(hv >> 19 & 3u)) + Math.Abs(x - y) * (int)(hv >> 21 & 3u)) / 16;
            return Math.Max(d1, d2) * 256 / Math.Max(1, r);
        }

        int d = Reach(dx, dy);
        if (d <= 256)
        {
            Rgb c = TerrainBake.Mix(TerrainBake.Mix(look.Body, look.Shade, (int)(hv >> 24 & 7u) * 100), col, 180);
            int lit = -(dx * 2 + dy * 3) * 256 / Math.Max(1, r);   // upper left is positive
            c = lit > 300 ? TerrainBake.Mix(c, look.Light, 600) : lit > 80 ? TerrainBake.Mix(c, look.Light, 220)
                : lit < -330 ? TerrainBake.Mix(look.Shade, Black, 320) : lit < -90 ? TerrainBake.Mix(c, look.Shade, 700) : c;
            col = TerrainBake.Mix(c, col, 120);   // a little of the ground's dust on it
            return true;
        }

        if (Reach(dx - 18, dy - 16) <= 256) shadow = Math.Max(shadow, 430);
        return false;
    }

    /// <summary>A crystal: two or three leaning shards out of one dark foot, lit on the left facet.</summary>
    private static bool Shard(ref Rgb col, TerrainPalette.FieldLook look, Rgb glint, int dx, int dy, int size, uint hv, ref int shadow)
    {
        int tall = Math.Max(3, size * 3 / 32), n = 2 + (int)(hv >> 14 & 1u);
        for (int b = 0; b < n; b++)
        {
            int side = b == 0 ? 0 : b == 1 ? -1 : 1, len = b == 0 ? tall : Math.Max(2, tall * (5 + (int)(hv >> (15 + b) & 1u)) / 9);
            int up = -dy + (b == 0 ? tall / 3 : tall / 3 - 1);   // 0 at the foot
            if (up < 0 || up > len) continue;
            int axis = side * (2 + up * 2 / 3), off = dx - axis, half = b == 0 ? Math.Max(1, tall / 5) : 1;
            if (up >= len - 1) half = 0;
            if (off < -half || off > half) continue;
            Rgb c = off < 0 || (half == 0 && side <= 0) ? look.Light : off > 0 ? look.Shade : look.Body;
            if (up == len && b == 0) c = glint;
            if (up == 0) c = TerrainBake.Mix(c, look.Rim, 600);
            col = c;
            return true;
        }

        int fy = dy - tall / 3;
        if (dx >= -tall / 3 - 1 && dx <= tall / 2 + 2 && fy >= -1 && fy <= 1) shadow = Math.Max(shadow, 480);
        return false;
    }
}
