"""Service and office building models (3D 11, 3D 12, 3D 14 to 3D 20; D-136, D-146, D-147, D-148, D-151, D-155).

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
    building_police_station  a two-storey station with the checkered Indigo and Cream band, an
                             Indigo roof and canopy, a shield badge, a beacon, solar panels, a
                             radio mast and a roof garden; a parking strip with three painted bays
                             and a charger (Security: Indigo + checker, spec 040, D-152)
    building_prison          a two-storey ring block around a green courtyard with a tree, the
                             checkered band, an Indigo roof, slit windows, solar panels, a low
                             perimeter wall with an Indigo gate and a corner watch post (spec 040)
    building_fire_station    a white engine hall with two Red roller doors, a striped band, a Cream
                             roof with Red diagonal stripes and solar panels; two-storey crew
                             quarters with a timber front and a green roof; a hose-drying tower
                             with Red rings and a bell; an apron with markings (Emergency: Red +
                             diagonal stripes, spec 041, D-153)
    building_school          a one-storey timber classroom wing under a Rose solar roof with flower
                             planters, a two-storey white entrance block with a Rose band, canopy
                             and a clock, a playground with a Rose slide, swings, a sandbox and
                             vegetable beds (Education: Rose + Cream, spec 043, D-154)
    building_high_school     a three-storey white block with Rose slab edges, ribbon windows,
                             timber fins, a stepped-back top floor with a green terrace, a covered
                             entrance with four columns and a Rose pediment, a basketball court and
                             a flagpole with a Rose flag (spec 043)
    building_university      a classical two-storey hall with a six-column portico, a Rose frieze
                             and pediment, a Rose library dome with a lantern, a glass atrium with
                             a tree inside, solar panels, a lawn quad with a statue, benches and
                             trees (spec 043)
    transport_bus_stop       a 3.0 x 1.5 m timber shelter with a glass back, a planted roof with a small
                             solar panel, a bench on a Cream pad and a round bus sign; open side toward
                             -Y (spec 045, D-159); published to blender/transport, models/transport
    transport_metro_station  a 3.0 x 3.0 m stair entrance (from -Y) on a Cream pad, Anchor railings, a
                             curved glass canopy on timber ribs with a green crest, a round M sign
                             (spec 045); published to blender/transport, models/transport
    leisure_park             a Lime lawn with Leaf patches, a winding Cream path to a round clearing, a
                             pond with lily pads, five round trees and two cypresses, benches, a solar
                             lamp and flower beds (Leisure: Lime + Leaf, spec 046, D-157)
    leisure_sports_court     a Leaf court of 9.4 x 7.2 m with a Lime border and Cream lines, two futsal
                             goals each with a basketball backboard, a low fence, four 6 m solar light
                             posts, a timber bleacher and two trees (spec 046)
    leisure_plaza            Cream paving with an Earth ring and radiating lines, a two-tier fountain
                             with a Glass jet, four corner planters, benches, solar lamps and a timber
                             pergola with a vine (spec 046)
    environment_cleaning_station
                             a low white building with a green roof (Lime edge) and solar panels, a slim
                             air-filter tower with Lime filter bands, a Lime water-filter tank with Anchor
                             pipes into the ground, wildflowers and trees (Environment: Lime + Leaf,
                             spec 047, D-156). Its four vanes are a child object,
                             environment_cleaning_station_vanes, origin on the tower's axis at
                             VANE_Z, static, so the game can turn them about its up axis
    tourism_hotel            a four-storey white hotel with a Coral roof slab, a glazed lobby, balconies
                             with Coral railings and plants, a roof garden with solar panels, a striped
                             Coral and Cream awning, a Coral blade sign, a terrace with parasols and
                             loungers, luggage by the door (Tourism: Coral + Cream, spec 048, D-158)
    tourism_attraction       an observation tower: four timber legs round a Cream core, three timber decks
                             with Coral handrails and hanging plants, a glass viewing pod (top deck) with a green
                             roof; a circular plaza with benches and a ticket kiosk with a Coral roof
                             and sign (spec 048)

Same lot conventions as buildings.py (the two transport stops excepted): a 12.8 x 12.8 m lot (within 13 x 13 m on its 20 m cell,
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


# --- shared pieces for the public services ----------------------------------------------------

def clip_u(poly, lo, hi):
    """Clip a 2D polygon [(u, v)] to lo <= u <= hi (Sutherland-Hodgman, keeps orientation)."""
    def clip(points, keep, cross):
        out = []
        n = len(points)
        for i in range(n):
            a, c = points[i - 1], points[i]
            ka, kc = keep(a), keep(c)
            if kc:
                if not ka:
                    out.append(cross(a, c))
                out.append(c)
            elif ka:
                out.append(cross(a, c))
        return out

    def at_u(u):
        return lambda a, c: (u, a[1] + (c[1] - a[1]) * (u - a[0]) / (c[0] - a[0]))
    pts = clip(poly, lambda p: p[0] >= lo - 1e-9, at_u(lo))
    if pts:
        pts = clip(pts, lambda p: p[0] <= hi + 1e-9, at_u(hi))
    return pts if len(pts) >= 3 else []


def diagonal_stripes(u0, u1, v0, v1, width, gap, slant=1.0):
    """Parallelogram stripes at 45 deg (slant = run in u per unit of v) across the rectangle
    u0..u1, v0..v1, clipped to it. Returns polygons [(u, v)], counter-clockwise."""
    h = (v1 - v0) * slant
    out = []
    u = u0 - h
    while u < u1:
        poly = [(u, v0), (u + width, v0), (u + width + h, v1), (u + h, v1)]
        c = clip_u(poly, u0, u1)
        if c:
            out.append(c)
        u += width + gap
    return out


def paint_wall(b, polys, side, plane, colour):
    """Draw 2D polygons (u, v) on a vertical plane. side "-y"/"+y": u = x, v = z at y = plane;
    "-x"/"+x": u = y, v = z at x = plane. Polygons are counter-clockwise as seen from outside
    for "-y" and "+x"; mirrored automatically for "+y" and "-x"."""
    for poly in polys:
        if side == "-y":
            pts = [(u, plane, v) for u, v in poly]
        elif side == "+y":
            pts = [(u, plane, v) for u, v in reversed(poly)]
        elif side == "+x":
            pts = [(plane, u, v) for u, v in poly]
        else:
            pts = [(plane, u, v) for u, v in reversed(poly)]
        b.face(pts, colour)


def checker_band(b, x0, x1, y0, y1, z0, z1, rows=2, out=0.08, sides=("-y", "+y", "-x", "+x"),
                 dark="Indigo", light="Cream"):
    """The Security band (D-152): a light band standing out of the walls of the box
    x0..x1, y0..y1, with dark squares in a checker of `rows` rows on each side in `sides`."""
    xa, xb, ya, yb = x0 - out, x1 + out, y0 - out, y1 + out
    b.box((xa, ya, z0), (xb, yb, z1), light)
    cell = (z1 - z0) / rows
    e = 0.012
    for side in sides:
        if side in ("-y", "+y"):
            u0, u1, plane = xa, xb, (ya - e if side == "-y" else yb + e)
        else:
            u0, u1, plane = ya, yb, (xa - e if side == "-x" else xb + e)
        n = max(1, round((u1 - u0) / cell))
        w = (u1 - u0) / n
        polys = []
        for i in range(n):
            for r in range(rows):
                if (i + r) % 2 == 0:
                    ua, va = u0 + i * w, z0 + r * cell
                    polys.append([(ua, va), (ua + w, va), (ua + w, va + cell), (ua, va + cell)])
        paint_wall(b, polys, side, plane, dark)


def frame_ring(b, outer, inner, z0, z1, colour, top=True, bottom=True, outer_sides=True, inner_sides=True):
    """A rectangular ring (a box with a rectangular hole): outer and inner are (x0, y0, x1, y1).
    colour: one name or {"top", "bottom", "side", "inner"}."""
    if isinstance(colour, str):
        c = {"top": colour, "bottom": colour, "side": colour, "inner": colour}
    else:
        c = dict(colour)
        c.setdefault("inner", c.get("side"))
    ox0, oy0, ox1, oy1 = outer
    ix0, iy0, ix1, iy1 = inner
    O = [(ox0, oy0), (ox1, oy0), (ox1, oy1), (ox0, oy1)]
    I = [(ix0, iy0), (ix1, iy0), (ix1, iy1), (ix0, iy1)]
    for k in range(4):
        j = (k + 1) % 4
        if top:
            b.face([(*O[k], z1), (*O[j], z1), (*I[j], z1), (*I[k], z1)], c["top"])
        if bottom:
            b.face([(*O[j], z0), (*O[k], z0), (*I[k], z0), (*I[j], z0)], c["bottom"])
        if outer_sides:
            b.face([(*O[k], z0), (*O[j], z0), (*O[j], z1), (*O[k], z1)], c["side"])
        if inner_sides:
            b.face([(*I[j], z0), (*I[k], z0), (*I[k], z1), (*I[j], z1)], c["inner"])


def slit(b, x0, x1, z0, z1, wall, side, depth=0.07, colour="Ink"):
    """A narrow window pane standing `depth` out of a wall: on "-y"/"+y" walls x0..x1 is x; on
    "-x"/"+x" walls it is y."""
    if side == "-y":
        b.box((x0, wall - depth, z0), (x1, wall, z1), colour, skip=("+y", "bottom"))
    elif side == "+y":
        b.box((x0, wall, z0), (x1, wall + depth, z1), colour, skip=("-y", "bottom"))
    elif side == "-x":
        b.box((wall - depth, x0, z0), (wall, x1, z1), colour, skip=("+x", "bottom"))
    else:
        b.box((wall, x0, z0), (wall + depth, x1, z1), colour, skip=("-x", "bottom"))


def tilted_panels(b, xs, y0, y1, z_base, rise, cols=2, leg="Anchor"):
    """Solar panels side by side on a flat roof, each from (xa, y0) to (xb, y1), its low edge
    z_base + 0.25 at y0 and rising `rise` toward y1, with a back leg."""
    for xa, xb in xs:
        z_of = (lambda x, y: z_base + 0.25 + (y - y0) * rise / (y1 - y0))
        solar_panel(b, (xa, y0), (xb, y1), z_of, cols=cols, rows=1, lift=0.0)
        b.box((xa + 0.2, y1 - 0.2, z_base), (xb - 0.2, y1 - 0.1, z_of(0, y1 - 0.15)), leg, skip=("bottom",))


def ev_charger(b, x, y, z=PAVE_TOP, identity="Cream"):
    """A chunky charging post with a small solar cap, facing -Y."""
    b.box((x - 0.22, y - 0.15, z), (x + 0.22, y + 0.15, z + 1.35), {"top": identity, "side": "Cream"}, skip=("bottom",))
    b.box((x - 0.14, y - 0.18, z + 0.75), (x + 0.14, y - 0.15, z + 1.15), "Ink")
    with b.at((x, y, z + 1.55), rx=math.radians(-20)):
        b.box((-0.38, -0.3, -0.05), (0.38, 0.3, 0.05), {"top": "Anchor", "side": "Cream", "bottom": "Cream"})
    b.box((x - 0.04, y - 0.04, z + 1.35), (x + 0.04, y + 0.04, z + 1.52), "Anchor")


def bench(b, x, y, z=LOT_TOP, length=1.5, rz=0.0):
    """A chunky timber bench with Anchor legs, its seat facing -Y before turning."""
    with b.at((x, y, z), rz=rz):
        b.box((-length / 2, -0.22, 0.4), (length / 2, 0.22, 0.52), "Earth")
        b.box((-length / 2, 0.16, 0.52), (length / 2, 0.26, 0.95), "Earth")
        for sx in (-1, 1):
            b.box((sx * length / 2 - 0.12 * sx - 0.06, -0.18, 0), (sx * length / 2 - 0.12 * sx + 0.06, 0.18, 0.4),
                  "Anchor", skip=("bottom",))


# --- 3D 15: police station (Security: Indigo + checker, D-152) ---------------------------------

def shield(b, cx, cz, y, s=1.0):
    """The police shield badge on a wall facing -Y: an Indigo shield with a Cream face and an
    Indigo star."""
    outer = [(-0.75, 0.85), (0.0, 1.05), (0.75, 0.85), (0.75, 0.05), (0.0, -0.95), (-0.75, 0.05)]
    inner = [(-0.55, 0.7), (0.0, 0.85), (0.55, 0.7), (0.55, 0.1), (0.0, -0.68), (-0.55, 0.1)]
    b.extrude([(cx + u * s, cz + v * s) for u, v in outer], "y", y, y - 0.14, "Indigo")
    b.extrude([(cx + u * s, cz + v * s) for u, v in inner], "y", y - 0.14, y - 0.18, "Cream", skip=("cap0",))
    star = []
    for k in range(10):
        a = math.pi / 2 + k * math.pi / 5
        r = 0.36 if k % 2 == 0 else 0.15
        star.append((cx + r * math.cos(a) * s, cz + 0.08 * s + r * math.sin(a) * s))
    b.extrude(star, "y", y - 0.18, y - 0.22, "Indigo", skip=("cap0",))


def building_police_station():
    b = B()
    lot(b)
    x0, x1, y0, y1 = -5.0, 5.0, -2.6, 4.6
    top = 7.0
    roof = top + 0.5

    # Parking strip in front: Anchor asphalt with three Cream bays, a charger at its end.
    b.box((-6.1, -6.2, 0), (0.9, -3.3, PAVE_TOP), {"top": "Anchor", "side": "Anchor"}, skip=("bottom",))
    for x in (-5.85, -3.55, -1.25, 1.05 - 0.4):
        b.box((x - 0.07, -5.95, PAVE_TOP), (x + 0.07, -3.55, PAVE_TOP + 0.01), "Cream", skip=("bottom",))
    b.box((-5.85, -3.69, PAVE_TOP), (0.65, -3.55, PAVE_TOP + 0.01), "Cream", skip=("bottom",))
    ev_charger(b, -2.4, -3.0)
    # Path from the front edge to the door.
    paving(b, 1.5, -HALF, 3.3, y0)

    # Two-storey block: Cream walls, the checkered band between the floors, an Indigo roof.
    b.box((x0, y0, 0), (x1, y1, top), "Cream", skip=("bottom", "top"))
    checker_band(b, x0, x1, y0, y1, 3.15, 3.95)
    b.box((x0 - 0.4, y0 - 0.4, top), (x1 + 0.4, y1 + 0.4, roof), {"top": "Indigo", "side": "Indigo", "bottom": "Cream"})

    # Front: door under an Indigo canopy on Cream posts, windows, the shield badge upstairs.
    b.box((1.75, y0 - 0.06, 0), (3.05, y0, 2.55), "Cream")
    b.box((1.9, y0 - 0.1, PAVE_TOP), (2.9, y0, 2.4), "Ink")
    b.box((2.38, y0 - 0.12, PAVE_TOP), (2.42, y0 - 0.1, 2.4), "Cream", skip=("bottom",))
    b.box((1.0, y0 - 1.5, 2.75), (3.8, y0, 3.0), {"top": "Indigo", "side": "Indigo", "bottom": "Cream"})
    for x in (1.15, 3.65):
        b.cyl((x, y0 - 1.35), 0.09, PAVE_TOP, 2.75, "Cream", segments=6, skip=("bottom", "top"))
    window(b, -4.4, -2.7, 0.8, 2.5, y0, mullions=1)
    window(b, -2.1, -0.4, 0.8, 2.5, y0, mullions=1)
    window(b, 3.7, 4.5, 0.8, 2.5, y0, mullions=0)
    window(b, -4.4, 0.2, 4.6, 6.3, y0, mullions=3)
    window(b, 3.75, 4.5, 4.6, 6.3, y0, mullions=0)
    shield(b, 2.4, 5.35, y0, s=1.05)

    # Sides and back.
    for z in (0.8, 4.6):
        window_x(b, -1.6, 0.6, z, z + 1.7, x1, mullions=1, face=1)
        window_x(b, 1.6, 3.8, z, z + 1.7, x1, mullions=1, face=1)
        window_x(b, -1.6, 0.6, z, z + 1.7, x0, mullions=1)
        window(b, -3.8, -1.4, z, z + 1.7, y1, mullions=1, face=1)
        window(b, 1.4, 3.8, z, z + 1.7, y1, mullions=1, face=1)
    window_x(b, 2.0, 3.6, 4.6, 6.3, x0, mullions=1)

    # Roof: beacon over the entrance, solar panels at the back, a radio mast, a roof garden.
    bx, by = 2.4, -2.1
    b.box((bx - 0.65, by - 0.5, roof), (bx + 0.65, by + 0.5, roof + 0.35), "Cream", skip=("bottom",))
    b.cyl((bx, by), 0.45, roof + 0.35, roof + 1.0, "Indigo", segments=8, skip=("bottom",))
    b.cyl((bx, by), 0.55, roof + 1.0, roof + 1.18, "Cream", segments=8, radius_top=0.3)
    tilted_panels(b, [(-2.4, -0.45), (-0.25, 1.7), (1.9, 3.85)], 1.4, 3.6, roof, 0.75)
    mx, my = -3.9, 3.7
    b.box((mx - 0.35, my - 0.35, roof), (mx + 0.35, my + 0.35, roof + 0.25), "Anchor", skip=("bottom",))
    b.cyl((mx, my), 0.08, roof + 0.25, 10.0, "Anchor", segments=5, skip=("bottom",))
    for z, w in ((8.6, 0.55), (9.4, 0.38)):
        b.box((mx - w, my - 0.04, z), (mx + w, my + 0.04, z + 0.08), "Anchor")
    b.cyl((mx, my), 0.14, 10.0, 10.1, "Cream", segments=5)
    planters(b, -4.8, 0.4, y0 - 0.0, roof, seed=310, depth=0.7)
    bush(b, -4.2, 0.6, roof, r=0.45, colour="Lime", seed=318)

    # Garden: a tree at the front right, bushes, a planter by the door.
    tree(b, 4.85, -4.85, height=4.4, crown=1.05, seed=31)
    tree(b, -5.2, 5.2, height=3.9, crown=0.9, seed=32, colours=("Lime", "Leaf"), detail=1)
    bush(b, 4.3, -3.2, r=0.55, seed=321)
    bush(b, 5.7, 1.0, r=0.5, colour="Lime", seed=322)
    bush(b, 5.6, 5.6, r=0.55, seed=323)
    b.box((0.2, -4.4, 0), (1.3, -3.3, 0.5), "Earth", skip=("bottom",))
    b.blob((0.75, -3.85, 0.6), 0.5, "Leaf", subdivisions=1, jitter=0.18, seed=324, scale=(1, 1, 0.8))
    return b.finish("building_police_station")


# --- 3D 16: prison (Security: Indigo + checker, D-152) -----------------------------------------

def building_prison():
    b = B()
    lot(b)
    outer = (-4.6, -3.0, 4.6, 4.7)
    court = (-2.0, -0.6, 2.0, 2.3)
    top = 6.6
    roof = top + 0.4

    # Low perimeter wall with an Indigo gate at the front.
    e, t, h = 6.25, 0.25, 1.3
    gate = (-1.3, 1.3)
    runs = [((-e, -e), (gate[0], -e + t)), ((gate[1], -e), (e, -e + t)), ((-e, e - t), (e, e)),
            ((-e, -e + t), (-e + t, e - t)), ((e - t, -e + t), (e, e - t))]
    for lo, hi in runs:
        b.box((lo[0], lo[1], 0), (hi[0], hi[1], h), {"top": "Anchor", "side": "Cream"}, skip=("bottom",))
    for gx in gate:
        b.box((gx - 0.25, -e - 0.05, 0), (gx + 0.25, -e + t + 0.05, 1.9), {"top": "Indigo", "side": "Cream"},
              skip=("bottom",))
    b.box((gate[0] + 0.25, -e + 0.05, 0), (gate[1] - 0.25, -e + 0.2, 1.7), "Indigo", skip=("bottom",))
    for k in range(1, 6):
        x = gate[0] + 0.25 + k * (gate[1] - gate[0] - 0.5) / 6
        b.box((x - 0.05, -e, 0.15), (x + 0.05, -e + 0.05, 1.55), "Cream", skip=("bottom", "+y"))
    # vines over the wall
    for k, (vx, vy, sx, sy) in enumerate(((-3.9, -e + 0.3, 1.2, 0.6), (e - 0.3, 1.0, 0.6, 1.2),
                                          (-e + 0.3, 3.0, 0.6, 1.2))):
        b.blob((vx, vy, h - 0.1), 0.5, "Leaf" if k % 2 else "Lime", subdivisions=1, jitter=0.2,
               seed=400 + k, scale=(sx, sy, 0.8))

    # Path from the gate to the door.
    paving(b, -0.8, -e + t, 0.8, outer[1])

    # The ring block: Cream walls, checkered band between the floors, an Indigo roof ring.
    frame_ring(b, outer, court, 0, top, "Cream", top=False, bottom=False)
    ox0, oy0, ox1, oy1 = outer
    checker_band(b, ox0, ox1, oy0, oy1, 2.9, 3.9)
    o, i = 0.35, 0.25
    frame_ring(b, (ox0 - o, oy0 - o, ox1 + o, oy1 + o), (court[0] + i, court[1] + i, court[2] - i, court[3] - i),
               top, roof, {"top": "Indigo", "side": "Indigo", "bottom": "Cream", "inner": "Indigo"})

    # Slit windows on the outer walls, two storeys.
    for z0 in (1.0, 4.4):
        z1 = z0 + 1.4
        for x in (-3.8, -2.5, 2.2, 3.5):
            slit(b, x, x + 0.3, z0, z1, oy0, "-y")
        for x in (-3.5, -1.8, -0.15, 1.5, 3.2):
            slit(b, x, x + 0.3, z0, z1, oy1, "+y")
        for y in (-1.9, -0.2, 1.5, 3.2):
            slit(b, y, y + 0.3, z0, z1, ox0, "-x")
            slit(b, y, y + 0.3, z0, z1, ox1, "+x")
    # Front door with an Indigo canopy and two slits over it.
    b.box((-0.75, oy0 - 0.06, 0), (0.75, oy0, 2.5), "Indigo")
    b.box((-0.55, oy0 - 0.1, PAVE_TOP), (0.55, oy0 - 0.06, 2.3), "Ink")
    b.box((-1.2, oy0 - 1.0, 2.6), (1.2, oy0, 2.8), {"top": "Indigo", "side": "Indigo", "bottom": "Cream"})
    for x in (-0.55, 0.25):
        slit(b, x, x + 0.3, 4.4, 5.8, oy0, "-y")
    # Courtyard windows, wider (the cells look onto the garden).
    cx0, cy0, cx1, cy1 = court
    for z0 in (1.0, 4.3):
        window(b, -1.3, 1.3, z0, z0 + 1.3, cy0, mullions=1, face=1)
        window(b, -1.3, 1.3, z0, z0 + 1.3, cy1, mullions=1, face=-1)

    # Courtyard garden: a tree, bushes, a bench, a Cream path.
    paving(b, cx0, 0.55, cx1, 1.15)
    tree(b, 0.6, 1.5, height=7.6, crown=1.25, seed=41, detail=1)
    bush(b, -1.4, 1.8, r=0.45, colour="Lime", seed=411)
    bush(b, 1.5, -0.1, r=0.4, seed=412)
    bench(b, -0.9, 0.0, length=1.2)

    # Roof: solar panels along the back and both sides, planters at the front.
    tilted_panels(b, [(-4.4, -2.5), (-2.3, -0.4), (-0.2, 1.7), (1.9, 3.8)], 2.75, 4.65, roof, 0.2)
    tilted_panels(b, [(court[2] + 0.05, ox1 - 0.25)], -0.4, 1.8, roof, 0.2, cols=1)
    planters(b, -3.8, -0.4, -2.0, roof, seed=420, depth=0.6)

    # Watch post at the front-left corner: a Cream column, a glazed cabin, an Indigo roof.
    wx, wy = -5.05, -5.05
    b.box((wx - 0.6, wy - 0.6, 0), (wx + 0.6, wy + 0.6, 5.0), "Cream", skip=("bottom",))
    b.box((wx - 1.0, wy - 1.0, 5.0), (wx + 1.0, wy + 1.0, 5.25), {"top": "Cream", "side": "Indigo", "bottom": "Cream"})
    b.box((wx - 0.85, wy - 0.85, 5.25), (wx + 0.85, wy + 0.85, 6.55), "Ink", skip=("bottom", "top"))
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box((wx + sx * 0.85 - 0.08, wy + sy * 0.85 - 0.08, 5.25), (wx + sx * 0.85 + 0.08, wy + sy * 0.85 + 0.08, 6.55),
                  "Cream", skip=("bottom", "top"))
    b.box((wx - 1.15, wy - 1.15, 6.55), (wx + 1.15, wy + 1.15, 6.85), {"top": "Indigo", "side": "Indigo", "bottom": "Cream"})
    b.cyl((wx, wy), 0.55, 6.85, 7.35, "Indigo", segments=4, radius_top=0.0, rotation=math.pi / 4)
    b.cyl((wx, wy), 0.12, 7.2, 7.6, "Cream", segments=5)

    # Front yard: trees and bushes.
    tree(b, 3.9, -4.7, height=4.0, crown=0.95, seed=43, detail=1)
    bush(b, -2.8, -4.6, r=0.5, seed=431)
    bush(b, 5.4, -2.0, r=0.45, colour="Lime", seed=432)
    return b.finish("building_prison")


# --- 3D 17: fire station (Emergency: Red + diagonal Red and Cream stripes, D-153) -------------

def stripe_band(b, x0, x1, y0, y1, z0, z1, sides=("-y", "+y", "-x", "+x"), out=0.1, width=0.4, gap=0.4,
                dark="Red", light="Cream"):
    """The Emergency band (D-153): a light band standing out of the walls of the box
    x0..x1, y0..y1, with diagonal dark stripes on each side in `sides`."""
    xa, xb, ya, yb = x0 - out, x1 + out, y0 - out, y1 + out
    skip = tuple(s for s in ("-y", "+y", "-x", "+x") if s not in sides)
    b.box((xa, ya, z0), (xb, yb, z1), light, skip=skip)
    e = 0.012
    for side in sides:
        if side in ("-y", "+y"):
            u0, u1, plane = xa, xb, (ya - e if side == "-y" else yb + e)
        else:
            u0, u1, plane = ya, yb, (xa - e if side == "-x" else xb + e)
        paint_wall(b, diagonal_stripes(u0, u1, z0, z1, width, gap), side, plane, dark)


def roof_stripes(b, x0, x1, y0, y1, z, width=0.5, gap=0.5, colour="Red"):
    """Diagonal stripes painted on a flat roof (or apron) top at height z."""
    for poly in diagonal_stripes(x0, x1, y0, y1, width, gap):
        b.face([(u, v, z) for u, v in poly], colour)


def roller_door(b, x0, x1, z1, wall_y, colour="Red"):
    """A roller door on a wall facing -Y: a Red leaf with Cream slat lines and a Cream frame."""
    b.box((x0 - 0.15, wall_y - 0.05, 0), (x1 + 0.15, wall_y, z1 + 0.15), "Cream", skip=("+y", "bottom"))
    b.box((x0, wall_y - 0.1, PAVE_TOP), (x1, wall_y - 0.05, z1), colour, skip=("+y", "bottom"))
    for k in range(1, 5):
        z = PAVE_TOP + (z1 - PAVE_TOP) * k / 5
        b.box((x0, wall_y - 0.13, z - 0.04), (x1, wall_y - 0.1, z + 0.04), "Cream", skip=("+y",))


def building_fire_station():
    b = B()
    lot(b)
    hx0, hx1, hy0, hy1, hz = -5.9, 1.3, -2.8, 4.6, 5.4
    qx0, qx1, qy0, qy1, qz = 1.3, 5.9, -2.0, 4.6, 7.0

    # Apron in front of the doors: Anchor, Cream lane lines, a Red-striped keep-clear box.
    b.box((hx0, -HALF, 0), (hx1, hy0, PAVE_TOP), {"top": "Anchor", "side": "Anchor"}, skip=("bottom",))
    for x in (hx0 + 0.3, -2.3, hx1 - 0.3):
        b.box((x - 0.07, -HALF + 0.3, PAVE_TOP), (x + 0.07, hy0 - 0.2, PAVE_TOP + 0.01), "Cream", skip=("bottom",))
    kx0, kx1, ky0, ky1 = hx0 + 0.6, hx1 - 0.6, -4.4, -3.4
    b.box((kx0, ky0, PAVE_TOP), (kx1, ky1, PAVE_TOP + 0.01), "Cream", skip=("bottom",))
    roof_stripes(b, kx0, kx1, ky0, ky1, PAVE_TOP + 0.015, width=0.35, gap=0.45)
    paving(b, 2.0, -HALF, 3.1, qy0)

    # Engine hall: white walls, two Red roller doors, a striped band, a Cream roof with Red
    # stripes along its front and solar panels behind them.
    b.box((hx0, hy0, 0), (hx1, hy1, hz), "Cream", skip=("bottom", "top", "+x"))
    roller_door(b, -5.35, -2.65, 4.0, hy0)
    roller_door(b, -1.95, 0.75, 4.0, hy0)
    stripe_band(b, hx0, hx1, hy0, hy1, 4.35, 5.05, sides=("-y", "-x", "+y"), out=0.1)
    rx0, rx1, ry0, ry1 = hx0 - 0.35, hx1, hy0 - 0.4, hy1 + 0.35
    b.box((rx0, ry0, hz), (rx1, ry1, hz + 0.4), {"top": "Cream", "side": "Cream", "bottom": "Cream"}, skip=("+x",))
    roof_stripes(b, rx0, rx1, ry0, ry0 + 1.3, hz + 0.41, width=0.5, gap=0.5)
    tilted_panels(b, [(-5.8, -3.75), (-3.55, -1.5), (-1.3, 0.75)], -0.6, 1.4, hz + 0.4, 0.5)
    tilted_panels(b, [(-5.8, -3.75), (-3.55, -1.5), (-1.3, 0.75)], 2.0, 4.0, hz + 0.4, 0.5)
    window_x(b, -1.5, 1.5, 2.2, 3.6, hx0, mullions=1)

    # Crew quarters: two storeys, a timber front, Ink windows, a Red door, a green roof.
    b.box((qx0, qy0, 0), (qx1, qy1, qz), "Cream", skip=("bottom", "top", "-x"))
    # the faces where hall and quarters meet: only the parts that show
    b.face([(qx0, qy1, hz), (qx0, qy0, hz), (qx0, qy0, qz), (qx0, qy1, qz)], "Cream")        # quarters, above the hall
    b.face([(hx1, hy0, 0), (hx1, qy0, 0), (hx1, qy0, hz), (hx1, hy0, hz)], "Cream")          # hall, ahead of the quarters
    b.face([(hx1, ry0, hz), (hx1, qy0, hz), (hx1, qy0, hz + 0.4), (hx1, ry0, hz + 0.4)], "Cream")
    b.face([(hx1, qy1, hz), (hx1, ry1, hz), (hx1, ry1, hz + 0.4), (hx1, qy1, hz + 0.4)], "Cream")
    b.box((qx0, qy0 - 0.12, 0), (qx1, qy0, qz), "Earth", skip=("+y", "bottom", "top"))
    for k in range(9):
        x = qx0 + 0.25 + k * 0.5
        b.box((x, qy0 - 0.2, 0.1), (x + 0.12, qy0 - 0.12, qz - 0.1), "Earth", skip=("+y", "bottom"))
    b.box((2.05, qy0 - 0.25, 0), (3.05, qy0 - 0.12, 2.4), "Red", skip=("+y", "bottom"))
    window(b, 3.5, 5.5, 0.8, 2.5, qy0 - 0.12, mullions=1)
    window(b, 1.8, 5.5, 4.2, 6.0, qy0 - 0.12, mullions=2)
    for z in (0.8, 4.2):
        window_x(b, -1.0, 1.2, z, z + 1.7, qx1, mullions=1, face=1)
        window_x(b, 2.0, 4.0, z, z + 1.7, qx1, mullions=1, face=1)
    stripe_band(b, qx0, qx1, qy0, qy1, 3.3, 3.75, sides=("+x", "+y"), out=0.08, width=0.3, gap=0.3)
    b.box((qx0 - 0.15, qy0 - 0.5, qz), (qx1 + 0.35, qy1 + 0.35, qz + 0.4),
          {"top": "Leaf", "side": "Earth", "bottom": "Earth"})
    for k, (x, y) in enumerate(((2.3, -0.9), (4.9, 0.6), (3.0, 3.6))):
        bush(b, x, y, qz + 0.4, r=0.5, colour="Lime" if k % 2 else "Leaf", seed=510 + k)

    # Hose-drying tower behind the quarters: Cream with Red rings, an open belfry with a bell.
    tx, ty, th = 5.25, 5.45, 0.8
    b.box((tx - th, ty - th, 0), (tx + th, ty + th, 9.0), "Cream", skip=("bottom", "top"))
    for z in (2.6, 5.2, 7.8):
        b.box((tx - th - 0.08, ty - th - 0.08, z), (tx + th + 0.08, ty + th + 0.08, z + 0.35), "Red")
    for z in (1.0, 3.6, 6.2):
        slit(b, tx - 0.15, tx + 0.15, z, z + 1.0, ty - th, "-y")
        slit(b, ty - 0.15, ty + 0.15, z, z + 1.0, tx + th, "+x")
    b.box((tx - th - 0.1, ty - th - 0.1, 9.0), (tx + th + 0.1, ty + th + 0.1, 9.15), "Cream")
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box((tx + sx * 0.7 - 0.1, ty + sy * 0.7 - 0.1, 9.15), (tx + sx * 0.7 + 0.1, ty + sy * 0.7 + 0.1, 10.0),
                  "Cream", skip=("bottom", "top"))
    b.box((tx - 0.95, ty - 0.95, 10.0), (tx + 0.95, ty + 0.95, 10.15), "Red")
    b.cyl((tx, ty), 1.3, 10.15, 10.8, "Red", segments=4, radius_top=0.0, rotation=math.pi / 4)
    b.cyl((tx, ty), 0.32, 9.25, 9.75, "Earth", segments=6, radius_top=0.16)
    b.box((tx - 0.04, ty - 0.04, 9.75), (tx + 0.04, ty + 0.04, 10.0), "Anchor", skip=("bottom", "top"))

    # Garden: a tree, a planter by the crew door, bushes.
    tree(b, 4.9, -4.9, height=4.4, crown=1.05, seed=51)
    b.box((3.4, -3.0, 0), (5.6, -2.3, 0.45), "Earth", skip=("bottom",))
    b.blob((4.0, -2.65, 0.5), 0.45, "Leaf", subdivisions=1, jitter=0.2, seed=521, scale=(1.4, 0.8, 0.8))
    b.blob((5.0, -2.65, 0.5), 0.4, "Lime", subdivisions=1, jitter=0.2, seed=522, scale=(1.3, 0.8, 0.8))
    bush(b, -5.6, 5.6, r=0.5, seed=523)
    bush(b, 3.2, 5.7, r=0.45, colour="Lime", seed=524)
    return b.finish("building_fire_station")


# --- 3D 18 to 3D 20: education (Rose + Cream, D-154) --------------------------------------------

def flower_planter(b, x0, x1, y, z=0.0, seed=600, depth=0.6):
    """An Earth planter along X with Leaf greenery and Rose flowers."""
    b.box((x0, y - depth / 2, z), (x1, y + depth / 2, z + 0.45), "Earth", skip=("bottom",))
    n = max(2, round((x1 - x0) / 1.4))
    for k in range(n):
        x = x0 + (x1 - x0) * (k + 0.5) / n
        b.blob((x, y, z + 0.5), 0.4, "Leaf" if k % 2 else "Rose", subdivisions=1, jitter=0.2,
               seed=seed + k, scale=(1.5, 0.85, 0.75))


def clock_face(b, cx, cz, y, r=0.55):
    """A wall clock facing -Y: Rose rim, Cream face, Ink hands."""
    with b.at((cx, y, cz), rx=math.pi / 2):
        b.cyl((0, 0), r, 0.0, 0.1, "Rose", segments=8, rotation=math.pi / 8)
        b.cyl((0, 0), r * 0.8, 0.1, 0.14, "Cream", segments=8, rotation=math.pi / 8, skip=("bottom",))
    b.box((cx - 0.04, y - 0.17, cz - 0.04), (cx + 0.04, y - 0.14, cz + r * 0.62), "Ink", skip=("+y",))
    b.box((cx - 0.04, y - 0.17, cz - 0.04), (cx + r * 0.45, y - 0.14, cz + 0.04), "Ink", skip=("+y",))


def veg_bed(b, x0, x1, y0, y1, rows=3):
    """A raised Earth bed with Leaf rows along X."""
    b.box((x0, y0, 0), (x1, y1, 0.35), {"top": "Earth", "side": "Earth"}, skip=("bottom",))
    for k in range(rows):
        y = y0 + (y1 - y0) * (k + 0.5) / rows
        b.extrude([(x0 + 0.15, 0.35), (x1 - 0.15, 0.35), ((x0 + x1) / 2, 0.62)], "y", y - 0.12, y + 0.12, "Leaf")


def building_school():
    b = B()
    lot(b)
    # Classroom wing: one storey of Earth timber with big windows under a Rose mono-pitch roof.
    wx0, wx1, wy0, wy1, wz = -6.0, 1.0, 1.4, 5.7, 3.4
    rz = lambda y: wz + 0.35 + (y - (wy0 - 1.0)) * 0.12
    b.extrude([(wy0, 0), (wy1, 0), (wy1, rz(wy1) - 0.3), (wy0, rz(wy0) - 0.3)], "x", wx0, wx1, "Earth",
              skip=(0, "cap1"))
    for x0_, x1_ in ((-5.6, -3.5), (-3.0, -0.9)):
        window(b, x0_, x1_, 0.6, 2.9, wy0, mullions=2)
    window_x(b, 2.4, 4.6, 0.8, 2.8, wx0, mullions=1)
    quad = [(wx0 - 0.4, wy0 - 1.0, rz(wy0 - 1.0)), (wx1, wy0 - 1.0, rz(wy0 - 1.0)),
            (wx1, wy1 + 0.55, rz(wy1 + 0.55)), (wx0 - 0.4, wy1 + 0.55, rz(wy1 + 0.55))]
    b.slab(quad, 0.3, {"top": "Rose", "side": "Cream", "bottom": "Cream"})
    solar_panel(b, (-5.8, 1.7), (-0.2, 4.9), lambda x, y: rz(y), cols=4, rows=2)
    flower_planter(b, -5.8, -0.6, wy0 - 0.55, seed=601)

    # Entrance block: two white storeys, a Rose band, a Rose canopy, a clock on the parapet.
    ex0, ex1, ey0, ey1, ez = wx1, 5.8, -0.4, 5.7, 6.6
    b.box((ex0, ey0, 0), (ex1, ey1, ez), "Cream", skip=("bottom", "top", "-x"))
    b.face([(ex0, wy0, 0), (ex0, ey0, 0), (ex0, ey0, ez), (ex0, wy0, ez)], "Cream")
    b.face([(ex0, ey1, rz(wy1) - 0.3), (ex0, wy0, rz(wy0) - 0.3), (ex0, wy0, ez), (ex0, ey1, ez)], "Cream")
    b.box((ex0, ey0 - 0.1, 3.15), (ex1 + 0.1, ey1 + 0.1, 3.6), "Rose", skip=("-x",))
    b.box((ex0 - 0.3, ey0 - 0.3, ez), (ex1 + 0.3, ey1 + 0.3, ez + 0.4), {"top": "Leaf", "side": "Rose", "bottom": "Cream"})
    b.box((2.3, ey0 - 0.05, 0), (3.9, ey0, 2.55), "Cream")
    b.box((2.5, ey0 - 0.09, PAVE_TOP), (3.7, ey0, 2.4), "Ink")
    b.box((3.08, ey0 - 0.11, PAVE_TOP), (3.12, ey0 - 0.09, 2.4), "Cream", skip=("bottom",))
    b.box((1.8, ey0 - 1.5, 2.7), (4.4, ey0, 2.95), {"top": "Rose", "side": "Rose", "bottom": "Cream"})
    for x in (1.95, 4.25):
        b.cyl((x, ey0 - 1.35), 0.09, PAVE_TOP, 2.7, "Cream", segments=6, skip=("bottom", "top"))
    window(b, 4.5, 5.4, 0.8, 2.5, ey0, mullions=0)
    window(b, 1.5, 2.5, 4.2, 5.9, ey0, mullions=0)
    window(b, 4.1, 5.4, 4.2, 5.9, ey0, mullions=1)
    for z in (0.8, 4.2):
        window_x(b, 0.4, 2.2, z, z + 1.7, ex1, mullions=1, face=1)
        window_x(b, 3.2, 5.0, z, z + 1.7, ex1, mullions=1, face=1)
    # parapet gable over the door with the clock
    b.extrude([(2.1, ez + 0.4), (4.1, ez + 0.4), (4.1, 7.3), (3.1, 7.8), (2.1, 7.3)], "y", ey0 + 0.1, ey0 - 0.3, "Cream",
              skip=(0,))
    clock_face(b, 3.1, 7.05, ey0 - 0.3, r=0.48)
    for k, (x, y) in enumerate(((2.0, 4.6), (4.6, 2.6), (5.0, 4.9))):
        bush(b, x, y, ez + 0.4, r=0.42, colour="Lime" if k % 2 else "Leaf", seed=610 + k)

    # Playground and garden in front.
    paving(b, 2.5, -HALF, 3.7, ey0)
    # sandbox
    frame_ring(b, (-5.8, -6.0, -3.8, -4.2), (-5.55, -5.75, -4.05, -4.45), 0, 0.32, "Earth", bottom=False)
    b.box((-5.55, -5.75, 0), (-4.05, -4.45, 0.2), "Cream", skip=("bottom", "-x", "+x", "-y", "+y"))
    # slide: Anchor posts, a Rose platform, a Rose chute down to the front, a ladder behind
    px, py = -1.6, -2.4
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box((px + sx * 0.45 - 0.07, py + sy * 0.45 - 0.07, 0), (px + sx * 0.45 + 0.07, py + sy * 0.45 + 0.07, 1.6),
                  "Anchor", skip=("bottom", "top"))
    b.box((px - 0.6, py - 0.6, 1.6), (px + 0.6, py + 0.6, 1.8), "Rose")
    b.slab([(px - 0.4, py - 0.6, 1.75), (px + 0.4, py - 0.6, 1.75), (px + 0.4, py - 2.9, 0.25), (px - 0.4, py - 2.9, 0.25)],
           0.12, "Rose")
    for sx in (-1, 1):
        b.slab([(px + sx * 0.45 - 0.05, py - 0.6, 1.95), (px + sx * 0.45 + 0.05, py - 0.6, 1.95),
                (px + sx * 0.45 + 0.05, py - 2.9, 0.45), (px + sx * 0.45 - 0.05, py - 2.9, 0.45)], 0.25, "Rose")
        b.box((px + sx * 0.35 - 0.05, py + 0.6, 0), (px + sx * 0.35 + 0.05, py + 0.7, 2.3), "Anchor", skip=("bottom",))
    for z in (0.45, 0.9, 1.35):
        b.box((px - 0.3, py + 0.6, z), (px + 0.3, py + 0.7, z + 0.07), "Cream")
    # swings: an Anchor A-frame and beam, two Earth seats on Ink chains
    sx0, sx1, sy = -5.6, -3.0, -2.0
    for x in (sx0, sx1):
        for d in (-1, 1):
            with b.at((x, sy, 0), rx=d * math.radians(14)):
                b.box((-0.07, -0.07, 0), (0.07, 0.07, 2.5), "Anchor", skip=("bottom",))
    b.box((sx0 - 0.1, sy - 0.08, 2.4), (sx1 + 0.1, sy + 0.08, 2.56), "Anchor")
    for x in (sx0 + 0.75, sx1 - 0.75):
        b.box((x - 0.3, sy - 0.18, 0.55), (x + 0.3, sy + 0.18, 0.65), "Earth")
        for dx in (-0.25, 0.25):
            b.box((x + dx - 0.025, sy - 0.025, 0.65), (x + dx + 0.025, sy + 0.025, 2.4), "Ink", skip=("top", "bottom"))
    # vegetable beds and greenery
    veg_bed(b, 4.2, 6.0, -5.9, -4.5)
    veg_bed(b, 4.2, 6.0, -3.9, -2.5)
    tree(b, -5.3, 0.2, height=4.3, crown=1.0, seed=61)
    bush(b, 0.3, -5.6, r=0.5, seed=621)
    bush(b, 5.9, 0.0, r=0.4, colour="Lime", seed=622)
    return b.finish("building_school")


def building_high_school():
    b = B()
    lot(b)
    x0, x1, y0, y1 = -5.4, 5.2, -0.6, 5.4
    f1, f2 = 3.2, 6.45            # floor tops (slab bottoms)
    st = 0.3                      # slab thickness
    tx1 = 1.2                     # the top floor stops here; the terrace is to its right
    top0, top1 = f2 + st, f2 + st + 3.0

    # Two lower storeys, a Rose slab edge between them and under the terrace.
    b.box((x0, y0, 0), (x1, y1, f2), "Cream", skip=("bottom", "top"))
    b.box((x0 - 0.15, y0 - 0.15, f1), (x1 + 0.15, y1 + 0.15, f1 + st), "Rose")
    b.box((x0 - 0.25, y0 - 0.25, f2), (x1 + 0.25, y1 + 0.25, f2 + st), {"top": "Lime", "side": "Rose", "bottom": "Cream"})
    # Top floor and its Rose roof with solar panels.
    b.box((x0, y0, top0), (tx1, y1, top1), "Cream", skip=("bottom", "top"))
    b.box((x0 - 0.3, y0 - 0.3, top1), (tx1 + 0.3, y1 + 0.3, top1 + st), {"top": "Rose", "side": "Rose", "bottom": "Cream"})
    tilted_panels(b, [(-5.1, -3.0), (-2.8, -0.7)], 1.0, 4.6, top1 + st, 0.12)

    # Ribbon windows and timber fins.
    window(b, x0 + 0.4, -2.2, 0.8, 2.6, y0, mullions=2)
    window(b, 2.2, x1 - 0.4, 0.8, 2.6, y0, mullions=2)
    window(b, x0 + 0.4, x1 - 0.4, f1 + st + 0.6, f2 - 0.5, y0, mullions=7)
    window(b, x0 + 0.4, tx1 - 0.4, top0 + 0.6, top1 - 0.5, y0, mullions=4)
    for k in range(9):
        x = x0 + 0.95 + k * 1.15
        zt = f2 - 0.05 if x > tx1 - 0.3 else top1 - 0.05
        b.box((x - 0.06, y0 - 0.45, f1 + st), (x + 0.06, y0 - 0.12, zt), "Earth", skip=("+y", "bottom"))
    for z0_, z1_ in ((0.8, 2.6), (f1 + st + 0.6, f2 - 0.5)):
        window_x(b, y0 + 0.5, y1 - 0.5, z0_, z1_, x1, mullions=3, face=1)
        window_x(b, y0 + 0.5, y1 - 0.5, z0_, z1_, x0, mullions=3)
        window(b, x0 + 0.5, x1 - 0.5, z0_, z1_, y1, mullions=5, face=1)
    window_x(b, y0 + 0.5, y1 - 0.5, top0 + 0.6, top1 - 0.5, tx1, mullions=3, face=1)

    # Green terrace on the right of the top floor: planters, bushes and a small tree.
    tz = f2 + st
    planters(b, tx1 + 0.6, x1 - 0.1, y0 + 0.1, tz, seed=640, depth=0.55)
    b.box((x1 - 0.65, y0 + 0.5, tz), (x1 - 0.1, y1 - 0.4, tz + 0.45), "Earth", skip=("bottom",))
    with b.at((0, 0, tz)):
        tree(b, 3.6, 3.5, height=2.9, crown=0.8, seed=64, detail=1)
    bench(b, 2.6, 1.4, tz, length=1.3)

    # Covered entrance: four Cream columns, a flat roof and a Rose pediment, a glass door.
    px0, px1, py0 = -1.9, 1.9, -2.7
    for x in (-1.55, -0.52, 0.52, 1.55):
        b.cyl((x, py0 + 0.3), 0.17, PAVE_TOP, 2.9, "Cream", segments=6, skip=("bottom", "top"))
    b.box((px0, py0, 2.9), (px1, y0, 3.15), "Cream")
    b.extrude([(px0 - 0.1, 3.15), (px1 + 0.1, 3.15), (0.0, 4.05)], "y", y0, py0 - 0.05, "Rose", cap="Cream", skip=(0,))
    b.box((-0.9, y0 - 0.06, PAVE_TOP), (0.9, y0, 2.5), "Cream")
    b.box((-0.75, y0 - 0.1, PAVE_TOP), (0.75, y0, 2.35), "Ink")
    paving(b, -1.6, -HALF, 1.6, y0)

    # Basketball court (front right) and flagpole with a Rose flag (front left).
    cx0, cx1, cy0, cy1 = 2.2, 6.1, -6.1, -2.1
    b.box((cx0, cy0, 0), (cx1, cy1, PAVE_TOP), {"top": "Anchor", "side": "Anchor"}, skip=("bottom",))
    frame_ring(b, (cx0 + 0.2, cy0 + 0.2, cx1 - 0.2, cy1 - 0.2), (cx0 + 0.32, cy0 + 0.32, cx1 - 0.32, cy1 - 0.32),
               PAVE_TOP, PAVE_TOP + 0.01, "Cream", bottom=False, outer_sides=False, inner_sides=False)
    frame_ring(b, (cx1 - 1.9, -4.8, cx1 - 0.32, -3.4), (cx1 - 1.78, -4.68, cx1 - 0.32, -3.52),
               PAVE_TOP, PAVE_TOP + 0.012, "Cream", bottom=False, outer_sides=False, inner_sides=False)
    b.box((cx1 - 0.25, -4.15, 0), (cx1 - 0.1, -4.05, 3.0), "Anchor", skip=("bottom",))
    b.box((cx1 - 0.45, -4.75, 2.6), (cx1 - 0.25, -3.45, 3.5), {"top": "Cream", "side": "Cream"})
    b.box((cx1 - 0.48, -4.35, 2.75), (cx1 - 0.45, -3.85, 3.1), "Rose")
    frame_ring(b, (cx1 - 1.0, -4.3, cx1 - 0.45, -3.9), (cx1 - 0.9, -4.2, cx1 - 0.55, -4.0), 2.95, 3.02, "Rose", bottom=False)
    b.cyl((-4.9, -4.9), 0.08, 0, 7.4, "Cream", segments=6, skip=("bottom",))
    b.box((-5.2, -5.2, 0), (-4.6, -4.6, 0.3), "Cream", skip=("bottom",))
    b.box((-4.82, -4.94, 6.3), (-3.6, -4.86, 7.2), "Rose")
    b.cyl((-4.9, -4.9), 0.14, 7.4, 7.55, "Cream", segments=6)

    # Trees and bushes.
    tree(b, -3.4, -2.8, height=4.0, crown=0.95, seed=65, detail=1)
    bush(b, -5.7, -1.4, r=0.45, seed=651)
    bush(b, 5.8, 5.8, r=0.45, colour="Lime", seed=652)
    bush(b, -5.8, 5.8, r=0.45, seed=653)
    return b.finish("building_high_school")


def building_university():
    b = B()
    lot(b)
    hx0, hx1, hy0, hy1, hz = -6.0, 2.3, 0.5, 5.8, 7.0
    cx = (hx0 + hx1) / 2 + 0.0        # portico and dome centre line
    cx = -1.85

    # Classical hall: white walls, a Rose frieze, a Cream cornice and roof.
    b.box((hx0, hy0, 0), (hx1, hy1, hz), "Cream", skip=("bottom", "top"))
    b.box((hx0 - 0.12, hy0 - 0.12, 6.0), (hx1 + 0.12, hy1 + 0.12, 6.55), "Rose")
    b.box((hx0 - 0.3, hy0 - 0.3, hz), (hx1 + 0.3, hy1 + 0.3, hz + 0.35), "Cream")
    roof = hz + 0.35
    for z0_, z1_ in ((1.0, 3.2), (3.9, 5.6)):
        for x in (-5.2, 0.9):
            window(b, x, x + 0.9, z0_, z1_, hy0, mullions=0)
        for y in (1.6, 3.4):
            window_x(b, y, y + 1.0, z0_, z1_, hx0, mullions=0)
        for x in (-5.2, -3.4, -1.6, 0.2):
            window(b, x, x + 1.0, z0_, z1_, hy1, mullions=0, face=1)

    # Portico: two steps, six columns, an entablature with the Rose frieze, a Rose pediment.
    b.box((cx - 3.9, -2.3, 0), (cx + 3.9, hy0, 0.25), {"top": "Cream", "side": "Cream"}, skip=("bottom",))
    b.box((cx - 3.7, -2.0, 0.25), (cx + 3.7, hy0, 0.5), {"top": "Cream", "side": "Cream"}, skip=("bottom",))
    for i in range(6):
        x = cx - 3.25 + i * 1.3
        b.cyl((x, -1.5), 0.27, 0.5, 5.25, "Cream", segments=6, skip=("bottom", "top"))
        b.box((x - 0.36, -1.86, 5.25), (x + 0.36, -1.14, 5.45), "Cream")
    b.box((cx - 3.7, -2.0, 5.45), (cx + 3.7, hy0, 5.95), "Cream", skip=("+y",))
    b.box((cx - 3.75, -2.05, 5.95), (cx + 3.75, hy0, 6.55), "Rose", skip=("+y",))
    b.box((cx - 3.9, -2.2, 6.55), (cx + 3.9, hy0, 6.75), "Cream", skip=("+y",))
    b.extrude([(cx - 3.9, 6.75), (cx + 3.9, 6.75), (cx, 8.3)], "y", hy0 + 0.6, -2.2, ["Cream", "Rose", "Rose"],
              cap="Rose", skip=(0,))
    b.box((cx - 0.8, hy0 - 0.06, 0.5), (cx + 0.8, hy0, 3.4), "Cream")
    b.box((cx - 0.6, hy0 - 0.1, 0.5), (cx + 0.6, hy0, 3.2), "Ink")
    window(b, cx - 2.6, cx - 1.6, 1.4, 3.2, hy0, mullions=0)
    window(b, cx + 1.6, cx + 2.6, 1.4, 3.2, hy0, mullions=0)
    window(b, cx - 2.6, cx + 2.6, 3.9, 4.9, hy0, mullions=3)

    # Library dome: a Cream drum with windows, a Rose dome, a lantern.
    dx, dy, dr = cx, 3.4, 1.9
    b.cyl((dx, dy), dr + 0.15, roof, roof + 0.25, "Cream", segments=10, skip=("bottom",))
    b.cyl((dx, dy), dr, roof + 0.25, roof + 1.25, "Cream", segments=10, skip=("bottom", "top"))
    for k in range(3):
        a = -math.pi / 2 + (k - 1) * TAU / 10
        with b.at((dx + dr * math.cos(a), dy + dr * math.sin(a), 0), rz=a):
            b.box((-0.02, -0.22, roof + 0.4), (0.06, 0.22, roof + 1.05), "Ink", skip=("-x",))
    b.cyl((dx, dy), dr + 0.12, roof + 1.25, roof + 1.4, "Rose", segments=10)
    b.dome((dx, dy), dr, roof + 1.4, "Rose", segments=10, rings=3, height=1.75)
    b.cyl((dx, dy), 0.38, roof + 3.05, roof + 3.55, "Cream", segments=6, skip=("bottom",))
    b.cyl((dx, dy), 0.45, roof + 3.55, 11.4, "Rose", segments=6, radius_top=0.0)

    # Solar panels on the roof either side of the dome.
    tilted_panels(b, [(0.45, 2.1)], 0.9, 2.6, roof, 0.35, cols=1)
    tilted_panels(b, [(-5.8, -4.15)], 3.6, 5.3, roof, 0.35, cols=1)
    tilted_panels(b, [(0.45, 2.1)], 3.6, 5.3, roof, 0.35, cols=1)

    # Glass atrium on the right with a tree inside.
    ax0, ax1, ay0, ay1, az = hx1, 6.0, 1.2, 5.6, 5.2
    for px in (ax1,):
        for py in (ay0, ay1):
            b.box((px - 0.1, py - 0.1, 0), (px + 0.1, py + 0.1, az), "Earth", skip=("bottom", "top"))
    b.box((ax0, ay0, 0), (ax1, ay1, 0.15), "Earth", skip=("bottom", "-x"))
    b.box((ax0, ay0, 0.15), (ax1, ay1, az), "Glass", skip=("bottom", "top", "-x"))
    frame_ring(b, (ax0, ay0 - 0.15, ax1 + 0.15, ay1 + 0.15), (ax0 + 0.3, ay0 + 0.3, ax1 - 0.3, ay1 - 0.3),
               az, az + 0.3, "Earth")
    b.face([(ax0 + 0.3, ay0 + 0.3, az + 0.25), (ax1 - 0.3, ay0 + 0.3, az + 0.25), (ax1 - 0.3, ay1 - 0.3, az + 0.25),
            (ax0 + 0.3, ay1 - 0.3, az + 0.25)], "Glass")
    tree(b, 4.0, 3.2, height=4.9, crown=1.35, seed=72, detail=1)
    bush(b, 5.2, 1.9, 0.15, r=0.6, colour="Lime", seed=721)
    bush(b, 3.0, 4.8, 0.15, r=0.5, seed=722)

    # Lawn quad: Cream paths, a statue, benches, trees.
    paving(b, cx - 0.7, -HALF, cx + 0.7, -2.3)
    paving(b, -6.0, -4.9, 6.0, -4.1)
    b.box((cx - 0.5, -5.0, PAVE_TOP), (cx + 0.5, -4.0, 1.2), "Cream", skip=("bottom",))
    b.box((cx - 0.65, -5.15, PAVE_TOP), (cx + 0.65, -3.85, 0.3), "Cream", skip=("bottom",))
    b.blob((cx, -4.5, 1.85), 0.5, "Cream", subdivisions=1, jitter=0.1, seed=73, scale=(0.8, 0.6, 1.3))
    b.blob((cx, -4.5, 2.75), 0.32, "Cream", subdivisions=1, jitter=0.08, seed=74)
    bench(b, -4.2, -3.6, length=1.4, rz=math.pi)
    bench(b, 1.0, -3.6, length=1.4, rz=math.pi)
    tree(b, -5.0, -2.6, height=4.6, crown=1.1, seed=75, detail=1)
    tree(b, 4.6, -5.5, height=4.2, crown=1.0, seed=76, colours=("Lime", "Leaf"), detail=1)
    bush(b, 3.6, -2.4, r=0.5, seed=761)
    bush(b, -5.8, -5.8, r=0.45, colour="Lime", seed=762)
    return b.finish("building_university")


# --- small shared props for leisure, environment, transport and tourism -----------------------

def solar_lamp(b, x, y, z=LOT_TOP, height=3.0, rz=0.0):
    """A chunky street lamp: Anchor pole, a Cream head with a Sun light, a tilted solar cap."""
    b.cyl((x, y), 0.08, z, z + height, "Anchor", segments=6, skip=("bottom",))
    b.box((x - 0.28, y - 0.28, z + height - 0.25), (x + 0.28, y + 0.28, z + height),
          {"top": "Cream", "side": "Cream", "bottom": "Sun"})
    with b.at((x, y, z + height + 0.12), rz=rz, rx=math.radians(-22)):
        b.box((-0.38, -0.3, -0.05), (0.38, 0.3, 0.05), {"top": "Anchor", "side": "Cream", "bottom": "Cream"})


def cypress(b, x, y, z=LOT_TOP, height=4.2, r=0.55, colour="Leaf"):
    """A tall faceted cypress cone on a short Earth trunk."""
    b.cyl((x, y), 0.12, z, z + 0.5, "Earth", segments=5, skip=("bottom", "top"))
    b.cyl((x, y), r, z + 0.4, z + height, colour, segments=6, radius_top=0.0, rotation=0.3)


def flowers(b, x, y, z, colours=("Sun", "Coral"), r=0.17, n=3, spread=0.35, seed=0):
    """A few small flower lumps in a cluster."""
    for k in range(n):
        a = TAU * k / n + seed
        b.blob((x + spread * math.cos(a), y + spread * math.sin(a), z + r * 0.6), r, colours[k % len(colours)],
               subdivisions=1, jitter=0.15, seed=seed * 7 + k, scale=(1, 1, 0.75))


def flat_poly(b, points, z, colour):
    """A flat cut-paper shape (top face only) at height z; points counter-clockwise from above."""
    b.face([(x, y, z) for x, y in points], colour)


def ribbon(b, pts, width, z, colour):
    """A flat strip of `width` along a polyline (top faces only), with mitred joints."""
    n = len(pts)
    left, right = [], []
    for i in range(n):
        if i == 0:
            dx, dy = pts[1][0] - pts[0][0], pts[1][1] - pts[0][1]
        elif i == n - 1:
            dx, dy = pts[-1][0] - pts[-2][0], pts[-1][1] - pts[-2][1]
        else:
            ax, ay = pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]
            bx, by = pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1]
            la, lb = math.hypot(ax, ay), math.hypot(bx, by)
            dx, dy = ax / la + bx / lb, ay / la + by / lb
        l = math.hypot(dx, dy)
        nx, ny = -dy / l, dx / l
        h = width / 2
        left.append((pts[i][0] + nx * h, pts[i][1] + ny * h, z))
        right.append((pts[i][0] - nx * h, pts[i][1] - ny * h, z))
    for i in range(n - 1):
        b.face([right[i], right[i + 1], left[i + 1], left[i]], colour)


def octagon(cx, cy, r, rot=math.pi / 8, n=8):
    return [(cx + r * math.cos(rot + TAU * k / n), cy + r * math.sin(rot + TAU * k / n)) for k in range(n)]


def railing(b, points, z, height, colour, w=0.045, closed=True, posts="Anchor"):
    """A handrail at z + height along points, with a post at every point."""
    n = len(points)
    for i in range(n if closed else n - 1):
        (ax, ay), (cx, cy) = points[i], points[(i + 1) % n]
        beam(b, (ax, ay, z + height), (cx, cy, z + height), w, colour, caps=False)
    for (px, py) in points:
        b.box((px - w, py - w, z), (px + w, py + w, z + height + w), posts, skip=("bottom",))


# --- 3D 28 and 3D 29: transport (base palette, D-159) ------------------------------------------

def transport_bus_stop():
    """A 3.0 x 1.5 m timber shelter, open side toward -Y (Godot +Z), about 3.1 m tall."""
    b = B()
    x0, x1, y0, y1 = -1.5, 1.5, -0.75, 0.75
    # Cream pad
    b.box((x0, y0, 0), (x1, y1, 0.1), "Cream", skip=("bottom",))
    pad = 0.1
    # Timber frame: four posts, the front pair taller (the roof tilts toward the back).
    zf, zb = 2.6, 2.4
    for px in (-1.3, 1.3):
        b.box((px - 0.07, -0.55 - 0.07, pad), (px + 0.07, -0.55 + 0.07, zf), "Earth", skip=("bottom", "top"))
        b.box((px - 0.07, 0.55 - 0.07, pad), (px + 0.07, 0.55 + 0.07, zb), "Earth", skip=("bottom", "top"))
    # Glass back panel in a timber sill and head.
    b.box((-1.23, 0.52, pad), (1.23, 0.6, 0.35), "Earth", skip=("bottom",))
    b.box((-1.23, 0.53, 0.35), (1.23, 0.59, 2.2), "Glass", skip=("bottom", "top"))
    b.box((-1.23, 0.52, 2.2), (1.23, 0.6, zb), "Earth", skip=("bottom",))
    # Planted roof: an Earth slab with a Leaf top, sloping back; bushes on it; a small solar panel.
    z_of = lambda y: zf + 0.18 - (y - y0) * (zf - zb) / (y1 - y0)
    quad = [(x0, y0, z_of(y0)), (x1, y0, z_of(y0)), (x1, y1, z_of(y1)), (x0, y1, z_of(y1))]
    b.slab(quad, 0.2, {"top": "Leaf", "side": "Earth", "bottom": "Earth"})
    solar_panel(b, (0.05, -0.6), (1.35, 0.6), lambda x, y: z_of(y), cols=2, rows=1, lift=0.0)
    b.blob((-0.95, 0.05, z_of(0) + 0.12), 0.38, "Lime", subdivisions=1, jitter=0.18, seed=801, scale=(1.3, 1.5, 0.7))
    b.blob((-0.3, 0.25, z_of(0.25) + 0.1), 0.3, "Leaf", subdivisions=1, jitter=0.18, seed=802, scale=(1.2, 1.2, 0.7))
    # Bench along the back.
    b.box((-1.1, 0.1, 0.48), (1.1, 0.5, 0.58), "Earth")
    for sx in (-0.85, 0.85):
        b.box((sx - 0.06, 0.2, pad), (sx + 0.06, 0.4, 0.48), "Anchor", skip=("bottom", "top"))
    # Round bus sign on a post at the front left, facing along the street (+-X).
    sx, sy = -1.36, -0.42
    b.box((sx - 0.05, sy - 0.05, pad), (sx + 0.05, sy + 0.05, 2.45), "Anchor", skip=("bottom",))
    with b.at((sx, sy, 2.05), ry=math.pi / 2):
        b.cyl((0, 0), 0.32, -0.05, 0.05, {"top": "Cream", "bottom": "Cream", "side": "Anchor"}, segments=8,
              rotation=math.pi / 8)
    for side in (-1, 1):            # the bus glyph on both faces: an Anchor body and two Ink wheels
        xf = sx + side * 0.055
        lo, hi = sorted((xf, xf + side * 0.02))
        b.box((lo, sy - 0.17, 1.98), (hi, sy + 0.17, 2.2), "Anchor", skip=("bottom", "top"))
        b.box((lo, sy - 0.12, 1.9), (hi, sy - 0.04, 1.98), "Ink", skip=("bottom", "top"))
        b.box((lo, sy + 0.04, 1.9), (hi, sy + 0.12, 1.98), "Ink", skip=("bottom", "top"))
    return b.finish("transport_bus_stop")


def transport_metro_station():
    """A 3.0 x 3.0 m metro entrance entered from -Y, about 3.5 m tall."""
    b = B()
    h = 1.5
    pad = 0.15
    ox0, ox1, oy0, oy1 = -0.85, 0.85, -1.35, 1.05      # the stair opening
    # Cream pad around the opening, a dark well inside.
    frame_ring(b, (-h, -h, h, h), (ox0, oy0, ox1, oy1), 0, pad, {"top": "Cream", "side": "Cream", "inner": "Anchor"},
               bottom=False)
    b.box((ox0, -h, 0), (ox1, oy0, 0.02), "Cream", skip=("bottom",))         # the front edge of the opening
    b.face([(ox0, oy0, 0.02), (ox1, oy0, 0.02), (ox1, oy1, 0.02), (ox0, oy1, 0.02)], "Ink")
    # Steps going down: Cream noses that fade into the dark.
    for k, (y, d) in enumerate(((-1.35, 0.12), (-1.0, 0.1), (-0.65, 0.08), (-0.3, 0.06))):
        col = "Cream" if k < 2 else "Anchor"
        b.box((ox0, y, 0.02), (ox1, y + d, 0.12 - k * 0.025), col, skip=("bottom",))
    # Anchor railings along both sides and the back of the opening.
    for x in (ox0 - 0.08, ox1 + 0.08):
        railing(b, [(x, oy0 + 0.1), (x, oy1)], pad, 0.95, "Anchor", closed=False)
    railing(b, [(ox0 - 0.08, oy1 + 0.08), (ox1 + 0.08, oy1 + 0.08)], pad, 0.95, "Anchor", closed=False)
    # Curved glass canopy on three timber ribs, a green strip along its crest.
    R, zs, rise = 1.05, 2.25, 0.9
    cy0, cy1 = -1.33, 1.25
    arc = [(R * math.cos(math.pi * k / 6), zs + rise * math.sin(math.pi * k / 6)) for k in range(7)]

    def band(t):
        outer = [(x * (R + t) / R, zs + (z - zs) * (rise + t) / rise) for x, z in arc]
        return outer + list(reversed(arc))
    shell = band(0.06)[:7]
    for k in range(6):                       # one glass surface (the glass material is two-sided)
        (xa, za), (xb, zb_) = shell[k], shell[k + 1]
        b.face([(xa, cy0, za), (xa, cy1, za), (xb, cy1, zb_), (xb, cy0, zb_)], "Glass")
    for y in (cy0, (cy0 + cy1) / 2, cy1 - 0.12):
        b.extrude(band(0.12), "y", y, y + 0.12, "Earth")
        for sx in (-1, 1):
            b.box((sx * R - 0.07, y, pad), (sx * R + 0.07, y + 0.12, zs), "Earth", skip=("bottom", "top"))
    crest = zs + rise + 0.12
    b.box((-0.22, cy0 + 0.15, crest - 0.02), (0.22, cy1 - 0.05, crest + 0.04), "Leaf", skip=("bottom",))
    for k, y in enumerate((-0.75, 0.05, 0.85)):
        b.blob((0.0, y, crest + 0.06), 0.3, "Leaf" if k % 2 else "Lime", subdivisions=1, jitter=0.2,
               seed=820 + k, scale=(0.9, 1.4, 0.55))
    # Round Cream sign with an Anchor M over the front arch, facing -Y.
    sz, sy = zs + rise + 0.02, cy0
    b.box((-0.05, sy, crest - 0.1), (0.05, sy + 0.1, sz), "Anchor", skip=("bottom", "top"))
    with b.at((0, sy - 0.06, sz), rx=math.pi / 2):
        b.cyl((0, 0), 0.32, -0.06, 0.06, {"top": "Cream", "bottom": "Cream", "side": "Anchor"}, segments=8,
              rotation=math.pi / 8)
    m = [(-0.2, -0.18), (-0.12, -0.18), (-0.12, 0.05), (0.0, -0.07), (0.12, 0.05), (0.12, -0.18), (0.2, -0.18),
         (0.2, 0.18), (0.12, 0.18), (0.0, 0.04), (-0.12, 0.18), (-0.2, 0.18)]
    b.extrude([(u, sz + v) for u, v in m], "y", sy - 0.12, sy - 0.14, "Anchor", skip=("cap0",))
    return b.finish("transport_metro_station")


# --- 3D 23 to 3D 25: leisure (Lime + Leaf, shared with Environment; Sun and Coral only as small
# flowers, D-157). Mostly flat, so the houses around them stay readable. ---------------------------

PATH_Z = 0.075          # flat paths and patches lie just above the lawn


def leisure_park():
    b = B()
    lot(b)
    # Darker Leaf grass patches, cut-paper shapes.
    flat_poly(b, [(-6.2, 1.0), (-2.6, 0.6), (-1.4, 3.4), (-2.4, 6.2), (-6.2, 6.2)], PATH_Z - 0.008, "Leaf")
    flat_poly(b, [(2.6, -6.2), (6.2, -6.2), (6.2, -1.6), (4.2, -1.0), (2.4, -2.8)], PATH_Z - 0.008, "Leaf")
    # A winding Cream path from the front edge to a round clearing.
    path = [(-0.6, -6.25), (-0.9, -5.0), (-0.2, -3.7), (1.0, -2.8), (1.4, -1.6), (0.9, -0.4), (0.6, 0.6)]
    ribbon(b, path, 1.3, PATH_Z, "Cream")
    cx, cy, cr = 0.7, 1.8, 2.0
    flat_poly(b, octagon(cx, cy, cr, rot=0.0, n=10), PATH_Z + 0.001, "Cream")
    ribbon(b, [(cx + 1.6, cy + 0.8), (3.6, 3.4), (5.0, 4.0), (6.4, 4.0)], 1.0, PATH_Z, "Cream")
    # Benches around the clearing, facing it; a solar lamp.
    bench(b, cx, cy + 1.45, z=PATH_Z, length=1.6, rz=math.pi)
    bench(b, cx - 1.45, cy + 0.2, z=PATH_Z, length=1.4, rz=-math.pi / 2)
    solar_lamp(b, cx + 1.5, cy - 1.25, z=PATH_Z, height=3.0)
    # A small pond with lily pads (Anchor water in an Earth rim), left of the path.
    pond = [(-5.2, -3.0), (-3.6, -4.1), (-1.9, -3.6), (-1.5, -2.0), (-2.5, -0.8), (-4.4, -0.9), (-5.4, -1.8)]
    b.prism(pond, 0, 0.14, {"top": "Earth", "side": "Earth"}, skip=("bottom",))
    inner = [(x * 0.86 + (-3.4) * 0.14, y * 0.86 + (-2.4) * 0.14) for x, y in pond]
    flat_poly(b, inner, 0.145, "Anchor")
    for k, (lx, ly, r) in enumerate(((-4.1, -2.0, 0.32), (-2.8, -3.0, 0.26), (-2.4, -1.6, 0.22))):
        b.cyl((lx, ly), r, 0.145, 0.17, "Leaf", segments=6, rotation=k, skip=("bottom",))
    b.blob((-2.8, -1.6, 0.22), 0.09, "Coral", subdivisions=1, jitter=0.1, seed=840)
    # Flower beds: Earth rings with Leaf greenery and small Sun and Coral flowers.
    for k, (fx, fy) in enumerate(((3.0, -0.2), (-1.5, 5.2))):
        b.cyl((fx, fy), 0.75, 0, 0.3, {"top": "Earth", "side": "Earth"}, segments=8, skip=("bottom",))
        b.blob((fx, fy, 0.38), 0.45, "Leaf", subdivisions=1, jitter=0.2, seed=850 + k, scale=(1.2, 1.2, 0.6))
        flowers(b, fx, fy, 0.45, n=4, spread=0.3, seed=k + 3)
    # Five round trees and two cypresses (up to about 5.7 m).
    tree(b, -4.6, 4.5, height=5.6, crown=1.5, seed=861)
    tree(b, -2.3, 2.4, height=4.5, crown=1.2, seed=862, colours=("Lime", "Leaf"))
    tree(b, 4.4, 0.9, height=5.1, crown=1.4, seed=863)
    tree(b, 4.2, -4.4, height=4.4, crown=1.2, seed=864, colours=("Lime", "Leaf"))
    tree(b, 3.5, 4.9, height=4.8, crown=1.3, seed=865, detail=1)
    cypress(b, -5.6, -5.4, height=4.6, r=0.6)
    cypress(b, -4.6, -5.7, height=3.8, r=0.5, colour="Lime")
    bush(b, 2.2, -5.4, r=0.5, seed=871)
    bush(b, -0.9, 4.2, r=0.45, colour="Lime", seed=872)
    bush(b, 5.7, -2.6, r=0.45, seed=873)
    return b.finish("leisure_park")


def light_post(b, x, y, height=6.0, face=0.0):
    """A slim sports light post topped with a lamp head and a small solar panel."""
    b.box((x - 0.2, y - 0.2, 0), (x + 0.2, y + 0.2, 0.3), "Cream", skip=("bottom",))
    b.cyl((x, y), 0.08, 0.3, height, "Anchor", segments=6, skip=("bottom",))
    with b.at((x, y, height), rz=face):
        b.box((-0.08, -0.35, -0.35), (0.25, 0.35, 0.0), {"top": "Cream", "side": "Cream", "bottom": "Cream"})
        b.box((0.25, -0.3, -0.3), (0.28, 0.3, -0.05), "Sun", skip=("-x",))
    with b.at((x, y, height + 0.15), rz=face + math.pi, ry=math.radians(-25)):
        b.box((-0.3, -0.35, -0.04), (0.5, 0.35, 0.04), {"top": "Anchor", "side": "Cream", "bottom": "Cream"})


def leisure_sports_court():
    b = B()
    lot(b)
    cx, cy = 0.0, 0.7
    hw, hd = 4.7, 3.6                                   # court 9.4 x 7.2 m
    lz = PAVE_TOP + 0.01
    # Lime border, Leaf court, Cream lines.
    b.box((cx - hw - 0.45, cy - hd - 0.45, 0), (cx + hw + 0.45, cy + hd + 0.45, PAVE_TOP), "Lime", skip=("bottom",))
    b.box((cx - hw, cy - hd, PAVE_TOP), (cx + hw, cy + hd, PAVE_TOP + 0.005), "Leaf", skip=("bottom",))
    frame_ring(b, (cx - hw + 0.2, cy - hd + 0.2, cx + hw - 0.2, cy + hd - 0.2),
               (cx - hw + 0.32, cy - hd + 0.32, cx + hw - 0.32, cy + hd - 0.32), lz - 0.005, lz, "Cream",
               bottom=False, outer_sides=False, inner_sides=False)
    flat_poly(b, [(cx - 0.06, cy - hd + 0.32), (cx + 0.06, cy - hd + 0.32), (cx + 0.06, cy + hd - 0.32),
                  (cx - 0.06, cy + hd - 0.32)], lz, "Cream")
    ring_o, ring_i = octagon(cx, cy, 1.25, n=12), octagon(cx, cy, 1.13, n=12)
    for k in range(12):
        j = (k + 1) % 12
        b.face([(*ring_o[k], lz), (*ring_o[j], lz), (*ring_i[j], lz), (*ring_i[k], lz)], "Cream")
    for sx in (-1, 1):                                  # goal areas
        xa, xb = sorted((cx + sx * (hw - 0.32), cx + sx * (hw - 1.6)))
        frame_ring(b, (xa, cy - 1.5, xb, cy + 1.5), (xa + (0.12 if sx < 0 else 0), cy - 1.38, xb - (0.12 if sx > 0 else 0),
                   cy + 1.38), lz - 0.005, lz, "Cream", bottom=False, outer_sides=False, inner_sides=False)
    # Two futsal goals (Cream frames, Ink nets) with a basketball backboard behind each.
    for sx in (-1, 1):
        gx = cx + sx * (hw - 0.3)
        bx = gx + sx * 0.75
        for gy in (cy - 1.0, cy + 1.0):
            b.box((gx - 0.06, gy - 0.06, PAVE_TOP), (gx + 0.06, gy + 0.06, 1.3), "Cream", skip=("bottom",))
        b.box((gx - 0.06, cy - 1.06, 1.3), (gx + 0.06, cy + 1.06, 1.42), "Cream")
        # the net: a sloping Anchor roof from the crossbar down to a low back panel, open sides
        b.slab([(gx, cy - 1.0, 1.36), (bx, cy - 1.0, 0.55), (bx, cy + 1.0, 0.55), (gx, cy + 1.0, 1.36)], 0.03, "Anchor")
        xa, xb = sorted((bx - sx * 0.03, bx))
        b.box((xa, cy - 1.0, PAVE_TOP), (xb, cy + 1.0, 0.55), "Anchor", skip=("bottom", "top"))
        for gy in (cy - 1.0, cy + 1.0):
            tri = [(gx, gy, 1.3), (bx, gy, 0.55), (bx, gy, PAVE_TOP), (gx, gy, PAVE_TOP)]
            b.face(tri, "Anchor")
            b.face(list(reversed(tri)), "Anchor")
        # backboard post behind the goal
        px = cx + sx * (hw + 0.2)
        b.box((px - 0.08, cy - 0.08, 0), (px + 0.08, cy + 0.08, 3.4), "Anchor", skip=("bottom",))
        b.box((min(px, px - sx * 0.6), cy - 0.06, 3.2), (max(px, px - sx * 0.6), cy + 0.06, 3.32), "Anchor")
        ba, bb = sorted((px - sx * 0.6, px - sx * 0.7))
        b.box((ba, cy - 0.85, 2.85), (bb, cy + 0.85, 3.85), "Cream")
        ra, rb = sorted((px - sx * 0.7, px - sx * 1.15))
        frame_ring(b, (ra, cy - 0.24, rb, cy + 0.24), (ra + 0.06, cy - 0.18, rb - 0.06, cy + 0.18), 3.0, 3.06,
                   "Anchor", bottom=False)
    # Low fence: Anchor posts with a Cream top rail, an opening at the front.
    fx0, fx1, fy0, fy1 = cx - hw - 0.75, cx + hw + 0.75, cy - hd - 0.75, cy + hd + 0.75
    railing(b, [(fx0 + 0.0, fy0), (fx0, fy1), (fx1, fy1), (fx1, fy0), (cx + 1.0, fy0)], 0, 1.0, "Cream",
            closed=False)
    railing(b, [(cx - 1.0, fy0), (fx0, fy0)], 0, 1.0, "Cream", closed=False)
    # Four solar light posts at the fence corners, lamps turned toward the court.
    for (lx, ly) in ((fx0, fy0), (fx1, fy0), (fx0, fy1), (fx1, fy1)):
        light_post(b, lx + (0.45 if lx < 0 else -0.45), ly + (0.45 if ly < cy else -0.45), height=6.0,
                   face=math.atan2(cy - ly, cx - lx))
    # A timber bleacher in front, two trees.
    for k in range(3):                                   # three timber tiers on Anchor risers
        y = -4.95 - k * 0.45
        b.box((-3.0, y - 0.45, 0), (3.0, y, 0.3 + k * 0.35), {"top": "Earth", "side": "Anchor"}, skip=("bottom",))
        b.box((-3.0, y - 0.47, 0.3 + k * 0.35), (3.0, y - 0.15, 0.38 + k * 0.35), "Earth")
    tree(b, -4.9, -5.2, height=4.6, crown=1.0, seed=881, detail=1)
    tree(b, 4.9, -5.3, height=4.2, crown=0.95, seed=882, colours=("Lime", "Leaf"), detail=1)
    bush(b, 3.6, -6.0, r=0.4, seed=883)
    return b.finish("leisure_sports_court")


def planter_box(b, x, y, s=0.9, h=0.6):
    b.box((x - s, y - s, 0), (x + s, y + s, h), {"top": "Earth", "side": "Earth"}, skip=("bottom",))


def leisure_plaza():
    b = B()
    lot(b)
    # Cream paving over almost the whole lot, an Earth paver ring and radiating lines.
    b.box((-6.1, -6.1, 0), (6.1, 6.1, PAVE_TOP), "Cream", skip=("bottom",))
    z = PAVE_TOP + 0.005
    ro, ri = octagon(0, 0, 3.1, n=12), octagon(0, 0, 2.6, n=12)
    for k in range(12):
        j = (k + 1) % 12
        b.face([(*ro[k], z), (*ro[j], z), (*ri[j], z), (*ri[k], z)], "Earth")
    for k in range(8):
        a = k * TAU / 8 + TAU / 16
        ca, sa = math.cos(a), math.sin(a)
        r0, r1 = 3.1, 5.6
        w = 0.07
        b.face([(ca * r0 + sa * w, sa * r0 - ca * w, z), (ca * r1 + sa * w, sa * r1 - ca * w, z),
                (ca * r1 - sa * w, sa * r1 + ca * w, z), (ca * r0 - sa * w, sa * r0 + ca * w, z)], "Earth")
    # Two-tier fountain about 3 m tall with a Glass jet.
    b.cyl((0, 0), 1.75, PAVE_TOP, 0.6, "Cream", segments=12, skip=("bottom", "top"))
    frame_ring_poly = octagon(0, 0, 1.75, n=12)
    inner = octagon(0, 0, 1.5, n=12)
    for k in range(12):
        j = (k + 1) % 12
        b.face([(*frame_ring_poly[k], 0.6), (*frame_ring_poly[j], 0.6), (*inner[j], 0.6), (*inner[k], 0.6)], "Cream")
    b.face([(x, y, 0.5) for x, y in inner], "Anchor")
    for k in range(12):
        j = (k + 1) % 12
        b.face([(*inner[j], 0.5), (*inner[k], 0.5), (*inner[k], 0.6), (*inner[j], 0.6)], "Cream")
    b.cyl((0, 0), 0.32, 0.5, 1.5, "Cream", segments=6, skip=("bottom", "top"))
    b.cyl((0, 0), 0.35, 1.4, 1.75, "Cream", segments=8, radius_top=0.95, skip=("bottom",))
    b.cyl((0, 0), 0.8, 1.72, 1.77, "Anchor", segments=8, skip=("bottom",))
    b.cyl((0, 0), 0.16, 1.75, 2.3, "Cream", segments=6, skip=("bottom", "top"))
    b.cyl((0, 0), 0.18, 2.25, 2.45, "Cream", segments=6, radius_top=0.45, skip=("bottom",))
    b.cyl((0, 0), 0.3, 2.42, 3.0, "Glass", segments=6, radius_top=0.05, skip=("bottom",))
    for k in range(6):                                   # water falling into the basin
        a = k * TAU / 6
        b.cyl((0.85 * math.cos(a), 0.85 * math.sin(a)), 0.08, 0.5, 1.72, "Glass", segments=4, skip=("bottom", "top"))
    # Four corner planters: two with small trees, two with shrubs and flowers.
    for k, (px, py) in enumerate(((-5.0, -5.0), (5.0, -5.0), (-5.0, 5.0), (5.0, 5.0))):
        planter_box(b, px, py)
        if k in (1, 2):
            tree(b, px, py + 0.0, height=3.4, crown=0.8, seed=890 + k, detail=1)
            b.box((px - 0.8, py - 0.8, 0.6), (px + 0.8, py + 0.8, 0.62), "Leaf", skip=("bottom",))
        else:
            b.blob((px, py, 0.75), 0.6, "Leaf", subdivisions=1, jitter=0.2, seed=895 + k, scale=(1.2, 1.2, 0.7))
            flowers(b, px, py, 0.9, n=3, spread=0.4, seed=k + 9)
    # Benches facing the fountain, solar lamps.
    bench(b, 0, -3.9, z=PAVE_TOP, length=1.8, rz=math.pi)
    bench(b, -3.9, 0, z=PAVE_TOP, length=1.8, rz=-math.pi / 2)
    bench(b, 3.9, 0, z=PAVE_TOP, length=1.8, rz=math.pi / 2)
    solar_lamp(b, -2.9, -3.3, z=PAVE_TOP, height=2.9)
    solar_lamp(b, 2.9, -3.3, z=PAVE_TOP, height=2.9)
    # A timber pergola with a vine at the back, a bench under it.
    gx0, gx1, gy0, gy1 = -2.6, 2.6, 4.1, 5.7
    for px in (gx0, gx1):
        for py in (gy0, gy1):
            b.box((px - 0.1, py - 0.1, PAVE_TOP), (px + 0.1, py + 0.1, 2.6), "Earth", skip=("bottom", "top"))
    for py in (gy0, gy1):
        b.box((gx0 - 0.3, py - 0.08, 2.6), (gx1 + 0.3, py + 0.08, 2.8), "Earth")
    for k in range(6):
        x = gx0 + k * (gx1 - gx0) / 5
        b.box((x - 0.06, gy0 - 0.3, 2.8), (x + 0.06, gy1 + 0.3, 2.92), "Earth")
    for k, (vx, vy, s) in enumerate(((-1.6, 4.9, 1.3), (0.4, 5.1, 1.0), (2.0, 4.6, 0.8))):
        b.blob((vx, vy, 2.95), 0.55, "Leaf" if k % 2 == 0 else "Lime", subdivisions=1, jitter=0.2, seed=900 + k,
               scale=(s * 1.4, 1.1, 0.45))
    b.blob((gx1 + 0.05, gy0, 1.4), 0.4, "Leaf", subdivisions=1, jitter=0.2, seed=905, scale=(0.5, 0.5, 2.6))
    bench(b, 0.0, 5.0, z=PAVE_TOP, length=2.0)
    return b.finish("leisure_plaza")


# --- 3D 22: environment cleaning station (Lime + Leaf, D-156) -----------------------------------

FILTER_XY = (3.7, 3.3)        # the air-filter tower's axis
VANE_Z = 8.55                 # the vanes' pivot (origin of the vanes object), on the tower's axis


def cleaning_station_vanes():
    """The four Lime vanes of the air-filter tower, built around their own vertical axis (their
    object origin), so the game can turn them about Godot's Y axis."""
    b = B()
    b.cyl((0, 0), 0.12, 0.0, 1.0, "Anchor", segments=6, skip=("bottom",))
    b.cyl((0, 0), 0.22, 1.0, 1.25, "Lime", segments=6, radius_top=0.08)
    for k in range(4):
        a = k * TAU / 4
        with b.at((0, 0, 0), rz=a):
            b.box((0.1, -0.03, 0.55), (0.95, 0.03, 0.62), "Anchor")            # arm
            with b.at((0.95, 0, 0), rz=math.radians(30)):
                b.box((-0.05, -0.32, 0.15), (0.05, 0.32, 1.2), "Lime")          # blade
    return b.finish("environment_cleaning_station_vanes")


def environment_cleaning_station():
    b = B()
    lot(b)
    # Low white building with a green roof (Lime edge) and solar panels.
    x0, x1, y0, y1, hz = -5.7, 1.3, -1.6, 3.2, 3.4
    b.box((x0, y0, 0), (x1, y1, hz), "Cream", skip=("bottom", "top"))
    b.box((x0 - 0.35, y0 - 0.35, hz), (x1 + 0.35, y1 + 0.35, hz + 0.35), {"top": "Leaf", "side": "Lime", "bottom": "Cream"})
    tilted_panels(b, [(-5.4, -3.3), (-3.1, -1.0)], 0.2, 2.4, hz + 0.35, 0.45)
    for k, (bx, by) in enumerate(((-0.1, 0.6), (0.4, 2.4), (-0.3, -1.1))):
        bush(b, bx, by, hz + 0.35, r=0.42, colour="Lime" if k % 2 else "Leaf", seed=910 + k)
    # Front: timber door with a Lime canopy, wide windows, a Lime sign with a Leaf leaf.
    b.box((-1.3, y0 - 0.06, 0), (-0.1, y0, 2.45), "Cream")
    b.box((-1.15, y0 - 0.1, PAVE_TOP), (-0.25, y0, 2.3), "Earth")
    b.box((-1.6, y0 - 1.1, 2.55), (0.2, y0, 2.75), {"top": "Lime", "side": "Lime", "bottom": "Cream"})
    window(b, -5.2, -1.9, 0.9, 2.5, y0, mullions=2)
    window_x(b, -0.6, 2.4, 0.9, 2.5, x1, mullions=1, face=1)
    b.box((-4.6, y0 - 0.1, 2.75), (-2.5, y0, 3.25), "Lime")
    leaf = [(-3.95, 2.82), (-3.75, 2.86), (-3.45, 3.0), (-3.2, 3.18), (-3.5, 3.17), (-3.8, 3.05)]
    b.extrude(leaf, "y", y0 - 0.1, y0 - 0.14, "Leaf", skip=("cap0",))
    # Vines climbing the left wall.
    for k, (vy, vz) in enumerate(((-0.6, 1.0), (0.8, 1.9), (2.2, 1.2))):
        b.blob((x0, vy, vz), 0.55, "Leaf" if k % 2 == 0 else "Lime", subdivisions=1, jitter=0.2, seed=915 + k,
               scale=(0.3, 1.2, 1.6))
    # Slim air-filter tower: a Cream shaft with Lime filter bands, a Cream head.
    tx, ty = FILTER_XY
    b.cyl((tx, ty), 1.1, 0, 0.45, {"top": "Cream", "side": "Anchor"}, segments=8, skip=("bottom",))
    b.cyl((tx, ty), 0.7, 0.45, 7.8, "Cream", segments=8, radius_top=0.55, skip=("bottom", "top"))
    for z0_, z1_ in ((1.6, 2.6), (3.6, 4.5), (5.4, 6.2)):
        r0 = 0.7 - 0.15 * z0_ / 7.35 + 0.08
        r1 = 0.7 - 0.15 * z1_ / 7.35 + 0.08
        b.cyl((tx, ty), r0, z0_, z1_, "Lime", segments=8, radius_top=r1)
        for k in range(8):                            # Ink louvre slits on the front faces of the band
            a = TAU * (k + 0.5) / 8
            if math.sin(a) > 0.2:
                continue
            with b.at((tx, ty, 0), rz=a):
                b.box((r0 - 0.01, -0.06, z0_ + 0.18), (r0 + 0.03, 0.06, z1_ - 0.18), "Ink", skip=("-x",))
    b.cyl((tx, ty), 0.75, 7.8, 8.15, "Cream", segments=8)
    b.cyl((tx, ty), 0.6, 8.15, VANE_Z, "Lime", segments=8, radius_top=0.3, skip=("bottom",))
    # Water-filter tank: Lime with Cream bands and a Cream cap; Anchor pipes down into the ground.
    wx, wy, wr = 4.3, -2.6, 1.05
    b.cyl((wx, wy), wr + 0.15, 0, 0.3, {"top": "Cream", "side": "Cream"}, segments=8, skip=("bottom",))
    b.cyl((wx, wy), wr, 0.3, 2.5, "Lime", segments=8, skip=("bottom", "top"))
    for z in (0.9, 1.8):
        b.cyl((wx, wy), wr + 0.05, z, z + 0.14, "Cream", segments=8, skip=("bottom", "top"))
    b.cyl((wx, wy), wr + 0.1, 2.5, 2.75, "Cream", segments=8, radius_top=0.4)
    b.cyl((wx, wy), 0.25, 2.75, 3.0, "Anchor", segments=6)
    pipe_x(b, x1, wx - wr + 0.05, -1.0, 1.3, 0.13, colour="Anchor")          # from the building
    pipe_x(b, wx + wr - 0.05, 5.9, -2.6, 0.6, 0.13, colour="Anchor")         # out to the ground pipe
    b.cyl((5.9, -2.6), 0.13, 0, 0.73, "Anchor", segments=6, skip=("bottom",))
    b.cyl((5.9, -2.6), 0.3, 0, 0.18, "Cream", segments=6, skip=("bottom",))
    pipe_y(b, wy + wr - 0.05, 0.4, wx, 0.6, 0.13, colour="Anchor")
    b.cyl((wx, 0.4), 0.13, 0, 0.73, "Anchor", segments=6, skip=("bottom",))
    b.cyl((wx, 0.4), 0.3, 0, 0.18, "Cream", segments=6, skip=("bottom",))
    # Path to the door, a lawn with wildflowers and trees.
    paving(b, -1.3, -HALF, -0.1, y0)
    flat_poly(b, [(-6.2, -6.2), (-2.2, -6.2), (-2.6, -3.6), (-6.2, -3.0)], PATH_Z - 0.008, "Leaf")
    for k, (fx, fy) in enumerate(((-4.8, -4.6), (-3.2, -5.4), (1.6, -4.8), (-5.4, 5.6))):
        flowers(b, fx, fy, LOT_TOP, colours=("Sun", "Cream", "Coral"), r=0.15, n=3, spread=0.28, seed=k + 20)
    tree(b, 1.8, 5.2, height=4.6, crown=1.05, seed=921, detail=1)
    tree(b, -5.3, -5.3, height=4.2, crown=1.0, seed=922, colours=("Lime", "Leaf"), detail=1)
    bush(b, 5.7, 5.6, r=0.5, seed=923)
    bush(b, 2.4, -1.4, r=0.45, colour="Lime", seed=924)
    return b.finish("environment_cleaning_station")


# --- 3D 26 and 3D 27: tourism (Coral + Cream on roofs, railings, awnings, parasols and signs, D-158)

def parasol(b, x, y, z=LOT_TOP, height=2.3, r=1.1, seed=0):
    """A parasol: Anchor pole, a canopy of alternating Coral and Cream panels."""
    b.cyl((x, y), 0.05, z, z + height + 0.15, "Anchor", segments=4, skip=("bottom",))
    n = 8
    rim = [(x + r * math.cos(TAU * k / n + seed), y + r * math.sin(TAU * k / n + seed), z + height - 0.45)
           for k in range(n)]
    tip = (x, y, z + height)
    for k in range(n):
        j = (k + 1) % n
        b.face([rim[k], rim[j], tip], "Coral" if k % 2 == 0 else "Cream")
    b.face(list(reversed(rim)), "Cream")


def lounger(b, x, y, z, rz=0.0):
    with b.at((x, y, z), rz=rz):
        b.box((-0.3, -0.85, 0.25), (0.3, 0.45, 0.35), "Cream")
        b.slab([(-0.3, 0.45, 0.35), (0.3, 0.45, 0.35), (0.3, 0.95, 0.75), (-0.3, 0.95, 0.75)], 0.1, "Cream")
        for ly in (-0.7, 0.35):
            b.box((-0.25, ly - 0.05, 0), (0.25, ly + 0.05, 0.25), "Anchor", skip=("bottom", "top"))


def tourism_hotel():
    b = B()
    lot(b)
    x0, x1, y0, y1 = -4.8, 4.0, -1.2, 4.8
    floors = (3.6, 6.6, 9.6)            # floor levels of the three guest storeys
    roof = 12.6
    # Four storeys of white walls, a Coral roof slab with a Cream fascia.
    b.box((x0, y0, 0), (x1, y1, roof), "Cream", skip=("bottom", "top"))
    b.box((x0 - 0.4, y0 - 0.4, roof), (x1 + 0.4, y1 + 0.4, roof + 0.45), {"top": "Coral", "side": "Coral", "bottom": "Cream"})
    b.box((x0 - 0.2, y0 - 0.2, 3.3), (x1 + 0.2, y1 + 0.2, 3.6), "Cream")
    # Glazed lobby: floor-to-ceiling Ink glass with Cream mullions, a door under the awning.
    window(b, -4.4, 1.2, 0.3, 3.0, y0, mullions=3)
    b.box((1.7, y0 - 0.06, 0), (3.5, y0, 2.75), "Cream")
    b.box((1.9, y0 - 0.1, PAVE_TOP), (3.3, y0, 2.6), "Ink")
    b.box((2.58, y0 - 0.12, PAVE_TOP), (2.62, y0 - 0.1, 2.6), "Cream", skip=("bottom",))
    # Striped Coral and Cream awning over the entrance, with a valance.
    ax0, ax1, ay = 1.3, 3.9, y0 - 1.7
    n = 4
    for k in range(n):
        xa = ax0 + (ax1 - ax0) * k / n
        xb = ax0 + (ax1 - ax0) * (k + 1) / n
        col = "Coral" if k % 2 == 0 else "Cream"
        b.slab([(xa, ay, 2.85), (xb, ay, 2.85), (xb, y0, 3.3), (xa, y0, 3.3)], 0.08, col)
        b.box((xa, ay - 0.04, 2.55), (xb, ay + 0.02, 2.85), col, skip=("+y",))
    # Guest floors: balconies with Coral railings and plants, French windows.
    for i, fz in enumerate(floors):
        b.box((-4.5, y0 - 1.0, fz), (3.7, y0, fz + 0.2), "Cream")
        b.box((-4.5, y0 - 1.0, fz + 1.0), (3.7, y0 - 0.92, fz + 1.12), "Coral")
        for k in range(5):
            x = -4.45 + k * (8.1 / 4)
            b.box((x - 0.05, y0 - 1.0, fz + 0.2), (x + 0.05, y0 - 0.92, fz + 1.0), "Coral", skip=("bottom", "top"))
        window(b, -4.1, -0.6, fz + 0.4, fz + 2.6, y0, mullions=2)
        window(b, 0.2, 3.3, fz + 0.4, fz + 2.6, y0, mullions=2)
        for k, px in enumerate((-3.4 + i * 0.7, 1.9 - i * 0.5)):
            b.blob((px, y0 - 0.65, fz + 0.45), 0.42, "Leaf" if (k + i) % 2 == 0 else "Lime", subdivisions=1,
                   jitter=0.2, seed=930 + 3 * i + k, scale=(1.5, 0.7, 0.75))
        b.blob((-4.2 + (i % 2) * 7.6, y0 - 0.85, fz + 0.5), 0.35, "Leaf", subdivisions=1, jitter=0.2,
               seed=940 + i, scale=(0.6, 0.5, 1.9))                                         # hanging vine
        window_x(b, 0.2, 3.6, fz + 0.5, fz + 2.4, x1, mullions=1, face=1)
    window_x(b, 0.6, 3.6, 0.6, 2.6, x1, mullions=1, face=1)
    # Coral blade sign at the front right corner with Cream letter bars.
    sx, sy = x1, y0 + 0.3
    b.box((sx, sy - 0.1, 4.2), (sx + 0.85, sy + 0.1, 9.6), "Coral", skip=("-x",))
    for k in range(5):
        z = 4.6 + k * 1.0
        b.box((sx + 0.2, sy - 0.13, z), (sx + 0.65, sy - 0.1, z + 0.6), "Cream", skip=("bottom", "top", "+y"))
    # Roof garden: Earth planters with greenery, solar panels, a small tree.
    rz = roof + 0.45
    tilted_panels(b, [(-4.4, -2.4), (-2.2, -0.2), (0.0, 2.0)], 2.2, 4.2, rz, 0.6)
    planters(b, -4.4, 3.6, y0 + 0.1, rz, seed=950, depth=0.6)
    b.box((2.4, 1.0, rz), (3.8, 4.4, rz + 0.45), "Earth", skip=("bottom",))
    with b.at((0, 0, rz + 0.45)):
        tree(b, 3.1, 3.0, height=1.5, crown=0.55, seed=95, detail=1)
    # Front terrace: a timber deck with two parasols and two loungers; a path to the door.
    b.box((-6.1, -6.0, 0), (0.6, y0, 0.2), {"top": "Earth", "side": "Earth"}, skip=("bottom",))
    parasol(b, -4.6, -3.9, z=0.2, seed=0.2)
    parasol(b, -1.5, -4.2, z=0.2, seed=0.6)
    lounger(b, -3.4, -4.9, 0.2, rz=0.15)
    lounger(b, -0.4, -3.2, 0.2, rz=-0.2)
    paving(b, 1.9, -HALF, 3.3, y0)
    # Luggage by the door: two Coral and Earth suitcases and a bag.
    b.box((3.5, -2.0, PAVE_TOP), (3.9, -1.75, 0.75), {"top": "Earth", "side": "Coral"}, skip=("bottom",))
    b.box((3.95, -2.05, PAVE_TOP), (4.4, -1.75, 0.6), "Earth", skip=("bottom",))
    b.box((3.6, -1.93, 0.75), (3.8, -1.82, 0.9), "Anchor", skip=("bottom",))
    b.box((3.6, -2.5, PAVE_TOP), (4.1, -2.15, 0.4), "Anchor", skip=("bottom",))
    # Greenery.
    tree(b, 5.0, -4.9, height=4.6, crown=1.05, seed=961, detail=1)
    bush(b, 5.5, 5.4, r=0.7, colour="Lime", seed=962)
    bush(b, 5.6, -1.6, r=0.5, seed=964)
    return b.finish("tourism_hotel")


def tourism_attraction():
    b = B()
    lot(b)
    cx, cy = -0.6, 1.0
    # A small circular plaza around the tower, an Earth ring, a path from the front edge.
    plaza = octagon(cx, cy, 4.6, n=12)
    b.prism(plaza, 0, PAVE_TOP, "Cream", skip=("bottom",))
    ro, ri = octagon(cx, cy, 3.0, n=12), octagon(cx, cy, 2.6, n=12)
    z = PAVE_TOP + 0.005
    for k in range(12):
        j = (k + 1) % 12
        b.face([(*ro[k], z), (*ro[j], z), (*ri[j], z), (*ri[k], z)], "Earth")
    paving(b, cx - 0.8, -HALF, cx + 0.8, cy - 4.4)
    # Observation tower: a Cream core with a lift, four timber legs, three timber decks with Coral
    # handrails and hanging plants.
    b.cyl((cx, cy), 0.6, PAVE_TOP, 9.4, "Cream", segments=8, rotation=math.pi / 8, skip=("bottom", "top"))
    b.box((cx - 0.35, cy - 0.62, PAVE_TOP), (cx + 0.35, cy - 0.5, 2.3), "Ink")
    top = 9.2
    for sx in (-1, 1):
        for sy in (-1, 1):
            beam(b, (cx + sx * 2.1, cy + sy * 2.1, 0), (cx + sx * 1.1, cy + sy * 1.1, top), 0.13, "Earth", caps=True)
            b.box((cx + sx * 2.1 - 0.3, cy + sy * 2.1 - 0.3, 0), (cx + sx * 2.1 + 0.3, cy + sy * 2.1 + 0.3, 0.4),
                  "Cream", skip=("bottom",))
    decks = ((3.4, 2.5), (6.4, 2.1))
    for i, (dz, dr) in enumerate(decks):
        pts = octagon(cx, cy, dr)
        b.prism(pts, dz - 0.25, dz, {"top": "Earth", "side": "Earth", "bottom": "Earth"})
        railing(b, pts, dz, 0.9, "Coral", w=0.05, posts="Coral")
        for k in range(3):
            a = TAU * (k + 0.3 * i) / 3 + 0.4
            b.blob((cx + (dr - 0.15) * math.cos(a), cy + (dr - 0.15) * math.sin(a), dz - 0.7), 0.4,
                   "Leaf" if (k + i) % 2 == 0 else "Lime", subdivisions=1, jitter=0.2, seed=970 + 3 * i + k,
                   scale=(0.8, 0.8, 1.6))
    # Top deck and the glass viewing pod with plants inside and a green roof.
    pts = octagon(cx, cy, 2.0)
    b.prism(pts, top - 0.25, top, {"top": "Earth", "side": "Earth", "bottom": "Earth"})
    railing(b, pts, top, 0.9, "Coral", w=0.05, posts="Coral")
    pod = octagon(cx, cy, 1.4)
    b.prism(pod, top, top + 0.15, "Earth", skip=("bottom",))
    b.prism(pod, top + 0.15, 11.2, "Glass", skip=("bottom", "top"))
    for (px, py) in pod[::2]:
        b.box((px - 0.07, py - 0.07, top + 0.15), (px + 0.07, py + 0.07, 11.2), "Earth", skip=("bottom", "top"))
    bush(b, cx - 0.5, cy + 0.3, top + 0.15, r=0.45, seed=981)
    bush(b, cx + 0.55, cy - 0.2, top + 0.15, r=0.35, colour="Lime", seed=982)
    b.prism(octagon(cx, cy, 1.75), 11.2, 11.5, {"top": "Leaf", "side": "Coral", "bottom": "Cream"})
    b.blob((cx, cy, 11.55), 0.95, "Lime", subdivisions=1, jitter=0.15, seed=983, scale=(1.3, 1.3, 0.62))
    # Benches on the plaza, facing the tower.
    for k, a in enumerate((math.radians(-130), math.radians(-50), math.radians(160))):
        r = 3.6
        bench(b, cx + r * math.cos(a), cy + r * math.sin(a), z=PAVE_TOP, length=1.5, rz=a + math.pi / 2)
    # Ticket kiosk with a Coral roof and sign, front right.
    kx0, kx1, ky0, ky1 = 3.4, 5.6, -5.2, -3.4
    b.box((kx0, ky0, 0), (kx1, ky1, 2.3), "Cream", skip=("bottom", "top"))
    b.box((kx0 + 0.3, ky0 - 0.06, 1.0), (kx1 - 0.3, ky0, 1.9), "Ink", skip=("+y", "bottom"))
    b.box((kx0 + 0.2, ky0 - 0.35, 0.95), (kx1 - 0.2, ky0, 1.03), "Earth")
    b.box((kx0 - 0.35, ky0 - 0.5, 2.3), (kx1 + 0.35, ky1 + 0.35, 2.6), {"top": "Coral", "side": "Coral", "bottom": "Cream"})
    b.box((kx0 + 0.2, ky0 - 0.2, 2.6), (kx1 - 0.2, ky0 - 0.05, 3.3), "Coral")
    for k in range(4):
        x = kx0 + 0.5 + k * 0.4
        b.box((x, ky0 - 0.24, 2.75), (x + 0.25, ky0 - 0.2, 3.15), "Cream", skip=("+y",))
    # Trees and bushes.
    tree(b, -5.2, -5.0, height=4.4, crown=1.0, seed=991, detail=1)
    tree(b, 5.2, 4.9, height=4.6, crown=1.05, seed=992, colours=("Lime", "Leaf"), detail=1)
    bush(b, -5.6, 5.5, r=0.55, seed=993)
    bush(b, 2.6, -5.6, r=0.45, colour="Lime", seed=994)
    flowers(b, -2.6, -5.5, LOT_TOP, n=3, seed=31)
    return b.finish("tourism_attraction")


def environment_cleaning_station_group():
    """The station and its vanes, a child object with its origin on the tower's axis."""
    site = environment_cleaning_station()
    vanes = cleaning_station_vanes()
    vanes.parent = site
    vanes.location = (FILTER_XY[0], FILTER_XY[1], VANE_Z)
    return [site, vanes]


def publish_group(objects, category):
    """build.publish for a model made of a root object and its children."""
    import bpy
    from mathutils import Vector
    bpy.context.view_layer.update()
    root = objects[0]
    blend = build.save_blend(objects, build.BLEND_DIR / category / f"{root.name}.blend")
    glb = build.export_glb(objects, build.MODELS_DIR / category / f"{root.name}.glb")
    pts = [o.matrix_world @ v.co for o in objects for v in o.data.vertices]
    lo = Vector([min(p[i] for p in pts) for i in range(3)])
    hi = Vector([max(p[i] for p in pts) for i in range(3)])
    size = hi - lo
    tris = sum(build.triangles(o) for o in objects)
    return (f"{root.name}: {size.x:.3f} x {size.y:.3f} x {size.z:.3f} m (z {lo.z:.3f}..{hi.z:.3f}), "
            f"{tris} tris, {len(objects)} objects -> {blend.relative_to(build.ROOT)}, {glb.relative_to(build.ROOT)}")


MODELS = [building_utility_plant, building_telecom_tower, building_office,
          building_police_station, building_prison, building_fire_station,
          building_school, building_high_school, building_university,
          transport_bus_stop, transport_metro_station,
          leisure_park, leisure_sports_court, leisure_plaza,
          environment_cleaning_station_group,
          tourism_hotel, tourism_attraction]

# Models published outside blender/buildings and game/assets/models/buildings (spec 045's paths).
CATEGORY_OF = {"transport_bus_stop": "transport", "transport_metro_station": "transport"}


def build_one(make):
    """Build one model in a cleared scene, save its .blend and export its .glb; returns the report line."""
    build.clear_scene()
    made = make()
    if isinstance(made, list):
        return publish_group(made, CATEGORY_OF.get(made[0].name, CATEGORY))
    return build.publish(made, CATEGORY_OF.get(made.name, CATEGORY))


def build_all():
    lines = [build_one(make) for make in MODELS]
    for line in lines:
        print(line)
    return lines


if __name__ == "__main__":
    build_all()
