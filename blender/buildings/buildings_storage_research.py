"""Utility storage and research centre (3D 13, spec 036; 3D 21, spec 060; D-136, D-146, D-147,
D-148, D-151, D-154).

    building_utility_storage   stored water and energy at a glance (Utilities: Aqua + Cream):
                               two white water tanks with Aqua bands under planted domes, joined
                               by an Aqua pipe; an Aqua battery block with Cream end caps, four
                               charge bars and a solar roof, fed by an Ink cable on low posts;
                               the plant's front sign with a drop and a bolt
    building_research_centre   a contemporary research campus (Education: Rose + Cream): a timber
                               ground floor with a full glass front and a Rose door under a
                               cantilevered glass upper floor behind timber slats; a green roof
                               with a Rose edge, an observatory dome, antenna dishes and solar
                               panels; a test garden of planting beds and a small greenhouse

One look each, no variants (spec 066 V1). Same lot conventions as buildings.py: a 12.8 x 12.8 m
lot (within 13 x 13 m on its 20 m cell, D-104), origin at the centre of the base, bottom at
z = 0, front toward -Y (Godot +Z).

Run headless:  blender -b --factory-startup -P blender/buildings/buildings_storage_research.py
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
importlib.reload(palette)
importlib.reload(build)
importlib.reload(buildings)
importlib.reload(buildings_services)
from buildings import (B, HALF, LOT_TOP, PAVE_TOP, TAU, lot, paving, tree, bush,  # noqa: E402
                       solar_panel, window, window_x, glass_room)
from buildings_services import (beam, pipe_y, plant_sign, cypress, flowers, bench, planters)  # noqa: E402

CATEGORY = "buildings"


# --- 3D 13: utility storage ---------------------------------------------------------------------

def building_utility_storage():
    b = B()
    lot(b)
    paving(b, -5.9, -3.6, 5.9, 5.0, colour="Cream", top=PAVE_TOP)
    paving(b, -0.8, -HALF, 0.8, -3.6)

    # Water: two white tanks with Aqua bands, each under a planted Leaf dome.
    for k, (tx, ty) in enumerate(((-3.5, 2.6), (-3.5, -1.2))):
        r, top = 1.6, 3.6
        b.cyl((tx, ty), r + 0.15, 0, 0.35, "Anchor", segments=10)
        b.cyl((tx, ty), r, 0.35, top, "Cream", segments=10, skip=("bottom", "top"))
        for z in (1.0, 2.6):
            b.cyl((tx, ty), r + 0.06, z, z + 0.3, "Aqua", segments=10, skip=("bottom", "top"))
        b.cyl((tx, ty), r + 0.15, top, top + 0.25, "Cream", segments=10)
        b.dome((tx, ty), r, top + 0.25, "Leaf", segments=10, rings=3, height=1.15)
        bush(b, tx - 0.4, ty + 0.2, top + 1.05, r=0.45, colour="Lime", seed=501 + k)
        bush(b, tx + 0.5, ty - 0.3, top + 0.8, r=0.38, colour="Leaf", seed=503 + k)
        b.cyl((tx + 1.1, ty - 0.6), 0.22, 0.35, 1.0, "Aqua", segments=6)          # valve
    pipe_y(b, -1.2 + 1.55, 2.6 - 1.55, -3.5, 1.6, 0.2, "Aqua")
    b.cyl((-3.5, 0.7), 0.3, 1.25, 1.95, "Aqua", segments=6)

    # Energy: an Aqua battery block with Cream end caps, four charge bars and a solar roof.
    bx0, bx1, by0, by1, bh = 0.6, 5.4, -1.8, 2.6, 2.7
    b.box((bx0, by0, 0), (bx1, by1, bh), "Aqua", skip=("bottom",))
    for xa, xb in ((bx0 - 0.25, bx0 + 0.5), (bx1 - 0.5, bx1 + 0.25)):
        b.box((xa, by0 - 0.2, 0), (xb, by1 + 0.2, bh + 0.25), "Cream", skip=("bottom",))
    for k in range(4):
        x = 1.6 + k * 0.85
        b.box((x, by0 - 0.08, 0.5), (x + 0.5, by0, 2.1), "Ink", skip=("+y",))
        b.box((x + 0.08, by0 - 0.12, 0.58), (x + 0.42, by0 - 0.08, 0.58 + (1.4 if k < 3 else 0.7)),
              "Lime", skip=("+y",))
    z_of = lambda x, y: bh + 0.45 + (y - by0) * 0.12
    solar_panel(b, (bx0 + 0.6, by0 + 0.1), (bx1 - 0.6, by1 - 0.1), z_of, cols=3, rows=2, lift=0.0)
    for x in (bx0 + 0.8, bx1 - 0.8):
        for y in (by0 + 0.3, by1 - 0.3):
            b.box((x - 0.06, y - 0.06, bh), (x + 0.06, y + 0.06, z_of(x, y)), "Anchor", skip=("bottom",))
    # An Ink cable on low Anchor posts from the tanks to the battery.
    cz = 1.3
    for x in (-1.6, -0.2):
        b.box((x - 0.07, 0.4 - 0.07, 0), (x + 0.07, 0.4 + 0.07, cz), "Anchor", skip=("bottom",))
    beam(b, (-1.9, 0.4, cz), (bx0 - 0.25, 0.4, cz), 0.05, "Ink", caps=True)

    # Front: the sign with a drop and a bolt; planters, trees and bushes.
    plant_sign(b, 2.9, -4.6)
    tree(b, -5.2, -5.2, height=4.2, crown=1.05, seed=507, detail=1)
    for k, x in enumerate((-2.0, 0.6, 3.2)):
        b.blob((x, 5.8, 0.5), 0.6, "Leaf" if k % 2 else "Lime", subdivisions=1, jitter=0.12, seed=509 + k, scale=(1.6, 0.7, 0.85))
    bush(b, 5.7, -3.2, r=0.55, seed=512)
    bush(b, -2.0, -4.8, r=0.5, colour="Lime", seed=513)
    return b.finish("building_utility_storage")


# --- 3D 21: research centre ---------------------------------------------------------------------

def dish(b, x, y, z, r=0.6, tilt=-50, turn=0.0):
    """A Cream antenna dish on an Anchor post, facing up and out."""
    b.cyl((x, y), 0.07, z, z + 0.9, "Anchor", segments=5, skip=("bottom",))
    with b.at((x, y, z + 0.9), rz=turn, rx=math.radians(tilt)):
        b.cyl((0, 0), r, 0, 0.28, "Cream", segments=8, radius_top=r * 0.25)
        b.cyl((0, 0), 0.05, 0.0, 0.55, "Anchor", segments=4)


def building_research_centre():
    b = B()
    lot(b)
    paving(b, -2.2, -HALF, 6.0, -3.4)
    gx0, gx1, gy0, gy1, gh = -3.8, 4.2, -1.8, 4.2, 3.3
    ux0, ux1, uy0, uy1 = -4.2, 4.8, -2.9, 4.4
    sl = 0.3
    uz0, uz1 = gh + sl, gh + sl + 3.2

    # Ground floor: timber walls with a full glass front (Cream mullions) and a Rose door.
    b.box((gx0, gy0, 0), (gx1, gy1, gh), "Earth", skip=("bottom", "top"))
    window(b, gx0 + 0.3, 1.0, 0.15, gh - 0.3, gy0, mullions=3)
    window(b, 2.4, gx1 - 0.3, 0.15, gh - 0.3, gy0, mullions=1)
    b.box((1.2, gy0 - 0.12, 0), (2.2, gy0, 2.6), "Rose")
    window_x(b, gy0 + 0.6, gy1 - 0.6, 0.9, 2.5, gx1, mullions=3, face=1)
    # Floor slab and the cantilevered glass upper floor behind Earth timber slats.
    b.box((ux0, uy0, gh), (ux1, uy1, gh + sl), {"top": "Cream", "side": "Cream", "bottom": "Cream"})
    b.box((ux0 + 0.2, uy0 + 0.2, uz0), (ux1 - 0.2, uy1 - 0.2, uz1), "Ink", skip=("bottom", "top"))
    for k in range(16):
        x = ux0 + 0.35 + k * 0.56
        b.box((x, uy0 + 0.02, uz0), (x + 0.14, uy0 + 0.16, uz1), "Earth", skip=("bottom", "top"))
    for k in range(12):
        y = uy0 + 0.35 + k * 0.6
        b.box((ux1 - 0.16, y, uz0), (ux1 - 0.02, y + 0.14, uz1), "Earth", skip=("bottom", "top"))
    for x in (ux0 + 0.1, ux1 - 0.1):
        for y in (uy0 + 0.1, uy1 - 0.1):
            b.box((x - 0.12, y - 0.12, uz0), (x + 0.12, y + 0.12, uz1), "Cream", skip=("bottom", "top"))
    # Roof: a Rose-edged slab with a green roof, the observatory, dishes and solar panels.
    b.box((ux0 - 0.25, uy0 - 0.25, uz1), (ux1 + 0.25, uy1 + 0.25, uz1 + 0.4), {"top": "Cream", "side": "Rose", "bottom": "Cream"})
    rt = uz1 + 0.4
    b.box((ux0 + 0.3, uy0 + 1.9, rt), (ux1 - 0.3, uy1 - 0.3, rt + 0.06), "Lime", skip=("bottom",))
    ox, oy = -1.8, 1.8
    b.cyl((ox, oy), 1.6, rt, rt + 1.0, "Cream", segments=10, skip=("bottom",))
    b.dome((ox, oy), 1.6, rt + 1.0, "Cream", segments=10, rings=3, height=1.4)
    with b.at((ox, oy, rt + 1.5), rz=math.radians(-60), rx=math.radians(-50)):
        b.cyl((0, 0), 0.32, 0.0, 1.75, "Cream", segments=6)
        b.cyl((0, 0), 0.24, 1.75, 1.8, "Ink", segments=6)
    b.cyl((ox, oy), 1.68, rt + 0.6, rt + 0.85, "Rose", segments=10, skip=("bottom", "top"))
    dish(b, 2.6, 3.4, rt, r=0.65, tilt=-45, turn=math.radians(30))
    dish(b, 3.9, 2.4, rt, r=0.5, tilt=-55, turn=math.radians(-20))
    tilt = math.radians(22)
    for k in range(3):
        px = ux0 + 0.4 + k * 1.6
        z_of = lambda x, y: rt + 0.25 + (y - (uy0 + 0.3)) * math.tan(tilt)
        solar_panel(b, (px, uy0 + 0.3), (px + 1.4, uy0 + 1.6), z_of, cols=2, rows=1, lift=0.0)
    for k, (x, y) in enumerate(((1.4, 0.0), (3.8, -1.6), (0.6, 3.8))):
        bush(b, x, y, rt, r=0.4, colour="Leaf" if k % 2 else "Lime", seed=521 + k)
    # Rose canopy over the door; Rose sign band on the slab edge.
    b.box((0.8, gy0 - 1.4, 2.8), (2.6, gy0, 2.98), {"top": "Rose", "side": "Rose", "bottom": "Cream"})

    # Test garden on the front left: planting beds in rows, a small greenhouse, labels; a tree.
    for k in range(4):
        y = -6.0 + k * 1.05
        b.box((-6.0, y, 0), (-2.8, y + 0.7, 0.3), {"top": "Earth", "side": "Earth"}, skip=("bottom",))
        for j in range(3):
            b.blob((-5.4 + j * 1.05, y + 0.35, 0.38), 0.32, ("Leaf", "Lime", "Leaf")[(j + k) % 3], subdivisions=1,
                   jitter=0.15, seed=530 + k * 3 + j, scale=(1.2, 0.8, 0.8))
        b.box((-2.95, y + 0.3, 0.3), (-2.85, y + 0.4, 0.8), "Rose")
    glass_room(b, -6.0, 0.4, -4.5, 2.4, LOT_TOP, 2.0, seed=541)
    b.box((-6.1, 0.3, 2.0), (-4.4, 2.5, 2.16), {"top": "Lime", "side": "Earth", "bottom": "Earth"})
    bench(b, 4.6, -4.8, z=PAVE_TOP, length=1.6)
    tree(b, -1.2, -5.2, height=4.4, crown=1.05, seed=543, detail=1)
    cypress(b, 5.7, 5.6, height=4.4, r=0.5)
    cypress(b, -5.8, 5.6, height=4.0, r=0.45, colour="Lime")
    bush(b, 5.7, 0.4, r=0.5, seed=545)
    return b.finish("building_research_centre")


MODELS = [building_utility_storage, building_research_centre]


def build_all():
    lines = []
    for make in MODELS:
        build.clear_scene()
        lines.append(build.publish(make(), CATEGORY))
    for line in lines:
        print(line)
    return lines


if __name__ == "__main__":
    build_all()
