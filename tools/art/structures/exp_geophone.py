"""Expedition Geophone Post (1x1): seismic listening spike.  Original design.

A short, thick chrome spike driven into the pad through a round navy collar with a signal-orange house band.  A white instrument box
with an orange lid is clamped to the spike at mid height; a small copper drum recorder with a moving pen sits on its front face, and a
low chrome whip aerial with a blinking lamp rises from one corner.  Three small copper sensor pucks lie in a ring round the post on
thin cables.  Lower than the Sonar Picket (exp_picket): a low, wide post, not a mast.
Idle loop: the three pucks light up one after another (ring pulse), the drum turns, the lamp blinks.
Damage (structural, D-069): whip bent over, one sensor cable cut, lid knocked askew; fire and smoke are FX anchors.
Build: stakes, pad, spike and collar, instrument box, drum and whip.
Contract: see auth_refinery.py (same as exp_picket.py).  Units: 3.4 per cell, footprint centred on (0, 0): x, y in [-1.7, 1.7].
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import exp_common as K
import exp_parts_art_exp_e as P

ID = "exp_geophone"
TITLE = "Expedition Geophone Post"
FOOTPRINT = (1, 1)
CANVAS = (80, 152)
ORIGIN = (8, 80)
DOCK = (0, 0)
CAP_MATERIAL = "pad2"
PALETTE = K.PALETTE
MATERIALS = K.MATERIALS
STATES = [("idle", 8, 2), ("damaged", 8, 2), ("build", 6, 5)]     # 8-frame loops at tpf 2, as exp_picket
FX = [
    K.fx(FOOTPRINT, ORIGIN, "damaged", "fire_small", 0.0, 0.0, 1.3, 0),
    K.fx(FOOTPRINT, ORIGIN, "damaged", "smoke_plume", 0.0, 0.0, 1.5, 0),
]
PUCK_R = 0.95                                              # ring radius of the sensor pucks
PUCK_ANG = [90, 210, 330]                                  # three pucks, 120 deg apart


def g_ground(S, dmg, i):
    P.apron(S, -1.6, 1.6, -1.6, 1.6, lines=False)
    S.bb("edge", -1.45, 1.45, -1.45, -1.35, 0.12, 0.14, "house", 0.0, nocast=True)       # house-colour strip on the pad edge
    S.cyl("ringO", PUCK_R + 0.125, 0.02, (0, 0, 0.13), "house", verts=28, nocast=True)     # house ring, 0.25 wide, on the pucks' circle
    S.cyl("ringI", PUCK_R - 0.125, 0.02, (0, 0, 0.145), "pad", verts=28, nocast=True)


def g_spike(S, dmg, i):
    S.cyl("collar", 0.36, 0.3, (0, 0, 0.27), "navy", verts=22)
    S.cyl("cband", 0.375, 0.1, (0, 0, 0.3), "house", verts=22, nocast=True)
    S.cyl("cedge", 0.39, 0.04, (0, 0, 0.43), "chrome2", verts=22, nocast=True)
    K.post(S, "spike", 0, 0, 0.12, 2.0, 0.2, "chrome")           # thick spike, driven into the pad, 1.0 above the box
    S.cyl("clamp", 0.26, 0.14, (0, 0, 0.56), "chrome2", verts=16)
    for k, a in enumerate(PUCK_ANG):                             # sensor cables lie on the pad to the pucks
        r = math.radians(a)
        if dmg and k == 1:
            K.beam(S, f"cable{k}", (0.2 * math.cos(r), 0.2 * math.sin(r), 0.16), (0.55 * math.cos(r), 0.55 * math.sin(r), 0.14),
                   0.05, "dark", nocast=True)
        else:
            K.beam(S, f"cable{k}", (0.2 * math.cos(r), 0.2 * math.sin(r), 0.16),
                   (PUCK_R * math.cos(r), PUCK_R * math.sin(r), 0.16), 0.05, "chrome2", nocast=True)


def g_box(S, dmg, i):
    S.bb("ibox", -0.42, 0.42, -0.36, 0.36, 0.6, 1.0, "white", 0.04)
    S.bb("iband", -0.43, 0.43, -0.37, 0.37, 0.7, 0.8, "house", 0.0, nocast=True)        # house band round the box side
    S.bb("ilid", -0.3, 0.3, -0.26, 0.26, 1.0, 1.06, "orange", 0.03)                     # orange lid, inset on the white top
    if dmg:
        S.bb("ilidc", -0.3, 0.0, -0.26, -0.12, 1.06, 1.1, "orange2", 0.0, nocast=True)  # knocked lid, cracked corner
    S.bb("iwin", -0.22, 0.22, -0.37, -0.36, 0.84, 0.94, "glass", 0.0, nocast=True)      # meter window on the front


def g_drum(S, dmg, i):
    a = 2 * math.pi * i / 8                                      # drum turns one step per frame (8 frames = one turn)
    S.cyl("drum", 0.2, 0.3, (-0.12, -0.5, 0.84), "navy", "Y", 16)
    S.cyl("drumface", 0.21, 0.03, (-0.12, -0.66, 0.84), "chrome2", "Y", 16, nocast=True)
    sx = -0.12 + 0.205 * math.cos(a)
    sz = 0.84 + 0.205 * math.sin(a)
    S.bb("drumstripe", sx - 0.03, sx + 0.03, -0.6, -0.4, sz - 0.04, sz + 0.04, "orange", 0.0, nocast=True)
    S.bb("pen", 0.08, 0.38, -0.41, -0.37, 0.76 + 0.03 * math.sin(a), 0.8 + 0.03 * math.sin(a), "copper", 0.0, nocast=True)


def g_top(S, dmg, i):
    S.sphere("splamp", 0.1, (0, 0, 2.06), "lamp" if i % 2 == 0 else "lamp_off")   # blinking lamp on top of the spike


def g_whip(S, dmg, i):
    if dmg:
        K.beam(S, "whip", (0.34, 0.22, 1.1), (0.62, 0.3, 1.5), 0.04, "chrome2")
        S.sphere("whipknob", 0.05, (0.66, 0.31, 1.52), "dark")
    else:
        K.post(S, "whip", 0.34, 0.22, 1.1, 1.72, 0.05, "chrome")
        S.sphere("whipknob", 0.06, (0.34, 0.22, 1.76), "lamp" if i % 2 == 0 else "lamp_off")
    for k, a in enumerate(PUCK_ANG):                             # copper pucks; the ring lights in turn, three frames of eight
        r = math.radians(a)
        lit = (not dmg) and ((i * 3) // 8 == k)
        S.cyl(f"puck{k}", 0.28, 0.196, (PUCK_R * math.cos(r), PUCK_R * math.sin(r), 0.2), "orange" if lit else "copper", verts=14)


GROUPS = [g_ground, g_spike, g_box, g_drum, g_whip, g_top]


def site(S):
    K.stakes_site(S, 1.3, 1.3)


def build(S, state, i, n):
    K.stage_driver(S, state, i, n, GROUPS, site)
