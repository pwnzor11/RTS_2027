"""Directorate Listening Gallery: half-buried acoustic listening chamber (2x2 cells).  Original design.

The read is a ROUND, LOW DOMED CHAMBER sunk into the pad: only the top half of a bone-grey concrete dome shows, on a rim collar,
with a broad house-coloured ring round its shoulder.  Out of the crown rise three huge brass ear-trumpet horns on steel stands,
each facing a different way (a big one to the north-east, a mid one to the south-east, a small one to the west), with dark mouths
and oxide rims.  A stair hatch housing sits on the south edge just west of centre, with a ramp trench and a hood, amber light in its mouth.
Thick cables run from the dome's flank into the ground, one small lamp blinks on the crown, bone / oxide hazard bar on the south edge.
Idle loop (8 frames): the big horn swings a little back and forth (14 degrees either side, one full loop), the lamp blinks.
No smoke is baked.  Damage is structural only (D-069): the big horn has snapped at its stand (the bell lies on the pad), the
hood end has fallen, scorch marks on the pad; fire / smoke are FX anchors.
Contract: see auth_refinery.py.  Units: 3.4 per cell, x east, y NORTH, z up, footprint centred on (0, 0): x, y in [-3.4, 3.4].
"""
import math
import os
import sys

_HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, _HERE)
import dir_struct_common as D

L = D.L
ID = "dir_listening_gallery"
TITLE = "Directorate Listening Gallery"
FOOTPRINT = (2, 2)
CANVAS = (128, 196)
ORIGIN = (0, 60)        # headroom for the tallest horn (about 2.6 units above the crown)
DOCK = (0, 2)
CAP_MATERIAL = D.CAP_MATERIAL
HOUSE2_MID = True
PALETTE = D.PALETTE
STATES = [("idle", 8, 2), ("damaged", 8, 2), ("build", 8, 5)]     # idle/damaged: 8-frame loops at tpf 2 (S43 fan)
MATERIALS = D.MATERIALS
SOOT_SKIN = D.SOOT_SKIN
PRIMER_SKIN = D.PRIMER_SKIN

PAD = (-3.3, 3.3, -3.3, 3.3)
TR = (-1.3, -0.1)                       # ramp trench (south edge, just west of centre)
TR_YTOP, TR_BOT = -3.0, -0.6
FRONT = (-1.5, 0.0, -2.3, -1.6)         # stair hatch housing
HATCH_H = 1.0
CX, CY = 0.6, 0.8                       # dome centre
R = 1.95                                # dome radius on the ground
SQ = 0.7                                # dome height / radius (low dome)
ZC = 0.14                               # dome centre sits on the pad, so the lower half is buried
COLLAR = R + 0.16


def anchor(x, y, z):
    return L.anchor(FOOTPRINT, ORIGIN, x, y, z)


def dome_z(x, y):
    d = math.hypot(x - CX, y - CY) / R
    return ZC + SQ * R * math.sqrt(max(0.0, 1 - d * d))


def ell(S, name, r, h, loc, m, verts=32, nocast=False):
    """Round Z cylinder, widened on screen: the y axis carries S.YS (ground units), so the scale is applied after."""
    o = S.cyl(name, r, h, loc, m, "Z", verts, nocast=nocast)
    if o is not None:
        o.scale = (1.0, S.YS, 1.0)
    return o


def horn(S, name, hub, az, tilt, length, rmouth, m="earth"):
    """Ear trumpet from the hub: thin neck, flared bell, dark mouth, oxide rim.  az = yaw (deg), tilt = elevation (deg)."""
    ca, sa = math.cos(math.radians(az)), math.sin(math.radians(az))
    ct, st = math.cos(math.radians(tilt)), math.sin(math.radians(tilt))
    d = (ct * ca, ct * sa, st)
    rot = (0, 90 - tilt, az)
    hx, hy, hz = hub
    c = (hx + d[0] * length / 2, hy + d[1] * length / 2, hz + d[2] * length / 2)
    S.cone(name, 0.12, rmouth, length, c, m, verts=18, nocast=False, rot=rot)
    mx, my, mz = hx + d[0] * length, hy + d[1] * length, hz + d[2] * length
    S.cone(name + "rim", rmouth * 1.03, rmouth * 1.03, 0.12, (mx - d[0] * 0.05, my - d[1] * 0.05, mz - d[2] * 0.05), "brass", verts=18, nocast=False, rot=rot)
    S.cone(name + "mouth", rmouth * 0.84, rmouth * 0.84, 0.06, (mx + d[0] * 0.01, my + d[1] * 0.01, mz + d[2] * 0.01), "dark", verts=18, nocast=True, rot=rot)


def stand(S, name, hub, m="steel"):
    x, y, z = hub
    zd = dome_z(x, y)
    ell(S, name, 0.14, z - zd + 0.2, (x, y, (z + zd - 0.2) / 2), m, verts=12)
    ell(S, name + "pl", 0.34, 0.1, (x, y, zd + 0.02), "steel", verts=18)


def hub_ball(S, name, hub):
    o = S.sphere(name, 0.2, hub, "brass", nocast=False)
    if o is not None:
        o.scale = (1.0, S.YS, 1.0)


def crown_pts():
    """Hub points on the dome crown: big (NE), mid (SE), small (W)."""
    return (
        (CX - 0.45, CY + 0.45, dome_z(CX - 0.45, CY + 0.45)),
        (CX + 0.7, CY - 0.45, dome_z(CX + 0.7, CY - 0.45)),
        (CX - 0.75, CY - 0.35, dome_z(CX - 0.75, CY - 0.35)),
    )


def chamber(S, i, dmg):
    # half-buried dome: an ico sphere centred on the pad, scaled flat, so only the top half shows
    o = S.sphere("dome", R, (CX, CY, ZC), "concrete", squash=SQ)
    if o is not None:
        o.scale = (1.0, S.YS, SQ)
    ell(S, "rim", COLLAR, 0.26, (CX, CY, ZC + 0.04), "concrete2", verts=40)
    ell(S, "rimcap", COLLAR + 0.05, 0.06, (CX, CY, ZC + 0.3), "concrete", verts=40)
    # house ring round the shoulder of the dome
    ell(S, "gband", R * 0.99, 0.26, (CX, CY, 0.44), "house", verts=40)
    ell(S, "gbandedge", R * 0.99 + 0.03, 0.05, (CX, CY, 0.44), "oxide", verts=40)
    # cables into the ground from the flank
    L.beam(S, "cabA", (CX + 1.5, CY - 1.0, 0.5), (CX + 2.2, CY - 2.0, 0.14), 0.1, "dark")
    L.beam(S, "cabB", (CX + 1.6, CY - 0.6, 0.45), (CX + 2.6, CY - 1.1, 0.14), 0.08, "dark")
    # crown lamp, blinks
    lx, ly = CX - 0.25, CY + 0.1
    lz = dome_z(lx, ly)
    S.cyl("lampstem", 0.06, 0.22, (lx, ly, lz + 0.1), "steel", verts=8)
    o = S.sphere("blink", 0.16, (lx, ly, lz + 0.3), "redglow" if i % 2 == 0 else "oxide2")
    if o is not None:
        o.scale = (1.0, S.YS, 1.0)


def horns(S, i, dmg):
    p1, p2, p3 = crown_pts()
    if dmg:
        # the big horn has snapped at its stand: a short neck stub stays, the bell lies on the pad
        stand(S, "standD", p1)
        S.cone("hornDstub", 0.12, 0.2, 0.45, (p1[0] + 0.1, p1[1] + 0.05, p1[2] + 0.22), "brass", verts=12, nocast=False, rot=(20, 10, 0))
        S.cone("hornDlying", 0.5, 0.78, 1.5, (2.2, -0.1, 0.9), "brass", verts=18, nocast=False, rot=(0, 90, 200))
        S.cone("hornDlyingrim", 0.8, 0.8, 0.1, (2.2 - 0.67, -0.1 - 0.13, 0.9), "bone", verts=18, nocast=False, rot=(0, 90, 200))
    else:
        sw = 14.0 * math.sin(2 * math.pi * i / 8)           # one full back-and-forth swing per 8-frame loop
        stand(S, "standA", p1)
        hub_ball(S, "hubA", (p1[0], p1[1], p1[2] + 0.1))
        horn(S, "hornA", (p1[0], p1[1], p1[2] + 0.1), 40 + sw, 32, 2.1, 0.78)
        # panel on the big horn's stand, facing south
        S.bb("spanel", p1[0] - 0.36, p1[0] + 0.36, p1[1] - 0.3, p1[1] - 0.22, p1[2] - 0.5, p1[2] + 0.1, "house", 0.0)
        stand(S, "standB", p2)
        hub_ball(S, "hubB", (p2[0], p2[1], p2[2] + 0.1))
        horn(S, "hornB", (p2[0], p2[1], p2[2] + 0.1), -35, 45, 1.5, 0.5)
        stand(S, "standC", p3)
        hub_ball(S, "hubC", (p3[0], p3[1], p3[2] + 0.1))
        horn(S, "hornC", (p3[0], p3[1], p3[2] + 0.1), 200, 18, 1.1, 0.36)


def finished(S, i, dmg, mode):
    if dmg:
        S.skin.update(D.SOOT_SKIN)
    fx0, fx1, fy0, fy1 = FRONT
    ydoor = fy0 + 0.02
    D.pad_with_trench(S, PAD, TR, TR_YTOP, ydoor)
    D.hazard_bar(S, -3.3, 3.3, -3.28, -3.0, 0.55)
    D.ramp_entrance(S, TR, TR_YTOP, ydoor, TR_BOT, dmg, mouth_top=1.0, nst=4)
    S.bb("hatch", fx0, fx1, fy0, fy1, 0.14, HATCH_H, "concrete", 0.05)
    S.bb("hplinth", fx0 - 0.1, fx1 + 0.1, fy0 - 0.1, fy1 + 0.1, 0.14, 0.4, "concrete2", 0.04)
    S.bb("hroof", fx0 - 0.1, fx1 + 0.15, fy0 - 0.2, fy1 + 0.05, HATCH_H, HATCH_H + 0.16, "roof", 0.05)
    D.hood(S, TR[0] - 0.25, TR[1] + 0.25, ydoor - 1.0, ydoor - 0.1, dmg, z0=0.95, z1=1.15, band_z=(0.98, 1.12), collapse=0.7)
    chamber(S, i, dmg)
    horns(S, i, dmg)
    D.ash_drift(S, ((1.6, -2.6, 0.9), (-2.8, 1.8, 0.6)))
    if dmg:
        L.R.scorch(S, "scH", 1.2, -2.0, 1.4, 1.1, 0.5)
        L.R.scorch(S, "scM", -0.4, -2.6, 1.0, 0.8, 0.6)


def _clutter(S, i):
    if i <= 1:
        S.bb("crate", 2.4, 3.1, -2.8, -2.1, 0.14, 0.7, "crate", 0.03)
    if i <= 2:
        for z in (0.3, 0.6):
            S.cyl("lpipe", 0.13, 1.8, (1.0, -2.6, z), "steel", axis="X", verts=10)
        S.cyl("barrel", 0.28, 0.65, (-0.2, -2.5, 0.5), "rust", verts=12)
    S.bb("planks", 2.2, 3.2, -1.2, -0.6, 0.14, 0.4, "timber", 0.0)


def _left(S):
    S.bb("planks", 2.4, 3.0, -2.6, -2.0, 0.14, 0.3, "timber", 0.0)
    S.cyl("lpipe", 0.13, 1.6, (0.6, -2.6, 0.3), "steel", axis="X", verts=10)
    L.spark(S, 0.0, -1.0, 1.2, 3, 6)


FX = [
    dict(state="damaged", kind="fire_large", x=anchor(CX, CY, 1.2)[0], y=anchor(CX, CY, 1.2)[1], phase=0),
    dict(state="damaged", kind="fire_small", x=anchor(1.2, -2.0, 0.5)[0], y=anchor(1.2, -2.0, 0.5)[1], phase=4),
    dict(state="damaged", kind="fire_small", x=anchor(-0.6, -2.3, 0.6)[0], y=anchor(-0.6, -2.3, 0.6)[1], phase=2),
    dict(state="damaged", kind="smoke_plume", x=anchor(CX, CY, 1.4)[0], y=anchor(CX, CY, 1.4)[1], phase=0),
    dict(state="damaged", kind="smoke_plume", x=anchor(2.2, -0.1, 1.0)[0], y=anchor(2.2, -0.1, 1.0)[1], phase=5),
]

SPEC = dict(
    pad=PAD, env=(-3.1, 3.1, -2.8, 3.1), H=2.8,
    boxes=[(CX - COLLAR - 0.1, CX + COLLAR + 0.1, CY - COLLAR - 0.1, CY + COLLAR + 0.1)], rings=[(CX, CY, R)],
    clips=(1.2, 2.2), scaf=[(-3.1, -2.5, -3.1, -2.6), (0.2, 0.8, -3.1, -2.6)],
    derrick=(2.8, -2.4, 3.6, (1.9, -1.6, 3.8)), sparks=[(-1.0, -0.5, 1.8), (CX, CY, 2.0), (-1.0, 2.2, 1.6)],
    hide=D.HIDE_ANIM + ("horn", "hub", "stand", "blink", "lamp", "spanel", "gband"), clutter=_clutter, left=_left)


def build(S, state, i, n):
    L.stages(S, state, i, SPEC, finished)
