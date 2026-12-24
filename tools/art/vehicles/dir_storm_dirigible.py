"""Directorate Storm Dirigible (depth-charge airship, air unit) for tools/art/build_vehicle.py.  Contract: see auth_jeep.py.  Original design.

A storm-dark grey airship, slimmer and shorter than the Great Dirigible: a ribbed, dark-grey envelope with a pale bone belly stripe
and one wide house-coloured band round the middle.  Under it a short dark gondola with two racks of fat depth-charge drums (three a
side, oxide bands, hanging out past the gondola so they show from above), a brass listening bell on a short cable below the bow,
two rear propeller pods and a cruciform tail whose fins carry the house colour.  Told apart from the pale scout (dir_dirigible) by the
dark hull and the drums, and from the Great Dirigible by its size and its lack of oxide bands.
AIR convention: see dir_dirigible.py (body baked at ALT, no shadow; separate _shadow sheet).
House paint: the four tail-fin panels and a wide band round the envelope.
"""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import dir_common as D

ID = "dir_storm_dirigible"
TITLE = "Directorate Storm Dirigible (depth-charge airship)"
CANVAS = 224
ALT = 2.0
TARGET = (0.0, 0.0, 1.8)
STATES = [("idle", 16, 1, 1)]
LAYERS = ["body", "shadow"]
PALETTE = D.PALETTE
MATERIALS = dict(D.MATERIALS)
MATERIALS.update({
    "storm": ("#4B5157", dict(rough=0.7)), "storm2": ("#2F3439", dict(rough=0.8)),
})


def build(S, state, k, n):
    box, cyl, sph, cone = S.box, S.cyl, S.sphere, S.cone
    S.begin("body")
    z0 = ALT                        # gondola underside
    ez = z0 + 1.85                  # envelope axis height
    RY, RR = 2.9, 0.95              # half-length, radius
    sph("envelope", RR, (0, 0, ez), "storm", scale=(1, RY / RR, 1))

    def rad(y):
        return RR * math.sqrt(max(0.0, 1 - (y / RY) ** 2))
    for y in (-2.0, -1.0, 0.0, 1.0, 2.0):      # ribs: thin dark rings on the envelope
        cyl(f"rib{y}", rad(y) + 0.03, 0.09, (0, y, ez), "storm2", "Y", 22)
    cyl("houseband", rad(-0.25) + 0.05, 0.62, (0, -0.25, ez), "house", "Y", 24)   # wide house band round the envelope
    box("bellystripe", (0.34, 4.6, 0.1), (0, 0.0, ez - RR + 0.03), "bone", 0.02)  # pale belly stripe
    box("spine", (0.14, 4.4, 0.1), (0, 0.0, ez + RR - 0.02), "storm2", 0.02)
    # ---- tail: cruciform fins, house-coloured flat panels with dark edges
    fy = -2.25
    box("finTop", (0.07, 1.0, 1.1), (0, fy, ez + 0.85), "house", 0.0)
    box("finBot", (0.07, 1.0, 0.65), (0, fy, ez - 0.8), "storm2", 0.02)
    for sx in (-1, 1):
        box(f"finSide{sx}", (0.95, 1.0, 0.07), (sx * 0.85, fy, ez), "house", 0.0)
        box(f"finEdge{sx}", (0.95, 0.07, 0.08), (sx * 0.85, fy - 0.5, ez), "storm2", 0.0)
    box("finEdgeT", (0.08, 0.07, 1.1), (0, fy - 0.5, ez + 0.85), "storm2", 0.0)
    # ---- short gondola with bow glass
    box("gondola", (0.95, 1.7, 0.72), (0, 0.2, z0 + 0.36), "storm2", 0.1)
    box("gnose", (0.7, 0.3, 0.48), (0, 1.12, z0 + 0.32), "storm", 0.1)
    box("gglass", (0.6, 0.06, 0.2), (0, 1.28, z0 + 0.4), "glass", 0.0)
    for sx in (-1, 1):
        box(f"gwin{sx}", (0.06, 0.5, 0.18), (sx * 0.49, 0.45, z0 + 0.45), "glass", 0.0)
        for y in (0.8, -0.4):
            cyl(f"strut{sx}{y}", 0.03, 0.55, (sx * 0.36, y, z0 + 0.8), "dark", "Z", 6)
    # ---- two racks of fat depth-charge drums, three a side, hanging out past the gondola
    for sx in (-1, 1):
        box(f"rack{sx}", (0.14, 1.7, 0.06), (sx * 0.66, 0.0, z0 - 0.02), "dark", 0.0)
        for j, y in enumerate((-0.6, 0.0, 0.6)):
            x = sx * 0.66
            cyl(f"drum{sx}{j}", 0.27, 0.5, (x, y, z0 - 0.3), "steel", "Y", 14)
            cyl(f"drumband{sx}{j}", 0.285, 0.09, (x, y, z0 - 0.3), "oxide", "Y", 14)
            cyl(f"drumcap{sx}{j}", 0.2, 0.04, (x, y - 0.27, z0 - 0.3), "dark", "Y", 12)
    # ---- brass listening bell on a short cable below the bow
    cyl("bellcable", 0.025, 0.56, (0, 1.0, z0 - 0.28), "dark", "Z", 6)
    cone("bell", 0.07, 0.4, 0.34, (0, 1.0, z0 - 0.72), "brass", verts=16, rot=(180, 0, 0))
    cyl("bellrim", 0.4, 0.05, (0, 1.0, z0 - 0.9), "steel", "Z", 16)
    # ---- two rear propeller pods on pylons
    for sx in (-1, 1):
        box(f"pylon{sx}", (0.5, 0.14, 0.12), (sx * 0.62, -1.3, z0 + 0.35), "storm2", 0.02)
        cyl(f"pod{sx}", 0.16, 0.42, (sx * 0.85, -1.45, z0 + 0.35), "steel", "Y", 10)
        cyl(f"prop{sx}", 0.34, 0.03, (sx * 0.85, -1.7, z0 + 0.35), "dark", "Y", 16)
        cyl(f"spin{sx}", 0.07, 0.1, (sx * 0.85, -1.68, z0 + 0.35), "oxide", "Y", 8)
    box("ventral", (0.1, 1.0, 0.1), (0, -0.2, z0 - 0.04), "dark", 0.0)
