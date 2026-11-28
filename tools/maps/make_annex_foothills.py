#!/usr/bin/env python3
# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
"""Builds data/maps/annex_foothills.map.toml: the 96x96 mountains story map "annex_foothills" (D-341 Q6 (b), design 22 sections 1 and 5).

The old shafts under the Annex range. A hand-finished story map (design 16 section 3.6: no symmetry or fairness checks; connectivity and prop
safety only), built from scratch like make_rustbelt_mill.py. A river enters the sea bay on the south edge (x 12-19) and runs north to a
source pond; two rock ridges (R1 y62-64, R2 y40-42) and two shorter ones (R3 x62-64, R4 x46-48) cut the ground into basins with readable
passes; three cliff-ringed plateaus carry the Directorate shaft-head base (centre north), the Authority base (north east) and the mast
(north west, above the river valley).

Deterministic: no random module, no wall-clock. Re-running gives byte-identical output.
Used by dir_07, dir_08 and exp_08. Zones are listed in the map file header ("# zone <name> x0 y0 x1 y1", inclusive cell rects); missions
copy them into their own [zones.*] tables, and tests/Scripting.Tests/S49/S49MapAnnexTests.cs reads the header.

Usage:
  python3 tools/maps/make_annex_foothills.py            # write the map
"""
import base64
import os
import struct
import sys
from collections import deque

W = H = 96
MAP_NAME = "annex_foothills"
THEATER = "mountains"
STARTS = [(40, 24), (80, 17)]        # Directorate shaft-head base, Authority base
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
MAP_OUT = os.path.join(REPO, "data", "maps", MAP_NAME + ".map.toml")

# LandType and OverlayKind values from src/Sim/Rules/Enums.cs (append-only, persisted).
CLEAR, ROAD, ROUGH, ASH, WATER, ROCK, CLIFF, SHALLOW, COAST = range(9)
NO_OVL, ASHFALL, PITCH, WALL, TREE, WRECK, BLOCK, PYLON, SNAG = range(9)
M32 = 0xFFFFFFFF

# Zones: name -> (x0, y0, x1, y1) inclusive. Order is the order of the header.
ZONES = {
    "dir_plateau": (36, 10, 58, 28),
    "auth_plateau": (70, 10, 90, 30),
    "shaft_seven": (42, 14, 47, 19),
    "shaft_pool": (49, 15, 52, 18),
    "core_route": (44, 31, 49, 52),
    "core_exit": (43, 53, 50, 58),
    "auth_camp": (73, 12, 83, 22),
    "battalion_start": (78, 84, 88, 92),
    "far_hatch": (34, 86, 39, 91),
    "patrol_a": (66, 72, 74, 80),
    "patrol_b": (52, 66, 60, 70),
    "patrol_c": (36, 66, 44, 72),
    "informant_post": (28, 74, 34, 80),
    "river_mouth": (10, 84, 21, 95),
    "hover_landing": (20, 76, 28, 83),
    "mast_plateau": (4, 5, 25, 29),
    "mast_pad": (13, 11, 17, 15),
    "mast_guard": (8, 7, 22, 19),
    "spawn_n": (62, 0, 70, 2),
    "spawn_e": (93, 44, 95, 52),
    "spawn_s": (62, 93, 72, 95),
    "spawn_w": (0, 50, 2, 58),
}
# Zones that stay free of scatter props, rubble and rock (the missions build or place actors there).
CLEAN = ["shaft_seven", "core_exit", "auth_camp", "battalion_start", "far_hatch", "mast_pad",
         "spawn_n", "spawn_e", "spawn_s", "spawn_w"]

NOTES = [
    "dir_plateau: the Directorate shaft-head base area (dir_07). Cliff ring y9-29 x35-59; ramps west (x35,y14-19), east (x59,y14-19), south (x44-49,y29). Start 1 at (40,24).",
    "auth_plateau: the Authority base area, north east (dir_07 column origin). Cliff ring x69-91 y9-31; ramps west (x69,y14-19) and south (x78-83,y31). Start 2 at (80,17).",
    "shaft_seven: clean buildable pad of the flooded shaft head (dir_07 hold point); shaft_pool: the flood water beside it (ground cannot enter).",
    "core_route: the road from the plateau's south ramp through the R2 pass to the hatch (dir_07: moles drag the core this way, 2-cell road x46-47).",
    "core_exit: clean buildable hatch yard at the end of the core route (dir_07 core_exit hatch).",
    "auth_camp: clean buildable camp site on the Authority plateau (dir_07 Authority column staging).",
    "battalion_start: clean buildable south-east yard (dir_08 conscripts start). far_hatch: clean buildable yard in the south-west basin (dir_08 goal).",
    "The dir_08 route: north from battalion_start, west through the R1 pass (x50-55), then the R4 gap (y65-70), down to far_hatch. R4 (x46-48, y71-95) forbids the short way.",
    "patrol_a / patrol_b / patrol_c: Authority patrol beats along that route (start yard, R1 pass, R4 west side). informant_post: Commissariat informant lot near the hatch basin.",
    "river_mouth: the deep river where it meets the south bay (x12-19, open to the south edge); boats and hovers enter here (exp_08 landing). hover_landing: the east bank beside it (Coast and Clear).",
    "mast_plateau / mast_guard / mast_pad: the Directorate broadcast mast (exp_08). Plateau ring x3-26 y4-30, ramps south (x11-17,y30) and east (x26,y14-19); mast_pad is the clean 5x5 pad.",
    "The exp_08 hover route: up the river (ford shallows y55-58), past the source pond (15,47), through the R2 river gap, up the valley and the south ramp onto the plateau.",
    "spawn_n/e/s/w: 3-cell-deep strips on each map edge for reinforcements (all open ground, linked to the rest by ground).",
]


def inb(x, y):
    return 0 <= x < W and 0 <= y < H


def hash3(a, b, salt):
    h = (a * 0x9E3779B1 + b * 0x85EBCA77 + salt * 0xC2B2AE3D + 0x27D4EB2F) & M32
    h ^= h >> 16
    h = (h * 0x7FEB352D) & M32
    h ^= h >> 15
    h = (h * 0x846CA68B) & M32
    h ^= h >> 16
    return h


def rect_cells(r):
    x0, y0, x1, y1 = r
    return [(x, y) for y in range(y0, y1 + 1) for x in range(x0, x1 + 1)]


def in_rect(x, y, r):
    return r[0] <= x <= r[2] and r[1] <= y <= r[3]


class Grid:
    def __init__(self):
        n = W * H
        self.land = [CLEAR] * n
        self.height = [0] * n
        self.ovl = [NO_OVL] * n
        self.dens = [0] * n
        self.fixed = [False] * n

    def i(self, x, y):
        return y * W + x

    def land_at(self, x, y):
        return self.land[self.i(x, y)]

    def put_land(self, x, y, v, fix=False):
        if inb(x, y):
            k = self.i(x, y)
            self.land[k] = v
            if fix:
                self.fixed[k] = True

    def put_ovl(self, x, y, kind, dens=0, fix=True):
        if inb(x, y):
            k = self.i(x, y)
            self.ovl[k] = kind
            self.dens[k] = dens
            if fix:
                self.fixed[k] = True

    def clear_ovl(self, x, y):
        k = self.i(x, y)
        self.ovl[k] = NO_OVL
        self.dens[k] = 0


def road(g, x0, y0, x1, y1):
    for (x, y) in rect_cells((x0, y0, x1, y1)):
        if inb(x, y) and g.land_at(x, y) not in (CLIFF, ROCK, WATER, SHALLOW):
            g.put_land(x, y, ROAD, fix=True)
            g.clear_ovl(x, y)


def disc(cx, cy, r):
    return [(x, y) for y in range(cy - r, cy + r + 1) for x in range(cx - r, cx + r + 1)
            if inb(x, y) and (x - cx) ** 2 + (y - cy) ** 2 <= r * r + r // 2]


def ashfall(g, cx, cy, r):
    for (x, y) in disc(cx, cy, r):
        d = max(abs(x - cx), abs(y - cy))
        if g.land_at(x, y) in (CLEAR, ROUGH, ASH) and g.ovl[g.i(x, y)] in (NO_OVL, ASHFALL):
            g.put_land(x, y, ASH)
            g.put_ovl(x, y, ASHFALL, max(60, 255 - 60 * d))


def pit(g, cx, cy):
    for (x, y) in disc(cx, cy, 1):
        if g.land_at(x, y) in (CLEAR, ROUGH, ASH):
            g.put_ovl(x, y, PITCH, 255 if (x, y) == (cx, cy) else 200)


def make_clean(g, name, land=CLEAR):
    for (x, y) in rect_cells(ZONES[name]):
        g.put_land(x, y, land if hash3(x, y, 43) % 6 else ASH, fix=True)
        g.clear_ovl(x, y)


def ridge_h(g, y0, x0, x1, passes, salt):
    """East-west ridge of rock, 3 rows thick with a one-row wobble, with passes (inclusive x ranges) left open."""
    for x in range(x0, x1 + 1):
        if any(a <= x <= b for (a, b) in passes):
            continue
        w = hash3(x // 6, y0, salt) % 2
        for y in range(y0 + w, y0 + w + 3):
            if inb(x, y) and not g.fixed[g.i(x, y)]:
                g.put_land(x, y, ROCK)


def ridge_v(g, x0, y0, y1, passes, salt):
    for y in range(y0, y1 + 1):
        if any(a <= y <= b for (a, b) in passes):
            continue
        w = hash3(y // 6, x0, salt) % 2
        for x in range(x0 + w, x0 + w + 3):
            if inb(x, y) and not g.fixed[g.i(x, y)]:
                g.put_land(x, y, ROCK)


def plateau(g, x0, y0, x1, y1, gaps):
    """Raised ground (height 1) with a one-cell cliff ring; gaps are lists of ('n'|'s'|'w'|'e', lo, hi) ramp openings."""
    for (x, y) in rect_cells((x0, y0, x1, y1)):
        k = g.i(x, y)
        g.height[k] = 1
        edge = x in (x0, x1) or y in (y0, y1)
        if edge:
            open_ = False
            for (side, lo, hi) in gaps:
                if side == "n" and y == y0 and lo <= x <= hi: open_ = True
                if side == "s" and y == y1 and lo <= x <= hi: open_ = True
                if side == "w" and x == x0 and lo <= y <= hi: open_ = True
                if side == "e" and x == x1 and lo <= y <= hi: open_ = True
            g.put_land(x, y, CLEAR if open_ else CLIFF, fix=True)
        else:
            g.put_land(x, y, CLEAR if g.land_at(x, y) in (ROCK, CLIFF) else g.land_at(x, y), fix=True)


def build():
    g = Grid()

    # 1. Base ground: sparse rough and ash patches.
    for y in range(H):
        for x in range(W):
            m = hash3(x >> 2, y >> 2, 11) % 16
            if m == 0:
                g.put_land(x, y, ROUGH)
            elif m == 1 and hash3(x, y, 12) % 3:
                g.put_land(x, y, ASH)

    # 2. Plateaus (cliff rings with ramps). Zone rects of the pads are cleared again below.
    plateau(g, 35, 9, 59, 29, [("w", 14, 19), ("e", 14, 19), ("s", 44, 49)])          # dir_plateau ring
    plateau(g, 69, 9, 91, 31, [("w", 14, 19), ("s", 78, 83)])                          # auth_plateau ring
    plateau(g, 3, 4, 26, 30, [("s", 11, 17), ("e", 14, 19)])                           # mast plateau ring
    for (x, y) in rect_cells((36, 10, 58, 28)) + rect_cells((70, 10, 90, 30)) + rect_cells((4, 5, 25, 29)):
        k = g.i(x, y)
        if hash3(x >> 2, y >> 2, 15) % 14 == 0:
            g.put_land(x, y, ROUGH)
        elif g.land[k] == ROCK:
            g.put_land(x, y, CLEAR)

    # 3. River: x 12-19 from the south edge up to the source pond; deep core x14-17, shallow banks; ford y55-58; bay on the south edge.
    for y in range(47, H):
        for x in range(12, 20):
            g.put_land(x, y, WATER if 14 <= x <= 17 else SHALLOW, fix=True)
    for (x, y) in rect_cells((12, 55, 19, 58)):
        g.put_land(x, y, SHALLOW, fix=True)
    for y in range(43, 52):                                      # source pond (ellipse)
        for x in range(7, 24):
            if ((x - 15) / 8.0) ** 2 + ((y - 47) / 4.5) ** 2 <= 1.0:
                g.put_land(x, y, WATER if ((x - 15) / 6.0) ** 2 + ((y - 47) / 3.0) ** 2 <= 1.0 else SHALLOW, fix=True)
    for y in range(91, H):                                       # south bay
        for x in range(0, 31 - (y - 91)):
            g.put_land(x, y, WATER if x < 28 - (y - 91) // 2 and y >= 92 else SHALLOW, fix=True)
    for (x, y) in rect_cells((12, 91, 19, 95)):
        g.put_land(x, y, WATER if 14 <= x <= 17 else SHALLOW, fix=True)
    for (x, y) in rect_cells((14, 91, 17, 95)):
        g.put_land(x, y, WATER, fix=True)
    # banks: land next to water is Coast (one cell)
    for y in range(H):
        for x in range(W):
            if g.land_at(x, y) in (CLEAR, ROUGH, ASH) and not g.fixed[g.i(x, y)]:
                if any(inb(x + dx, y + dy) and g.land_at(x + dx, y + dy) in (WATER, SHALLOW)
                       for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    g.put_land(x, y, COAST)

    # 4. Ridges (rock) with passes. R1 and R2 start east of the river valley (x24) so the valley stays open.
    ridge_h(g, 62, 24, 95, [(50, 55), (84, 89)], 31)               # R1: passes x50-55 (dir_08), x84-89
    ridge_h(g, 40, 24, 95, [(44, 49), (76, 81)], 32)               # R2: passes x44-49 (core route), x76-81
    ridge_v(g, 62, 43, 61, [(50, 54)], 33)                         # R3: pass y50-54
    ridge_v(g, 46, 71, 95, [], 34)                                 # R4: closes the south basin below y70
    # Spurs and outcrops (decor, away from the passes).
    for (cx, cy, r) in [(30, 36, 2), (70, 36, 2), (56, 58, 2), (90, 58, 2), (86, 72, 2), (60, 88, 2), (30, 66, 1), (74, 50, 2), (34, 52, 2),
                        (28, 90, 1), (64, 34, 1), (92, 36, 2), (30, 2, 2), (2, 38, 2), (58, 94, 1)]:
        for (x, y) in disc(cx, cy, r):
            if not g.fixed[g.i(x, y)] and g.land_at(x, y) in (CLEAR, ROUGH, ASH):
                g.put_land(x, y, ROCK)

    # 5. Clean pads and yards.
    for name in ("shaft_seven", "core_exit", "auth_camp", "battalion_start", "far_hatch", "mast_pad",
                 "spawn_n", "spawn_e", "spawn_s", "spawn_w"):
        make_clean(g, name)
    for (x, y) in rect_cells(ZONES["shaft_pool"]):
        g.put_land(x, y, WATER, fix=True)                      # the flooded shaft head
        g.clear_ovl(x, y)
    for (x, y) in rect_cells((48, 14, 53, 19)):
        if g.land_at(x, y) not in (WATER,):
            g.put_land(x, y, COAST, fix=True)
    # Starts: clear flat squares.
    for (sx, sy) in STARTS:
        for (x, y) in rect_cells((sx - 3, sy - 3, sx + 3, sy + 3)):
            g.put_land(x, y, CLEAR, fix=True)
            g.clear_ovl(x, y)

    # 6. Roads: core route, plateau links, column road, battalion route, valley.
    road(g, 46, 29, 47, 52)                  # core route (south ramp -> pass -> hatch)
    road(g, 44, 52, 49, 54)
    road(g, 35, 15, 35, 16)
    road(g, 27, 15, 34, 16)                  # west ramp to the mast plateau
    road(g, 59, 15, 69, 16)                  # east ramp -> Authority west ramp (the column's short road)
    road(g, 80, 31, 81, 45)                  # Authority south ramp -> pass x76-81
    road(g, 77, 40, 81, 43)
    road(g, 62, 52, 80, 53)                  # east-west track through the R3 pass
    road(g, 50, 62, 55, 66)                  # R1 pass
    road(g, 52, 66, 52, 70)
    road(g, 40, 68, 52, 69)                  # R4 gap west
    road(g, 84, 62, 89, 66)
    road(g, 12, 30, 17, 40)                  # valley track below the mast ramp
    road(g, 14, 20, 15, 29)                  # on the plateau, to the pad
    road(g, 22, 71, 36, 72)                  # hatch basin track
    road(g, 36, 72, 37, 90)
    road(g, 70, 72, 70, 92)
    road(g, 56, 92, 70, 93)

    # 7. Resources: two ash fields and a pitch pit per base, plus contested pits in the basins.
    ashfall(g, 38, 12, 2)
    ashfall(g, 55, 26, 2)
    pit(g, 53, 11)
    ashfall(g, 72, 26, 2)
    ashfall(g, 88, 12, 2)
    pit(g, 86, 27)
    ashfall(g, 6, 20, 2)                     # mast plateau
    pit(g, 22, 25)
    ashfall(g, 56, 52, 1)
    pit(g, 70, 56)
    ashfall(g, 76, 56, 2)
    ashfall(g, 40, 82, 2)
    pit(g, 60, 80)
    ashfall(g, 26, 84, 2)
    ashfall(g, 90, 78, 2)

    # 8. Props: pylons and wrecks around the shaft head and the mast (outside the clean pads), dead trees and snags in open ground.
    for (x, y) in [(41, 13), (48, 13), (41, 20), (48, 20)]:
        g.put_ovl(x, y, PYLON, hash3(x, y, 51) % 3)
    for (x, y) in [(12, 10), (18, 10), (12, 16), (18, 16)]:
        g.put_ovl(x, y, PYLON, hash3(x, y, 52) % 3)
    for (x, y) in [(40, 32), (52, 33), (55, 60), (62, 74), (30, 80), (66, 66)]:
        if g.land_at(x, y) in (CLEAR, ROUGH, ASH):
            g.put_ovl(x, y, WRECK, hash3(x, y, 53) % 3)
    protected = [ZONES[n] for n in CLEAN] + [ZONES["shaft_seven"], ZONES["mast_guard"], ZONES["core_route"], ZONES["patrol_a"],
                                             ZONES["patrol_b"], ZONES["patrol_c"], ZONES["informant_post"], ZONES["hover_landing"]]
    for y in range(H):
        for x in range(W):
            k = g.i(x, y)
            if g.fixed[k] or g.land[k] not in (CLEAR, ROUGH, ASH) or g.ovl[k] != NO_OVL:
                continue
            if any(in_rect(x, y, r) for r in protected):
                continue
            if hash3(x, y, 71) % 41 == 0:
                g.put_ovl(x, y, SNAG, hash3(x, y, 72) % 3, fix=False)
            elif hash3(x, y, 73) % 67 == 0:
                g.put_ovl(x, y, TREE, hash3(x, y, 74) % 3, fix=False)

    fix_up(g)
    return g


def passable(g, x, y):
    k = g.i(x, y)
    return g.land[k] not in (WATER, ROCK, CLIFF) and g.ovl[k] not in (WALL, TREE, WRECK, BLOCK, PYLON, SNAG)


def components(g):
    comp = [-1] * (W * H)
    n = 0
    for y in range(H):
        for x in range(W):
            if comp[g.i(x, y)] != -1 or not passable(g, x, y):
                continue
            comp[g.i(x, y)] = n
            q = deque([(x, y)])
            while q:
                cx, cy = q.popleft()
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = cx + dx, cy + dy
                    if inb(nx, ny) and comp[g.i(nx, ny)] == -1 and passable(g, nx, ny):
                        comp[g.i(nx, ny)] = n
                        q.append((nx, ny))
            n += 1
    return comp, n


def fix_up(g):
    """Resources never touch a prop; sealed ground pockets are filled with rock so no unit can be stranded."""
    for y in range(H):
        for x in range(W):
            if g.ovl[g.i(x, y)] in (TREE, WRECK, BLOCK, PYLON, SNAG, WALL):
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        nx, ny = x + dx, y + dy
                        if inb(nx, ny) and g.ovl[g.i(nx, ny)] in (ASHFALL, PITCH):
                            g.clear_ovl(nx, ny)
    comp, n = components(g)
    main = comp[g.i(*STARTS[0])]
    for y in range(H):
        for x in range(W):
            c = comp[g.i(x, y)]
            if c != -1 and c != main:
                g.put_land(x, y, ROCK)
                g.clear_ovl(x, y)
    # resources on non-passable cells make no sense
    for k in range(W * H):
        if g.ovl[k] in (ASHFALL, PITCH) and g.land[k] in (ROCK, CLIFF, WATER):
            g.ovl[k] = NO_OVL
            g.dens[k] = 0


def check(g):
    comp, n = components(g)
    if n != 1:
        raise SystemExit(f"map has {n} separate ground areas")
    for name, r in ZONES.items():
        if name in ("river_mouth", "shaft_pool"):
            if not any(g.land_at(x, y) == WATER for (x, y) in rect_cells(r)):
                raise SystemExit(f"zone {name} has no water")
            continue
        if not any(passable(g, x, y) for (x, y) in rect_cells(r)):
            raise SystemExit(f"zone {name} has no passable cell")
    for name in CLEAN:
        for (x, y) in rect_cells(ZONES[name]):
            if g.land_at(x, y) not in (CLEAR, ROAD, ASH) or g.ovl[g.i(x, y)] != NO_OVL:
                raise SystemExit(f"zone {name} is not clean at ({x},{y})")
    for (sx, sy) in STARTS:
        for (x, y) in rect_cells((sx - 2, sy - 2, sx + 2, sy + 2)):
            if g.land_at(x, y) not in (CLEAR, ROAD, ASH) or g.ovl[g.i(x, y)] != NO_OVL or g.height[g.i(x, y)] != g.height[g.i(sx, sy)]:
                raise SystemExit(f"start square at ({sx},{sy}) is not clear and flat")


def header():
    lines = ["# Generated by tools/maps/make_annex_foothills.py. Do not hand-edit; change the script and re-run.",
             "# annex_foothills: story map (D-341 Q6 (b), M16-C-12). Used by dir_07 Shaft Seven, dir_08 A Redistribution of Effort and exp_08 The Hum. Not symmetric; not fairness-checked.",
             "# Starts: (40,24) Directorate shaft-head base, (80,17) Authority base. River mouth on the south edge (x12-19); ridges R1 y62-64, R2 y40-42, R3 x62-64, R4 x46-48.",
             "#"]
    lines += ["# " + n for n in NOTES]
    lines += ["#", "# Zones (inclusive cell rects). The format is exact: S49MapAnnexTests reads these lines.",
              "# zone <name> <x0> <y0> <x1> <y1>"]
    for name, (x0, y0, x1, y1) in ZONES.items():
        lines.append(f"# zone {name} {x0} {y0} {x1} {y1}")
    return "\n".join(lines) + "\n"


def write_map(g, path):
    n = W * H
    tpl = b"".join(struct.pack("<H", 0) for _ in range(n))
    b64 = lambda b: base64.b64encode(bytes(b)).decode()
    starts = ", ".join(f"[{x}, {y}]" for (x, y) in STARTS)
    text = (
        header() +
        "[map]\n"
        f'name = "{MAP_NAME}"\n'
        f'theater = "{THEATER}"\n'
        f"width = {W}\n"
        f"height = {H}\n"
        "format_version = 4\n"
        f"start_positions = [{starts}]\n\n"
        "[layers]\n"
        f'template = "{base64.b64encode(tpl).decode()}"\n'
        f'land = "{b64(g.land)}"\n'
        f'height = "{b64(g.height)}"\n'
        f'overlay = "{b64(g.ovl)}"\n'
        f'density = "{b64(g.dens)}"\n'
    )
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)


def main():
    g = build()
    check(g)
    write_map(g, MAP_OUT)
    print(f"wrote {MAP_OUT}")
    if "--ascii" in sys.argv:
        ch = {CLEAR: ".", ROAD: "=", ROUGH: ",", ASH: "a", WATER: "~", ROCK: "#", CLIFF: "X", SHALLOW: "s", COAST: "c"}
        for y in range(H):
            print("".join(("*" if g.ovl[g.i(x, y)] in (TREE, WRECK, BLOCK, PYLON, SNAG) else ch[g.land_at(x, y)]) for x in range(W)))


if __name__ == "__main__":
    sys.exit(main())
