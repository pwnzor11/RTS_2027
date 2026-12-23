"""Left Behind Pike Crew: a shaped charge on a long pole (close-range anti-armour).  Original design (session 70, M21).
Same contract/states as dir_conscript.py (see lb_parts.py).

Teal wrap coat with a pale canvas shoulder wrap and a stubby hood, goggles and the filter-tin respirator, a house-colour scarf, a
scrap-plate breast shield and a roll of spare charges on the back.  Both hands carry a pole longer than the man with a fat
hazard-banded charge at the tip; it is couched low on the walk and driven forward in the fire frames.
Silhouette at 1x: one long diagonal line with a bright lump at its end; nobody else in the faction carries a pole.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lb_parts as LP

SCALE = 1.25
ID = "lb_pike_crew"
TITLE = "Left Behind Pike Crew"
CANVAS, ORIGIN, STATES, DIE_FACING = LP.CANVAS, LP.ORIGIN, LP.STATES, LP.DIE_FACING
PALETTE, MATERIALS, EMIT_STRENGTH = LP.PALETTE, LP.MATERIALS, LP.EMIT_STRENGTH
pose = LP.make_pose(lean=14.0, stride=0.29, hold=((0.17, 0.10, 0.12), 26.0, 14.0), fire=((0.15, 0.14, 0.20), 12.0, 2.0),
                    fire2=((0.13, 0.30, 0.22), 10.0, 2.0), flash=False, fire_lean=20.0)


def extra(S, U, up, R):
    S.box((0.28, 0.04, 0.24), (0, 0.235, 0.20), "ashA", U, bevel=0.01)                   # scrap breast shield
    S.box((0.24, 0.02, 0.04), (0, 0.26, 0.27), "rust", U, bevel=0)
    S.box((0.10, 0.08, 0.12), (-0.22, 0.05, -0.06), "wrapB", U)


def pack(S, U, R):
    S.box((0.26, 0.10, 0.22), (0.0, -0.24, 0.10), "wrapC", U)
    for i, z in enumerate((0.26, 0.38)):
        S.cyl(0.065, 0.30, (0.0, -0.30, z), "rust" if i else "hazard", "X", U, verts=8)      # spare charges


def weapon(S, GM, p, R):
    S.cyl(0.024, 1.02, (0, 0.16, 0), "wood", "Y", GM, verts=6)                            # pole
    S.cyl(0.034, 0.08, (0, -0.02, 0), "rope", "Y", GM, verts=6)
    S.cyl(0.034, 0.08, (0, 0.34, 0), "rope", "Y", GM, verts=6)
    S.cyl(0.085, 0.20, (0, 0.70, 0), "rust", "Y", GM, verts=10)                           # charge
    S.cyl(0.092, 0.06, (0, 0.69, 0), "hazard", "Y", GM, verts=10)
    S.cyl(0.085, 0.10, (0, 0.85, 0), "bone", "Y", GM, verts=10, r2=0.03)                   # cone


SPEC = dict(house_boost=True, panel=((0.18, 0.03, 0.12), (0.0, -0.305, 0.10)), shoulder=(0.19, 0.02, 0.36), grips=((0, -0.03, 0.0), (0, 0.32, 0.0)), bulk=1.0,
            coat=("teal", "wrapD", "ashB", "wrapF"), hem_z=-0.22, cape="wrapF", scarf="house",
            hood=("wrapF", 0.10, 0.06), extra=extra, pack=pack, weapon=weapon, sleeves=("wrapD", "wrapF", "rope"))


def build(S, p):
    LP.build_figure(S, p, SPEC)
