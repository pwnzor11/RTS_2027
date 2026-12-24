"""Expedition Breacher (exp_breacher): heavy assault hovercraft with a fixed spigot mortar, for tools/art/build_vehicle.py.
Contract: see auth_jeep.py and exp_glide_tank.py.

The Glide Tank's hover body with the turret taken away: a long rubber skirt (heavy, dark, grey ash tidemark) carries a white lagoon-white
hull with a thick sloped navy ram-shield at the bow.  Through the middle of the shield a fat, short, wide-mouthed spigot mortar barrel
is fixed, pointing forward and slightly up; a big finned copper charge shows in its mouth.  Two more charges in orange canisters are
racked on the rear deck, and twin chrome lift fans sit at the back in ducts.  Team colour: the deck panel and the top edge of the shield.
Footprint about 2.5 x 4.3 units.  Original design.
Layers: body (hull, shield, fixed mortar and the whole-vehicle shadow); there is no turret layer.
"""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import exp_common as E

ID = "exp_breacher"
TITLE = "Expedition Breacher"
K = 0.86          # whole-model scale: same skirt and footprint as the Glide Tank (0.86)
LIFT = 0.14       # hull floats this far above the skirt
CANVAS = 128
TARGET = (0.0, 0.2, 0.9 * K)
STATES = [("idle", 16, 1, 1)]
LAYERS = ["body"]
PALETTE = E.PALETTE
MATERIALS = E.MATERIALS
AIM = -82         # rot about X that turns a Z-axis primitive to point along +Y, tilted up by 8 deg
UP = 8            # barrel elevation, degrees


def _along(p, t):
    """Point p moved t units along the barrel axis (+Y tilted up by UP degrees)."""
    return (p[0], p[1] + t * math.cos(math.radians(UP)), p[2] + t * math.sin(math.radians(UP)))


def build(S0, state, k, n):
    S = E.Scaled(S0, K)
    box, cyl, sph, cone = S.box, S.cyl, S.sphere, S.cone
    S.begin("body")
    E.skirt(S, 2.5, 3.8, 0.0, 0.42, LIFT)
    S.lift(LIFT)
    # white hull, a little lower and shorter at the bow
    box("hullL", (2.2, 3.0, 0.46), (0, -0.25, 0.66), "white2", 0.16)
    box("hullU", (1.9, 2.6, 0.34), (0, -0.35, 1.0), "white", 0.15)
    for s in (-1, 1):
        box(f"trim{s}", (0.06, 2.6, 0.06), (s * 0.97, -0.35, 1.02), "copper", 0.0)
        box(f"sill{s}", (0.07, 2.8, 0.05), (s * 1.12, -0.35, 0.9), "copper", 0.0)
        E.lamp(S, f"L{s}", s * 0.8, 1.1, 0.72)                                               # side lights under the shield
        box(f"vent{s}", (0.35, 0.5, 0.04), (s * 0.55, -1.3, 1.19), "chrome2", 0.0)           # intake grilles on the deck
    # thick sloped navy ram-shield at the bow, and its house-colour top edge
    box("shield", (2.1, 0.55, 1.0), (0, 1.55, 0.95), "navy", 0.14, rot=(-30, 0, 0))
    box("shieldtop", (2.12, 0.14, 0.07), (0, 1.8, 1.38), "house", 0.0, rot=(-30, 0, 0))
    box("shieldrib", (2.0, 0.08, 0.08), (0, 1.27, 0.53), "chrome2", 0.0, rot=(-30, 0, 0))  # bottom bead
    # deck panel in team colour, and the two charges racked on the rear deck
    box("deckpanel", (1.1, 1.0, 0.045), (0, 0.0, 1.18), "house", 0.0)
    box("deckw", (1.0, 0.5, 0.04), (0, 0.9, 1.18), "white", 0.01)
    for s in (-1, 1):
        cyl(f"chg{s}", 0.2, 0.7, (s * 0.5, -0.95, 1.38), "orange", "Y", 14)
        cyl(f"chgb{s}", 0.215, 0.07, (s * 0.5, -0.95, 1.38), "copper", "Y", 14)
        cyl(f"chgcap{s}", 0.2, 0.04, (s * 0.5, -0.6, 1.38), "dark", "Y", 14)
    # fixed spigot mortar: fat, short barrel through the middle of the shield
    base = (0.0, 1.85, 1.0)
    cyl("barrel", 0.34, 0.9, base, "chrome2", "Z", 20, rot=(AIM, 0, 0))
    cyl("barrelring", 0.37, 0.1, _along(base, 0.25), "copper", "Z", 20, rot=(AIM, 0, 0))
    cone("flare", 0.34, 0.6, 0.4, _along(base, 0.6), "chrome", 20, rot=(AIM, 0, 0))     # wide-mouthed flare
    cyl("mouthring", 0.62, 0.07, _along(base, 0.82), "copper", "Z", 20, rot=(AIM, 0, 0))
    cyl("mouth", 0.52, 0.04, _along(base, 0.8), "dark", "Z", 18, rot=(AIM, 0, 0))
    # big finned charge sitting in the mouth: a fat copper nose with a cross of dark fins that stand out past its body
    cyl("charge", 0.27, 0.5, _along(base, 0.6), "copper", "Z", 16, rot=(AIM, 0, 0))
    box("finA", (0.8, 0.05, 0.42), _along(base, 0.58), "dark", 0.0, rot=(AIM, 0, 0))
    box("finB", (0.05, 0.8, 0.42), _along(base, 0.58), "dark", 0.0, rot=(AIM, 0, 0))
    sph("nose", 0.27, _along(base, 0.82), "orange")
    # twin lift fans at the rear, in chrome ducts with copper rings
    for s in (-1, 1):
        cyl(f"duct{s}", 0.42, 0.3, (s * 0.75, -1.75, 0.95), "chrome", "Y", 24)
        cyl(f"ductring{s}", 0.46, 0.08, (s * 0.75, -1.9, 0.95), "copper", "Y", 24)
        cyl(f"ductin{s}", 0.36, 0.05, (s * 0.75, -1.9, 0.95), "dark", "Y", 22)
        cyl(f"hub{s}", 0.1, 0.09, (s * 0.75, -1.93, 0.95), "chrome2", "Y", 10)
        for q in range(3):
            box(f"vane{s}{q}", (0.7, 0.04, 0.08), (s * 0.75, -1.9, 0.95), "chrome", 0.0, rot=(0, q * 60, 0))
    box("tailbar", (1.9, 0.12, 0.08), (0, -2.0, 1.0), "chrome2", 0.0)
    S.lift(0)
