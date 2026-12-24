"""Authority Flak Half-track for tools/art/build_vehicle.py.  Contract: see auth_jeep.py.  Original design.

An open-backed armoured half-track: two front wheels under a long sloped bonnet, and a rear tracked bogie (a track loop of seven
link plates with three road wheels a side) under an open cargo bed.  On its own turret layer, on the bed, sits a low ring-mounted
platform with two crew seats, a small curved shield, and twin slender anti-aircraft barrels raised about 45 deg skyward.
House paint: the bonnet panel, the bed side panels and the top of the shield.
Idle reuses move frame 0, so nothing pops when it stops.  Move: the front wheels and the tracks roll together (a three-bolt face turns
30 deg a frame, and one track pitch is four frames, so the wheels and the track agree); the body bobs on its springs; the barrels stay put.
"""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mot_roll as M
import mot_track as T

ID = "auth_flak_halftrack"
TITLE = "Flak Half-track"
CANVAS = 112
TARGET = (0.0, -0.1, 1.1)
STATES = [("idle", 16, 1, 1), ("move", 16, 4, 1)]
MATERIALS = {"link": T.LINK}
LAYERS = ["body", "turret"]
LOOP = T.Loop(yc=-1.3, h=0.85, r=0.3, zc=0.36, n=7)     # rear track loop: 7 link plates, pitch 0.755 = 4 frames of a 30 deg bolt turn
STEP_PX = {"move": LOOP.step_px()}
DECK_Z = 0.99                                            # top of the cargo-bed floor under the turret
PIVOT = (0.0, -0.95, 1.12)                               # turret collar top sits on the bed
MOUNT = dict(deck_z=DECK_Z, r_lip=0.5, r_well=0.0, r_shadow=0.82, soft_r=0.82, lip="hull2", well="dark")
ELEV = math.radians(45)                                  # barrel elevation (about 45 deg skyward, forward)


def build(S, state, k, n):
    box, cyl = S.box, S.cyl
    move = state in ("idle", "move")   # idle = move frame 0 detail, so the wheels and tracks do not pop when stopping
    S.begin("body")
    # ---- front wheels: tyres, hubs, three rolling bolts a side (30 deg a frame, see the docstring)
    for s, side in ((-1, "L"), (1, "R")):
        x = s * 0.78
        cyl(f"tyre{side}F", 0.36, 0.28, (x, 1.05, 0.36), "track", "X", 16)
        cyl(f"hub{side}F", 0.18, 0.31, (x, 1.05, 0.36), "steel", "X", 12)
        box(f"guardF{side}", (0.36, 0.95, 0.05), (x, 1.05, 0.78), "hull2", 0.02)
        if move:
            T.bolts(S, f"bolt{side}F", x + s * 0.16, 1.05, 0.36, 0.36, k)
    box("axleF", (1.5, 0.1, 0.1), (0, 1.05, 0.36), "dark", 0)
    # ---- rear tracked bogie: track body, idlers, road wheels, link plates
    for s, side in ((-1, "L"), (1, "R")):
        x = s * 0.8
        box(f"trk{side}", (0.46, 2 * LOOP.h + 2 * LOOP.r, 0.6), (x, LOOP.yc, LOOP.zc), "track", 0.08)
        cyl(f"idlF{side}", LOOP.r, 0.46, (x, LOOP.yc + LOOP.h, LOOP.zc), "rust", "X", 14)
        cyl(f"idlR{side}", LOOP.r, 0.46, (x, LOOP.yc - LOOP.h, LOOP.zc), "rust", "X", 14)
        for j, y in enumerate((LOOP.yc + 0.45, LOOP.yc, LOOP.yc - 0.45)):
            cyl(f"rw{side}{j}", 0.22, 0.07, (x + s * 0.27, y, LOOP.zc), "steel", "X", 14)
            cyl(f"rwc{side}{j}", 0.07, 0.09, (x + s * 0.31, y, LOOP.zc), "dark", "X", 8)
            if move:
                T.bolts(S, f"bolt{side}{j}", x + s * 0.34, y, LOOP.zc, 0.22, k)
        if move:
            T.links(S, f"link{side}", x, LOOP, 0.45, k)
        box(f"skirt{side}", (0.06, 2.3, 0.4), (s * 1.0, LOOP.yc, 0.8), "hull2", 0.03)
    # ---- hull: belly, long sloped bonnet with house panel, nose, grille, lamps, bed floor and sides
    box("belly", (1.25, 3.0, 0.2), (0, -0.1, 0.56), "dark", 0.03)
    box("bonnet", (1.1, 1.4, 0.38), (0, 0.85, 0.8), "hull", 0.06)
    box("bonnethouse", (0.8, 1.0, 0.04), (0, 0.8, 1.01), "house", 0.0)
    box("nose", (1.1, 0.42, 0.08), (0, 1.5, 0.82), "hull2", 0.02, rot=(-52, 0, 0))
    box("grille", (0.6, 0.05, 0.2), (0, 1.68, 0.66), "dark", 0.0)
    for s in (-1, 1):
        cyl(f"lamp{s}", 0.09, 0.08, (s * 0.42, 1.68, 0.86), "lens", "Y", 10)
    box("bulk", (1.25, 0.07, 0.4), (0, -0.12, 1.2), "hull2", 0.02)
    box("bedfloor", (1.25, 1.9, 0.08), (0, -1.05, DECK_Z - 0.04), "hull2", 0.02)
    for s, side in ((-1, "L"), (1, "R")):
        box(f"bed{side}", (0.07, 1.9, 0.42), (s * 0.625, -1.05, 1.19), "hull", 0.03)
        box(f"bedside{side}", (0.04, 1.6, 0.3), (s * 0.66, -1.05, 1.15), "house", 0.0)
        box(f"stow{side}", (0.14, 0.5, 0.2), (s * 0.68, -1.6, 1.25), "yellow", 0.02)
    box("tail", (1.25, 0.07, 0.42), (0, -2.05, 1.19), "hull2", 0.02)
    cyl("spare", 0.28, 0.14, (0, -2.22, 0.9), "track", "Y", 14)
    cyl("exhaust", 0.06, 0.8, (0.5, -1.45, 0.56), "rust", "X", 8)
    # ---- turret layer: crew platform on a ring, two seats, curved shield, twin raised barrels
    S.mount(PIVOT, **MOUNT)
    S.begin("turret", PIVOT)
    px, py, pz = PIVOT
    cyl("ring", 0.46, 0.08, (px, py, pz + 0.04), "dark", "Z", 20)
    cyl("plat", 0.44, 0.1, (px, py, pz + 0.13), "hull2", "Z", 16)
    for s in (-1, 1):
        box(f"seat{s}", (0.3, 0.32, 0.12), (px + s * 0.26, py - 0.02, pz + 0.28), "dark", 0.02)
        box(f"back{s}", (0.3, 0.07, 0.3), (px + s * 0.26, py - 0.18, pz + 0.42), "dark", 0.02)
    arc = (-40, -20, 0, 20, 40)
    for a in arc:
        r_ = math.radians(a)
        cx, cy = px + 0.55 * math.sin(r_), py + 0.55 * math.cos(r_)
        box(f"shield{a}", (0.3, 0.06, 0.5), (cx, cy, pz + 0.42), "hull", 0.02, rot=(0, 0, -a))
    for a in (-40, -20, 0, 20, 40):       # shield top in house colour (a strip over the three middle plates, plus the outer two)
        r_ = math.radians(a)
        cx, cy = px + 0.55 * math.sin(r_), py + 0.55 * math.cos(r_)
        box(f"shieldtop{a}", (0.3, 0.07, 0.05), (cx, cy, pz + 0.68), "house", 0.0, rot=(0, 0, -a))
    cyl("saddle", 0.2, 0.1, (px, py + 0.02, pz + 0.27), "hull2", "Z", 12)
    box("cradle", (0.44, 0.18, 0.18), (px, py + 0.05, pz + 0.5), "steel", 0.02)
    L = 1.1
    dx, dz = 0.0, math.sin(ELEV)
    dy = math.cos(ELEV)
    for s in (-1, 1):
        bx, by, bz = px + s * 0.13, py + 0.05, pz + 0.5
        rot = (-45, 0, 0)                  # Z axis tilted to (0, cos45, sin45): forward and up
        cyl(f"barrel{s}", 0.035, L, (bx, by + dy * L / 2, bz + dz * L / 2), "dark", "Z", 8, rot=rot)
        cyl(f"jacket{s}", 0.07, 0.42, (bx, by + dy * 0.3, bz + dz * 0.3), "steel", "Z", 10, rot=rot)
        cyl(f"muzzle{s}", 0.05, 0.1, (bx, by + dy * (L - 0.05), bz + dz * (L - 0.05)), "dark", "Z", 8, rot=rot)
    # ring sight on the left arm, facing forward; ammunition box on the right
    cyl("ringS", 0.09, 0.03, (px - 0.36, py + 0.2, pz + 0.6), "dark", "Y", 12)
    cyl("ringSin", 0.05, 0.04, (px - 0.36, py + 0.22, pz + 0.6), "lens", "Y", 10)
    box("feed", (0.2, 0.3, 0.25), (px + 0.36, py - 0.25, pz + 0.3), "yellow", 0.02)
