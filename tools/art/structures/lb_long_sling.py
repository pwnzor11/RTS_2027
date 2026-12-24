"""Left Behind Long Sling Rig (2x2): a siege catapult-gun on a junk wagon.  Original design.

A wagon of bus-panel timber stands on four splayed outrigger legs over a dust pad, its wheels down and its chassis lifted clear.
In the centre of the wagon an A-frame pivot carries a steel cross-axle on a row of fat coil springs from truck suspensions.  From
the axle a very long timber throwing arm (about 10 units, a thick timber beam with lattice steel straps, cross braces and a wide
house-colour band) rises at roughly 50 degrees towards the south-east and leaves the footprint at the top.  At its tip a sling
cradle of cable holds a large wrapped boulder.  A winch drum with a crank sits at the west side; one big house-colour tarpaulin
covers the east half of the deck.  A pile of wrapped stones lies beside the wagon on the west side; a cloth pennant flies from a
pole at the rear.
Idle loop (8 frames, seamless): the crank turns a full turn (45 deg per frame, the spoke is 180-degree symmetric), the arm creeps
up and down by 2 degrees on sin(2 pi i / 8), the sling and boulder follow it, the pennant flaps on the same phase.
Damage (structural only, D-069): the arm snapped at mid-length and its outer piece lies on the pad with the boulder, one outrigger
leg broken, the winch crank gone, the deck scorched; fire / smoke are FX anchors only.
Contract: see auth_refinery.py.  Units: 3.4 per cell, footprint centred on (0, 0): x, y in [-3.4, 3.4].
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lb_common as K

ID = "lb_long_sling"
TITLE = "Left Behind Long Sling Rig"
FOOTPRINT = (2, 2)
CANVAS = (208, 224)
ORIGIN = (40, 48)
DOCK = (0, 0)           # not a refinery: no dock (as auth_power)
CAP_MATERIAL = "dust"
PALETTE = K.PALETTE
MATERIALS = K.MATERIALS
STATES = [("idle", 8, 2), ("damaged", 8, 2), ("build", 8, 5)]  # S43: 8-frame loops at tpf 2 (owner choice)

PIVOT = (0.0, 0.0, 2.6)             # arm pivot on the cross-axle, centre of the wagon
ARM_LEN = 10.0                      # units, about twice the first version
ELEV = 50.0                         # degrees above the ground
AZ = (math.sqrt(0.5), -math.sqrt(0.5))      # south-east in game x, y (x east, y north)
PERP = (math.sqrt(0.5), math.sqrt(0.5))     # horizontal, across the arm
WX, WY = -1.1, -0.6                 # winch drum, west side of the deck
CORNERS = ((-1.5, -1.2), (1.5, -1.2), (-1.5, 1.2), (1.5, 1.2))
FEET = ((-2.8, -2.6), (2.8, -2.6), (-2.8, 2.6), (2.8, 2.6))
FX = [
    K.fx(FOOTPRINT, ORIGIN, "damaged", "fire_small", WX, WY, 2.1, 0),
    K.fx(FOOTPRINT, ORIGIN, "damaged", "smoke_plume", WX, WY, 2.7, 3),
    K.fx(FOOTPRINT, ORIGIN, "damaged", "fire_small", 2.6, -2.2, 1.4, 5),
]


def arm_pose(i, dmg):
    """Unit direction of the arm and its length.  Idle creeps the elevation by +-2 deg; damaged is the snapped piece."""
    if dmg:
        el, L = 17.0, 4.5
    else:
        el, L = ELEV + 2.0 * math.sin(2 * math.pi * i / 8), ARM_LEN
    e = math.radians(el)
    return (math.cos(e) * AZ[0], math.cos(e) * AZ[1], math.sin(e)), L


def arm_pt(d, L, t, off=0.0):
    return (PIVOT[0] + t * L * d[0] + off * PERP[0], PIVOT[1] + t * L * d[1] + off * PERP[1], PIVOT[2] + t * L * d[2])


def g_chassis(S, dmg, i):
    K.pad(S, 3.1, 3.0)
    S.bb("deck", -1.8, 1.8, -1.5, 1.2, 1.36, 1.5, "wood", 0.03)
    S.bb("railL", -1.8, -1.62, -1.5, 1.2, 1.5, 1.72, "ash2", 0.02)
    S.bb("railR", 1.62, 1.8, -1.5, 1.2, 1.5, 1.72, "ash2", 0.02)
    S.bb("tail", -1.8, 1.8, -1.56, -1.46, 1.5, 1.7, "hazard", 0.0, nocast=True)
    for k, (x, y) in enumerate(((-1.85, -0.9), (-1.85, 0.9), (1.85, -0.9), (1.85, 0.9))):
        K.wheel(S, f"w{k}", x, y, 0.66, 0.66, 0.35, "steel" if k % 2 == 0 else "rust")


def g_legs(S, dmg, i):
    for k, ((cx, cy), (fx, fy)) in enumerate(zip(CORNERS, FEET)):
        if dmg and k == 3:
            # outrigger 3 snapped: a stub on the corner and the lower piece lying on the pad
            K.beam(S, "legstub", (cx, cy, 1.4), (cx + 0.3 * (fx - cx), cy + 0.3 * (fy - cy), 1.0), 0.2, "rust2")
            K.beam(S, "legfall", (fx - 0.4, fy - 0.4, 0.1), (fx + 0.1, fy - 0.9, 0.1), 0.2, "rust2", nocast=True)
            continue
        K.beam(S, f"leg{k}", (cx, cy, 1.4), (fx, fy, 0.14), 0.2, "rust2")
        S.bb(f"foot{k}", fx - 0.22, fx + 0.22, fy - 0.22, fy + 0.22, 0.0, 0.12, "ash2", 0.02)


def g_mech(S, dmg, i):
    # A-frame pivot tower in the centre, a spring pack under the cross-axle
    K.beam(S, "afl", (-0.9, 0.0, 1.5), PIVOT, 0.18, "ash2")
    K.beam(S, "afr", (0.9, 0.0, 1.5), PIVOT, 0.18, "ash2")
    for k, yy in enumerate((-0.6, 0.0, 0.6)):
        for j, z in enumerate((1.6, 1.8, 2.0, 2.2)):
            S.cyl(f"coil{k}{j}", 0.2, 0.1, (0.0, yy, z), "steel" if j % 2 == 0 else "rust", verts=12)
    K.beam(S, "axle", (PIVOT[0], -0.95, PIVOT[2]), (PIVOT[0], 0.95, PIVOT[2]), 0.18, "steel")
    # winch drum on the west side
    K.drum(S, "winch", WX, WY, 1.5, m="ochre", band="rust2", h=0.5, r=0.32)
    if not dmg:
        a = math.radians(i * 45.0)      # 8 frames x 45 deg = one turn of the crank
        cx, cy = WX + 0.42 * math.cos(a), WY + 0.42 * math.sin(a)
        K.beam(S, "crank", (WX - 0.42 * math.cos(a), WY - 0.42 * math.sin(a), 2.14), (cx, cy, 2.14), 0.08, "steel", nocast=True)
        S.sphere("knob", 0.07, (cx, cy, 2.14), "rust")
    # one big house-colour tarpaulin over the east half of the deck
    S.bb("tarp", 0.2, 1.8, -1.2, 0.0, 1.5, 1.56, "house", 0.0)


def g_arm(S, dmg, i):
    d, L = arm_pose(i, dmg)
    K.beam(S, "arm", arm_pt(d, L, 0.0), arm_pt(d, L, 1.0), 0.35, "wood")
    for s, nm in ((0.26, "A"), (-0.26, "B")):
        K.beam(S, f"strap{nm}", arm_pt(d, L, 0.03, s), arm_pt(d, L, 0.97, s), 0.1, "steel", nocast=True)
    for k, t in enumerate((0.15, 0.3, 0.45, 0.6, 0.75, 0.9)):
        K.beam(S, f"brace{k}", arm_pt(d, L, t, -0.26), arm_pt(d, L, t, 0.26), 0.08, "rust2", nocast=True)
    K.beam(S, "armband", arm_pt(d, L, 0.38), arm_pt(d, L, 0.5), 0.42, "house")
    if dmg:
        return
    tip = arm_pt(d, L, 1.0)
    B = (tip[0], tip[1], tip[2] - 0.9)                      # the boulder hangs below the tip
    for s in (0.3, -0.3):
        K.beam(S, f"cord{'a' if s > 0 else 'b'}", tip, (B[0] + s * PERP[0], B[1] + s * PERP[1], B[2] + 0.5), 0.05, "rope", nocast=True)
    S.sphere("boulder", 0.75, B, "ash2")
    S.cyl("wrap", 0.77, 0.14, (B[0], B[1], B[2] + 0.16), "rope", axis="Z", verts=16)
    S.cyl("wrap2", 0.77, 0.14, (B[0], B[1], B[2] - 0.36), "rope", axis="Z", verts=16)


def g_extras(S, dmg, i):
    # wrapped stones beside the wagon on the west side
    for k, (x, y, r, m) in enumerate(((-2.5, -0.3, 0.28, "ash2"), (-2.25, 0.1, 0.24, "ash"), (-2.55, 0.25, 0.22, "ash2"))):
        S.sphere(f"stone{k}", r, (x, y, r), m)
        S.cyl(f"stonewrap{k}", r + 0.01, 0.06, (x, y, r), "rope", axis="Z", verts=12)
    K.flag(S, "pen", -1.6, 0.9, 3.5 if not dmg else 2.9, i / 2.0, w=0.8, h=0.5, dmg=dmg)


GROUPS = [g_chassis, g_legs, g_mech, g_arm, g_extras]


def site(S):
    K.stakes_site(S, 2.9, 2.8, sign=False)


def dmg_extra(S, i):
    S.bb("scorch", 0.2, 1.1, -0.9, 0.0, 1.5, 1.505, "char", 0.0, nocast=True)
    S.bb("rubble", 1.4, 2.6, -2.5, -1.8, 0.1, 0.25, "ash2", 0.04)
    S.sphere("boulderdown", 0.75, (2.6, -2.2, 0.75), "ash2")
    K.beam(S, "armfall", (1.3, -2.6, 0.12), (2.6, -3.1, 0.12), 0.3, "wood", nocast=True)


def build(S, state, i, n):
    K.stage_driver(S, state, i, n, GROUPS, site, dmg_extra)
