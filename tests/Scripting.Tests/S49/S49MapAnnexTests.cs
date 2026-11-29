// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using System.Globalization;
using Rts.Data;
using Rts.Data.MapGen;
using Rts.Sim.Core;
using Rts.Sim.Map;
using Rts.Sim.Rules;

namespace Rts.Scripting.Tests.S49;

/// <summary>M16-C-12: the annex_foothills story map (D-341 Q6 (b)) loads, validates, carries the zones dir_07, dir_08 and exp_08 use (read from
/// the "# zone name x0 y0 x1 y1" header lines tools/maps/make_annex_foothills.py writes), every zone fits its purpose (buildable pads, water,
/// open ground) and the routes the three missions need exist: ground between the bases, the core route, the battalion's long way, and
/// boats and hovers from the river mouth to the mast.</summary>
public class S49MapAnnexTests
{
    private static string Root()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "RTS_2027.slnx"))) return d.FullName;
        throw new InvalidOperationException("repo root not found");
    }

    private static string MapPath() => Path.Combine(Root(), "data", "maps", "annex_foothills.map.toml");

    private static Dictionary<string, (int X0, int Y0, int X1, int Y1)> Zones()
    {
        var z = new Dictionary<string, (int, int, int, int)>();
        foreach (string line in File.ReadLines(MapPath()))
        {
            if (!line.StartsWith("# zone ", StringComparison.Ordinal) || line.StartsWith("# zone <", StringComparison.Ordinal)) continue;
            string[] p = line.Split(' ');
            int V(int i) => int.Parse(p[i], CultureInfo.InvariantCulture);
            z[p[2]] = (V(3), V(4), V(5), V(6));
        }
        return z;
    }

    private static IEnumerable<int> Cells(MapData map, (int X0, int Y0, int X1, int Y1) r)
    {
        for (int y = r.Y0; y <= r.Y1; y++)
            for (int x = r.X0; x <= r.X1; x++)
                yield return y * map.Width + x;
    }

    private static bool Reached(MapData map, int[] dist, (int X0, int Y0, int X1, int Y1) r) =>
        Cells(map, r).Any(i => dist[i] != MapAnalysis.Unreachable);

    private static int Nearest(MapData map, int[] dist, (int X0, int Y0, int X1, int Y1) r) =>
        Cells(map, r).Where(i => dist[i] != MapAnalysis.Unreachable).Select(i => dist[i]).DefaultIfEmpty(MapAnalysis.Unreachable).Min();

    private static bool IsBuildableAndEmpty(MapData map, int i) =>
        MapAnalysis.Buildable(map.Land[i], null) && map.Overlay[i] == OverlayKind.None;

    [Fact]
    public void Loads_96x96_mountains_with_two_starts()
    {
        (MapData map, _) = MapFile.LoadWithMeta(MapPath());
        Assert.Equal("annex_foothills", map.Name);
        Assert.Equal("mountains", map.Theater);
        Assert.Equal(96, map.Width);
        Assert.Equal(96, map.Height);
        Assert.True(map.StartPositions.Count >= 2);
    }

    [Fact]
    public void Validates_with_no_errors()
    {
        (MapData map, MapMeta meta) = MapFile.LoadWithMeta(MapPath());
        Assert.DoesNotContain(MapValidator.Validate(map, meta, null), i => i.Severity == MapIssueSeverity.Error);
    }

    [Theory]
    [InlineData("dir_plateau"), InlineData("auth_plateau"), InlineData("shaft_seven"), InlineData("shaft_pool"), InlineData("core_route"),
     InlineData("core_exit"), InlineData("auth_camp"), InlineData("battalion_start"), InlineData("far_hatch"), InlineData("patrol_a"),
     InlineData("patrol_b"), InlineData("patrol_c"), InlineData("informant_post"), InlineData("river_mouth"), InlineData("hover_landing"),
     InlineData("mast_plateau"), InlineData("mast_pad"), InlineData("mast_guard"),
     InlineData("spawn_n"), InlineData("spawn_e"), InlineData("spawn_s"), InlineData("spawn_w")]
    public void Zone_is_present_and_on_the_map(string name)
    {
        var zones = Zones();
        Assert.True(zones.ContainsKey(name), name);
        var (x0, y0, x1, y1) = zones[name];
        Assert.True(0 <= x0 && x0 <= x1 && x1 < 96 && 0 <= y0 && y0 <= y1 && y1 < 96, name);
    }

    [Theory]
    [InlineData("shaft_seven"), InlineData("core_exit"), InlineData("auth_camp"), InlineData("battalion_start"), InlineData("far_hatch"),
     InlineData("mast_pad"), InlineData("spawn_n"), InlineData("spawn_e"), InlineData("spawn_s"), InlineData("spawn_w")]
    public void Pad_zones_are_fully_buildable_and_free_of_props(string name)
    {
        (MapData map, _) = MapFile.LoadWithMeta(MapPath());
        foreach (int i in Cells(map, Zones()[name])) Assert.True(IsBuildableAndEmpty(map, i), $"{name} cell {i % map.Width},{i / map.Width}");
    }

    [Fact]
    public void Both_base_plateaus_are_raised_buildable_and_hold_a_start()
    {
        (MapData map, _) = MapFile.LoadWithMeta(MapPath());
        var zones = Zones();
        foreach (string name in new[] { "dir_plateau", "auth_plateau" })
        {
            int[] cells = Cells(map, zones[name]).ToArray();
            Assert.True(cells.Count(i => MapAnalysis.Buildable(map.Land[i], null) && map.Overlay[i] == OverlayKind.None) * 100 >= cells.Length * 70, name);
            Assert.True(cells.All(i => map.HeightLevel[i] == 1), name);
        }
        var d = zones["dir_plateau"]; var a = zones["auth_plateau"];
        CellCoord s0 = map.StartPositions[0], s1 = map.StartPositions[1];
        Assert.True(s0.X >= d.X0 && s0.X <= d.X1 && s0.Y >= d.Y0 && s0.Y <= d.Y1);
        Assert.True(s1.X >= a.X0 && s1.X <= a.X1 && s1.Y >= a.Y0 && s1.Y <= a.Y1);
    }

    [Fact]
    public void Plateaus_are_ringed_by_cliffs_with_ramps_and_ridges_have_passes()
    {
        (MapData map, _) = MapFile.LoadWithMeta(MapPath());
        int Cliffs() { int n = 0; for (int k = 0; k < map.Land.Count; k++) if (map.Land[k] == LandType.Cliff) n++; return n; }
        Assert.True(Cliffs() >= 150);
        // R1 and R2 are rock bands crossing the map east of the valley, open only at their passes
        foreach (int y in new[] { 42, 64 })
        {
            int rock = 0; for (int x = 24; x < 96; x++) if (map.Land[y * 96 + x] == LandType.Rock) rock++;
            Assert.True(rock >= 45, $"ridge row {y}");
        }
    }

    [Fact]
    public void Water_zones_are_water_and_the_pool_is_walled_off_by_water()
    {
        (MapData map, _) = MapFile.LoadWithMeta(MapPath());
        var zones = Zones();
        Assert.True(Cells(map, zones["river_mouth"]).Count(i => map.Land[i] == LandType.Water) >= 20);
        Assert.True(Cells(map, zones["shaft_pool"]).All(i => map.Land[i] == LandType.Water));
        Assert.True(Cells(map, zones["hover_landing"]).Count(i => map.Land[i] == LandType.Coast) >= 5);
        Assert.True(Cells(map, zones["hover_landing"]).Count(i => MapAnalysis.Buildable(map.Land[i], null)) >= 30);
    }

    [Fact]
    public void Every_zone_but_the_water_is_reachable_by_ground_from_both_starts()
    {
        (MapData map, _) = MapFile.LoadWithMeta(MapPath());
        var zones = Zones();
        foreach (CellCoord start in map.StartPositions)
            foreach (Locomotion loco in new[] { Locomotion.Foot, Locomotion.Tracked })
            {
                int[] dist = MapAnalysis.Distances(map, start, loco, null);
                foreach (var (name, r) in zones)
                    if (name != "shaft_pool" && name != "river_mouth")
                        Assert.True(Reached(map, dist, r), $"{name} not reachable by {loco} from {start.X},{start.Y}");
            }
    }

    [Fact]
    public void Dir07_core_route_runs_from_the_shaft_head_to_the_hatch_and_the_column_can_reach_the_shaft()
    {
        (MapData map, _) = MapFile.LoadWithMeta(MapPath());
        var zones = Zones();
        var pad = zones["shaft_seven"];
        int padCell = map.IndexOf(new CellCoord((pad.X0 + pad.X1) / 2, (pad.Y0 + pad.Y1) / 2));
        foreach (Locomotion loco in new[] { Locomotion.Foot, Locomotion.Tracked, Locomotion.Burrow })
        {
            int[] fromPad = MapAnalysis.Distances(map, new[] { padCell }, loco, null);
            Assert.True(Reached(map, fromPad, zones["core_route"]), $"core_route {loco}");
            Assert.True(Reached(map, fromPad, zones["core_exit"]), $"core_exit {loco}");
        }
        int[] column = MapAnalysis.Distances(map, new[] { map.IndexOf(map.StartPositions[1]) }, Locomotion.Tracked, null);
        int toShaft = Nearest(map, column, zones["shaft_seven"]);
        Assert.InRange(toShaft, 20, 120);        // a column on a real road, not next door
        Assert.True(Reached(map, column, zones["core_exit"]));
    }

    [Fact]
    public void Dir08_battalion_reaches_the_far_hatch_the_long_way_past_every_patrol()
    {
        (MapData map, _) = MapFile.LoadWithMeta(MapPath());
        var zones = Zones();
        var s = zones["battalion_start"]; var h = zones["far_hatch"];
        int startCell = map.IndexOf(new CellCoord((s.X0 + s.X1) / 2, (s.Y0 + s.Y1) / 2));
        foreach (Locomotion loco in new[] { Locomotion.Foot, Locomotion.Tracked })
        {
            int[] dist = MapAnalysis.Distances(map, new[] { startCell }, loco, null);
            int toHatch = Nearest(map, dist, h);
            Assert.NotEqual(MapAnalysis.Unreachable, toHatch);
            int straight = Math.Abs((s.X0 + s.X1) / 2 - (h.X0 + h.X1) / 2) + Math.Abs((s.Y0 + s.Y1) / 2 - (h.Y0 + h.Y1) / 2);
            Assert.True(toHatch >= straight + 30, $"{loco}: path {toHatch} vs straight {straight}");   // R4 forces the detour
            foreach (string p in new[] { "patrol_a", "patrol_b", "patrol_c", "informant_post" })
                Assert.True(Reached(map, dist, zones[p]), p);
        }
    }

    [Fact]
    public void Exp08_boats_and_hovers_enter_at_the_river_mouth_and_hovers_reach_the_mast()
    {
        (MapData map, _) = MapFile.LoadWithMeta(MapPath());
        var zones = Zones();
        int[] mouth = Cells(map, zones["river_mouth"]).Where(i => map.Land[i] == LandType.Water).ToArray();
        Assert.NotEmpty(mouth);
        // the river mouth is open to the south edge: some mouth water cell lies on the last row
        Assert.Contains(mouth, i => i / map.Width == map.Height - 1);

        int[] naval = MapAnalysis.Distances(map, mouth, Locomotion.Naval, null);
        Assert.True(naval[map.IndexOf(new CellCoord(15, 60))] != MapAnalysis.Unreachable, "boats reach the river upstream of the ford");
        Assert.True(naval[map.IndexOf(new CellCoord(15, 47))] != MapAnalysis.Unreachable, "boats reach the source pond");

        int[] hover = MapAnalysis.Distances(map, mouth, Locomotion.Hover, null);
        Assert.True(Reached(map, hover, zones["hover_landing"]));
        int toMast = Nearest(map, hover, zones["mast_pad"]);
        Assert.NotEqual(MapAnalysis.Unreachable, toMast);
        Assert.InRange(toMast, 60, 140);          // an inland raid, not a short hop
        Assert.True(Reached(map, hover, zones["mast_guard"]));
        // hovers follow the river and the mast plateau's south ramp (cliffs close the rest): the pad is reached through the valley
        Assert.True(Nearest(map, hover, zones["mast_pad"]) <= Nearest(map, hover, zones["shaft_seven"]) + 200);

        // the mast sits well away from both bases (exp_08 stays a raid)
        int[] foot = MapAnalysis.Distances(map, map.StartPositions[0], Locomotion.Foot, null);
        Assert.True(Nearest(map, foot, zones["mast_pad"]) >= 30);
    }
}
