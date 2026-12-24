"""Left Behind Dowser Mast (1x1): detector post that dowses for burrowing machines and submarines.  Original design.

A leaning-proof timber-and-lattice tripod (three wooden legs on feet blocks, steel lattice rings and diagonals) over a small
scrap-plate pad with a ring of eight tin cans set in the ground as resonators.  From the crown at the top hangs a heavy bronze
plumb-bob on a chain; it swings in the idle loop just above the can ring.  Two long copper dowsing rods stick out sideways from the
crown, each ending in a two-tined fork (a Y in silhouette).  A house-colour cloth pennant flies from a short pole on the crown and a
house-colour band runs along the pad; one small lamp on the crown blinks.  It reads as a tripod with forked rods and a hanging
bob, unlike lb_lookout (tall lattice mast with a dish).
Idle loop (8 frames, seamless): the bob swings on sin(2 pi i / 8), the pennant flutters on the same phase, the lamp blinks.
Damage (structural only, D-069): one back leg broken (stub plus the fallen top), the right rod bent down, the bob on the ground.
Fire / smoke are FX anchors only.
Contract: see auth_refinery.py.  Units: 3.4 per cell, footprint centred on (0, 0): x, y in [-1.7, 1.7].
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lb_common as K

ID = "lb_dowser_mast"
TITLE = "Left Behind Dowser Mast"
FOOTPRINT = (1, 1)
CANVAS = (72, 112)          # 4 px wider than the 1x1 footprint on each side: the copper fork tips reach about 1.6 units out
ORIGIN = (4, 48)
DOCK = (0, 1)
CAP_MATERIAL = "dust"
PALETTE = K.PALETTE
MATERIALS = dict(K.MATERIALS, copper=("#B5672F", dict(rough=0.4, metal=0.4)), bronze=("#C49A4A", dict(rough=0.4, metal=0.4)))
STATES = [("idle", 8, 2), ("damaged", 8, 2), ("build", 8, 5)]  # 8-frame loops at tpf 2, like lb_flak_net
FX = [
    K.fx(FOOTPRINT, ORIGIN, "damaged", "fire_small", 0.0, 0.7, 1.3, 0),
    K.fx(FOOTPRINT, ORIGIN, "damaged", "smoke_plume", 0.0, 0.0, 3.1, 3),
]

LEG_R = 1.15       # feet radius on the pad
LEG_TOP = 2.85     # crown underside: legs converge here
PIVOT = (0.0, 0.0, LEG_TOP)
CHAIN_L = 1.8      # chain length from the pivot to the bob's attachment point
SWING = 0.22       # idle swing amplitude, radians
CAN_R = 0.7        # tin-can ring radius
RING_Z = (0.85, 1.6, 2.3)   # lattice ring heights


def leg_foot(k):
    a = math.radians(90 + 120 * k)      # leg 0 at the back (north), legs 1 and 2 at the front
    return LEG_R * math.cos(a), LEG_R * math.sin(a)


def leg_pt(k, z):
    """Point on leg k at height z (straight line from its foot to the crown)."""
    t = (z - 0.12) / (LEG_TOP - 0.12)
    fx, fy = leg_foot(k)
    return (fx * (1 - t), fy * (1 - t), z)


def g_base(S, dmg, i):
    S.bb("pad", -1.62, 1.62, -1.62, 1.62, 0.0, 0.1, "dust", 0.03)
    # scrap-plate pad: four sheets of junk on the dust
    S.bb("plateA", -1.52, -0.75, -1.2, -0.78, 0.1, 0.15, "ash2", 0.02)
    S.bb("plateB", 0.7, 1.5, -1.2, -0.7, 0.1, 0.14, "rust", 0.02)
    S.bb("plateC", -1.5, -0.9, 0.7, 1.5, 0.1, 0.14, "ash", 0.02)
    S.bb("plateD", 0.75, 1.5, 0.6, 1.45, 0.1, 0.13, "ash2", 0.02)
    # ring of tin-can resonators set in the ground
    for k in range(8):
        a = math.radians(k * 45 + 22.5)
        x, y = CAN_R * math.cos(a), CAN_R * math.sin(a)
        S.cyl(f"can{k}", 0.13, 0.12, (x, y, 0.16), ("ash", "rust", "ash2")[k % 3], verts=10)
        S.cyl(f"canrim{k}", 0.135, 0.02, (x, y, 0.23), "steel", verts=10, nocast=True)
    # team-colour band along the front edge of the pad
    S.bb("padband", -1.2, 1.2, -1.52, -1.38, 0.1, 0.12, "house", 0.0, nocast=True)


def g_legs(S, dmg, i):
    for k in range(3):
        fx, fy = leg_foot(k)
        S.bb(f"foot{k}", fx - 0.12, fx + 0.12, fy - 0.12, fy + 0.12, 0.1, 0.16, "ash2", 0.02)
        if dmg and k == 0:
            brk = leg_pt(0, 1.25)
            K.beam(S, "leg0", (fx, fy, 0.14), brk, 0.12, "wood")                   # lower stub, splintered
            K.beam(S, "leg0fall", brk, (0.7, 0.3, 0.14), 0.12, "wood")             # fallen top lying on the pad
        else:
            K.beam(S, f"leg{k}", (fx, fy, 0.14), PIVOT, 0.12, "wood")
    # steel lattice: horizontal rings and diagonals between the legs
    for zi, z in enumerate(RING_Z):
        for k in range(3):
            k2 = (k + 1) % 3
            if dmg and z > 1.2 and 0 in (k, k2):
                continue
            K.beam(S, f"ring{zi}_{k}", leg_pt(k, z), leg_pt(k2, z), 0.05, "steel", nocast=True)
    zs = (0.12,) + RING_Z + (LEG_TOP - 0.05,)
    for k in range(3):
        k2 = (k + 1) % 3
        for zi in range(len(zs) - 1):
            if dmg and (k == 0 or k2 == 0) and zs[zi + 1] > 1.2:
                continue
            K.beam(S, f"diag{k}_{zi}", leg_pt(k, zs[zi]), leg_pt(k2, zs[zi + 1]), 0.045, "steel", nocast=True)


def g_head(S, dmg, i):
    S.bb("crown", -0.2, 0.2, -0.2, 0.2, LEG_TOP, LEG_TOP + 0.2, "ash2", 0.03)
    S.cyl("rodhub", 0.11, 0.1, (0.0, 0.0, LEG_TOP + 0.25), "copper", verts=10)
    # two copper dowsing rods out sideways from the crown, each forked at its tip (a Y in silhouette)
    for s in (-1, 1):
        if dmg and s == 1:
            tip = (1.42, 0.0, 2.7)
            K.beam(S, "rodR0", (0.15, 0.0, 3.08), (0.95, 0.0, 3.2), 0.07, "copper")
            K.beam(S, "rodR1", (0.95, 0.0, 3.2), tip, 0.07, "copper")
        else:
            tip = (s * 1.45, 0.0, 3.72)
            K.beam(S, f"rod{s}", (s * 0.15, 0.0, 3.08), tip, 0.07, "copper")
        K.beam(S, f"tine{s}a", tip, (tip[0] + s * 0.17, 0.0, tip[2] + 0.22), 0.05, "copper")
        K.beam(S, f"tine{s}b", tip, (tip[0] + s * 0.17, 0.0, tip[2] - 0.22), 0.05, "copper")
    # cloth pennant on a short pole behind the crown (house colour)
    S.bb("pennantpole", -0.025, 0.025, 0.27, 0.33, LEG_TOP + 0.2, 3.9, "wood", 0.0)
    if dmg:
        S.box("pennant", (0.3, 0.04, 0.22), (0.2, 0.3, 3.7), "house", 0.0, rot=(0, 0, -12), stretch=True)
    else:
        ph = 2 * math.pi * i / 8
        S.box("pennant", (0.5, 0.04, 0.3), (0.28, 0.3, 3.6 + 0.03 * math.cos(ph)), "house", 0.0,
              rot=(0, 0, 7 * math.sin(ph)), stretch=True)
    # the one small lamp on the crown: blinks in the idle loop
    S.sphere("lamp", 0.12, (0.0, -0.27, 2.97), "lamp" if (i % 2 == 0 and not dmg) else "lamp_off", nocast=True)


def g_bob(S, dmg, i):
    if dmg:
        bc = (0.85, -0.2, 0.33)     # bob fallen on the pad
        K.beam(S, "chain", PIVOT, (bc[0] - 0.1, bc[1], bc[2] + 0.2), 0.06, "steel", nocast=True)
        S.sphere("bobbody", 0.26, bc, "bronze", squash=1.0, nocast=False)
        S.cone("bobtip", 0.05, 0.24, 0.32, (bc[0] + 0.33, bc[1], bc[2]), "bronze", verts=10, nocast=False, rot=(0, -90, 0))
        return
    th = SWING * math.sin(2 * math.pi * i / 8)
    ax, az = CHAIN_L * math.sin(th), LEG_TOP - CHAIN_L * math.cos(th)
    K.beam(S, "chain", PIVOT, (ax, 0.0, az), 0.06, "steel", nocast=True)
    bodyz = az - 0.3
    S.sphere("bobbody", 0.26, (ax, 0.0, bodyz), "bronze", squash=1.25, nocast=False)
    S.cone("bobtip", 0.05, 0.24, 0.32, (ax, 0.0, bodyz - 0.45), "bronze", verts=10, nocast=False)


GROUPS = [g_base, g_legs, g_head, g_bob]


def site(S):
    S.bb("pad", -1.62, 1.62, -1.62, 1.62, 0.0, 0.1, "dust", 0.03)
    for sx, sy in ((-1.4, -1.4), (1.4, -1.4), (-1.4, 1.4), (1.4, 1.4)):
        K.post(S, "stake", sx, sy, 0.1, 0.9, 0.1, "wood")
    K.beam(S, "legl0", (-0.4, -0.9, 0.14), (0.6, -0.9, 0.14), 0.12, "wood")      # timber laid out for the build
    K.beam(S, "legl1", (-0.4, -0.65, 0.14), (0.6, -0.65, 0.14), 0.12, "wood")
    S.cyl("roll", 0.28, 1.2, (0.0, 0.8, 0.4), "rope", axis="X", verts=10)
    S.cyl("can_s", 0.13, 0.12, (-0.9, 0.5, 0.16), "ash", verts=10)


def dmg_extra(S, i):
    S.bb("debris", 0.5, 0.95, -1.0, -0.6, 0.1, 0.2, "ash2", 0.03)


def build(S, state, i, n):
    K.stage_driver(S, state, i, n, GROUPS, site, dmg_extra)
