"""Workshops of the upper industry tiers, with their variants (3D 07, 3D 08, 3D 39; spec 050,
spec 066; D-136, D-146, D-147, D-148, D-149). Industry identity: Amber + Sun.

    building_workshop_processing     intermediate tier (variant a): an Amber vaulted hall with solar
                                     strips on its flanks, a lunette window and a striped gate;
                                     three processing tanks joined by pipes, fed by a conveyor
                                     carrying crates up to a hopper
    building_workshop_hightech       high-tech tier (variant a): a two-storey rounded glass capsule,
                                     a green roof ringed by an Amber slab with a Glass clean-room
                                     dome and an antenna, a plaza with a reflecting pool
    building_workshop_processing_b   a processing plant: a flat-roofed Cream plant with an Amber
                                     roof and solar panels, a row of four Sun-capped silos linked
                                     by a gantry, a loading dock with a Sun truck
    building_workshop_processing_c   a recycling centre: an open sorting shed under an Amber solar
                                     roof, four coloured sorting bins, a compactor, bales and a
                                     round recycling sign
    building_workshop_hightech_b     a sawtooth clean factory: a white hall with Lime green slopes
                                     and Ink north lights on its sawtooth roof, an Amber edge,
                                     ribbon windows and an Amber canopy
    building_workshop_hightech_c     a drone lab: an octagonal two-storey lab with a glass upper
                                     floor, a rooftop landing pad with two drones, a Sun hangar door
                                     and an antenna

Variants b and c (D-149) are picked by the cell (spec 066). Same lot conventions as buildings.py:
a 12.8 x 12.8 m lot (within 13 x 13 m on its 20 m cell, D-104), origin at the centre of the base,
bottom at z = 0, front toward -Y (Godot +Z).

Run headless:  blender -b --factory-startup -P blender/buildings/buildings_industry.py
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
                       solar_panel, window, window_x, offset)
from buildings_services import (beam, pipe_x, pipe_y, cypress, flowers, flat_poly, octagon,  # noqa: E402
                                railing, bench, solar_lamp, planters)

CATEGORY = "buildings"


# --- shared pieces ------------------------------------------------------------------------------

def arch(cx, half_w, z0, rise, n=8):
    """Points (x, z) of a half-ellipse from (cx - half_w, z0) over to (cx + half_w, z0)."""
    return [(cx - half_w * math.cos(math.pi * k / n), z0 + rise * math.sin(math.pi * k / n)) for k in range(n + 1)]


def panel_on_facet(b, p0, p1, y0, y1, cols, rows=1, inset=0.15):
    """A solar panel lying on the sloped facet from (x, z) p0 to p1 (p0.x < p1.x), between y0 and y1."""
    (xa, za), (xb, zb) = p0, p1
    alpha = math.atan2(zb - za, xb - xa)
    w = math.hypot(xb - xa, zb - za)
    with b.at(((xa + xb) / 2, 0, (za + zb) / 2), ry=-alpha):
        solar_panel(b, (-w / 2 + inset, y0), (w / 2 - inset, y1), lambda x, y: 0.0, cols=cols, rows=rows, lift=-0.04)


def roller_gate(b, x0, x1, z1, wall_y, bands=7):
    """A Sun and Amber striped roller gate in an Anchor frame on a wall facing -Y."""
    b.box((x0 - 0.2, wall_y - 0.12, 0), (x1 + 0.2, wall_y, z1 + 0.25), "Anchor")
    for k in range(bands):
        b.box((x0, wall_y - 0.18, k * z1 / bands), (x1, wall_y - 0.12, (k + 1) * z1 / bands),
              "Sun" if k % 2 == 0 else "Amber", skip=("+y", "bottom"))


def tank(b, x, y, r, z0, z1, cap, band_z=(), colour="Cream", band="Amber", segments=8):
    """A vertical tank: walls, Amber bands, a conical cap rising `cap` and a small hatch."""
    b.cyl((x, y), r, z0, z1, colour, segments=segments, skip=("bottom", "top"))
    for z in band_z:
        b.cyl((x, y), r + 0.05, z, z + 0.25, band, segments=segments, skip=("bottom", "top"))
    b.cyl((x, y), r + 0.08, z1, z1 + cap, band, segments=segments, radius_top=0.22)
    b.cyl((x, y), 0.22, z1 + cap, z1 + cap + 0.15, "Anchor", segments=6)


def crate(b, x, y, z, s=0.6, colour="Sun"):
    b.box((x - s / 2, y - s / 2, z), (x + s / 2, y + s / 2, z + s), colour)


def conveyor(b, p0, p1, width=0.8, legs=3, crates=3):
    """A sloped conveyor from p0 to p1 (x, y, z of the belt's centre line): a Cream frame with an
    Ink belt, Anchor legs and Sun crates riding on it."""
    dx, dy, dz = (p1[i] - p0[i] for i in range(3))
    length = math.sqrt(dx * dx + dy * dy + dz * dz)
    heading = math.atan2(dy, dx)
    pitch = math.atan2(dz, math.hypot(dx, dy))
    with b.at(p0, rz=heading, ry=-pitch):
        b.box((0, -width / 2, -0.3), (length, width / 2, 0.0), "Cream")
        b.box((0, -width / 2 + 0.1, 0.0), (length, width / 2 - 0.1, 0.04), "Ink", skip=("bottom",))
        for k in range(crates):
            t = length * (k + 0.6) / (crates + 0.4)
            b.box((t - 0.25, -0.25, 0.04), (t + 0.25, 0.25, 0.5), "Sun" if k % 2 == 0 else "Amber", skip=("bottom",))
    for k in range(legs):
        t = (k + 0.5) / legs
        x, y, z = (p0[i] + (p1[i] - p0[i]) * t for i in range(3))
        b.box((x - 0.08, y - 0.08, 0), (x + 0.08, y + 0.08, z - 0.3), "Anchor", skip=("bottom", "top"))


def stadium(cx, cy, half_straight, r, n_end=5):
    """Counter-clockwise outline of a stadium (rounded ends along X)."""
    pts = []
    for k in range(n_end + 1):                       # right end, from bottom to top
        a = -math.pi / 2 + math.pi * k / n_end
        pts.append((cx + half_straight + r * math.cos(a), cy + r * math.sin(a)))
    for k in range(n_end + 1):                       # left end, from top to bottom
        a = math.pi / 2 + math.pi * k / n_end
        pts.append((cx - half_straight + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def antenna(b, x, y, z0, h, dish=True):
    b.cyl((x, y), 0.08, z0, z0 + h, "Anchor", segments=6, skip=("bottom",))
    b.cyl((x, y), 0.16, z0 + h, z0 + h + 0.2, "Sun", segments=6)
    for z in (z0 + h * 0.45, z0 + h * 0.75):
        b.box((x - 0.4, y - 0.03, z), (x + 0.4, y + 0.03, z + 0.06), "Anchor")
    if dish:
        with b.at((x + 0.1, y - 0.1, z0 + h * 0.3), rx=math.radians(-60)):
            b.cyl((0, 0), 0.45, 0, 0.18, "Cream", segments=8, radius_top=0.1)


# --- 3D 07: intermediate workshop (processing) -------------------------------------------------

def building_workshop_processing():
    b = B()
    lot(b)
    paving(b, -HALF, -HALF, HALF, -2.9)
    x0, x1, y0, y1 = -5.8, 1.0, -2.6, 5.6
    wall = 3.6
    cx, hw, rise = (x0 + x1) / 2, (x1 - x0) / 2 + 0.25, 2.9

    # Hall: Cream walls, a Sun band, an Amber vault overhanging front and back.
    b.box((x0, y0, 0), (x1, y1, wall), "Cream", skip=("bottom", "top"))
    b.box((x0 - 0.06, y0 - 0.06, wall - 0.4), (x1 + 0.06, y1 + 0.06, wall), "Sun", skip=("bottom",))
    prof = arch(cx, hw, wall, rise, n=8)
    sides = ["Amber"] * 8 + ["Cream"]                  # the closing edge is the soffit
    b.extrude(prof, "y", y0 - 0.35, y1 + 0.3, sides, cap="Amber")
    for k in (1, 2, 5, 6):                             # solar strips on the flanks
        panel_on_facet(b, prof[k], prof[k + 1], y0 + 0.2, y1 - 0.4, cols=1, rows=4)
    # Lunette: a Cream-framed Ink window in the vault's front end.
    lun = arch(cx, hw - 0.9, wall + 0.05, rise - 0.8, n=6)
    b.extrude(lun, "y", y0 - 0.42, y0 - 0.36, ["Cream"] * 7, cap="Cream")
    lun_in = arch(cx, hw - 1.15, wall + 0.12, rise - 1.1, n=6)
    b.extrude(lun_in, "y", y0 - 0.46, y0 - 0.42, ["Ink"] * 7, cap="Ink")
    for k in (2, 4):
        mx = lun_in[k][0] if k == 2 else lun_in[k][0]
        b.box((mx - 0.06, y0 - 0.5, wall + 0.12), (mx + 0.06, y0 - 0.46, lun_in[k][1]), "Cream")

    # Front: striped gate and a door; side windows.
    roller_gate(b, -5.0, -1.9, 3.0, y0)
    b.box((-1.2, y0 - 0.1, 0), (-0.2, y0, 2.3), "Sun")
    for ya in (-1.6, 1.0, 3.6):
        window_x(b, ya, ya + 1.5, 1.8, 2.9, x0, mullions=1)
        window_x(b, ya, ya + 1.5, 1.8, 2.9, x1, mullions=1, face=1)

    # Processing tanks on the right, joined by pipes to each other and to the hall.
    tank(b, 3.1, 2.4, 1.0, 0.0, 5.0, 1.2, band_z=(1.4, 3.6))
    tank(b, 5.2, 2.0, 0.85, 0.0, 4.2, 1.0, band_z=(1.2, 3.0))
    tank(b, 4.3, 4.7, 0.9, 0.0, 5.6, 1.25, band_z=(1.6, 4.0))
    b.cyl((4.3, 4.7), 0.1, 6.85, 7.2, "Anchor", segments=6)
    pipe_x(b, x1, 2.15, 2.4, 4.3, 0.16, "Anchor")
    pipe_x(b, 4.0, 4.45, 2.2, 2.4, 0.14, "Anchor")
    pipe_y(b, 2.95, 3.85, 3.7, 3.2, 0.14, "Anchor")
    # Hopper at the top of the conveyor, over the front tank.
    b.cyl((3.1, 0.6), 0.85, 3.6, 4.6, "Amber", segments=6, radius_top=1.15)
    b.cyl((3.1, 0.6), 0.25, 2.9, 3.6, "Anchor", segments=6)
    for sx in (-1, 1):
        b.box((3.1 + sx * 0.75 - 0.07, 0.53, 0), (3.1 + sx * 0.75 + 0.07, 0.67, 3.7), "Anchor", skip=("bottom",))
    conveyor(b, (3.1, -5.4, 0.9), (3.1, -0.4, 4.4), width=0.8, legs=3, crates=3)

    # Yard: crate stacks by the conveyor's foot, a planter tree, a hedge and trees at the back.
    for (x, y, z, c) in ((4.6, -5.4, 0, "Earth"), (5.4, -5.4, 0, "Sun"), (4.6, -4.6, 0, "Amber"), (4.6, -5.4, 0.7, "Sun")):
        crate(b, x, y, z, 0.7, c)
    b.box((-6.0, -5.9, 0), (-4.8, -4.7, 0.55), "Earth", skip=("bottom",))
    tree(b, -5.4, -5.3, height=4.4, crown=1.1, seed=91, detail=1)
    for k in range(3):
        b.blob((-4.6 + k * 1.9, 5.8, 0.5), 0.6, "Leaf", subdivisions=1, jitter=0.12, seed=93 + k, scale=(1.6, 0.7, 0.85))
    bush(b, 5.7, 5.7, r=0.5, seed=97)
    bush(b, 1.8, 5.8, r=0.5, colour="Lime", seed=98)
    return b.finish("building_workshop_processing")


# --- 3D 08: high-tech workshop -----------------------------------------------------------------

def building_workshop_hightech():
    b = B()
    lot(b)
    paving(b, -HALF, -HALF, HALF, -1.6)
    cy = 1.7
    out = stadium(0.0, cy, 2.2, 2.6, n_end=5)         # x -4.8..4.8, y -0.9..4.3
    g0, g1, s1, u1, roof = LOT_TOP, 3.3, 3.6, 6.8, 7.2

    # Two glass storeys with Cream slab bands; Cream mullions at the outline's corners.
    b.extrude(out, "z", g0, g1, "Ink", skip=("cap0", "cap1"))
    b.extrude(offset(out, 0.3), "z", g1, s1, "Cream", cap="Cream")
    b.extrude(offset(out, 0.15), "z", s1, u1, "Ink", skip=("cap0", "cap1"))
    for x, y in out:
        b.cyl((x, y), 0.08, g0, g1, "Cream", segments=4, skip=("bottom", "top"))
    for x, y in offset(out, 0.15):
        b.cyl((x, y), 0.08, s1, u1, "Cream", segments=4, skip=("bottom", "top"))
    b.extrude(offset(out, 0.06), "z", 0.0, 0.45, "Cream", cap="Cream", skip=("cap0",))
    # Planters spilling over the slab ledge at the front.
    planters(b, -4.0, -1.4, -1.05, s1, seed=111, depth=0.5)
    planters(b, 1.4, 4.0, -1.05, s1, seed=114, depth=0.5)
    # Roof: an Amber slab ring round a green roof.
    b.extrude(offset(out, 0.45), "z", u1, roof, "Amber", cap="Amber")
    flat_poly(b, offset(out, -0.2), roof + 0.01, "Lime")

    # Glass clean-room dome with plants inside; antenna; solar panels.
    dx, dy = 1.7, cy + 0.3
    b.cyl((dx, dy), 1.75, roof, roof + 0.3, "Cream", segments=8, rotation=math.pi / 8)
    bush(b, dx - 0.5, dy - 0.2, roof + 0.25, r=0.6, seed=101)
    bush(b, dx + 0.55, dy + 0.35, roof + 0.25, r=0.5, colour="Lime", seed=102)
    b.dome((dx, dy), 1.6, roof + 0.3, "Glass", segments=8, rings=3, height=1.7)
    b.cyl((dx, dy), 0.15, roof + 1.95, roof + 2.25, "Amber", segments=6)
    antenna(b, -3.4, cy + 0.6, roof, 2.1)
    tilt = math.radians(20)
    for k in range(2):
        px = -2.6 + k * 1.55
        z_of = lambda x, y: roof + 0.25 + (y - (cy - 1.3)) * math.tan(tilt)
        solar_panel(b, (px, cy - 1.3), (px + 1.35, cy + 0.1), z_of, cols=2, rows=1, lift=0.0)
    # Entrance: an Amber canopy and door in the front glass.
    fy = cy - 2.6
    b.box((-1.0, fy - 0.12, g0), (1.0, fy, 2.5), "Amber")
    b.box((-0.8, fy - 0.16, g0), (0.8, fy - 0.12, 2.3), "Ink")
    b.box((-1.6, fy - 1.5, 2.7), (1.6, fy, 2.9), {"top": "Amber", "side": "Amber", "bottom": "Cream"})
    for x in (-1.4, 1.4):
        b.cyl((x, fy - 1.3), 0.07, PAVE_TOP, 2.7, "Cream", segments=6, skip=("bottom",))

    # Plaza: a reflecting pool in a Cream rim, benches, planter trees, cypresses at the back.
    px0, px1, py0, py1 = -5.6, -1.6, -5.6, -3.0
    b.box((px0, py0, 0), (px1, py1, 0.35), "Cream", skip=("bottom",))
    b.box((px0 + 0.25, py0 + 0.25, 0.35), (px1 - 0.25, py1 - 0.25, 0.36), "Anchor", skip=("bottom",))
    b.box((px0 + 0.8, py0 + 1.0, 0.36), (px0 + 2.2, py0 + 1.1, 0.37), "Cream", skip=("bottom",))
    bench(b, 0.0, -4.9, z=PAVE_TOP, length=1.8)
    for tx in (3.2, 5.3):
        b.box((tx - 0.6, -5.7, 0), (tx + 0.6, -4.5, 0.55), "Earth", skip=("bottom",))
        tree(b, tx, -5.1, height=4.3, crown=1.0, seed=105 + int(tx), detail=1)
    for k, x in enumerate((-5.6, -4.4, 4.6, 5.7)):
        cypress(b, x, 5.6, height=4.0 if k % 2 else 4.6, r=0.5, colour="Leaf" if k % 2 else "Lime")
    bush(b, -5.7, 1.0, r=0.6, seed=109)
    bush(b, 5.7, 0.4, r=0.55, colour="Lime", seed=110)
    return b.finish("building_workshop_hightech")


# --- 3D 39: variants of the intermediate workshop -----------------------------------------------

def truck(b, x, y, rz=0.0, cab="Sun", box="Cream"):
    """A chunky inflated electric truck, its cab toward local -Y: a tall cab on a short body,
    big wheels pushed to the corners, a round lamp and a solar roof on the box."""
    with b.at((x, y, 0), rz=rz):
        for wx in (-0.85, 0.85):
            for wy in (-1.25, 1.35):
                with b.at((wx, wy, 0.45), ry=math.pi / 2):
                    b.cyl((0, 0), 0.45, -0.22, 0.22, "Ink", segments=8)
        b.box((-0.95, -1.9, 0.4), (0.95, 2.0, 0.95), "Anchor")                       # chassis
        b.box((-0.9, -1.85, 0.95), (0.9, -0.6, 2.5), cab)                             # cab
        b.box((-0.75, -1.9, 1.75), (0.75, -1.85, 2.3), "Ink", skip=("+y",))           # windscreen
        b.box((-1.0, -2.05, 0.4), (1.0, -1.85, 0.75), "Cream")                         # bumper
        b.box((-0.92, -0.5, 0.95), (0.92, 2.05, 2.7), box)                            # cargo box
        b.box((-0.8, -0.4, 2.7), (0.8, 1.95, 2.78), "Anchor")                         # solar roof
        for sx in (-0.6, 0.6):
            with b.at((sx, -2.05, 0.6), rx=math.pi / 2):
                b.cyl((0, 0), 0.14, 0, 0.05, "Sun", segments=6)


def building_workshop_processing_b():
    """A processing plant: Cream plant with an Amber roof, four Sun-capped silos and a gantry."""
    b = B()
    lot(b)
    paving(b, -HALF, -HALF, 1.0, -3.0)
    x0, x1, y0, y1, h = -5.8, 1.0, -3.0, 2.6, 4.2

    # Plant: Cream walls, a Sun band, an Amber roof slab with two rows of tilted solar panels.
    b.box((x0, y0, 0), (x1, y1, h), "Cream", skip=("bottom", "top"))
    b.box((x0 - 0.06, y0 - 0.06, h - 0.45), (x1 + 0.06, y1 + 0.06, h - 0.1), "Sun", skip=("bottom",))
    b.box((x0 - 0.35, y0 - 0.35, h), (x1 + 0.35, y1 + 0.35, h + 0.4), {"top": "Amber", "side": "Amber", "bottom": "Cream"})
    rt = h + 0.4
    for ya in (y0 + 0.4, y0 + 2.9):
        z_of = (lambda ya_: (lambda x, y: rt + 0.2 + (y - ya_) * 0.4))(ya)
        solar_panel(b, (x0 + 0.3, ya), (x1 - 0.3, ya + 1.9), z_of, cols=5, rows=1, lift=0.0)
        b.box((x0 + 0.5, ya + 1.75, rt), (x1 - 0.5, ya + 1.85, z_of(0, ya + 1.8)), "Anchor", skip=("bottom",))
    # Loading dock: a raised Anchor platform, a striped gate, a door and windows.
    b.box((-5.6, y0 - 0.8, 0), (-1.8, y0, 0.9), {"top": "Cream", "side": "Anchor"}, skip=("bottom",))
    roller_gate(b, -5.2, -2.2, 3.3, y0)
    b.box((-0.9, y0 - 0.1, 0), (0.1, y0, 2.3), "Sun")
    window(b, -1.2, 0.6, 2.6, 3.4, y0, mullions=1)
    for ya in (-2.2, 0.2):
        window_x(b, ya, ya + 1.6, 1.4, 3.0, x0, mullions=1)
        window_x(b, ya, ya + 1.6, 1.4, 3.0, x1, mullions=1, face=1)
    truck(b, -2.9, -5.2, rz=math.pi / 2)

    # Four silos in a row at the back, Sun cones, joined by an Anchor gantry with a Sun walkway.
    xs = (-4.6, -2.0, 0.6, 3.2)
    for k, x in enumerate(xs):
        top = 5.6 if k % 2 == 0 else 5.2
        tank(b, x, 4.5, 1.05, 0.0, top, 1.0, band_z=(1.5, 3.6), band="Sun")
        b.box((x - 1.0, 4.4, 0), (x + 1.0, 4.6, 0.25), "Anchor", skip=("bottom",))
    gz = 6.9
    b.box((xs[0] - 0.3, 4.25, gz), (xs[-1] + 0.3, 4.75, gz + 0.18), {"top": "Sun", "side": "Anchor", "bottom": "Anchor"})
    railing(b, [(xs[0] - 0.3, 4.75), (xs[-1] + 0.3, 4.75)], gz + 0.18, 0.6, "Anchor", closed=False)
    for x in (xs[0] - 0.2, xs[-1] + 0.2):
        b.box((x - 0.08, 4.42, 0), (x + 0.08, 4.58, gz), "Anchor", skip=("bottom", "top"))
    # A conveyor from the plant roof up to the gantry.
    conveyor(b, (2.2, 0.8, 1.0), (2.2, 3.9, gz - 0.1), width=0.7, legs=2, crates=2)

    # Office corner on the right: Earth slats, a green roof; planters and trees.
    ox0, ox1, oy0, oy1, oh = 2.0, 5.8, -3.0, 0.4, 3.2
    b.box((ox0, oy0, 0), (ox1, oy1, oh), "Cream", skip=("bottom", "top"))
    for k in range(8):
        x = ox0 + 0.25 + k * 0.45
        b.box((x, oy0 - 0.18, 0.15), (x + 0.12, oy0, oh - 0.1), "Earth", skip=("+y", "bottom"))
    window(b, 2.6, 5.2, 0.8, 2.6, oy0, mullions=2)
    b.box((ox0 - 0.2, oy0 - 0.4, oh), (ox1 + 0.2, oy1 + 0.2, oh + 0.25), {"top": "Lime", "side": "Earth", "bottom": "Earth"})
    bush(b, 3.2, -1.5, oh + 0.2, r=0.5, seed=121)
    bush(b, 4.6, -1.0, oh + 0.2, r=0.45, colour="Leaf", seed=122)
    tree(b, 5.0, -5.2, height=4.4, crown=1.1, seed=123, detail=1)
    bush(b, 2.6, -5.6, r=0.5, colour="Lime", seed=124)
    return b.finish("building_workshop_processing_b")


def bin_(b, x0, y0, x1, y1, h, colour, fill="Cream"):
    """An open sorting bin: walls in its colour, its load showing at the top."""
    b.box((x0, y0, 0), (x1, y1, h), colour, skip=("bottom", "top"))
    b.box((x0 + 0.08, y0 + 0.08, 0), (x1 - 0.08, y1 - 0.08, h - 0.2), fill, skip=("bottom",))
    b.box((x0, y0 - 0.02, h - 0.1), (x1, y0, h), "Cream")


def recycle_sign(b, x, y, h=2.6, r=0.85):
    """A round Leaf sign on an Anchor post with three Cream chasing arrows, facing -Y."""
    b.cyl((x, y), 0.08, 0, h, "Anchor", segments=6, skip=("bottom",))
    with b.at((x, y - 0.1, h + r - 0.1), rx=math.pi / 2):
        b.cyl((0, 0), r, -0.08, 0.08, "Leaf", segments=10)
        for k in range(3):
            a = math.radians(90 + 120 * k)
            ca, sa = math.cos(a), math.sin(a)
            # an arrow head on the circle, pointing round it
            tip = (0.55 * math.cos(a + 0.7), 0.55 * math.sin(a + 0.7))
            p = [(0.75 * ca, 0.75 * sa), tip, (0.35 * ca, 0.35 * sa)]
            b.face([(px, py, 0.09) for px, py in p], "Cream")
            b.face([(px, py, -0.09) for px, py in reversed(p)], "Cream")


def building_workshop_processing_c():
    """A recycling centre: an open sorting shed under an Amber solar roof."""
    b = B()
    lot(b)
    paving(b, -HALF, -HALF, HALF, 1.6)
    sx0, sx1, sy0, sy1 = -5.8, 2.2, -1.6, 5.4
    z_front, z_back = 4.6, 3.7

    # Shed: Cream back and left walls, Anchor posts, an Amber mono-pitch roof with solar panels.
    b.box((sx0, sy1 - 0.3, 0), (sx1, sy1, z_back), "Cream", skip=("bottom",))
    b.box((sx0, sy0 + 1.5, 0), (sx0 + 0.3, sy1 - 0.3, z_back), "Cream", skip=("bottom",))
    for x in (sx0 + 0.2, -1.8, sx1 - 0.2):
        b.box((x - 0.12, sy0 + 0.2 - 0.12, 0), (x + 0.12, sy0 + 0.2 + 0.12, z_front), "Anchor", skip=("bottom", "top"))
    rz_ = lambda x, y: z_front + 0.1 - (y - (sy0 - 0.4)) * (z_front - z_back) / (sy1 - sy0 + 0.6)
    q = [(sx0 - 0.4, sy0 - 0.4), (sx1 + 0.4, sy0 - 0.4), (sx1 + 0.4, sy1 + 0.2), (sx0 - 0.4, sy1 + 0.2)]
    b.slab([(x, y, rz_(x, y) + 0.3) for x, y in q], 0.3, {"top": "Amber", "side": "Amber", "bottom": "Cream"})
    solar_panel(b, (sx0 + 0.2, sy0 + 0.2), (sx1 - 0.2, sy1 - 0.6), lambda x, y: rz_(x, y) + 0.26, cols=5, rows=3, lift=0.0)
    b.box((sx0 - 0.42, sy0 - 0.42, z_front - 0.15), (sx1 + 0.42, sy0 - 0.3, z_front + 0.4), "Sun")      # fascia

    # Four sorting bins in front of the shed; under it bales and a sorting table; a compactor.
    b.box((-1.6, 1.4, 0), (1.6, 3.6, 0.95), {"top": "Ink", "side": "Cream"}, skip=("bottom",))
    for k, (col, fill) in enumerate((("Sun", "Cream"), ("Amber", "Earth"), ("Leaf", "Lime"), ("Anchor", "Cream"))):
        x = -5.4 + k * 1.85
        bin_(b, x, -3.9, x + 1.55, -1.9, 1.4, col, fill)
    cx0, cx1 = 3.0, 5.6
    b.box((cx0, 1.6, 0), (cx1, 4.2, 2.6), {"top": "Cream", "side": "Cream"}, skip=("bottom",))
    b.box((cx0 - 0.04, 1.56, 1.2), (cx1 + 0.04, 4.24, 1.55), "Amber", skip=("bottom", "top"))
    b.box((cx0 + 0.6, 1.5, 0.3), (cx1 - 0.6, 1.6, 1.0), "Ink")
    with b.at((cx0 + 1.3, 3.4, 2.6), rx=math.radians(-30)):
        b.box((-0.5, -0.5, 0), (0.5, 0.5, 1.6), "Anchor", skip=("bottom",))
    for (x, y, z, c) in ((-4.8, 3.6, 0, "Earth"), (-3.8, 3.6, 0, "Lime"), (-2.8, 3.6, 0, "Earth"),
                         (-4.3, 3.6, 0.9, "Cream"), (-3.3, 3.6, 0.9, "Earth"), (-4.8, 2.6, 0, "Lime"),
                         (3.4, -1.2, 0, "Earth"), (4.4, -1.2, 0, "Lime"), (3.9, -1.2, 0.9, "Cream")):
        b.box((x - 0.45, y - 0.45, z + PAVE_TOP), (x + 0.45, y + 0.45, z + PAVE_TOP + 0.9), c)
        b.box((x - 0.47, y - 0.1, z + PAVE_TOP), (x + 0.47, y + 0.1, z + PAVE_TOP + 0.92), "Anchor", skip=("bottom",))

    # Front: the recycling sign, a drop-off bay with Cream marks, planters and trees.
    recycle_sign(b, -3.4, -5.4)
    for k in range(3):
        x = -1.6 + k * 1.6
        b.box((x, -5.9, PAVE_TOP), (x + 0.12, -3.6, PAVE_TOP + 0.01), "Anchor", skip=("bottom",))
    for tx in (-5.4, 5.2):
        b.box((tx - 0.6, -5.9, 0), (tx + 0.6, -4.7, 0.55), "Earth", skip=("bottom",))
        tree(b, tx, -5.3, height=4.2, crown=1.0, seed=131 + int(tx > 0), detail=1)
    bush(b, 5.6, 5.6, r=0.5, seed=134)
    bush(b, 3.5, 5.7, r=0.45, colour="Lime", seed=135)
    return b.finish("building_workshop_processing_c")


# --- 3D 39: variants of the high-tech workshop --------------------------------------------------

def building_workshop_hightech_b():
    """A sawtooth clean factory: white hall, Lime green slopes, Ink north lights, Amber edge."""
    b = B()
    lot(b)
    paving(b, -HALF, -HALF, HALF, -3.2)
    x0, x1, y0, y1, h = -5.6, 4.4, -2.6, 5.2, 3.6
    teeth, tooth_h = 4, 1.9

    b.box((x0, y0, 0), (x1, y1, h), "Cream", skip=("bottom", "top"))
    b.box((x0 - 0.3, y0 - 0.3, h), (x1 + 0.3, y1 + 0.3, h + 0.35), {"top": "Amber", "side": "Amber", "bottom": "Cream"})
    hz = h + 0.35
    depth = (y1 - y0) / teeth
    for t in range(teeth):
        ya, yb = y0 + t * depth, y0 + (t + 1) * depth
        b.extrude([(ya, hz), (yb, hz), (yb, hz + tooth_h)], "x", x0, x1, ["Cream", "Ink", "Lime"], cap="Cream")
        if t % 2 == 1:
            z_of = (lambda ya_: (lambda x, y: hz + tooth_h * (y - ya_) / depth))(ya)
            solar_panel(b, (x0 + 0.4, ya + 0.3), (x0 + 4.6, yb - 0.4), z_of, cols=3, rows=1, lift=-0.02)
    # Ribbon windows all round, an Amber canopy over the door.
    window(b, x0 + 0.4, -1.6, 1.0, 2.6, y0, mullions=3)
    window(b, 1.2, x1 - 0.4, 1.0, 2.6, y0, mullions=2)
    window_x(b, y0 + 0.4, y1 - 0.4, 1.0, 2.6, x0, mullions=5)
    window_x(b, y0 + 0.4, y1 - 0.4, 1.0, 2.6, x1, mullions=5, face=1)
    b.box((-1.2, y0 - 0.12, 0), (0.8, y0, 2.6), "Amber")
    b.box((-1.0, y0 - 0.16, 0), (0.6, y0 - 0.12, 2.4), "Ink")
    b.box((-1.9, y0 - 1.6, 2.8), (1.5, y0, 3.0), {"top": "Amber", "side": "Amber", "bottom": "Cream"})
    for x in (-1.7, 1.3):
        b.cyl((x, y0 - 1.4), 0.07, PAVE_TOP, 2.8, "Cream", segments=6, skip=("bottom",))

    # Forecourt: bike rack, planters, trees; cypresses along the back.
    for k in range(3):
        x = 2.4 + k * 0.7
        for xa, xb, za, zb in ((x - 0.04, x + 0.04, 0, 0.8), (x - 0.04, x + 0.04, 0, 0.8)):
            b.box((xa, -4.5, za), (xb, -3.7, zb), "Anchor", skip=("bottom",))
        b.box((x - 0.04, -4.5, 0.8), (x + 0.04, -3.7, 0.88), "Anchor")
    planters(b, -5.4, -2.4, -4.4, 0.0, seed=141, depth=0.8)
    for tx in (-4.4, 5.3):
        tree(b, tx, -5.6 if tx < 0 else -5.4, height=4.0, crown=0.95, seed=143 + int(tx > 0), detail=1)
    for k in range(3):
        cypress(b, 5.6, 1.0 + k * 1.9, height=4.2 if k % 2 else 4.8, r=0.5, colour="Leaf" if k % 2 else "Lime")
    return b.finish("building_workshop_hightech_b")


def drone(b, x, y, z, rz=0.0):
    """A small Ink drone with four Sun rotors on crossed Anchor arms."""
    with b.at((x, y, z), rz=rz):
        b.box((-0.35, -0.35, 0), (0.35, 0.35, 0.25), "Ink")
        b.box((-0.75, -0.05, 0.1), (0.75, 0.05, 0.18), "Anchor")
        b.box((-0.05, -0.75, 0.1), (0.05, 0.75, 0.18), "Anchor")
        for sx, sy in ((0.62, 0.0), (-0.62, 0.0), (0.0, 0.62), (0.0, -0.62)):
            b.cyl((sx, sy), 0.3, 0.2, 0.25, "Sun", segments=6)


def building_workshop_hightech_c():
    """A drone lab: octagonal, a glass upper floor, a rooftop landing pad with drones."""
    b = B()
    lot(b)
    paving(b, -HALF, -HALF, HALF, -2.6)
    cx, cy, r = -0.6, 1.4, 4.4
    oc = octagon(cx, cy, r)
    g1, s1, u1, roof = 3.4, 3.7, 6.6, 7.0

    # Ground floor: Cream walls with Ink windows on the diagonals, a Sun hangar door at the front.
    b.extrude(oc, "z", 0.0, g1, "Cream", skip=("cap0", "cap1"))
    b.extrude(offset(oc, 0.3), "z", g1, s1, "Amber", cap="Cream")
    # Upper floor: glass, with plants inside and Cream posts.
    up = offset(oc, -0.5)
    b.extrude(up, "z", s1, u1, "Glass", skip=("cap0", "cap1"))
    for x, y in up:
        b.cyl((x, y), 0.1, s1, u1, "Cream", segments=4, skip=("bottom", "top"))
    for k in range(5):
        a = TAU * k / 5 + 0.4
        bush(b, cx + 2.6 * math.cos(a), cy + 2.6 * math.sin(a), s1, r=0.6, colour="Leaf" if k % 2 else "Lime", seed=151 + k)
    b.extrude(offset(oc, 0.35), "z", u1, roof, "Amber", cap="Lime")
    for k in range(2):
        px = cx - 3.3 + k * 1.5
        z_of = lambda x, y: roof + 0.2 + (y - (cy + 1.4)) * 0.4
        solar_panel(b, (px, cy + 1.4), (px + 1.3, cy + 2.6), z_of, cols=2, rows=1, lift=0.0)
    # Landing pad: a Cream disc, an Amber ring and a Sun cross; two drones, one landed, one up.
    b.cyl((cx, cy), 2.4, roof, roof + 0.12, "Cream", segments=12, skip=("bottom",))
    b.cyl((cx, cy), 2.0, roof + 0.12, roof + 0.15, "Amber", segments=12, skip=("bottom",))
    b.cyl((cx, cy), 1.7, roof + 0.15, roof + 0.17, "Cream", segments=12, skip=("bottom",))
    b.box((cx - 1.0, cy - 0.15, roof + 0.17), (cx + 1.0, cy + 0.15, roof + 0.19), "Sun", skip=("bottom",))
    b.box((cx - 0.15, cy - 1.0, roof + 0.17), (cx + 0.15, cy + 1.0, roof + 0.19), "Sun", skip=("bottom",))
    drone(b, cx + 0.9, cy + 0.6, roof + 0.19, rz=0.3)
    drone(b, cx - 2.2, cy - 2.4, roof + 1.6, rz=-0.4)
    antenna(b, cx + 2.9, cy + 2.2, roof, 1.9)

    # Front: the striped Sun hangar door in the front face, windows on the diagonal faces.
    fy = cy - r * math.cos(math.pi / 8)
    hw = r * math.sin(math.pi / 8) - 0.3
    roller_gate(b, cx - hw, cx + hw, 2.8, fy, bands=6)
    for k in (0, 2, 4, 6):                       # the four diagonal faces
        a = (k + 1) * math.pi / 4
        d = r * math.cos(math.pi / 8)
        with b.at((cx + d * math.cos(a), cy + d * math.sin(a), 0), rz=a + math.pi / 2):
            b.box((-0.9, -0.08, 1.0), (0.9, 0.0, 2.6), "Cream", skip=("+y",))
            b.box((-0.75, -0.11, 1.12), (0.75, -0.08, 2.48), "Ink", skip=("+y",))
    # Yard: two Cream launch pads with Amber rings, a bench, trees and a hedge.
    for px in (3.4, 5.0):
        b.cyl((px, -4.6), 0.75, PAVE_TOP, PAVE_TOP + 0.06, "Amber", segments=8, skip=("bottom",))
        b.cyl((px, -4.6), 0.55, PAVE_TOP + 0.06, PAVE_TOP + 0.08, "Cream", segments=8, skip=("bottom",))
    bench(b, -3.6, -5.0, z=PAVE_TOP, length=1.8)
    tree(b, -5.2, -5.3, height=4.0, crown=0.95, seed=157, detail=1)
    tree(b, 4.9, 5.0, height=4.4, crown=1.05, seed=158, detail=1)
    for k in range(2):
        b.blob((-4.8 + k * 1.9, 5.8, 0.5), 0.6, "Leaf", subdivisions=1, jitter=0.12, seed=159 + k, scale=(1.6, 0.7, 0.85))
    return b.finish("building_workshop_hightech_c")


MODELS = [building_workshop_processing, building_workshop_hightech,
          building_workshop_processing_b, building_workshop_processing_c,
          building_workshop_hightech_b, building_workshop_hightech_c]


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
