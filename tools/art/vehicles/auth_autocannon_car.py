"""Authority Autocannon Car for tools/art/build_vehicle.py.  Contract: see auth_jeep.py.  Original design (session 70, M21).

A riveted four-wheel armoured car: long sloped bonnet, slab-sided fighting box and, on its own turret layer, a low octagonal
turret with two long autocannon barrels side by side, wrapped in perforated cooling jackets, and a big ammunition drum on each flank.
Silhouette at 1x: a jeep-sized car with an oversized two-barrelled turret.  House paint: bonnet panel, side doors, turret roof.
"""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mot_roll as M

ID = "auth_autocannon_car"
TITLE = "Authority Autocannon Car"
CANVAS = 104
TARGET = (0.0, 0.05, 0.75)
STATES = [("idle", 16, 1, 1), ("move", 16, 4, 1)]
STEP_PX = M.roll_step(0.36)
LAYERS = ["body", "turret"]
PIVOT = (0.0, -0.42, 1.16)
MOUNT = dict(deck_z=1.10, r_lip=0.62, r_well=0.0, r_shadow=0.8, soft_r=0.8, lip="hull2", well="dark")


def build(S, state, k, n):
    box, cyl = S.box, S.cyl
    S.begin("body")
    X = 0.74
    for s, side in ((-1, "L"), (1, "R")):
        for y, tag in ((0.98, "F"), (-0.92, "R")):
            cyl(f"tyre{side}{tag}", 0.36, 0.28, (s * X, y, 0.36), "track", "X", 16)
            cyl(f"hub{side}{tag}", 0.18, 0.31, (s * X, y, 0.36), "steel", "X", 12)
            M.hub_bar(S, f"{side}{tag}", s, s * X, y, 0.36, 0.28, k)
    for y in (0.98, -0.92):
        box(f"axle{y}", (1.35, 0.1, 0.1), (0, y, 0.36), "dark", 0)
    M.sprung(S, k)
    # hull: belly, slab fighting box, long bonnet with a sloped nose plate
    box("belly", (1.05, 2.9, 0.24), (0, 0.0, 0.56), "dark", 0.03)
    box("tub", (1.22, 1.75, 0.56), (0, -0.45, 0.82), "hull", 0.06)
    box("deck", (1.12, 1.6, 0.06), (0, -0.42, 1.09), "hull2", 0.02)
    box("bonnet", (1.0, 1.05, 0.42), (0, 0.95, 0.80), "hull", 0.06)
    box("bonnethouse", (0.72, 0.72, 0.04), (0, 0.92, 1.02), "house", 0.0)
    box("nose", (0.98, 0.42, 0.08), (0, 1.55, 0.78), "hull2", 0.02, rot=(-52, 0, 0))
    box("grille", (0.6, 0.05, 0.2), (0, 1.66, 0.66), "dark", 0.0)
    box("bumper", (1.2, 0.1, 0.12), (0, 1.76, 0.5), "steel", 0.02)
    box("visor", (0.95, 0.07, 0.26), (0, 0.46, 1.16), "hull2", 0.02, rot=(-24, 0, 0))
    box("slit", (0.6, 0.04, 0.07), (0, 0.51, 1.17), "dark", 0.0, rot=(-24, 0, 0))
    for s in (-1, 1):
        cyl(f"lamp{s}", 0.09, 0.08, (s * 0.42, 1.68, 0.86), "lens", "Y", 10)
        box(f"guardF{s}", (0.36, 0.95, 0.05), (s * X, 0.98, 0.78), "hull2", 0.02)
        box(f"guardR{s}", (0.36, 0.95, 0.05), (s * X, -0.92, 0.78), "hull2", 0.02)
        box(f"door{s}", (0.05, 0.62, 0.40), (s * 0.63, -0.02, 0.86), "house", 0.0)
        box(f"step{s}", (0.2, 0.6, 0.06), (s * 0.72, 0.02, 0.5), "steel", 0.0)
        box(f"stow{s}", (0.14, 0.5, 0.2), (s * 0.68, -0.98, 0.98), "yellow", 0.02)
    cyl("spare", 0.3, 0.14, (0, -1.42, 0.88), "track", "Y", 16)
    cyl("sparehub", 0.13, 0.16, (0, -1.42, 0.88), "rust", "Y", 10)
    cyl("exhaust", 0.06, 0.8, (0.5, -1.36, 0.56), "rust", "X", 8)
    # ---- turret layer: low octagon, twin jacketed barrels, a drum on each flank
    S.mount(PIVOT, **MOUNT)
    S.begin("turret", PIVOT)
    px, py, pz = PIVOT
    cyl("ring", 0.58, 0.10, (px, py, pz + 0.05), "dark", "Z", 24)
    cyl("house8", 0.60, 0.36, (px, py - 0.04, pz + 0.27), "hull", "Z", 8, rot=(0, 0, 22.5))
    cyl("roof", 0.50, 0.05, (px, py - 0.06, pz + 0.47), "house", "Z", 8, rot=(0, 0, 22.5))
    cyl("hatch", 0.17, 0.08, (px - 0.16, py - 0.2, pz + 0.52), "hull2", "Z", 12)
    box("mantlet", (0.62, 0.26, 0.30), (px, py + 0.55, pz + 0.27), "hull2", 0.04)
    for s in (-1, 1):
        x = px + s * 0.17
        cyl(f"jacket{s}", 0.075, 0.78, (x, py + 1.02, pz + 0.28), "steel", "Y", 10)
        for j in range(3):
            cyl(f"band{s}{j}", 0.085, 0.05, (x, py + 0.80 + 0.22 * j, pz + 0.28), "dark", "Y", 10)
        cyl(f"barrel{s}", 0.045, 0.46, (x, py + 1.60, pz + 0.28), "dark", "Y", 8)
        cyl(f"muzzle{s}", 0.075, 0.12, (x, py + 1.84, pz + 0.28), "steel", "Y", 8)
        cyl(f"drum{s}", 0.22, 0.2, (px + s * 0.62, py + 0.12, pz + 0.27), "yellow", "X", 14)
        cyl(f"drumcap{s}", 0.09, 0.23, (px + s * 0.62, py + 0.12, pz + 0.27), "dark", "X", 8)
    box("sight", (0.12, 0.2, 0.14), (px + 0.22, py + 0.18, pz + 0.55), "dark", 0.01)
