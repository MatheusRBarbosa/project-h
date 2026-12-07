"""Variants b and c of houses, shops, basic workshops and offices (3D 39, spec 066; D-136, D-143,
D-146, D-147, D-148). Variant a is the existing model of each type (buildings.py,
buildings_services.py); the industry tiers' variants are in buildings_industry.py.

    building_house_small_b       a timber house: Earth timber walls, a steep green roof with its gable
                                 to the street, a glazed gable, a porch, a solar slope and a stove pipe.
                                 Roof height at the origin 6.26 m (the ridge)
    building_house_small_c       a modern two-storey house: a Cream ground floor, a timber upper floor
                                 shifted over it, a flat green roof, a roof terrace with planters.
                                 Roof height at the origin 7.11 m (the green roof)
    building_shop_small_b        a market hall: a Sky gabled roof on Cream columns over three stalls
                                 with striped awnings and produce, a Sky sign
    building_shop_small_c        a corner café: a rounded Cream café with big windows, a striped Sky
                                 awning, a cup sign, a terrace with parasols and a green roof
    building_office_b            a timber campus: two two-storey timber wings with Ink ribbon windows,
                                 Indigo frames and Plum roofs, a glass bridge, a courtyard
    building_office_c            a five-storey glass tower (17.7 m): Ink curtain walls, Indigo
                                 mullions, Plum slab bands, green balconies, a green roof with solar
                                 panels and a Plum crown
    building_workshop_small_b    a timber barn: an Earth barn under an Amber gambrel roof with solar
                                 panels, Sun doors with Cream braces, a lean-to and timber stacks
    building_workshop_small_c    a container workshop: stacked Amber, Sun and Cream containers with
                                 cut windows, a stair, a solar canopy and a rooftop garden

Same lot conventions as buildings.py: a 12.8 x 12.8 m lot (within 13 x 13 m on its 20 m cell,
D-104), origin at the centre of the base, bottom at z = 0, front toward -Y (Godot +Z); the game
turns each building to face its street (spec 066). The flame marker of a burning house stands on
its variant's roof height (spec 066 F6), printed by build_all().

Run headless:  blender -b --factory-startup -P blender/buildings/buildings_variants.py
Or through rebuild_all.py, which calls build_all().
"""

import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "tools"))
sys.path.insert(0, str(HERE))
import importlib  # noqa: E402
import palette  # noqa: E402
import build  # noqa: E402
import buildings  # noqa: E402
import buildings_services  # noqa: E402
import buildings_industry  # noqa: E402
importlib.reload(palette)
importlib.reload(build)
importlib.reload(buildings)
importlib.reload(buildings_services)
importlib.reload(buildings_industry)
from buildings import (B, HALF, LOT_TOP, PAVE_TOP, TAU, lot, paving, tree, bush,  # noqa: E402
                       solar_panel, window, window_x, glass_room, offset, roof_height)
from buildings_services import (beam, cypress, flowers, flat_poly, railing, bench, solar_lamp,  # noqa: E402
                                planters, curtain_wall, parasol)
from buildings_industry import roller_gate, crate, antenna  # noqa: E402

CATEGORY = "buildings"


def rain_barrel(b, x, y):
    b.cyl((x, y), 0.4, 0, 1.0, "Anchor", segments=8, skip=("bottom",))
    b.cyl((x, y), 0.44, 0.75, 0.88, "Cream", segments=8, skip=("bottom", "top"))


def bike_rack(b, x, y, n=3, along="y"):
    for k in range(n):
        o = k * 0.7
        px, py = (x, y + o) if along == "y" else (x + o, y)
        if along == "y":
            for xa, xb, za, zb in ((px, px + 0.08, 0, 0.8), (px + 0.72, px + 0.8, 0, 0.8), (px, px + 0.8, 0.8, 0.88)):
                b.box((xa, py - 0.04, za), (xb, py + 0.04, zb), "Anchor", skip=("bottom",))
        else:
            for ya, yb, za, zb in ((py, py + 0.08, 0, 0.8), (py + 0.72, py + 0.8, 0, 0.8), (py, py + 0.8, 0.8, 0.88)):
                b.box((px - 0.04, ya, za), (px + 0.04, yb, zb), "Anchor", skip=("bottom",))


# --- house b: timber house ------------------------------------------------------------------------

HOUSE_B_RIDGE = 6.26


def building_house_small_b():
    b = B()
    lot(b)
    x0, x1, y0, y1 = -3.3, 3.3, -2.6, 3.4
    pitch, rt = 0.9, 0.3
    roof_z = lambda x: HOUSE_B_RIDGE - pitch * abs(x)
    wall_top = roof_z(x1) - rt
    gx, ey0, ey1 = 4.0, -3.4, 3.9

    paving(b, -0.6, -HALF, 0.6, -3.6)
    # Timber walls with the gable to the street (ridge along Y through the origin).
    gable = [(x0, 0), (x1, 0), (x1, wall_top), (0.0, HOUSE_B_RIDGE - rt), (x0, wall_top)]
    b.extrude(gable, "y", y0, y1, "Earth", skip=(0,))
    for k in range(4):                                  # Cream trims on the side walls
        z = 0.7 + k * 0.6
        b.box((x0 - 0.05, y0 + 0.2, z), (x0, y1 - 0.2, z + 0.06), "Cream", skip=("+x",))
        b.box((x1, y0 + 0.2, z), (x1 + 0.05, y1 - 0.2, z + 0.06), "Cream", skip=("-x",))
    # Steep Leaf roof with Cream fascia; the right slope is the solar roof.
    for xa, xb in ((-gx, 0.0), (0.0, gx)):
        quad = [(xa, ey0, roof_z(xa)), (xb, ey0, roof_z(xb)), (xb, ey1, roof_z(xb)), (xa, ey1, roof_z(xa))]
        b.slab(quad, rt, {"top": "Leaf", "side": "Cream", "bottom": "Earth"})
    with b.at((0, 0, 0)):
        alpha = math.atan(pitch)
        w = gx
        with b.at((gx / 2, 0, (roof_z(gx) + HOUSE_B_RIDGE) / 2), ry=alpha):
            hw = w / math.cos(alpha) / 2
            solar_panel(b, (-hw + 0.35, ey0 + 0.6), (hw - 0.4, ey1 - 1.4), lambda x, y: 0.0, cols=2, rows=4, lift=0.0)
    # Stove pipe on the left slope, chunky with a cap.
    b.cyl((-1.9, 1.6), 0.24, 3.5, 6.4, "Anchor", segments=6, skip=("bottom",))
    b.cyl((-1.9, 1.6), 0.4, 6.4, 6.7, "Anchor", segments=6, radius_top=0.15)

    # Glazed front gable over the door, a Coral door, a porch deck with Earth posts and a canopy.
    gz0 = wall_top + 0.15
    tri = [(-2.2, gz0), (2.2, gz0), (0.0, HOUSE_B_RIDGE - 0.9)]
    b.extrude([(-2.35, gz0 - 0.1), (2.35, gz0 - 0.1), (0.0, HOUSE_B_RIDGE - 0.75)], "y", y0 - 0.05, y0, "Cream")
    b.extrude(tri, "y", y0 - 0.09, y0 - 0.05, "Ink")
    b.box((-0.06, y0 - 0.12, gz0), (0.06, y0 - 0.09, HOUSE_B_RIDGE - 0.95), "Cream")
    b.box((-0.55, y0 - 0.1, 0.25), (0.55, y0, 2.4), "Coral")
    window(b, -2.8, -1.2, 0.9, 2.3, y0, mullions=1)
    window(b, 1.2, 2.8, 0.9, 2.3, y0, mullions=1)
    b.box((-3.2, -3.9, 0), (3.2, y0, 0.25), "Earth", skip=("bottom",))
    for x in (-3.0, 3.0):
        b.box((x - 0.1, -3.8, 0.25), (x + 0.1, -3.6, 2.6), "Earth", skip=("bottom",))
    b.box((-3.3, -4.0, 2.6), (3.3, y0, 2.8), {"top": "Leaf", "side": "Earth", "bottom": "Earth"})
    bench(b, -1.9, -3.25, z=0.25, length=1.4)
    # Side and back windows.
    for ya in (-1.4, 1.2):
        window_x(b, ya, ya + 1.3, 1.0, 2.3, x0, mullions=1)
        window_x(b, ya, ya + 1.3, 1.0, 2.3, x1, mullions=1, face=1)
    window(b, -1.2, 1.2, 1.0, 2.3, y1, mullions=1, face=1)

    # Garden: a tree, a rain barrel, a firewood stack, flowers and bushes.
    tree(b, 4.9, -4.7, height=4.6, crown=1.2, seed=301)
    rain_barrel(b, x1 + 0.55, 2.6)
    b.box((x0 - 0.7, 1.4, 0), (x0, 3.0, 1.2), {"top": "Leaf", "side": "Earth"}, skip=("bottom",))
    flowers(b, -2.4, -4.6, LOT_TOP, colours=("Sun", "Coral"), n=3, seed=3)
    flowers(b, 2.4, -4.6, LOT_TOP, colours=("Coral", "Sun"), n=3, seed=4)
    bush(b, -5.4, 4.8, r=0.75, seed=305)
    bush(b, 5.4, 5.0, r=0.6, colour="Lime", seed=306)
    bush(b, -5.3, -2.0, r=0.5, colour="Lime", seed=307)
    return b.finish("building_house_small_b")


# --- house c: modern two-storey house ------------------------------------------------------------

HOUSE_C_ROOF = 7.11


def building_house_small_c():
    b = B()
    lot(b)
    paving(b, 0.4, -HALF, 1.6, -3.0)
    # Ground floor: Cream, big windows, a Coral door; its roof on the left is a terrace.
    gx0, gx1, gy0, gy1, gh = -4.6, 2.6, -3.0, 3.2, 3.1
    b.box((gx0, gy0, 0), (gx1, gy1, gh), "Cream", skip=("bottom", "top"))
    b.box((gx0 - 0.2, gy0 - 0.2, gh), (gx1, gy1 + 0.2, gh + 0.3), {"top": "Earth", "side": "Cream", "bottom": "Cream"})
    window(b, -4.1, -0.6, 0.3, 2.6, gy0, mullions=3)
    b.box((0.5, gy0 - 0.1, 0), (1.5, gy0, 2.4), "Coral")
    window_x(b, -2.0, 1.6, 0.8, 2.4, gx0, mullions=2)
    # Upper floor: timber, shifted right and forward, overhanging a carport; flat green roof.
    ux0, ux1, uy0, uy1 = -1.6, 4.6, -3.6, 2.6
    uz0, uz1 = gh + 0.3, HOUSE_C_ROOF - 0.5
    b.box((ux0, uy0, uz0), (ux1, uy1, uz1), "Earth", skip=("top",))
    for k in range(6):                                  # vertical Cream battens on the front
        x = ux0 + 0.5 + k * 1.05
        if -0.4 < x < 3.6:
            continue
        b.box((x, uy0 - 0.08, uz0 + 0.1), (x + 0.12, uy0, uz1 - 0.1), "Cream", skip=("+y", "bottom"))
    window(b, -0.2, 3.4, uz0 + 0.5, uz1 - 0.4, uy0, mullions=2)
    window_x(b, -2.6, 1.6, uz0 + 0.6, uz1 - 0.5, ux1, mullions=2, face=1)
    window(b, 0.0, 3.0, uz0 + 0.6, uz1 - 0.5, uy1, mullions=1, face=1)
    b.box((ux0 - 0.25, uy0 - 0.25, uz1), (ux1 + 0.25, uy1 + 0.25, uz1 + 0.34), {"top": "Leaf", "side": "Cream", "bottom": "Cream"})
    b.box((-1.2, -2.4, uz1 + 0.34), (1.6, 1.2, HOUSE_C_ROOF), "Lime")                        # roof meadow
    bush(b, 2.6, -2.2, uz1 + 0.3, r=0.5, seed=311)
    tilt = math.radians(20)
    z_of = lambda x, y: uz1 + 0.55 + (y - 0.4) * math.tan(tilt)
    solar_panel(b, (2.0, 0.4), (4.4, 2.2), z_of, cols=2, rows=2, lift=0.0)
    b.box((2.2, 2.0, uz1 + 0.3), (4.2, 2.1, z_of(0, 2.05)), "Anchor", skip=("bottom",))
    # Carport posts under the overhang, an EV charger.
    for x in (ux1 - 0.2,):
        for y in (uy0 + 0.2, uy1 - 0.2):
            b.box((x - 0.1, y - 0.1, 0), (x + 0.1, y + 0.1, uz0), "Cream", skip=("bottom", "top"))
    b.box((gx1, -2.0, 0), (ux1, 2.0, PAVE_TOP), "Cream", skip=("bottom",))
    b.box((gx1 + 0.05, 1.0, 0), (gx1 + 0.35, 1.4, 1.4), {"top": "Anchor", "side": "Cream"})
    b.box((gx1 + 0.35, 1.08, 0.9), (gx1 + 0.38, 1.32, 1.2), "Lime")
    # Roof terrace over the ground floor's left part: planters and a railing.
    planters(b, gx0 + 0.2, ux0 - 0.3, gy0 + 0.2, gh + 0.3, seed=313, depth=0.5)
    railing(b, [(gx0 - 0.1, gy0 - 0.1), (gx0 - 0.1, gy1 + 0.1), (ux0, gy1 + 0.1)], gh + 0.3, 0.95, "Cream", closed=False)
    b.box((gx0 + 0.6, 1.0, gh + 0.3), (gx0 + 1.8, 1.9, gh + 0.75), "Earth")

    # Garden: two trees, a cypress, bushes and a rain barrel.
    tree(b, -4.8, -4.9, height=4.4, crown=1.15, seed=315)
    cypress(b, 5.6, 4.6, height=4.4, r=0.5)
    cypress(b, 5.6, 3.2, height=3.8, r=0.45, colour="Lime")
    rain_barrel(b, gx0 + 0.45, gy1 + 0.6)
    bush(b, -2.6, 5.2, r=0.7, seed=317)
    bush(b, -1.6, -4.6, r=0.5, colour="Lime", seed=318)
    return b.finish("building_house_small_c")


# --- shop b: market hall ----------------------------------------------------------------------------

def stall(b, x, y, colours, seed):
    """A market stall facing -Y: an Earth counter of produce crates and a striped Sky awning."""
    b.box((x - 1.0, y - 0.45, 0), (x + 1.0, y + 0.45, 0.9), "Earth", skip=("bottom",))
    for k, col in enumerate(colours):
        cx = x - 0.75 + k * 0.5
        b.box((cx - 0.22, y - 0.4, 0.9), (cx + 0.22, y + 0.4, 1.08), col)
    for px in (x - 0.95, x + 0.95):
        b.box((px - 0.05, y + 0.3, 0.9), (px + 0.05, y + 0.4, 2.3), "Anchor")
    n = 5
    for k in range(n):
        xa = x - 1.1 + 2.2 * k / n
        b.box((xa, y - 0.8, 2.15), (xa + 2.2 / n, y + 0.45, 2.3), "Sky" if k % 2 == 0 else "Cream")


def building_shop_small_b():
    b = B()
    lot(b)
    paving(b, -HALF, -HALF, HALF, 4.2)
    x0, x1, y0, y1 = -5.4, 5.4, -2.6, 3.6
    eave, ridge = 3.6, 6.4
    ridge_y = (y0 + y1) / 2
    roof_z = lambda y: ridge - (ridge - eave) * abs(y - ridge_y) / ((y1 - y0) / 2 + 0.6)

    # Columns and a Cream back wall; the Sky gabled roof with Cream fascia; gable ends glazed.
    for x in (x0 + 0.2, -1.8, 1.8, x1 - 0.2):
        for y in (y0 + 0.2, y1 - 0.2):
            b.box((x - 0.15, y - 0.15, 0), (x + 0.15, y + 0.15, roof_z(y) - 0.3), "Cream", skip=("bottom", "top"))
    b.box((x0, y1 - 0.3, 0), (x1, y1, 1.2), "Cream", skip=("bottom",))
    for ya, yb in ((y0 - 0.6, ridge_y), (ridge_y, y1 + 0.6)):
        quad = [(x0 - 0.4, ya, roof_z(ya)), (x1 + 0.4, ya, roof_z(ya)), (x1 + 0.4, yb, roof_z(yb)), (x0 - 0.4, yb, roof_z(yb))]
        b.slab(quad, 0.3, {"top": "Sky", "side": "Cream", "bottom": "Cream"})
    solar_panel(b, (0.4, y0 - 0.3), (x1 - 0.1, ridge_y - 0.3), lambda x, y: roof_z(y), cols=4, rows=2)
    for gx in (x0, x1):
        prof = [(y0 + 0.2, roof_z(y0 + 0.2) - 0.32), (y1 - 0.2, roof_z(y1 - 0.2) - 0.32), (ridge_y, ridge - 0.32)]
        b.extrude(prof, "x", gx - 0.05, gx + 0.05, "Ink")
    # A Sky sign board over the front.
    b.box((-2.0, y0 - 0.75, 3.45), (2.0, y0 - 0.55, 4.25), "Sky")
    for k in range(4):
        b.box((-1.6 + k * 0.85, y0 - 0.8, 3.7), (-1.0 + k * 0.85, y0 - 0.75, 4.0), "Cream")

    # Three stalls with produce and a central table.
    stall(b, -3.4, 0.4, ("Sun", "Lime", "Coral", "Leaf"), 1)
    stall(b, 0.0, 1.8, ("Coral", "Sun", "Leaf", "Lime"), 2)
    stall(b, 3.4, 0.4, ("Lime", "Leaf", "Sun", "Coral"), 3)
    # Outside: two more stalls spill onto the square, planter trees, a bike rack, a hedge.
    stall(b, -2.0, -4.7, ("Lime", "Coral", "Sun", "Leaf"), 4)
    stall(b, 1.6, -4.7, ("Sun", "Leaf", "Coral", "Lime"), 5)
    for tx in (-5.2, 5.2):
        b.box((tx - 0.6, -5.8, 0), (tx + 0.6, -4.6, 0.55), "Earth", skip=("bottom",))
        tree(b, tx, -5.2, height=4.4, crown=1.05, seed=321 + int(tx > 0), detail=1)
    bike_rack(b, 5.6, 4.3, n=2, along="y")
    for k in range(3):
        b.blob((-3.8 + k * 3.8, 5.6, 0.5), 0.65, "Leaf" if k % 2 else "Lime", subdivisions=1, jitter=0.12,
               seed=325 + k, scale=(1.8, 0.75, 0.85))
    return b.finish("building_shop_small_b")


# --- shop c: corner café ---------------------------------------------------------------------------

def cup_sign(b, x, y, z):
    """A round Sky sign facing -Y with a Cream cup and saucer."""
    with b.at((x, y, z), rx=math.pi / 2):
        b.cyl((0, 0), 0.8, -0.08, 0.08, "Sky", segments=10)
        b.box((-0.35, -0.3, 0.08), (0.3, 0.3, 0.12), "Cream")
        b.box((-0.5, -0.42, 0.08), (0.45, -0.32, 0.12), "Cream")
        b.box((0.3, -0.1, 0.08), (0.48, 0.18, 0.12), "Cream")


def building_shop_small_c():
    b = B()
    lot(b)
    paving(b, -HALF, -HALF, HALF, -0.8)
    paving(b, -HALF, -0.8, -1.4, HALF)
    x0, x1, y0, y1, corner = -1.4, 5.6, -0.8, 5.6, 2.2
    h, band, roof = 3.4, 4.1, 4.45

    # Body: a rounded front-left corner, big Ink windows on the two street sides.
    ccx, ccy = x0 + corner, y0 + corner
    outline = [(x0 + corner, y0), (x1, y0), (x1, y1), (x0, y1), (x0, y0 + corner)] + \
        [(ccx + corner * math.cos(math.radians(a)), ccy + corner * math.sin(math.radians(a))) for a in (202.5, 225, 247.5)]
    sides = ["Ink", "Cream", "Cream", "Ink", "Ink", "Ink", "Ink", "Ink"]
    b.extrude(outline, "z", 0, h, sides, cap="Cream", skip=("cap0",))
    b.extrude(offset(outline, 0.08), "z", h, band, "Cream", skip=("cap0",))
    b.extrude(offset(outline, 0.3), "z", band, roof, "Sky")
    flat_poly(b, offset(outline, -0.3), roof + 0.01, "Lime")
    for (x, y) in outline[4:] + outline[:1]:
        b.cyl((x, y), 0.07, 0, h, "Cream", segments=4, skip=("bottom", "top"))
    for y in (1.6, 3.6):
        b.box((x0 - 0.08, y - 0.07, 0), (x0, y + 0.07, h), "Cream", skip=("+x", "bottom", "top"))
    for x in (1.6, 3.6):
        b.box((x - 0.07, y0 - 0.08, 0), (x + 0.07, y0, h), "Cream", skip=("+y", "bottom", "top"))
    b.box((2.2, y0 - 0.1, 0), (3.0, y0, 2.4), "Sky")
    # Striped Sky and Cream awning along the front.
    aw_x0, aw_x1, ay = x0 + corner - 0.2, x1, y0 - 1.6
    z_aw = 3.1
    b.slab([(aw_x0, ay, z_aw - 0.4), (aw_x1, ay, z_aw - 0.4), (aw_x1, y0, z_aw), (aw_x0, y0, z_aw)], 0.1, "Cream")
    n = 9
    w = (aw_x1 - aw_x0) / n
    for k in range(n):
        xa = aw_x0 + k * w
        b.slab([(xa, ay, z_aw - 0.38), (xa + w, ay, z_aw - 0.38), (xa + w, y0, z_aw + 0.02), (xa, y0, z_aw + 0.02)],
               0.02, "Sky" if k % 2 == 0 else "Cream", bottom=False)
        b.box((xa, ay - 0.05, z_aw - 0.8), (xa + w, ay, z_aw - 0.45), "Sky" if k % 2 == 0 else "Cream")
    cup_sign(b, x0 + 0.2, y0 - 0.2, band + 0.6)
    # Roof: planters and a heat pump.
    b.box((x1 - 1.6, y1 - 1.6, roof), (x1 - 0.5, y1 - 0.5, roof + 0.8), {"top": "Anchor", "side": "Cream"})
    for k in range(3):
        bush(b, 0.2 + k * 1.5, 4.6, roof, r=0.45, colour="Leaf" if k % 2 else "Lime", seed=331 + k)

    # Terrace: three tables with Sky parasols, stools, planters and a tree.
    for k, (tx, ty) in enumerate(((-4.6, -4.4), (-1.6, -4.8), (-4.4, -1.4))):
        b.cyl((tx, ty), 0.08, PAVE_TOP, 0.75, "Anchor", segments=5, skip=("bottom",))
        b.cyl((tx, ty), 0.5, 0.75, 0.83, "Earth", segments=8)
        for a in (0.4, 2.5, 4.5):
            b.cyl((tx + 0.8 * math.cos(a), ty + 0.8 * math.sin(a)), 0.2, PAVE_TOP, 0.48, "Earth", segments=6, skip=("bottom",))
        b.cyl((tx, ty), 0.05, 0.83, 2.3, "Cream", segments=4, skip=("bottom",))
        b.cyl((tx, ty), 1.1, 2.1, 2.55, "Sky" if k != 1 else "Cream", segments=8, radius_top=0.08)
    planters(b, -5.8, -3.0, 2.8, 0.0, seed=335, depth=0.7)
    b.box((2.0, -5.9, 0), (3.2, -4.7, 0.55), "Earth", skip=("bottom",))
    tree(b, 2.6, -5.3, height=4.4, crown=1.1, seed=337, detail=1)
    bike_rack(b, 4.0, -5.6, n=3, along="x")
    bush(b, -5.4, 5.2, r=0.7, seed=339)
    return b.finish("building_shop_small_c")


# --- office b: timber campus --------------------------------------------------------------------------

def timber_wing(b, x0, x1, y0, y1, floors=2, fh=3.0, faces=("-y", "+y", "-x", "+x")):
    """A timber office wing: Earth walls, Ink ribbon windows with Indigo frames, a Plum roof."""
    h = floors * fh
    b.box((x0, y0, 0), (x1, y1, h), "Earth", skip=("bottom", "top"))
    for f in range(floors):
        z0, z1 = f * fh + 0.9, f * fh + 2.4
        if "-y" in faces:
            window(b, x0 + 0.4, x1 - 0.4, z0, z1, y0, mullions=max(1, round((x1 - x0) / 1.4) - 1), frame_colour="Indigo")
        if "+y" in faces:
            window(b, x0 + 0.4, x1 - 0.4, z0, z1, y1, mullions=max(1, round((x1 - x0) / 1.4) - 1), face=1, frame_colour="Indigo")
        if "-x" in faces:
            window_x(b, y0 + 0.4, y1 - 0.4, z0, z1, x0, mullions=max(1, round((y1 - y0) / 1.4) - 1), frame_colour="Indigo")
        if "+x" in faces:
            window_x(b, y0 + 0.4, y1 - 0.4, z0, z1, x1, mullions=max(1, round((y1 - y0) / 1.4) - 1), face=1, frame_colour="Indigo")
    b.box((x0 - 0.35, y0 - 0.35, h), (x1 + 0.35, y1 + 0.35, h + 0.35), {"top": "Plum", "side": "Plum", "bottom": "Cream"})
    return h + 0.35


def building_office_b():
    b = B()
    lot(b)
    paving(b, -HALF, -HALF, HALF, -4.4)
    paving(b, -1.6, -4.4, 1.6, 4.0)
    # Two timber wings.
    ha = timber_wing(b, -5.8, -1.8, -3.8, 5.0, faces=("-y", "+x", "-x"))
    hb = timber_wing(b, 1.8, 5.8, -2.0, 5.0, faces=("-y", "-x", "+x"))
    # Green roofs and solar panels on the Plum slabs.
    b.box((-5.5, 1.4, ha), (-2.1, 4.7, ha + 0.06), "Lime")
    for k in range(2):
        y = -3.4 + k * 2.2
        z_of = (lambda y_: (lambda x, yy: ha + 0.2 + (yy - y_) * 0.4))(y)
        solar_panel(b, (-5.4, y), (-2.2, y + 1.6), z_of, cols=3, rows=1, lift=0.0)
    b.box((2.1, -1.7, hb), (5.5, 1.6, hb + 0.06), "Lime")
    for k in range(2):
        y = 2.0 + k * 1.5
        z_of = (lambda y_: (lambda x, yy: hb + 0.2 + (yy - y_) * 0.4))(y)
        solar_panel(b, (2.2, y), (5.4, y + 1.2), z_of, cols=3, rows=1, lift=0.0)
    for k, (x, y) in enumerate(((-4.6, 2.6), (-3.2, 3.6), (3.0, -0.6), (4.4, 0.4))):
        bush(b, x, y, ha if x < 0 else hb, r=0.45, colour="Leaf" if k % 2 else "Lime", seed=341 + k)
    # A glass bridge between the wings on the upper floor, with an Indigo frame and plants.
    bx0, bx1, by0, by1, bz0, bz1 = -1.8, 1.8, 1.6, 3.4, 3.2, 5.6
    b.box((bx0, by0, bz0 - 0.3), (bx1, by1, bz0), "Indigo")
    b.box((bx0, by0, bz0), (bx1, by1, bz1), "Glass", skip=("-x", "+x", "bottom"))
    b.box((bx0, by0, bz1), (bx1, by1, bz1 + 0.25), {"top": "Plum", "side": "Indigo", "bottom": "Indigo"})
    for x in (bx0 + 0.1, 0.0, bx1 - 0.1):
        for y in (by0, by1):
            b.box((x - 0.06, y - 0.06, bz0), (x + 0.06, y + 0.06, bz1), "Indigo", skip=("bottom", "top"))
    bush(b, -0.8, 2.5, bz0, r=0.45, seed=346)
    bush(b, 0.8, 2.4, bz0, r=0.4, colour="Lime", seed=347)
    # Entrance canopies with Indigo doors.
    for (x0, x1, y0) in ((-4.6, -3.0, -3.8), (2.8, 4.4, -2.0)):
        b.box((x0, y0 - 0.12, 0), (x1, y0, 2.4), "Indigo")
        b.box((x0 + 0.15, y0 - 0.16, 0), (x1 - 0.15, y0 - 0.12, 2.2), "Ink")
        b.box((x0 - 0.4, y0 - 1.3, 2.6), (x1 + 0.4, y0, 2.78), {"top": "Plum", "side": "Plum", "bottom": "Cream"})
    # Courtyard: a tree, benches, planters, bikes.
    tree(b, 0.0, -0.8, height=4.8, crown=1.25, seed=349)
    bench(b, 0.0, -2.6, z=PAVE_TOP, length=1.6)
    bench(b, -0.9, 0.6, z=PAVE_TOP, length=1.2, rz=-math.pi / 2)
    planters(b, 2.4, 5.6, -3.4, 0.0, seed=351, depth=0.7)
    tree(b, -5.2, -5.4, height=4.0, crown=0.95, seed=353, detail=1)
    bike_rack(b, 2.4, -5.6, n=3, along="x")
    return b.finish("building_office_b")


# --- office c: five-storey glass tower -----------------------------------------------------------------

def building_office_c():
    b = B()
    lot(b)
    paving(b, -HALF, -HALF, HALF, -3.6)
    paving(b, -1.6, -3.6, 1.6, -2.8)
    x0, x1, y0, y1 = -3.8, 3.8, -2.8, 4.0
    fh, st = 3.0, 0.3
    z = LOT_TOP
    for f in range(5):
        z1 = z + fh
        curtain_wall(b, x0, x1, y0, y1, z, z1, spacing=1.9)
        o = 0.25 if f % 2 == 0 else 0.45
        b.box((x0 - o, y0 - o, z1), (x1 + o, y1 + o, z1 + st), {"top": "Plum", "side": "Plum", "bottom": "Plum"})
        if f in (1, 3):                                  # green balconies on the wider slabs
            planters(b, x0 - 0.3, x0 + 2.8, y0 - 0.25, z1 + st, seed=360 + f, depth=0.4)
        z = z1 + st
    roof = z
    # A climbing green wall up the right side, near the front corner.
    for k in range(6):
        zz = 1.2 + k * 2.6
        b.blob((x1 + 0.05, y0 + 1.0 + 0.5 * (k % 2), zz), 0.8, "Leaf" if k % 2 else "Lime", subdivisions=1,
               jitter=0.2, seed=380 + k, scale=(0.35, 1.3, 1.5))
    # Green roof, solar panels, a lift housing and the Plum crown frame.
    b.box((x0 + 0.1, y0 + 0.1, roof), (x1 - 0.1, y1 - 0.1, roof + 0.06), "Lime")
    tilt = math.radians(22)
    for k in range(3):
        px = x0 + 0.4 + k * 2.3
        z_of = lambda x, y: roof + 0.25 + (y - 1.0) * math.tan(tilt)
        solar_panel(b, (px, 1.0), (px + 2.0, 2.6), z_of, cols=2, rows=1, lift=0.0)
    b.box((-1.0, -2.2, roof), (1.0, -0.4, roof + 1.0), {"top": "Plum", "side": "Cream"})
    for x in (x0 - 0.25, x1 + 0.05):
        b.box((x, y0 - 0.25, roof), (x + 0.2, y0 - 0.05, roof + 0.95), "Plum", skip=("bottom",))
        b.box((x, y1 + 0.05, roof), (x + 0.2, y1 + 0.25, roof + 0.95), "Plum", skip=("bottom",))
    b.box((x0 - 0.25, y0 - 0.25, roof + 0.95), (x1 + 0.25, y0 - 0.05, roof + 1.2), "Plum")
    b.box((x0 - 0.25, y1 + 0.05, roof + 0.95), (x1 + 0.25, y1 + 0.25, roof + 1.2), "Plum")
    bush(b, -2.6, -1.6, roof, r=0.45, seed=371)
    bush(b, 2.6, -1.8, roof, r=0.4, colour="Leaf", seed=372)
    # Entrance: an Indigo door frame and a Plum canopy.
    b.box((-1.1, y0 - 0.12, LOT_TOP), (1.1, y0, 2.6), "Indigo")
    b.box((-0.9, y0 - 0.16, LOT_TOP), (0.9, y0 - 0.12, 2.4), "Ink")
    b.box((-1.8, y0 - 1.6, 2.8), (1.8, y0, 3.0), {"top": "Plum", "side": "Plum", "bottom": "Cream"})
    # Plaza: planter trees, benches, cypresses at the back.
    for tx in (-4.8, 4.8):
        b.box((tx - 0.65, -5.8, 0), (tx + 0.65, -4.5, 0.55), "Earth", skip=("bottom",))
        tree(b, tx, -5.15, height=4.4, crown=1.05, seed=373 + int(tx > 0), detail=1)
    bench(b, -2.4, -4.6, z=PAVE_TOP, length=1.6)
    bench(b, 2.4, -4.6, z=PAVE_TOP, length=1.6)
    for k, x in enumerate((-5.6, 5.6)):
        cypress(b, x, 4.8, height=4.6, r=0.5, colour="Leaf" if k else "Lime")
    bush(b, -5.5, 1.0, r=0.6, seed=376)
    bush(b, 5.5, 0.4, r=0.6, colour="Lime", seed=377)
    return b.finish("building_office_c")


# --- workshop b: timber barn ---------------------------------------------------------------------------

def building_workshop_small_b():
    b = B()
    lot(b)
    paving(b, -HALF, -HALF, HALF, -3.0)
    x0, x1, y0, y1 = -5.2, 1.8, -3.0, 4.8
    wall = 3.2
    cx = (x0 + x1) / 2
    hw = (x1 - x0) / 2
    # Gambrel profile in (x, z), with overhangs.
    prof = [(x0 - 0.4, wall - 0.3), (x0 + 0.5, wall + 1.9), (cx, wall + 3.3), (x1 - 0.5, wall + 1.9), (x1 + 0.4, wall - 0.3)]
    b.box((x0, y0, 0), (x1, y1, wall), "Earth", skip=("bottom", "top"))
    gable = [(x0, wall), (x0 + 0.85, wall + 1.75), (cx, wall + 3.0), (x1 - 0.85, wall + 1.75), (x1, wall)]
    b.extrude(gable, "y", y0, y1, "Earth", skip=(4,))
    for k in range(4):
        (xa, za), (xb, zb) = prof[k], prof[k + 1]
        nx, nz = -(zb - za), (xb - xa)
        ln = math.hypot(nx, nz)
        t = 0.28
        quad = [(xa, y0 - 0.45, za), (xb, y0 - 0.45, zb), (xb, y1 + 0.4, zb), (xa, y1 + 0.4, za)]
        b.slab([(p[0] + nx / ln * t, p[1], p[2] + nz / ln * t) for p in quad], t, {"top": "Amber", "side": "Cream", "bottom": "Earth"})
    from buildings_industry import panel_on_facet
    for k in (2,):
        (xa, za), (xb, zb) = prof[k], prof[k + 1]
        nx, nz = -(zb - za), (xb - xa)
        ln = math.hypot(nx, nz)
        panel_on_facet(b, (xa + nx / ln * 0.3, za + nz / ln * 0.3), (xb + nx / ln * 0.3, zb + nz / ln * 0.3),
                       y0 + 0.1, y1 - 0.2, cols=1, rows=4, inset=0.1)
    # Big Sun barn doors with Cream X braces, a hayloft door, windows.
    dx0, dx1 = cx - 1.6, cx + 1.6
    b.box((dx0 - 0.15, y0 - 0.1, 0), (dx1 + 0.15, y0, 3.0), "Cream")
    for xa, xb in ((dx0, cx), (cx, dx1)):
        b.box((xa + 0.05, y0 - 0.16, 0), (xb - 0.05, y0 - 0.1, 2.85), "Sun", skip=("+y",))
        beam(b, (xa + 0.2, y0 - 0.2, 0.2), (xb - 0.2, y0 - 0.2, 2.65), 0.06, "Cream", caps=True)
        beam(b, (xb - 0.2, y0 - 0.2, 0.2), (xa + 0.2, y0 - 0.2, 2.65), 0.06, "Cream", caps=True)
    b.box((cx - 0.6, y0 - 0.12, 3.8), (cx + 0.6, y0, 4.9), "Sun")
    b.box((cx - 0.75, y0 - 0.1, 3.65), (cx + 0.75, y0, 5.05), "Cream", skip=("-y",))
    for ya in (-1.6, 1.4):
        window_x(b, ya, ya + 1.2, 1.4, 2.4, x0, mullions=1)
    # Lean-to on the right: Amber mono-pitch roof on posts over a timber stack and a workbench.
    lx0, lx1 = x1, 5.4
    lz = lambda x: 3.0 - (x - lx0) * 0.25
    b.slab([(lx0, y0 + 0.5, lz(lx0)), (lx1 + 0.3, y0 + 0.5, lz(lx1 + 0.3)), (lx1 + 0.3, 3.6, lz(lx1 + 0.3)), (lx0, 3.6, lz(lx0))],
           0.18, {"top": "Amber", "side": "Sun", "bottom": "Earth"})
    for y in (y0 + 0.7, 3.4):
        b.box((lx1 - 0.1, y - 0.1, 0), (lx1 + 0.1, y + 0.1, lz(lx1) - 0.18), "Earth", skip=("bottom", "top"))
    for k in range(4):
        z = k * 0.3
        b.box((2.4, -1.4 + 0.1 * (k % 2), z), (4.8, -0.6 + 0.1 * (k % 2), z + 0.28), "Earth")
    b.box((2.4, 1.2, 0.85), (4.6, 2.2, 0.95), "Earth")
    for x in (2.5, 4.5):
        b.box((x - 0.05, 1.3, 0), (x + 0.05, 2.1, 0.85), "Anchor", skip=("bottom",))
    # Yard: timber logs, crates, a tree and hedge.
    for k in range(3):
        with b.at((-4.2 + k * 0.05, -4.6 + k * 0.5, 0.3 + (0.45 if k == 2 else 0)), ry=math.pi / 2):
            b.cyl((0, 0), 0.25 if k < 2 else 0.22, -1.2, 1.2, "Earth", segments=6)
    crate(b, 3.4, -4.6, PAVE_TOP, 0.7, "Sun")
    crate(b, 4.2, -4.6, PAVE_TOP, 0.7, "Amber")
    tree(b, 4.8, 4.8, height=4.6, crown=1.2, seed=381)
    for k in range(3):
        b.blob((-4.6 + k * 1.9, 5.8, 0.5), 0.6, "Leaf", subdivisions=1, jitter=0.12, seed=383 + k, scale=(1.6, 0.7, 0.85))
    return b.finish("building_workshop_small_b")


# --- workshop c: container workshop ---------------------------------------------------------------------

def container(b, x0, y0, z0, along="x", colour="Amber", length=6.0, width=2.4, height=2.6, ribs=5,
              windows=(), door=None):
    """A shipping container with Anchor corner frames and ribs on its long sides; windows:
    list of (u0, u1) along its length cut into its -Y (along x) or -X (along y) side."""
    if along == "x":
        lo, hi = (x0, y0, z0), (x0 + length, y0 + width, z0 + height)
    else:
        lo, hi = (x0, y0, z0), (x0 + width, y0 + length, z0 + height)
    b.box(lo, hi, colour)
    # corner frame posts
    for px in (lo[0], hi[0]):
        for py in (lo[1], hi[1]):
            sx = 0.12 if px == lo[0] else -0.12
            sy = 0.12 if py == lo[1] else -0.12
            b.box((min(px, px + sx) - 0.02, min(py, py + sy) - 0.02, z0), (max(px, px + sx) + 0.02, max(py, py + sy) + 0.02, z0 + height), "Anchor", skip=("bottom", "top"))
    for k in range(1, ribs):
        t = length * k / ribs
        if along == "x":
            for y, s in ((lo[1], -1), (hi[1], 1)):
                b.box((x0 + t - 0.06, min(y, y + s * 0.06), z0 + 0.1), (x0 + t + 0.06, max(y, y + s * 0.06), z0 + height - 0.1), colour, skip=("bottom", "top"))
        else:
            for x, s in ((lo[0], -1), (hi[0], 1)):
                b.box((min(x, x + s * 0.06), y0 + t - 0.06, z0 + 0.1), (max(x, x + s * 0.06), y0 + t + 0.06, z0 + height - 0.1), colour, skip=("bottom", "top"))
    for u0, u1 in windows:
        if along == "x":
            window(b, x0 + u0, x0 + u1, z0 + 0.7, z0 + 2.1, lo[1], mullions=1)
        else:
            window_x(b, y0 + u0, y0 + u1, z0 + 0.7, z0 + 2.1, lo[0], mullions=1)
    return hi[2]


def building_workshop_small_c():
    b = B()
    lot(b)
    paving(b, -HALF, -HALF, HALF, -2.4)
    # Ground row: three containers side by side along X, the middle one open to the yard.
    z1 = container(b, -5.9, -2.0, 0, "y", "Amber", length=6.0, ribs=4, windows=((0.6, 2.2),))
    container(b, -3.3, -2.0, 0, "y", "Cream", length=6.0, ribs=4)
    container(b, -0.7, -2.0, 0, "y", "Sun", length=6.0, ribs=4, windows=((3.4, 5.2),))
    roller_gate(b, -3.1, -1.1, 2.3, -2.0, bands=5)
    b.box((-5.5, -2.06, 0.2), (-4.0, -2.0, 2.2), "Ink")
    b.box((-0.4, -2.06, 0.08), (1.4, -2.0, 2.2), "Ink")
    b.box((-0.3, -2.1, 0.2), (1.3, -2.06, 2.1), "Coral")
    # Upper level: two containers crosswise, one carrying a roof garden, one a solar canopy.
    z2 = container(b, -5.9, -0.6, z1, "x", "Sun", length=6.2, ribs=5, windows=((1.0, 3.0), (3.6, 5.4)))
    container(b, -5.9, 2.0, z1, "x", "Amber", length=6.2, ribs=5)
    b.box((-5.7, 2.2, z2), (0.1, 4.2, z2 + 0.3), "Earth")
    for k in range(4):
        bush(b, -5.0 + k * 1.5, 3.2, z2 + 0.2, r=0.5, colour="Leaf" if k % 2 else "Lime", seed=391 + k)
    for x in (-5.7, 0.1):
        b.box((x - 0.07, -0.5, z2), (x + 0.07, -0.36, z2 + 1.4), "Anchor", skip=("bottom",))
    z_of = lambda x, y: z2 + 1.3 + (y + 0.6) * 0.18
    solar_panel(b, (-6.0, -0.8), (0.4, 1.9), z_of, cols=4, rows=2, lift=0.0)
    # Stair up the right side to the terrace on the Sun container, with Anchor railings.
    n = 9
    for k in range(n):
        z = (k + 1) * z1 / n
        ya = -1.9 + k * 0.48
        b.box((1.85, ya, z - 0.12), (2.85, ya + 0.5, z), "Anchor")
    beam(b, (2.85, -1.9, 0.9), (2.85, -1.9 + n * 0.48, z1 + 0.9), 0.04, "Anchor", caps=True)
    for y in (-1.6, 0.4, 2.4):
        zt = max(0.0, (y + 1.9) / (n * 0.48) * z1)
        b.box((2.8, y - 0.06, 0), (2.9, y + 0.06, zt + 0.9), "Anchor", skip=("bottom",))
    railing(b, [(0.4, -1.9), (1.7, -1.9), (1.7, 1.6)], z1, 0.9, "Anchor", closed=False)
    b.box((0.6, 2.4, z1), (1.6, 3.8, z1 + 0.5), "Earth")
    bush(b, 1.1, 3.1, z1 + 0.4, r=0.45, colour="Lime", seed=396)
    # Yard: a workbench under a Sun umbrella, crates, a tree and planters.
    b.box((2.4, -5.0, 0.85), (4.8, -4.2, 0.95), "Earth")
    for x in (2.5, 4.7):
        b.box((x - 0.05, -4.9, 0), (x + 0.05, -4.3, 0.85), "Anchor", skip=("bottom",))
    for (x, y, z, c) in ((-5.6, -4.8, 0, "Sun"), (-4.9, -4.8, 0, "Amber"), (-5.25, -4.8, 0.7, "Earth")):
        crate(b, x, y, z + PAVE_TOP, 0.7, c)
    tree(b, 4.8, 4.4, height=4.6, crown=1.2, seed=397)
    planters(b, -2.6, 0.6, -3.0, 0.0, seed=399, depth=0.6)
    bush(b, 5.6, -2.0, r=0.55, colour="Lime", seed=401)
    return b.finish("building_workshop_small_c")


MODELS = [building_house_small_b, building_house_small_c, building_shop_small_b, building_shop_small_c,
          building_office_b, building_office_c, building_workshop_small_b, building_workshop_small_c]


def build_all():
    lines = []
    for make in MODELS:
        build.clear_scene()
        obj = make()
        line = build.publish(obj, CATEGORY)
        if obj.name.startswith("building_house_small"):
            line += f"; roof height at origin {roof_height(obj):.3f} m"
        lines.append(line)
    for line in lines:
        print(line)
    return lines


if __name__ == "__main__":
    build_all()
