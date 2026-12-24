"""Authority Shore Battery: one long naval rifle in a round gun-house inside a half-open concrete ring (2x2 cells). Original design.

A low olive-steel gun-house on a khaki concrete ring; the ring runs round the north, west and south and stops at the
south-east, where a heavy sloped shield sits on the gun-house and one long rifle barrel with a muzzle brake points out over the
open side. House colour: a broad band round the gun-house and the roof panel of the control hut.  The hut is a small slit-windowed
box in the north-west corner, outside the ring; a spool of thick black hydrophone cable lies in the north-east and runs off the pad
edge; a short pole with a blinking lamp stands in the south-west.  Idle loop (8 frames, seamless): the lamp blinks, period 4 frames.
Damage is structural only (D-069): the barrel droops, one ring section is blown off and another lies tilted, the hut roof is half
fallen in, the shield is torn; fire / smoke are FX anchors.  Unlike the flak emplacement (sandbags, raised twin guns) and the gun
turret (rotating head), the gun here is fixed, single and horizontal.
Contract: see auth_refinery.py; build-site helpers come from auth_conyard.py (as auth_seismograph.py does).
Units: 3.4 per cell, x east, y NORTH, z up, footprint centred on (0, 0): x, y in [-3.4, 3.4].
"""
import importlib.util
import math
import os

_HERE = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("structlib_auth_conyard", os.path.join(_HERE, "auth_conyard.py"))
L = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(L)
R = L.R

ID = "auth_shore_battery"
TITLE = "Shore Battery"
FOOTPRINT = (2, 2)
CANVAS = (128, 156)
ORIGIN = (0, 28)
DOCK = (0, 0)
CAP_MATERIAL = "concrete2"
STATES = [("idle", 8, 2), ("damaged", 8, 2), ("build", 8, 5)]     # 8-frame loops at tpf 2 (0.4 s a frame)
MATERIALS = dict(L.MATERIALS)
MATERIALS.update({
    "khaki": ("#A59F6E", dict(rough=0.95)),        # khaki concrete (the ring, the hut)
    "khaki2": ("#857F55", dict(rough=0.95)),       # darker khaki for the plinth
    "barrel": ("#41453B", dict(rough=0.35, metal=0.6)),   # gunmetal rifle barrel
})
SOOT_SKIN = dict(L.SOOT_SKIN)
SOOT_SKIN.update({"khaki": "concrete2_s", "khaki2": "concrete2_s", "barrel": "dark"})
PRIMER_SKIN = dict(L.PRIMER_SKIN)
PRIMER_SKIN.update({"khaki": "raw", "khaki2": "raw", "barrel": "primer"})

RING_R = 2.25          # ring centre-line radius (ground units); the ring covers 0..270 deg, open from 270 to 360 (the south-east)
HUT_TOP = 1.3
ROT_SE = None          # set per frame from S.YS (Blender-space angle of the ground south-east direction)
D = math.sqrt(0.5)


def se_angle(YS):
    """Blender-space angle (deg) of the ground south-east direction: the y axis is stretched by YS in placement, so a
    rotated part must use the stretched direction to point at the same ground bearing as its placed centre."""
    return math.degrees(math.atan2(-D * YS, D))


def finished(S, i, dmg, mode):
    idle = mode == "idle"
    if dmg:
        S.skin.update(SOOT_SKIN)
    YS = S.YS
    aSE = se_angle(YS)

    def P(x, y, z=0.0):      # ground point -> location for a part placed with stretch=False (rotated boxes)
        return (x, y * YS, z)

    # ---- pad, lip and hazard stripes
    S.bb("pad", -3.3, 3.3, -3.3, 3.3, 0.0, 0.14, "pad", 0.02)
    S.bb("padlip", -3.3, 3.3, -3.3, -3.2, 0.14, 0.2, "khaki", 0.0)
    for k in range(12):
        S.bb(f"haz{k}", -3.2 + k * 0.5, -3.2 + (k + 1) * 0.5, -3.18, -2.86, 0.14, 0.2, "yellow" if k % 2 == 0 else "dark", 0.0)
    # ---- the concrete ring: 18 tangential sections from 0 to 270 deg (the gap is the south-east quadrant)
    for k in range(18):
        if dmg and k == 9:
            continue                                  # section blown off
        phi = math.radians(7.5 + 15 * k)
        cx, cy = RING_R * math.cos(phi), RING_R * math.sin(phi)
        rot = math.degrees(math.atan2(math.cos(phi) * YS, -math.sin(phi)))   # tangent direction, Blender space
        if dmg and k == 10:           # the neighbour section, tipped off its seat
            S.box(f"ring{k}", (0.7, 0.6, 0.34), P(cx + 0.1, cy - 0.1, 0.26), "khaki", 0.03, rot=(16, 0, rot), stretch=False)
        else:
            S.box(f"ring{k}", (0.7, 0.6, 0.34), P(cx, cy, 0.14 + 0.17), "khaki", 0.03, rot=(0, 0, rot), stretch=False)
    # ---- gun-house: plinth, olive-steel drum, house band round the waist, steel roof
    S.cyl("ghplinth", 1.14, 0.14, (0, 0, 0.21), "khaki2", "Z", 28)
    S.cyl("gh", 1.0, 0.86, (0, 0, 0.57), "hull", "Z", 28)
    S.cyl("ghband", 1.03, 0.2, (0, 0, 0.5), "house", "Z", 28)
    S.cyl("ghroof", 0.9, 0.07, (0, 0, 1.035), "steel", "Z", 28)
    if dmg:
        R.scorch(S, "scG", -0.35, -0.9, 0.45, 0.7, 0.45, 0.03, plane="S")
    # ---- heavy sloped shield on the south-east face and the rifle barrel through it
    if dmg:
        S.box("shield", (0.24, 1.1, 0.62), P(1.2 * D, -1.2 * D, 0.62), "hull", 0.03, rot=(0, -12, aSE), stretch=False)
        S.box("gash", (0.1, 0.5, 0.26), P(1.36 * D, -1.36 * D, 0.8), "dark", 0.0, rot=(0, -12, aSE), stretch=False, nocast=True)
        S.cone("barrel", 0.16, 0.15, 2.4, (1.75 * D, -1.75 * D, 0.6), "barrel", verts=12, rot=(0, 90 + 16, aSE), nocast=False)
    else:
        S.box("shield", (0.3, 1.8, 0.96), P(1.2 * D, -1.2 * D, 0.72), "hull", 0.03, rot=(0, -12, aSE), stretch=False)
        S.box("shieldhouse", (0.05, 1.3, 0.6), P(1.355 * D, -1.355 * D, 0.74), "house", 0.0, rot=(0, -12, aSE), stretch=False)
        S.cone("collar", 0.22, 0.22, 0.18, (1.95 * D, -1.95 * D, 0.72), "steel", verts=12, rot=(0, 90, aSE), nocast=False)
        S.cone("barrel", 0.16, 0.15, 2.7, (1.95 * D, -1.95 * D, 0.72), "barrel", verts=12, rot=(0, 90, aSE), nocast=False)
        S.cone("muzzle", 0.24, 0.24, 0.4, (3.2 * D, -3.2 * D, 0.72), "steel", verts=12, rot=(0, 90, aSE), nocast=False)
    # ---- control hut, north-west corner outside the ring: khaki box, slit windows, olive roof, house roof panel
    S.bb("hut", -3.1, -2.0, 1.9, 3.1, 0.14, HUT_TOP, "khaki", 0.04)
    for k, wx in enumerate((-2.8, -2.4)):
        S.bb(f"wf{k}", wx - 0.07, wx + 0.07, 1.87, 1.93, 0.85, 1.15, "dark", 0.0)
        S.bb(f"win{k}", wx - 0.05, wx + 0.05, 1.84, 1.87, 0.9, 1.1, "amber" if (idle and not dmg) else "amber_dim", 0.0, nocast=True)
    if not dmg:
        S.bb("roof", -3.2, -1.9, 1.8, 3.2, HUT_TOP, HUT_TOP + 0.2, "roof", 0.04)
        S.bb("roofhouse", -2.95, -2.15, 2.1, 2.9, HUT_TOP + 0.2, HUT_TOP + 0.24, "house", 0.0)
        for k in range(5):        # detail: rivet row along the hut's south edge
            S.cyl(f"hrv{k}", 0.03, 0.04, (-2.9 + k * 0.2, 1.93, 0.46), "steel", "Y", 6, nocast=True, stretch=False)
    else:
        S.bb("roofW", -3.2, -2.5, 1.8, 3.2, HUT_TOP, HUT_TOP + 0.16, "roof", 0.04)
        S.bb("pit", -2.5, -2.0, 2.0, 3.0, HUT_TOP - 0.25, HUT_TOP - 0.15, "dark", 0.0)
        S.box("roofF", (0.9, 0.9, 0.12), P(-1.45, 2.5, 0.3), "roof", 0.03, rot=(0, 0, 20), stretch=False)
        R.scorch(S, "scH", -2.7, 1.86, 0.4, 1.0, 0.7, 0.03, plane="S")
    # ---- hydrophone spool on the north-east pad, cable off the east edge
    S.cyl("spool", 0.42, 0.74, (2.65, 1.3, 0.56), "steel", axis="X", verts=18)
    S.cyl("spoolfl0", 0.5, 0.06, (2.28, 1.3, 0.56), "dark", axis="X", verts=18)
    S.cyl("spoolfl1", 0.5, 0.06, (3.02, 1.3, 0.56), "dark", axis="X", verts=18)
    L.beam(S, "cable", (2.65, 1.3, 0.5), (3.2, 0.5, 0.16), 0.1, "dark")
    L.beam(S, "cable", (3.2, 0.5, 0.16), (3.3, -1.0, 0.16), 0.1, "dark")
    # ---- short pole with a lamp, south-west, outside the ring
    L.post(S, "pole", -3.05, -1.3, 0.14, 2.45, 0.1, "steel")
    S.bb("lamp", -3.16, -2.94, -1.42, -1.18, 2.45, 2.62, "amber" if (idle and i % 4 < 2 and not dmg) else "amber_dim", 0.02)


def _a(x, y, z):
    return L.anchor(FOOTPRINT, ORIGIN, x, y, z)


FX = [
    dict(state="damaged", kind="fire_large", x=_a(-0.3, 0.4, 1.1)[0], y=_a(-0.3, 0.4, 1.1)[1], phase=0),
    dict(state="damaged", kind="fire_small", x=_a(-2.25, 2.4, 1.2)[0], y=_a(-2.25, 2.4, 1.2)[1], phase=4),
    dict(state="damaged", kind="smoke_plume", x=_a(-0.3, 0.4, 1.2)[0], y=_a(-0.3, 0.4, 1.2)[1], phase=0),
    dict(state="damaged", kind="smoke_plume", x=_a(-2.25, 2.4, 1.3)[0], y=_a(-2.25, 2.4, 1.3)[1], phase=5),
]


def _clutter(S, i):
    if i <= 1:
        S.bb("crate", 2.3, 3.1, -2.9, -2.1, 0.14, 0.8, "crate", 0.03)
    if i <= 2:
        for z in (0.3, 0.65):
            S.cyl("lpipe", 0.14, 2.2, (-1.2, -3.0, z), "steel", axis="X", verts=10)
        S.cyl("barrel", 0.3, 0.7, (3.0, 0.2, 0.5), "rust", verts=12)
    S.bb("planks", 0.9, 2.5, 2.6, 3.0, 0.14, 0.5, "timber", 0.0)
    S.bb("cabin", -3.2, -2.3, -3.0, -2.2, 0.14, 1.1, "primer", 0.03)


def _left(S):
    S.bb("planks", -2.0, -0.8, -3.0, -2.7, 0.14, 0.3, "timber", 0.0)
    S.bb("crate", 2.3, 3.1, -2.9, -2.2, 0.14, 0.8, "crate", 0.03)
    L.spark(S, 0.0, 1.0, 1.5, 3, 6)


SPEC = dict(
    pad=(-3.3, 3.3, -3.3, 3.3), env=(-3.2, 2.6, -2.6, 3.3), H=HUT_TOP, boxes=[(-3.1, -2.0, 1.9, 3.1)],
    rings=[(0.0, 0.0, 1.1), (0.0, 0.0, RING_R)], clips=(0.8, 1.2),
    scaf=[(-2.95, -2.3, -2.9, -2.4), (1.2, 2.1, 2.0, 2.8)],
    derrick=(2.6, -2.2, 2.5, (1.2, -1.4, 2.2)), sparks=[(-2.0, -0.5, 1.7), (0.0, 1.2, 1.8), (-1.0, 2.8, 1.8)],
    hide=("win", "lamp"), clutter=_clutter, left=_left)


def build(S, state, i, n):
    L.stages(S, state, i, SPEC, finished)
