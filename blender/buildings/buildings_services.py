"""Service and office building models (3D 11, 3D 12, 3D 14; D-136, D-146, D-147, D-148, D-151, D-155).

    building_utility_plant   power and water at a glance (Utilities: Aqua + Cream, spec 035):
                             a solar field of three tilted rows; an elevated Aqua water tank, a
                             pump house and a reservoir pool linked by Aqua pipes; a front sign
                             with a drop and a bolt
    building_telecom_tower   a 19 m three-legged timber lattice mast with Cream rings and climbing
                             greenery, antenna panels, a dish and a small Coral aviation light at
                             the top, and an equipment hut with a small solar panel on a gravel
                             pad (Telecom: base palette, spec 037)
    building_office          a four-storey stepped tower: Plum slabs, Ink curtain walls with
                             Indigo mullions, green terraces, a green wall, a green roof and solar
                             panels (Offices: Plum + Indigo, spec 039)

Same lot conventions as buildings.py: a 12.8 x 12.8 m lot (within 13 x 13 m on its 20 m cell,
D-104), origin at the centre of the base, bottom at z = 0, front toward -Y (Godot +Z).
Designs as described on City world and camera ("The building models").

Run headless:  blender -b --factory-startup -P blender/buildings/buildings_services.py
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
importlib.reload(palette)
importlib.reload(build)
importlib.reload(buildings)
from buildings import (B, HALF, LOT_TOP, PAVE_TOP, TAU, lot, paving, tree, bush,  # noqa: E402
                       solar_panel, window, window_x)

CATEGORY = "buildings"


def beam(b, p0, p1, w, colour, caps=False):
    """A square beam of half-width w from point p0 to point p1."""
    dx, dy, dz = (p1[i] - p0[i] for i in range(3))
    length = math.sqrt(dx * dx + dy * dy + dz * dz)
    rz = math.atan2(dy, dx)
    ry = math.acos(max(-1.0, min(1.0, dz / length)))
    with b.at(p0, rz=rz, ry=ry):
        b.box((-w, -w, 0), (w, w, length), colour, skip=() if caps else ("top", "bottom"))


def pipe_x(b, x0, x1, y, z, r, colour="Aqua", segments=6):
    with b.at((x0, y, z), ry=math.pi / 2):
        b.cyl((0, 0), r, 0, x1 - x0, colour, segments=segments, skip=("bottom", "top"))


def pipe_y(b, y0, y1, x, z, r, colour="Aqua", segments=6):
    with b.at((x, y0, z), rx=-math.pi / 2):
        b.cyl((0, 0), r, 0, y1 - y0, colour, segments=segments, skip=("bottom", "top"))


# --- 3D 12: utility plant -----------------------------------------------------------------------

def solar_row(b, x0, x1, y0, y1, z_low, tilt_deg, cols):
    """One tilted solar row facing -Y on Anchor legs."""
    t = math.tan(math.radians(tilt_deg))
    z_of = lambda x, y: z_low + (y - y0) * t
    solar_panel(b, (x0, y0), (x1, y1), z_of, cols=cols, rows=2, lift=0.0)
    for x in (x0 + 0.4, (x0 + x1) / 2, x1 - 0.4):
        b.box((x - 0.07, y0 + 0.25, 0), (x + 0.07, y0 + 0.39, z_of(x, y0 + 0.3)), "Anchor", skip=("bottom", "top"))
        b.box((x - 0.07, y1 - 0.39, 0), (x + 0.07, y1 - 0.25, z_of(x, y1 - 0.3)), "Anchor", skip=("bottom", "top"))


def plant_sign(b, x, y):
    """A Cream sign board on Anchor posts, with an Aqua water drop and an Anchor bolt."""
    w, z0, z1 = 1.6, 0.9, 2.35
    for px in (x - w + 0.2, x + w - 0.2):
        b.box((px - 0.08, y - 0.08, 0), (px + 0.08, y + 0.08, z0), "Anchor", skip=("bottom",))
    b.box((x - w - 0.08, y - 0.14, z0 - 0.08), (x + w + 0.08, y + 0.14, z1 + 0.08), "Aqua")
    b.box((x - w, y - 0.2, z0), (x + w, y + 0.14, z1), "Cream", skip=("+y",))
    zc = (z0 + z1) / 2
    # drop: round bottom, pointed top
    dx = x - 0.75
    drop = [(dx, zc + 0.58)] + [(dx + 0.36 * math.cos(math.radians(d)), zc - 0.12 + 0.36 * math.sin(math.radians(d)))
                                for d in (160, 200, 240, 270, 300, 340, 20)]
    b.extrude(drop, "y", y - 0.2, y - 0.28, "Aqua")
    # bolt
    bx = x + 0.75
    bolt = [(bx + 0.18, zc + 0.6), (bx - 0.3, zc - 0.02), (bx - 0.02, zc - 0.02),
            (bx - 0.2, zc - 0.6), (bx + 0.32, zc + 0.08), (bx + 0.04, zc + 0.08)]
    b.extrude(bolt, "y", y - 0.2, y - 0.28, "Anchor")


def building_utility_plant():
    b = B()
    lot(b)

    # Access: a Cream path from the front edge to the pump house and along the solar field.
    paving(b, 0.2, -HALF, 1.4, -2.6)
    paving(b, -6.0, -3.5, 0.2, -2.9)

    # Power: a solar field of three tilted rows on the left half.
    for y0 in (-2.4, 0.6, 3.6):
        solar_row(b, -6.0, -0.6, y0, y0 + 2.1, 0.45, 24, cols=4)

    # Water: reservoir pool (Anchor water in a Cream rim, an Aqua inlet).
    px0, px1, py0, py1 = 0.6, 5.9, -1.6, 1.8
    b.box((px0, py0, 0), (px1, py1, 0.45), {"top": "Cream", "side": "Cream"}, skip=("bottom",))
    b.box((px0 + 0.3, py0 + 0.3, 0.45), (px1 - 0.3, py1 - 0.3, 0.46), "Anchor", skip=("bottom",))
    for k in range(3):     # ripples
        x = px0 + 1.2 + k * 1.4
        b.box((x, py0 + 0.9 + 0.5 * (k % 2), 0.46), (x + 0.7, py0 + 1.0 + 0.5 * (k % 2), 0.47), "Aqua", skip=("bottom",))

    # Pump house: Cream walls, Aqua roof and door, a window, an Aqua band.
    hx0, hx1, hy0, hy1, hz = 1.6, 5.4, -5.4, -2.6, 2.7
    b.box((hx0, hy0, 0), (hx1, hy1, hz), "Cream", skip=("bottom", "top"))
    b.box((hx0 - 0.05, hy0 - 0.05, hz - 0.35), (hx1 + 0.05, hy1 + 0.05, hz - 0.15), "Aqua", skip=("bottom",))
    b.slab([(hx0 - 0.45, hy0 - 0.55, hz + 0.55), (hx1 + 0.45, hy0 - 0.55, hz + 0.55),
            (hx1 + 0.45, hy1 + 0.45, hz + 0.05), (hx0 - 0.45, hy1 + 0.45, hz + 0.05)], 0.25,
           {"top": "Aqua", "side": "Cream", "bottom": "Cream"})
    b.box((hx0 + 0.35, hy0 - 0.08, 0), (hx0 + 1.3, hy0, 2.1), "Aqua")              # door
    window(b, 2.9, 4.9, 1.0, 1.9, hy0, mullions=1)
    window_x(b, -4.9, -3.1, 1.0, 1.9, hx1, mullions=1, face=1)
    # a small solar panel on the pump house roof
    rz = lambda x, y: hz + 0.55 - (y - (hy0 - 0.55)) * 0.5 / (hy1 - hy0 + 1.0)
    solar_panel(b, (hx0 + 0.2, hy0 - 0.2), (hx1 - 0.2, hy0 + 1.4), rz, cols=3, rows=1)

    # Elevated water tank at the back right: Anchor legs, Aqua tank, Cream bands and cap.
    tx, ty, tr = 3.7, 4.2, 1.55
    leg_top = 4.1
    for sx in (-1, 1):
        for sy in (-1, 1):
            lx, ly = tx + sx * 1.05, ty + sy * 1.05
            beam(b, (lx + sx * 0.25, ly + sy * 0.25, 0), (lx, ly, leg_top), 0.12, "Anchor")
    for z in (1.4, 2.8):
        for sx in (-1, 1):
            b.box((tx + sx * 1.13 - 0.06, ty - 1.1, z), (tx + sx * 1.13 + 0.06, ty + 1.1, z + 0.12), "Anchor")
        for sy in (-1, 1):
            b.box((tx - 1.1, ty + sy * 1.13 - 0.06, z), (tx + 1.1, ty + sy * 1.13 + 0.06, z + 0.12), "Anchor")
    b.cyl((tx, ty), tr + 0.25, leg_top - 0.15, leg_top + 0.05, "Cream", segments=10)
    b.cyl((tx, ty), tr, leg_top + 0.05, 6.6, "Aqua", segments=10, skip=("bottom", "top"))
    for z in (4.9, 6.0):
        b.cyl((tx, ty), tr + 0.06, z, z + 0.18, "Cream", segments=10, skip=("bottom", "top"))
    b.cyl((tx, ty), tr + 0.2, 6.6, 7.45, "Cream", segments=10, radius_top=0.3)
    b.cyl((tx, ty), 0.3, 7.45, 7.7, "Aqua", segments=6, radius_top=0.18)
    # a ladder up the front leg
    for lx in (tx - 0.35, tx + 0.05):
        b.box((lx, ty - tr - 0.12, 0), (lx + 0.06, ty - tr - 0.06, leg_top), "Cream", skip=("bottom", "top"))

    # Aqua pipes: pool -> pump house, pump house -> up into the tank.
    pipe_y(b, hy1, py0 + 0.1, 3.2, 0.35, 0.16)
    pipe_x(b, hx1 - 0.2, 6.0, -3.5, 0.35, 0.16)
    pipe_y(b, -3.66, 2.6, 6.0, 0.35, 0.16)
    pipe_x(b, tx + 0.4, 6.16, 2.6, 0.35, 0.16)
    pipe_y(b, 2.44, ty - 0.2, tx + 0.4, 0.35, 0.16)
    b.cyl((tx + 0.4, ty - 0.2), 0.16, 0.2, leg_top, "Aqua", segments=6, skip=("bottom",))
    for (cx, cy) in ((6.0, -3.5), (6.0, 2.6), (tx + 0.4, 2.6), (tx + 0.4, ty - 0.2)):
        b.cyl((cx, cy), 0.24, 0, 0.6, "Cream", segments=6, skip=("bottom",))

    # Front sign with a drop and a bolt, facing the street.
    plant_sign(b, -3.4, -5.3)

    # Greenery.
    tree(b, 0.0, 4.9, height=4.0, crown=1.0, seed=12)
    bush(b, -0.2, -5.6, r=0.55, seed=91)
    bush(b, -0.3, 2.9, r=0.4, seed=93)
    bush(b, 5.9, 5.8, r=0.5, colour="Lime", seed=94)
    return b.finish("building_utility_plant")


# --- 3D 14: telecom tower -----------------------------------------------------------------------

MAST_TOP = 19.0


def building_telecom_tower():
    b = B()
    lot(b)

    # Gravel pad (Cream) under the mast and the hut, a path to the front edge.
    pad = [(3.6 * math.cos(a), 3.6 * math.sin(a)) for a in [TAU * k / 6 + math.pi / 6 for k in range(6)]]
    b.prism([(x + 0.2, y + 0.3) for x, y in pad], 0, PAVE_TOP, "Cream", skip=("bottom",))
    paving(b, 2.0, -HALF, 3.2, -3.4)

    # Three-legged timber lattice mast: Earth legs and diagonals, Cream rings.
    cx, cy = 0.2, 0.3
    r0, r1 = 2.3, 0.45
    angles = [math.radians(90 + 120 * k) for k in range(3)]

    def leg_point(k, z):
        r = r0 + (r1 - r0) * z / MAST_TOP
        return (cx + r * math.cos(angles[k]), cy + r * math.sin(angles[k]), z)

    for k in range(3):
        b.box((leg_point(k, 0)[0] - 0.35, leg_point(k, 0)[1] - 0.35, 0), (leg_point(k, 0)[0] + 0.35,
              leg_point(k, 0)[1] + 0.35, 0.4), "Anchor", skip=("bottom",))
        beam(b, leg_point(k, 0), leg_point(k, MAST_TOP), 0.13, "Earth", caps=True)
    levels = [0.4, 3.6, 6.6, 9.4, 12.0, 14.4, 16.6]
    for i, z in enumerate(levels):
        if i > 0:
            for k in range(3):
                beam(b, leg_point(k, z), leg_point((k + 1) % 3, z), 0.1, "Cream")
        if i + 1 < len(levels):
            z2 = levels[i + 1]
            for k in range(3):
                a, c = (k, (k + 1) % 3) if i % 2 == 0 else ((k + 1) % 3, k)
                beam(b, leg_point(a, z), leg_point(c, z2), 0.06, "Earth")

    # Top: a Cream deck, three antenna panels, a pole with the Coral aviation light.
    b.cyl((cx, cy), 1.0, 16.6, 16.85, "Cream", segments=6, rotation=math.pi / 6)
    for k in range(3):
        a = math.radians(30 + 120 * k)
        with b.at((cx + 0.75 * math.cos(a), cy + 0.75 * math.sin(a), 0), rz=a):
            b.box((-0.12, -0.32, 17.0), (0.12, 0.32, 18.9), {"top": "Anchor", "side": "Cream"})
            b.box((-0.32, -0.05, 17.3), (0.0, 0.05, 17.45), "Anchor")
    b.cyl((cx, cy), 0.12, 16.85, 21.4, "Anchor", segments=5, skip=("bottom",))
    b.cyl((cx, cy), 0.28, 19.6, 19.85, "Cream", segments=6)
    b.cyl((cx, cy), 0.26, 21.4, 21.9, "Coral", segments=6, radius_top=0.14)

    # Dish facing the front-left, on the mast at 14 m.
    dz = 14.4
    da = math.radians(-120)
    with b.at((cx + 0.6 * math.cos(da), cy + 0.6 * math.sin(da), dz + 0.5), rz=da, ry=math.pi / 2):
        b.cyl((0, 0), 0.25, 0.0, 0.5, "Anchor", segments=6, skip=("bottom",))
        b.cyl((0, 0), 0.35, 0.5, 1.0, "Cream", segments=8, radius_top=1.0)
        b.cyl((0, 0), 0.08, 1.0, 1.55, "Anchor", segments=4, radius_top=0.03)

    # Climbing greenery up the legs.
    for k in range(3):
        for j, (z, r) in enumerate(((0.7, 0.7), (1.9, 0.55), (3.1, 0.45), (4.3, 0.35), (5.4, 0.28))):
            px, py, _ = leg_point(k, z)
            b.blob((px, py, z), r, "Leaf" if (j + k) % 2 == 0 else "Lime", subdivisions=1,
                   jitter=0.18, seed=100 + 10 * k + j, scale=(1, 1, 1.25))

    # Equipment hut with a small solar panel, front right.
    ux0, ux1, uy0, uy1, uz = 1.7, 4.4, -3.4, -1.3, 2.2
    b.box((ux0, uy0, PAVE_TOP), (ux1, uy1, uz), "Cream", skip=("bottom", "top"))
    for k in range(6):
        x = ux0 + 0.15 + k * 0.45
        b.box((x, uy0 - 0.07, 0.25), (x + 0.3, uy0, uz - 0.2), "Earth", skip=("+y", "bottom"))
    b.box((ux1, uy0 + 0.4, PAVE_TOP), (ux1 + 0.08, uy0 + 1.4, 1.9), "Coral")     # door
    b.box((ux0 - 0.3, uy0 - 0.3, uz), (ux1 + 0.3, uy1 + 0.3, uz + 0.25), {"top": "Anchor", "side": "Anchor"})
    hz = lambda x, y: uz + 0.35 + (y - uy0) * 0.45
    solar_panel(b, (ux0 + 0.1, uy0 - 0.1), (ux1 - 0.1, uy1 - 0.2), hz, cols=3, rows=1, lift=0.0)
    b.box((ux0 + 0.3, uy1 - 0.4, uz + 0.25), (ux1 - 0.3, uy1 - 0.3, hz(0, uy1 - 0.3) + 0.05), "Anchor", skip=("bottom",))
    # cable tray from the hut to the mast
    b.box((ux0 - 0.1, -1.2, 1.6), (ux0 + 0.1, -0.6, 1.75), "Ink")
    beam(b, (ux0 - 0.0, -1.0, 1.7), leg_point(1, 1.7), 0.05, "Ink")

    # Garden: trees and bushes around the pad.
    tree(b, -4.9, -4.6, height=4.4, crown=1.2, seed=14)
    tree(b, 5.0, 4.7, height=4.0, crown=1.0, seed=15, colours=("Lime", "Leaf"), detail=1)
    bush(b, -5.3, 4.6, r=0.75, seed=101)
    bush(b, 5.4, -1.0, r=0.6, colour="Lime", seed=102)
    bush(b, -1.6, -4.9, r=0.5, seed=103)
    return b.finish("building_telecom_tower")


# --- 3D 11: office building ---------------------------------------------------------------------

FLOOR_H = 3.0
SLAB_T = 0.35


def curtain_wall(b, x0, x1, y0, y1, z0, z1, spacing=2.4, skip=()):
    """An Ink glass box with Indigo mullions on every side not in `skip` ("-y", "+y", "-x", "+x")."""
    b.box((x0, y0, z0), (x1, y1, z1), "Ink", skip=("bottom", "top") + tuple(skip))
    m, d = 0.07, 0.1
    for side in ("-y", "+y"):
        if side in skip:
            continue
        y = y0 if side == "-y" else y1
        n = max(1, round((x1 - x0) / spacing))
        for k in range(1, n):
            x = x0 + (x1 - x0) * k / n
            lo, hi = (y - d, y) if side == "-y" else (y, y + d)
            b.box((x - m, lo, z0), (x + m, hi, z1), "Indigo", skip=("bottom", "top", "+y" if side == "-y" else "-y"))
    for side in ("-x", "+x"):
        if side in skip:
            continue
        x = x0 if side == "-x" else x1
        n = max(1, round((y1 - y0) / spacing))
        for k in range(1, n):
            y = y0 + (y1 - y0) * k / n
            lo, hi = (x - d, x) if side == "-x" else (x, x + d)
            b.box((lo, y - m, z0), (hi, y + m, z1), "Indigo", skip=("bottom", "top", "+x" if side == "-x" else "-x"))


def planters(b, x0, x1, y, z, seed, depth=0.6):
    """A row of Earth planter boxes along y with Leaf and Lime greenery spilling over."""
    b.box((x0, y - depth / 2, z), (x1, y + depth / 2, z + 0.45), "Earth", skip=("bottom",))
    n = max(2, round((x1 - x0) / 2.0))
    for k in range(n):
        x = x0 + (x1 - x0) * (k + 0.5) / n
        b.blob((x, y - 0.05, z + 0.5), 0.45, "Leaf" if k % 2 == 0 else "Lime",
               subdivisions=1, jitter=0.2, seed=seed + k, scale=(2.0, 0.95, 0.75))


def building_office():
    b = B()
    lot(b)
    paving(b, -HALF, -HALF, HALF, -4.4)
    paving(b, -1.6, -4.4, 1.6, -3.6)

    # Floors from the ground up: (x0, x1, y0, y1). Each steps back from the front, leaving a
    # green terrace on the slab below.
    floors = [(-5.2, 5.2, -3.6, 4.8), (-5.2, 5.2, -2.1, 4.8), (-4.6, 4.6, -0.6, 4.8), (-3.8, 3.8, 0.9, 4.6)]
    z = 0.0
    for i, (x0, x1, y0, y1) in enumerate(floors):
        z0 = z + (SLAB_T if i else LOT_TOP)
        z1 = z + FLOOR_H + (SLAB_T if i else 0)
        if i == 0:
            curtain_wall(b, x0, x1, y0, y1, z0, z1, skip=("-x",))
            # ground floor left side: the green wall (Leaf panel with lumps)
            b.box((x0, y0, z0), (x0 + 0.15, y1, z1), "Leaf", skip=("bottom", "top", "+x"))
        elif i == 1:
            curtain_wall(b, x0, x1, y0, y1, z0, z1, skip=("-x",))
            b.box((x0, y0, z0), (x0 + 0.15, y1, z1), "Leaf", skip=("bottom", "top", "+x"))
        else:
            curtain_wall(b, x0, x1, y0, y1, z0, z1)
        # Plum slab on top, overhanging
        o = 0.3
        b.box((x0 - o, y0 - o, z1), (x1 + o, y1 + o, z1 + SLAB_T), {"top": "Lime" if i == 3 else "Plum",
              "side": "Plum", "bottom": "Plum"})
        z = z1

    # Green wall lumps on the left side of the two lower floors.
    for k in range(4):
        y = -2.6 + k * 2.1
        for j, zz in enumerate((1.2, 3.1, 5.0)):
            if k * 3 + j in (4, 9):
                continue
            b.blob((-5.2, y + 0.5 * (j % 2), zz), 0.75, "Leaf" if (k + j) % 2 else "Lime", subdivisions=1,
                   jitter=0.2, seed=200 + k * 3 + j, scale=(0.35, 1.4, 1.2))

    # Terraces: planters along the front edges of slabs 1-3, with a bench on the first.
    tz = [FLOOR_H, 2 * FLOOR_H + SLAB_T, 3 * FLOOR_H + 2 * SLAB_T]
    for i in range(3):
        x0, x1, y0, _ = floors[i]
        z_top = tz[i] + SLAB_T
        planters(b, x0 + 0.1, x1 - 0.1, y0 - 0.05, z_top, seed=220 + 20 * i)
        if i < 2:
            b.box((x0 - 0.3, y0 + 0.3, z_top), (x0 + 0.2, floors[i + 1][2] - 0.1, z_top + 0.4), "Earth")
    b.box((1.5, -2.9, tz[0] + SLAB_T + 0.4), (3.3, -2.5, tz[0] + SLAB_T + 0.5), "Earth")       # bench
    b.box((1.6, -2.85, tz[0] + SLAB_T), (1.75, -2.55, tz[0] + SLAB_T + 0.4), "Anchor", skip=("bottom",))
    b.box((3.05, -2.85, tz[0] + SLAB_T), (3.2, -2.55, tz[0] + SLAB_T + 0.4), "Anchor", skip=("bottom",))
    with b.at((0, 0, tz[1] + SLAB_T)):       # a small tree on the second terrace
        b.box((3.0, -2.2, 0), (4.2, -1.0, 0.45), "Earth", skip=("bottom",))
        tree(b, 3.6, -1.6, height=2.9, crown=0.75, seed=17, detail=1)

    # Roof: green roof (Lime slab top), solar panels, a lift housing and bushes.
    roof = tz[2] + FLOOR_H + SLAB_T + SLAB_T
    x0, x1, y0, y1 = floors[3]
    tilt = math.radians(22)
    for i in range(3):
        px0 = x0 + 0.2 + i * 2.05
        z_of = lambda x, y: roof + 0.25 + (y - 1.5) * math.tan(tilt)
        solar_panel(b, (px0, 1.5), (px0 + 1.8, 3.0), z_of, cols=2, rows=1, lift=0.0)
        b.box((px0 + 0.2, 2.85, roof), (px0 + 1.6, 2.95, z_of(0, 2.9)), "Anchor", skip=("bottom",))
    b.box((1.4, 1.1, roof), (3.4, 3.0, roof + 1.2), {"top": "Plum", "side": "Cream"})
    b.box((1.9, 1.05, roof), (2.9, 1.1, roof + 0.95), "Indigo")
    for k, (bx, by) in enumerate(((-3.0, 4.0), (-0.6, 4.1), (3.0, 3.8))):
        bush(b, bx, by, roof, r=0.38, colour="Leaf" if k % 2 else "Lime", seed=260 + k)

    # Entrance: an Indigo canopy and door in the ground-floor glass.
    fy = floors[0][2]
    b.box((-1.2, fy - 0.12, LOT_TOP), (1.2, fy, 2.6), "Indigo")
    b.box((-1.0, fy - 0.16, LOT_TOP), (1.0, fy - 0.12, 2.4), "Ink")
    b.box((-1.7, fy - 1.6, 2.8), (1.7, fy, 3.0), {"top": "Plum", "side": "Plum", "bottom": "Cream"})
    b.box((-1.05, fy - 0.2, 2.35), (1.05, fy - 0.16, 2.45), "Cream")

    # Forecourt and garden: planter trees, bushes.
    for tx_ in (-4.6, 4.9):
        b.box((tx_ - 0.6, -5.7, 0), (tx_ + 0.6, -4.5, 0.55), "Earth", skip=("bottom",))
        tree(b, tx_, -5.1, height=4.3, crown=1.0, seed=18 if tx_ < 0 else 19, detail=1)
    bush(b, 5.8, 1.0, r=0.6, seed=271)
    bush(b, -5.8, 5.7, r=0.5, seed=273)
    return b.finish("building_office")


MODELS = [building_utility_plant, building_telecom_tower, building_office]


def build_all():
    lines = []
    for make in MODELS:
        build.clear_scene()
        obj = make()
        lines.append(build.publish(obj, CATEGORY))
    for line in lines:
        print(line)
    return lines


if __name__ == "__main__":
    build_all()
