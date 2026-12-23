"""Expedition Lance Team: guided anti-tank missile infantry.  Original design (session 70, M21).  Same contract/states as exp_marine.py.

The Marine's navy fatigues and chrome helmet, with a long square white launch box carried on the shoulder, an orange nose cap,
a round copper aiming eye beside it and two spare missile boxes upright on the back.
Silhouette at 1x: a thick white bar over the shoulder, twice the thickness of any rifle.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import exp_parts as EP

SCALE = 1.25
ID = "exp_lance_team"
TITLE = "Expedition Lance Team"
CANVAS, ORIGIN, STATES, DIE_FACING = EP.CANVAS, EP.ORIGIN, EP.STATES, EP.DIE_FACING
PALETTE, MATERIALS, EMIT_STRENGTH = EP.PALETTE, EP.MATERIALS, EP.EMIT_STRENGTH
pose = EP.make_pose(lean=6.0, stride=0.26, hold=((0.24, 0.10, 0.50), 16.0, 4.0), fire=((0.23, 0.14, 0.50), 4.0, 2.0),
                    fire2=((0.23, 0.06, 0.52), 8.0, 2.0), fire_lean=4.0, bobamp=0.05)


def pack(S, U, R):
    S.box((0.30, 0.14, 0.30), (0, -0.24, 0.16), "navy3", U, bevel=0.02)
    for sx in (-1, 1):
        S.box((0.11, 0.11, 0.50), (sx * 0.08, -0.35, 0.26), "white", U, bevel=0.01)          # spare missile boxes
        S.box((0.115, 0.115, 0.05), (sx * 0.08, -0.35, 0.50), "orange", U, bevel=0)
    S.box((0.24, 0.03, 0.14), (0, -0.415, 0.16), "house", U, bevel=0)


def extra(S, U, up, R, p):
    S.cyl(EP.hs(0.05), EP.hs(0.12), EP.hp((0, 0.20, 0.43)), "chrome", "Y", U, verts=10)
    S.limb(up((-0.10, 0.12, 0.40)), up((-0.17, -0.10, 0.45)), 0.03, "rubber", bevel=0)


def weapon(S, GM, p, R):
    S.box((0.15, 0.74, 0.15), (0, 0.10, 0.05), "white", GM, bevel=0.01)                    # launch box
    S.box((0.16, 0.06, 0.16), (0, 0.12, 0.05), "navy2", GM, bevel=0)
    S.box((0.16, 0.09, 0.16), (0, 0.48, 0.05), "orange", GM, bevel=0)                       # nose cap
    S.box((0.17, 0.06, 0.17), (0, -0.27, 0.05), "chrome2", GM, bevel=0)                    # rear frame
    S.cyl(0.055, 0.16, (-0.12, 0.26, 0.07), "copper", "Y", GM, verts=10)                   # aiming eye
    S.box((0.05, 0.05, 0.13), (0, 0.10, -0.08), "dark", GM)                                # grip
    S.box((0.05, 0.05, 0.11), (0, 0.34, -0.07), "dark", GM)
    if p["flash"]:
        EP.flash_fx(S, GM, 0.53, (0.10, 0.26, 0.69), (0.12, 0.59), z=0.05)
        S.cyl(0.02, 0.30, (0, -0.50, 0.05), "flash", "Y", GM, verts=8, r2=0.11)             # backblast


SPEC = dict(shoulder=(0.245, 0.0, 0.37), grips=((0, 0.10, -0.10), (0, 0.34, -0.08)), bulk=1.0,
            pack=pack, extra=extra, weapon=weapon, house_boost=True)


def build(S, p):
    EP.build_figure(S, p, SPEC)
