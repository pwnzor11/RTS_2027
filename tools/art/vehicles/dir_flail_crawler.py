"""Directorate Flail Crawler for tools/art/build_vehicle.py.  Contract: see auth_jeep.py.  Original design (session 70, M21).

A low tunnel crawler turned into a weapon: a concrete-grey casemate on tracks that carries, on two heavy side arms, a wide drum hung
with chains and hammer heads.  No gun and no turret.  Silhouette at 1x: a squat box pushing a spiky roller wider than itself.
The drum turns in the move frames (chain rows shift by a quarter of their spacing).  House paint: roof slab and flank plates.
"""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import dir_dig_common as D
import mot_roll as M

ID = "dir_flail_crawler"
TITLE = "Directorate Flail Crawler"
CANVAS = 128
TARGET = (0.0, 0.25, 0.7)
STATES = [("idle", 16, 1, 1), ("move", 16, 4, 1)]
TRACK_H, TRACK_R = 1.1, 0.347
STEP_PX = M.track_step(TRACK_H, TRACK_R)
PALETTE = D.PALETTE
MATERIALS = dict(D.MATERIALS, link=M.LINK_MAT)
DY, DZ, DR = 1.98, 0.62, 0.26      # drum axle and radius


def build(S, state, k, n):
    box, cyl = S.box, S.cyl
    oy = -0.35
    D.tracks(S, 0.82, 2.3, 0.5, 0.62, y0=oy, nwheel=4)
    for s in (-1, 1):
        cx = s * 0.82
        for i in range(4):
            yy = oy - 2.3 / 2 + 0.35 + i * (2.3 - 0.7) / 3
            M.road_bolts(S, f"{'L' if s < 0 else 'R'}{i}", s, cx + s * 0.27, yy, 0.31, 0.248, 0.1, k)
        M.track_links(S, "LK" if s < 0 else "RK", cx, oy, TRACK_H, 0.367, TRACK_R, k, width=0.485)
    # casemate: low box, sloped front plate, engine deck
    box("hull", (1.36, 2.2, 0.5), (0, oy, 0.84), "conc2", 0.06)
    box("case", (1.5, 1.35, 0.42), (0, oy + 0.15, 1.24), "conc3", 0.08)
    box("roofhouse", (0.95, 0.85, 0.05), (0, oy + 0.1, 1.47), "house", 0.0)
    box("front", (1.46, 0.12, 0.5), (0, oy + 0.93, 1.16), "red", 0.02, rot=(-24, 0, 0))
    box("slit", (0.9, 0.06, 0.09), (0, oy + 1.0, 1.24), "glass", 0.0, rot=(-24, 0, 0))
    box("engdeck", (1.2, 0.72, 0.2), (0, oy - 0.85, 1.14), "red2", 0.03)
    for i in range(3):
        box(f"vent{i}", (0.9, 0.07, 0.05), (0, oy - 0.66 - 0.19 * i, 1.26), "dark", 0.0)
    for s in (-1, 1):
        box(f"flank{s}", (0.06, 1.0, 0.26), (s * 0.77, oy + 0.1, 1.24), "house", 0.0)
        cyl(f"stack{s}", 0.09, 0.5, (s * 0.52, oy - 1.0, 1.42), "steel2", "Z", 10)
        cyl(f"stackcap{s}", 0.11, 0.06, (s * 0.52, oy - 1.0, 1.68), "dark", "Z", 10)
        box(f"lamp{s}", (0.16, 0.08, 0.12), (s * 0.56, oy + 0.93, 1.44), "lens", 0.0)
        # side arms that carry the drum
        box(f"arm{s}", (0.14, 1.5, 0.2), (s * 1.16, oy + 1.55, 0.80), "red2", 0.02, rot=(-8, 0, 0))
        cyl(f"armhub{s}", 0.17, 0.2, (s * 1.14, DY, DZ), "steel2", "X", 12)
        box(f"pivot{s}", (0.2, 0.36, 0.36), (s * 1.12, oy + 0.85, 0.92), "conc3", 0.03)
    # drum with chain rows: each row leans round the drum, hammer head at the end
    cyl("drum", DR, 2.1, (0, DY, DZ), "red", "X", 14)
    for i in range(5):
        cyl(f"ringd{i}", DR + 0.03, 0.05, (-0.9 + 0.45 * i, DY, DZ), "dark", "X", 14)
    rows, per = 8, 6
    for j in range(rows):
        a = 2 * math.pi * (j + k / 4.0) / rows
        y, z = math.sin(a), math.cos(a)
        for i in range(per):
            x = -0.86 + (1.72 / (per - 1)) * i + (0.07 if j % 2 else -0.07)
            zz = DZ + (DR + 0.16) * z
            if zz < 0.04:
                continue
            box(f"ch{j}_{i}", (0.05, 0.05, 0.30), (x, DY + (DR + 0.13) * y, DZ + (DR + 0.13) * z), "steel2", 0.0, rot=(-math.degrees(a), 0, 0))
            if DZ + (DR + 0.3) * z > 0.05:
                box(f"hm{j}_{i}", (0.12, 0.10, 0.10), (x, DY + (DR + 0.3) * y, DZ + (DR + 0.3) * z), "bone", 0.0, rot=(-math.degrees(a), 0, 0))
    # splash guard above the drum, striped
    box("guard", (2.0, 0.5, 0.06), (0, DY - 0.42, DZ + 0.62), "conc3", 0.01, rot=(18, 0, 0))
    D.vbands(S, "gb", DY - 0.2, -0.95, 0.95, DZ + 0.70, 0.10, 6)
