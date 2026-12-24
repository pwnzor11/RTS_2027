"""Left Behind Long Sling Rig, packed (for tools/art/build_vehicle.py).  Contract: see auth_jeep.py.  Original design.

The same wagon on the road: a narrow tracked wagon pulled by its own small rust-red cab at the front.  The two outrigger legs
are folded up and lashed along the flanks (upright, with pads at the top), the long timber arm lies flat along the roof on two
saddle posts with lashing rings and overhangs the rear, its tip capped in hazard yellow.  The stones ride in the bed under a
house-colour tarpaulin and a rope net, and a hazard tail board closes the rear.  The tracks are mismatched: the right one is
patched in a faded teal skirt, the left one has its skirt in rust.
Footprint: about 7.3 world units long (the arm overhang) and 3.3 wide, about 2.9 high at the top of the stack; smaller and lower
than lb_mother_rig_packed, but longer.  House paint: the tarpaulin and the cab roof stripe.
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lb_common as L
import mot_track as MT

ID = "lb_long_sling_packed"
TITLE = "Left Behind Long Sling Rig (packed)"
CANVAS = 192
TARGET = (0.0, -0.6, 1.2)
STATES = [("idle", 16, 1, 1), ("move", 16, 4, 1)]
# "move": 4 frames per facing, track links one pitch per 4 frames, road-wheel bolts roll (auth_tank.py). Idle = move frame 0.
STEP_PX = {"move": round(MT.lb_loop(-2.2, 1.2).step_px(), 2)}
PALETTE = L.PALETTE
MATERIALS = dict(L.MATERIALS, link=MT.LINK)


def build(S, state, k, n):
    box, cyl, sphere = S.box, S.cyl, S.sphere
    S.begin("body")
    L.tracks(S, -1.2, -2.2, 1.2, "L", "rust", n=4)
    L.tracks(S, 1.2, -2.2, 1.2, "R", "hull2", n=4)
    if state in ("idle", "move"):
        MT.lb_track_move(S, "L", -1.2, -2.2, 1.2, 4, k)
        MT.lb_track_move(S, "R", 1.2, -2.2, 1.2, 4, k)
    # wagon frame, deck and hazard tail board
    box("frameL", (0.3, 3.9, 0.2), (-1.2, -0.35, 1.06), "ash2", 0.02)
    box("frameR", (0.3, 3.9, 0.2), (1.2, -0.35, 1.06), "ash2", 0.02)
    box("deck", (2.8, 3.9, 0.16), (0, -0.35, 1.2), "wood", 0.03)
    box("tail", (2.8, 0.1, 0.4), (0, -2.35, 1.4), "hazard", 0.02)
    # small cab at the front, pulling the wagon
    L.cab(S, 0.0, 2.2, 1.28, w=1.7, d=1.2, h=0.95, body="hull", roof="rust2")
    box("cabstripe", (0.9, 1.0, 0.04), (0.0, 2.2, 2.35), "house", 0.0)
    box("bumper", (2.2, 0.16, 0.3), (0.0, 2.88, 1.2), "hazard", 0.02)
    L.lamp(S, "L", -0.55, 2.84, 1.6)
    L.lamp(S, "R", 0.55, 2.84, 1.6)
    L.stack(S, "s", 0.7, 1.4, 2.2, h=0.7)
    # outrigger legs folded up and lashed along the flanks, pads at the top
    for s, nm in ((-1, "L"), (1, "R")):
        for y, tag in ((-1.9, "a"), (0.7, "b")):
            box(f"leg{nm}{tag}", (0.16, 0.16, 1.3), (s * 1.36, y, 1.9), "rust2", 0.03)
            box(f"foot{nm}{tag}", (0.34, 0.34, 0.08), (s * 1.36, y, 2.58), "ash", 0.02)
    # stones in the bed under a house-colour tarpaulin and a rope net
    for kk, (x, y) in enumerate(((-0.45, 0.1), (0.35, 0.25), (0.0, 0.9))):
        sphere(f"stone{kk}", 0.3, (x, y, 1.58), "ash2" if kk % 2 == 0 else "ash")
    box("tarp", (1.7, 1.25, 0.08), (0.0, 0.5, 1.9), "house", 0.02)
    box("net", (1.6, 1.2, 0.03), (0.0, 0.5, 1.97), "rope", 0.0)
    # the long arm lashed flat along the roof on two saddle posts, overhanging the rear
    cyl("arm", 0.17, 5.0, (0.0, -1.7, 2.3), "wood", "Y", 10)
    for y, nm in ((-0.9, "a"), (-2.0, "b")):
        cyl(f"post{nm}", 0.08, 1.0, (0.0, y, 1.78), "wood", "Z", 8)
        cyl(f"lash{nm}", 0.2, 0.08, (0.0, y, 2.3), "rope", "Y", 10)
    cyl("armtip", 0.19, 0.14, (0.0, -4.25, 2.3), "hazard", "Y", 10)
