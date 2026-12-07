"""Building models, variant a (3D 03 to 3D 06; D-136, D-146, D-147, D-148, D-150).

    building_house_small      a house on its own lot (Housing: Leaf + Earth)
    building_shop_small       a shop with a glass corner and a solar awning (Commercial: Sky + Cream)
    building_workshop_small   a basic workshop hall with a sawtooth roof (Industry: Amber + Sun)
    building_hospital_small   a two-storey hospital with an emergency wing (Health: Cream + Red)

Each stands on a 12.8 x 12.8 m lot (it must fit within 13 x 13 m on its 20 m cell, D-104), with
its origin at the centre of the base, its bottom at z = 0 and its front toward -Y (Godot +Z).
Designs as described on City world and camera ("The building models"). The house's roof height,
the highest point of the mesh straight above the origin, is 5.84 m (the flame marker of spec 041
stands on it); its wind turbine, beside the centre, reaches 9.03 m.

Run headless:  blender -b -P blender/buildings/buildings.py
Or through rebuild_all.py, which calls build_all().
"""

import math
import sys
from contextlib import contextmanager
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
import importlib  # noqa: E402
import palette  # noqa: E402
import build  # noqa: E402
importlib.reload(palette)
importlib.reload(build)

CATEGORY = "buildings"
HALF = 6.4             # half the lot side (12.8 m)
LOT_TOP = 0.06         # lawn top
PAVE_TOP = 0.08        # paths and paved yards
TAU = 2 * math.pi


# --- builder with a transform stack and a few extra shapes -----------------------------------

class B(build.Builder):
    """build.Builder whose faces go through a transform (see at()), plus extrusions along any
    axis, slabs under a sloped quad, domes and small composite pieces."""

    def __init__(self):
        super().__init__()
        from mathutils import Matrix
        self.M = Matrix.Identity(4)

    @contextmanager
    def at(self, loc=(0, 0, 0), rz=0.0, ry=0.0, rx=0.0):
        """Draw in a local frame: translated to loc, turned rz about Z, then ry about Y, then
        rx about X (radians)."""
        from mathutils import Matrix
        old = self.M
        self.M = (old @ Matrix.Translation(loc) @ Matrix.Rotation(rz, 4, "Z")
                  @ Matrix.Rotation(ry, 4, "Y") @ Matrix.Rotation(rx, 4, "X"))
        try:
            yield
        finally:
            self.M = old

    def face(self, points, colour):
        from mathutils import Vector
        return super().face([tuple(self.M @ Vector(p)) for p in points], colour)

    def extrude(self, profile, axis, a0, a1, side, cap=None, skip=()):
        """A 2D profile extruded along axis ("x": profile in (y, z); "y": (x, z); "z": (x, y))
        from a0 to a1. `side` is one colour or a list, one per profile edge (point i to i + 1).
        Orientation is worked out, so the profile may run either way round."""
        from mathutils import Vector
        n = len(profile)
        sides = side if isinstance(side, list) else [side] * n
        cap = cap or sides[0]

        def p3(u, v, w):
            return {"x": (w, u, v), "y": (u, w, v), "z": (u, v, w)}[axis]

        d = Vector({"x": (1, 0, 0), "y": (0, 1, 0), "z": (0, 0, 1)}[axis]) * (1 if a1 > a0 else -1)
        ring = [Vector(p3(u, v, a1)) for u, v in profile]
        normal = Vector((0, 0, 0))
        for i in range(n):
            a, b = ring[i], ring[(i + 1) % n]
            normal += Vector(((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y)))
        if normal.dot(d) < 0:
            profile = list(reversed(profile))
            sides = [sides[(n - 2 - j) % n] for j in range(n)]
        top = [p3(u, v, a1) for u, v in profile]
        bot = [p3(u, v, a0) for u, v in profile]
        if "cap1" not in skip:
            self.face(top, cap)
        if "cap0" not in skip:
            self.face(list(reversed(bot)), cap)
        for i in range(n):
            j = (i + 1) % n
            if i in skip:
                continue
            self.face([bot[i], bot[j], top[j], top[i]], sides[i])

    def slab(self, quad, thickness, colour, bottom=True):
        """A slab whose top is the planar polygon `quad` (3D points) and whose bottom is the
        same polygon `thickness` lower. colour: one name or {"top", "bottom", "side"}."""
        c = build._parts(colour, ("top", "bottom", "side"))
        pts = [tuple(p) for p in quad]
        area = sum(pts[i][0] * pts[(i + 1) % len(pts)][1] - pts[(i + 1) % len(pts)][0] * pts[i][1]
                   for i in range(len(pts)))
        if area < 0:
            pts.reverse()
        bot = [(x, y, z - thickness) for x, y, z in pts]
        self.face(pts, c["top"])
        if bottom:
            self.face(list(reversed(bot)), c["bottom"])
        for i in range(len(pts)):
            j = (i + 1) % len(pts)
            self.face([bot[i], bot[j], pts[j], pts[i]], c["side"])

    def finish(self, name, collection=None):
        """As build.Builder.finish, after lifting anything below the ground (buried bush and
        crown bottoms) to z = 0, so the bottom stays on the ground plane."""
        for v in self.bm.verts:
            if v.co.z < 0:
                v.co.z = 0.0
        return super().finish(name, collection)

    def dome(self, centre, radius, z0, colour, segments=8, rings=3, height=None):
        """An open hemisphere (faceted) standing on z0."""
        cx, cy = centre
        h = radius if height is None else height
        rows = []
        for r in range(rings):
            a = (math.pi / 2) * r / rings
            ring_r = radius * math.cos(a)
            z = z0 + h * math.sin(a)
            off = (r % 2) * math.pi / segments
            rows.append([(cx + ring_r * math.cos(off + TAU * i / segments),
                          cy + ring_r * math.sin(off + TAU * i / segments), z) for i in range(segments)])
        tip = (cx, cy, z0 + h)
        for r in range(rings - 1):
            lo, hi = rows[r], rows[r + 1]
            for i in range(segments):
                j = (i + 1) % segments
                self.face([lo[i], lo[j], hi[j], hi[i]], colour)
        for i in range(segments):
            self.face([rows[-1][i], rows[-1][(i + 1) % segments], tip], colour)


def offset(poly, d):
    """Offset a convex counter-clockwise polygon outward by d (mitred corners)."""
    out = []
    n = len(poly)
    for i in range(n):
        px, py = poly[i - 1]
        cx, cy = poly[i]
        nx, ny = poly[(i + 1) % n]
        e1 = (cx - px, cy - py)
        e2 = (nx - cx, ny - cy)
        l1, l2 = math.hypot(*e1), math.hypot(*e2)
        n1 = (e1[1] / l1, -e1[0] / l1)
        n2 = (e2[1] / l2, -e2[0] / l2)
        bx, by = n1[0] + n2[0], n1[1] + n2[1]
        k = d / max(1e-6, (bx * n1[0] + by * n1[1]))
        out.append((cx + bx * k, cy + by * k))
    return out


# --- shared pieces ------------------------------------------------------------------------------

def lot(b):
    """The 12.8 m lawn every building stands on: Lime top, Leaf edge."""
    b.box((-HALF, -HALF, 0), (HALF, HALF, LOT_TOP), {"top": "Lime", "side": "Leaf", "bottom": "Leaf"})


def paving(b, x0, y0, x1, y1, colour="Cream", top=PAVE_TOP):
    b.box((x0, y0, 0), (x1, y1, top), colour, skip=("bottom",))


def tree(b, x, y, height=4.2, crown=1.3, seed=1, colours=("Leaf", "Lime"), detail=2):
    """A tree: thin, tapered, slightly S-curved trunk and 2-3 jittered faceted lumps."""
    bend = 0.12 if seed % 2 else -0.12
    z1 = height * 0.38
    z2 = height * 0.62
    b.cyl((x, y), 0.16, 0, z1, "Earth", segments=5, radius_top=0.12, skip=("bottom",))
    b.cyl((x + bend, y + bend * 0.5), 0.12, z1 - 0.05, z2, "Earth", segments=5, radius_top=0.08, skip=("bottom",))
    cx, cy = x + bend * 0.6, y + bend * 0.3
    zc = height - crown * 0.9
    b.blob((cx, cy, zc), crown, colours[0], subdivisions=detail, jitter=0.12, seed=seed, scale=(1, 1, 0.92))
    b.blob((cx + crown * 0.55, cy - crown * 0.25, zc - crown * 0.45), crown * 0.62, colours[1],
           subdivisions=1, jitter=0.15, seed=seed + 7)
    b.blob((cx - crown * 0.5, cy + crown * 0.3, zc - crown * 0.3), crown * 0.55, colours[0],
           subdivisions=1, jitter=0.15, seed=seed + 13)


def bush(b, x, y, z=LOT_TOP, r=0.55, colour="Leaf", seed=3):
    b.blob((x, y, z + r * 0.7), r, colour, subdivisions=1, jitter=0.18, seed=seed, scale=(1, 1, 0.8))


def solar_panel(b, quad_lo, quad_hi, z_of, cols, rows, frame=0.1, gap=0.07, lift=0.04):
    """A solar panel lying on a sloped plane: Cream frame slab and Anchor cells.
    quad_lo/quad_hi: (x, y) corners; z_of(x, y): the surface height under the panel."""
    (x0, y0), (x1, y1) = quad_lo, quad_hi

    def q(xa, ya, xb, yb, up):
        return [(xa, ya, z_of(xa, ya) + up), (xb, ya, z_of(xb, ya) + up),
                (xb, yb, z_of(xb, yb) + up), (xa, yb, z_of(xa, yb) + up)]

    b.slab(q(x0, y0, x1, y1, lift + 0.08), 0.12, {"top": "Cream", "side": "Cream", "bottom": "Anchor"})
    cw = (x1 - x0 - 2 * frame - (cols - 1) * gap) / cols
    ch = (y1 - y0 - 2 * frame - (rows - 1) * gap) / rows
    for i in range(cols):
        for j in range(rows):
            xa = x0 + frame + i * (cw + gap)
            ya = y0 + frame + j * (ch + gap)
            b.slab(q(xa, ya, xa + cw, ya + ch, lift + 0.11), 0.04, "Anchor", bottom=False)


def window(b, x0, x1, z0, z1, wall_y, mullions=1, frame=0.1, face=-1, colour="Ink", frame_colour="Cream"):
    """A window on a wall facing -Y (face=-1) or +Y (face=+1) at wall_y: frame, pane, mullions."""
    s = face
    out = lambda d: sorted((wall_y, wall_y + s * d))
    back = "+y" if s < 0 else "-y"
    fy = out(0.06)
    b.box((x0 - frame, fy[0], z0 - frame), (x1 + frame, fy[1], z1 + frame), frame_colour, skip=(back, "bottom"))
    py = out(0.08)
    b.box((x0, py[0], z0), (x1, py[1], z1), colour, skip=(back, "bottom"))
    my = out(0.11)
    for k in range(1, mullions + 1):
        mx = x0 + (x1 - x0) * k / (mullions + 1)
        b.box((mx - 0.05, my[0], z0), (mx + 0.05, my[1], z1), frame_colour, skip=(back, "bottom", "top"))


def window_x(b, y0, y1, z0, z1, wall_x, mullions=1, frame=0.1, face=-1, colour="Ink", frame_colour="Cream"):
    """A window on a wall facing -X (face=-1) or +X (face=+1) at wall_x."""
    s = face
    out = lambda d: sorted((wall_x, wall_x + s * d))
    back = "+x" if s < 0 else "-x"
    fx = out(0.06)
    b.box((fx[0], y0 - frame, z0 - frame), (fx[1], y1 + frame, z1 + frame), frame_colour, skip=(back, "bottom"))
    px = out(0.08)
    b.box((px[0], y0, z0), (px[1], y1, z1), colour, skip=(back, "bottom"))
    mx = out(0.11)
    for k in range(1, mullions + 1):
        my = y0 + (y1 - y0) * k / (mullions + 1)
        b.box((mx[0], my - 0.05, z0), (mx[1], my + 0.05, z1), frame_colour, skip=(back, "bottom", "top"))


def glass_room(b, x0, y0, x1, y1, z0, z1, skip=(), seed=5):
    """A Glass room (sunroom, pavilion) with an Earth frame and plants inside (D-146)."""
    for px in (x0, x1):
        for py in (y0, y1):
            b.box((px - 0.07, py - 0.07, z0), (px + 0.07, py + 0.07, z1), "Earth", skip=("bottom",))
    b.box((x0, y0, z0), (x1, y1, z0 + 0.12), "Earth", skip=("bottom",))
    b.box((x0, y0, z0 + 0.12), (x1, y1, z1), "Glass", skip=("bottom", "top") + tuple(skip))
    w, d = x1 - x0, y1 - y0
    bush(b, x0 + w * 0.3, y0 + d * 0.35, z0 + 0.1, r=min(w, d) * 0.22, colour="Leaf", seed=seed)
    bush(b, x0 + w * 0.7, y0 + d * 0.6, z0 + 0.1, r=min(w, d) * 0.18, colour="Lime", seed=seed + 1)
    b.cyl((x0 + w * 0.55, y0 + d * 0.3), 0.05, z0, z0 + (z1 - z0) * 0.55, "Earth", segments=4, skip=("bottom",))
    b.blob((x0 + w * 0.55, y0 + d * 0.3, z0 + (z1 - z0) * 0.62), min(w, d) * 0.17, "Leaf",
           subdivisions=1, jitter=0.15, seed=seed + 2)


# --- 3D 03: house ---------------------------------------------------------------------------------

HOUSE_RIDGE_Y = 0.2
HOUSE_RIDGE_Z = 6.0
HOUSE_PITCH = 0.8       # rise per metre of the roof's top surface
HOUSE_ROOF_T = 0.3      # roof thickness (vertical)


def house_roof_z(y):
    """Height of the house roof's top surface at y (the ridge runs along X at HOUSE_RIDGE_Y)."""
    return HOUSE_RIDGE_Z - HOUSE_PITCH * abs(y - HOUSE_RIDGE_Y)


def building_house_small():
    b = B()
    lot(b)
    x0, x1, y0, y1 = -4.0, 4.0, -3.0, 3.4          # walls
    eave_front, eave_back, gx = -3.7, 4.1, 4.5       # roof overhangs
    wall_top = house_roof_z(y0) - HOUSE_ROOF_T

    # Path from the door to the front edge, and a timber deck along the big window.
    paving(b, -1.55, -HALF, -0.35, y0)
    b.box((0.1, -3.85, 0), (3.9, y0, 0.2), "Earth", skip=("bottom",))

    # Walls: one gabled block, Cream.
    gable = [(y0, 0), (y1, 0), (y1, wall_top), (HOUSE_RIDGE_Y, HOUSE_RIDGE_Z - HOUSE_ROOF_T), (y0, wall_top)]
    b.extrude(gable, "x", x0, x1, "Cream", skip=(0,))     # edge 0 is the floor

    # Oversized green roof (Leaf) with Earth fascia and soffit; front slope carries the solar roof.
    for ya, yb in ((eave_front, HOUSE_RIDGE_Y), (HOUSE_RIDGE_Y, eave_back)):
        quad = [(-gx, ya, house_roof_z(ya)), (gx, ya, house_roof_z(ya)),
                (gx, yb, house_roof_z(yb)), (-gx, yb, house_roof_z(yb))]
        b.slab(quad, HOUSE_ROOF_T, {"top": "Leaf", "side": "Earth", "bottom": "Earth"})
    solar_panel(b, (-3.9, -3.45), (1.9, -0.55), lambda x, y: house_roof_z(y), cols=4, rows=2)

    # Chunky chimney on the back slope, slightly tilted.
    with b.at((-2.7, 2.0, 0), ry=math.radians(4)):
        b.box((-0.45, -0.45, 3.6), (0.45, 0.45, 6.55), "Cream", skip=("bottom",))
        b.box((-0.55, -0.55, 6.55), (0.55, 0.55, 6.8), "Anchor")

    # Small vertical-axis wind turbine on the ridge, right of the centre (top 9.03 m).
    tx, ty = 2.9, HOUSE_RIDGE_Y
    b.box((tx - 0.35, ty - 0.35, 5.7), (tx + 0.35, ty + 0.35, 6.25), "Cream", skip=("bottom",))
    b.cyl((tx, ty), 0.09, 6.25, 8.85, "Anchor", segments=6, skip=("bottom",))
    for k in range(3):
        a = k * TAU / 3
        with b.at((tx, ty, 0), rz=a):
            b.box((0.52, -0.16, 7.05), (0.62, 0.16, 8.75), "Cream")
            b.box((0.0, -0.04, 7.25), (0.56, 0.04, 7.33), "Anchor")
            b.box((0.0, -0.04, 8.45), (0.56, 0.04, 8.53), "Anchor")
    b.cyl((tx, ty), 0.2, 8.85, 9.03, "Leaf", segments=6, radius_top=0.1)

    # Front: off-centre Coral door, Earth timber cladding on the left, a floor-to-ceiling window.
    b.box((-1.65, y0 - 0.05, 0), (-0.25, y0, 2.55), "Cream")
    b.box((-1.45, y0 - 0.09, 0.06), (-0.45, y0, 2.35), "Coral")
    b.box((-1.85, y0 - 0.9, 2.6), (-0.05, y0, 2.75), {"top": "Leaf", "side": "Earth"})   # door canopy
    for k in range(5):
        z = 0.25 + k * 0.55
        b.box((-3.95, y0 - 0.07, z), (-1.9, y0, z + 0.42), "Earth", skip=("+y",))
    window(b, 0.4, 3.5, 0.3, 2.75, y0, mullions=2)

    # Back: two windows.
    window(b, -2.0, -0.6, 1.0, 2.4, y1, mullions=1, face=1)
    window(b, 0.8, 2.8, 1.0, 2.4, y1, mullions=1, face=1)

    # Left gable (-X): round window high up, a big window, a home battery.
    with b.at((x0, -0.3, 4.3), ry=-math.pi / 2):
        b.cyl((0, 0), 0.62, 0, 0.06, "Cream", segments=8, skip=("bottom",))
        b.cyl((0, 0), 0.48, 0, 0.1, "Ink", segments=8, skip=("bottom",))
    window_x(b, -2.3, -0.4, 0.9, 2.5, x0, mullions=1)
    b.box((x0 - 0.38, 1.0, 0), (x0, 2.0, 1.35), {"top": "Anchor", "side": "Cream"})
    b.box((x0 - 0.42, 1.15, 0.95), (x0 - 0.38, 1.85, 1.08), "Lime")

    # Right gable (+X): a Glass sunroom with plants, Leaf roof.
    glass_room(b, x1, -2.4, 6.0, 1.6, 0, 2.6, skip=("-x",), seed=11)
    b.box((x1, -2.55, 2.6), (6.15, 1.75, 2.82), {"top": "Leaf", "side": "Earth", "bottom": "Earth"})
    with b.at((x1, 0, 4.3), ry=math.pi / 2):
        b.cyl((0, -0.3), 0.62, 0, 0.06, "Cream", segments=8, skip=("bottom",))
        b.cyl((0, -0.3), 0.48, 0, 0.1, "Ink", segments=8, skip=("bottom",))

    # Garden: a tree, a vegetable bed, a solar lamp post, bushes.
    tree(b, -4.9, -4.8, height=4.6, crown=1.25, seed=3)
    b.box((2.2, -5.9, 0), (5.0, -4.6, 0.35), {"top": "Earth", "side": "Earth"}, skip=("bottom",))
    for k in range(3):
        y = -5.6 + k * 0.42
        b.extrude([(2.35, 0.35), (4.85, 0.35), (3.6, 0.62)], "y", y - 0.13, y + 0.13, "Leaf")
    b.cyl((0.2, -5.6), 0.07, 0, 2.9, "Anchor", segments=6, skip=("bottom",))
    b.box((0.0, -5.85, 2.75), (0.55, -5.35, 2.95), {"top": "Cream", "side": "Cream", "bottom": "Sun"})
    with b.at((0.2, -5.6, 3.05), rx=math.radians(-25)):
        b.box((-0.4, -0.3, -0.05), (0.4, 0.3, 0.05), {"top": "Anchor", "side": "Cream", "bottom": "Cream"})
    bush(b, -5.6, 4.9, r=0.8, seed=21)
    bush(b, 5.3, 5.2, r=0.7, colour="Lime", seed=22)
    bush(b, -2.6, -3.6, r=0.42, seed=23)
    return b.finish("building_house_small")


# --- 3D 04: shop ----------------------------------------------------------------------------------

def building_shop_small():
    b = B()
    lot(b)
    front, back, left, right, corner = -2.0, 4.8, -4.6, 4.6, 2.0
    paving(b, -HALF, -HALF, HALF, front)

    # Body: Cream walls, a floor-to-ceiling storefront and a rounded front-right corner in glass.
    arc = [(right - corner + corner * math.cos(a), front + corner + corner * math.sin(a))
           for a in [-math.pi / 2 + (math.pi / 2) * k / 4 for k in range(5)]]
    outline = [(left, front), (-3.4, front)] + arc + [(right, back), (left, back)]
    sides = ["Cream", "Ink", "Ink", "Ink", "Ink", "Ink", "Cream", "Cream", "Cream"]
    body_top, band_top, roof_top = 3.3, 4.2, 4.55
    b.extrude(outline, "z", 0, body_top, sides, cap="Cream", skip=("cap0",))
    b.extrude(offset(outline, 0.08), "z", body_top, band_top, "Cream", skip=("cap0",))
    b.extrude(offset(outline, 0.35), "z", band_top, roof_top, "Sky")
    for x, y in arc[1:-1] + [(-1.1, front - 0.02), (1.3, front - 0.02)]:
        b.cyl((x, y), 0.06, 0, body_top, "Cream", segments=4, skip=("bottom", "top"))
    b.box((-0.4, front - 0.1, 0), (0.7, front, 2.5), "Sky")                      # door
    b.box((-0.42, front - 0.12, 2.5), (0.72, front, 2.6), "Cream")

    # Sky sign on the fascia.
    b.box((-3.3, front - 0.2, 3.45), (0.3, front - 0.08, 4.1), "Sky")
    for k in range(3):
        x = -2.9 + k * 1.1
        b.box((x, front - 0.24, 3.65), (x + 0.75, front - 0.2, 3.9), "Cream")

    # Solar awning with a striped Sky and Cream valance, on two posts.
    aw_y0, aw_y1, aw_x0, aw_x1 = front - 0.05, -4.6, -3.6, 2.4
    z_aw = lambda x, y: 3.25 - 0.16 * (aw_y0 - y)
    b.slab([(aw_x0, aw_y1, z_aw(0, aw_y1)), (aw_x1, aw_y1, z_aw(0, aw_y1)),
            (aw_x1, aw_y0, z_aw(0, aw_y0)), (aw_x0, aw_y0, z_aw(0, aw_y0))], 0.12, "Cream")
    solar_panel(b, (aw_x0 + 0.1, aw_y1 + 0.1), (aw_x1 - 0.1, aw_y0 - 0.1), z_aw, cols=5, rows=2, lift=-0.04)
    n = 10
    w = (aw_x1 - aw_x0) / n
    zv = z_aw(0, aw_y1) - 0.12
    for k in range(n):
        b.box((aw_x0 + k * w, aw_y1 - 0.06, zv - 0.38), (aw_x0 + (k + 1) * w, aw_y1, zv),
              "Sky" if k % 2 == 0 else "Cream")
    for x in (aw_x0 + 0.2, aw_x1 - 0.2):
        b.cyl((x, aw_y1 + 0.2), 0.07, 0, zv, "Anchor", segments=6, skip=("bottom",))

    # Forecourt: a table with stools, a produce stand.
    b.cyl((-1.6, -5.2), 0.08, PAVE_TOP, 0.72, "Anchor", segments=5, skip=("bottom",))
    b.cyl((-1.6, -5.2), 0.55, 0.72, 0.8, "Earth", segments=8)
    for a in (0.3, 2.4, 4.4):
        b.cyl((-1.6 + 0.85 * math.cos(a), -5.2 + 0.85 * math.sin(a)), 0.22, PAVE_TOP, 0.48, "Earth",
              segments=6, skip=("bottom",))
    sx, sy = 1.4, -5.3
    b.box((sx - 0.9, sy - 0.45, 0), (sx + 0.9, sy + 0.45, 0.8), "Earth", skip=("bottom",))
    for k, col in enumerate(("Sun", "Lime", "Coral", "Leaf")):
        x = sx - 0.85 + k * 0.43
        b.box((x, sy - 0.4, 0.8), (x + 0.38, sy + 0.4, 0.98), col)
    b.box((sx - 0.95, sy + 0.4, 0), (sx + 0.95, sy + 0.5, 1.5), "Earth", skip=("bottom",))

    # Roof garden and Glass greenhouse dome with plants.
    b.box((-4.3, -1.6, roof_top), (-0.6, 3.4, roof_top + 0.05), "Lime")
    b.box((-4.3, 3.7, roof_top), (0.4, 4.6, roof_top + 0.45), "Earth")
    for k in range(4):
        bush(b, -3.7 + k * 1.15, 4.15, roof_top + 0.3, r=0.45, colour="Leaf" if k % 2 else "Lime", seed=40 + k)
    dx, dy = 2.0, 1.9
    b.cyl((dx, dy), 2.15, roof_top, roof_top + 0.35, "Cream", segments=8, rotation=math.pi / 8)
    bush(b, dx - 0.6, dy - 0.3, roof_top + 0.3, r=0.75, seed=45)
    bush(b, dx + 0.7, dy + 0.4, roof_top + 0.3, r=0.6, colour="Lime", seed=46)
    b.dome((dx, dy), 2.0, roof_top + 0.35, "Glass", segments=8, rings=3, height=2.05)
    b.cyl((dx, dy), 0.18, roof_top + 2.38, 7.1, "Sky", segments=6)

    # Planter tree, bike rack, heat pump.
    b.box((-5.7, -3.6, 0), (-4.5, -2.4, 0.6), {"top": "Earth", "side": "Earth"}, skip=("bottom",))
    tree(b, -5.1, -3.0, height=4.4, crown=1.1, seed=7)
    for k in range(3):
        y = 0.6 + k * 0.7
        for xa, xb, za, zb in ((5.3, 5.38, 0, 0.8), (6.02, 6.1, 0, 0.8), (5.3, 6.1, 0.8, 0.88)):
            b.box((xa, y - 0.04, za), (xb, y + 0.04, zb), "Anchor", skip=("bottom",))
    b.box((left - 0.6, 2.2, 0), (left, 3.2, 0.9), {"top": "Cream", "side": "Cream"}, skip=("bottom",))
    with b.at((left - 0.6, 2.7, 0.45), ry=-math.pi / 2):
        b.cyl((0, 0), 0.32, 0, 0.04, "Ink", segments=8, skip=("bottom",))
    window_x(b, 0.2, 2.2, 1.0, 2.6, left, mullions=1)
    window(b, -3.0, 2.0, 1.0, 2.6, back, mullions=3, face=1)
    bush(b, 5.4, 4.4, r=0.7, seed=48)
    return b.finish("building_shop_small")


# --- 3D 05: basic workshop ------------------------------------------------------------------------

def building_workshop_small():
    b = B()
    lot(b)
    x0, x1, y0, y1 = -5.8, 2.2, -3.0, 5.4
    wall_top, tooth_top = 4.4, 6.3
    paving(b, -HALF, -HALF, HALF, y0)

    # Hall: Cream walls, a Sun band under the eaves.
    b.box((x0, y0, 0), (x1, y1, wall_top), "Cream", skip=("bottom", "top"))
    b.box((x0 - 0.06, y0 - 0.06, wall_top - 0.45), (x1 + 0.06, y1 + 0.06, wall_top), "Sun", skip=("bottom",))

    # Amber sawtooth roof of three teeth: north-light glazing (Ink) at the back of each tooth,
    # a solar strip on each front slope.
    depth = (y1 - y0) / 3
    rise = tooth_top - wall_top
    for t in range(3):
        ya = y0 + t * depth
        yb = ya + depth
        b.extrude([(ya, wall_top), (yb, wall_top), (yb, tooth_top)], "x", x0 - 0.3, x1 + 0.3,
                  ["Amber", "Ink", "Amber"], cap="Amber")
        z_of = (lambda ya_: (lambda x, y: wall_top + rise * (y - ya_) / depth))(ya)
        solar_panel(b, (x0 + 0.2, ya + 0.35), (x1 - 0.2, yb - 0.55), z_of, cols=5, rows=1, lift=-0.02)

    # Front: a Sun and Amber striped roller gate, high windows.
    gx0, gx1, gz = -4.9, -1.3, 3.5
    b.box((gx0 - 0.2, y0 - 0.12, 0), (gx1 + 0.2, y0, gz + 0.25), "Anchor")
    bands = 7
    for k in range(bands):
        b.box((gx0, y0 - 0.18, k * gz / bands), (gx1, y0 - 0.12, (k + 1) * gz / bands),
              "Sun" if k % 2 == 0 else "Amber", skip=("+y", "bottom"))
    window(b, -0.6, 1.7, 2.8, 3.5, y0, mullions=2)
    for ya in (-1.8, 0.6, 3.0):
        window_x(b, ya, ya + 1.6, 2.8, 3.5, x0, mullions=1)
        window_x(b, ya, ya + 1.6, 2.8, 3.5, x1, mullions=1, face=1)
    window(b, -4.6, 0.6, 2.8, 3.5, y1, mullions=3, face=1)

    # Timber-slatted office annex with a Sun door and a small roof garden.
    ax0, ax1, ay0, ay1, az = x1, 5.9, -3.0, 1.6, 3.3
    b.box((ax0, ay0, 0), (ax1, ay1, az), "Cream", skip=("bottom", "top", "-x"))
    window(b, 2.6, 4.4, 0.6, 2.7, ay0, mullions=1)
    b.box((4.75, ay0 - 0.1, 0), (5.6, ay0, 2.3), "Sun")
    for k in range(9):
        x = 2.45 + k * 0.25
        b.box((x, ay0 - 0.2, 0.1), (x + 0.1, ay0 - 0.12, az - 0.1), "Earth", skip=("+y", "bottom"))
    for k in range(10):
        y = ay0 + 0.25 + k * 0.43
        b.box((ax1, y, 0.1), (ax1 + 0.08, y + 0.16, az - 0.1), "Earth", skip=("-x", "bottom"))
    b.box((ax0, ay0 - 0.3, az), (ax1 + 0.25, ay1 + 0.15, az + 0.25), {"top": "Lime", "side": "Earth", "bottom": "Earth"})
    b.box((3.6, -0.2, az + 0.25), (5.6, 1.4, az + 0.6), "Earth")
    bush(b, 4.1, 0.6, az + 0.5, r=0.5, seed=61)
    bush(b, 5.0, 0.5, az + 0.5, r=0.42, colour="Lime", seed=62)

    # Slim exhaust stack with an Amber ring.
    b.cyl((-4.5, 4.5), 0.28, 4.6, 7.65, "Anchor", segments=8, skip=("bottom",))
    b.cyl((-4.5, 4.5), 0.34, 6.8, 7.15, "Amber", segments=8)
    b.cyl((-4.5, 4.5), 0.34, 7.65, 7.9, "Anchor", segments=8)

    # Loading yard: a Sun electric forklift, crates; a hedge and a tree on the lawn.
    with b.at((0.7, -4.5, 0), rz=math.radians(-70)):
        for wx in (-0.42, 0.42):
            for wy in (-0.55, 0.55):
                with b.at((wx + (0.12 if wx > 0 else -0.12), wy, 0.3), ry=math.pi / 2):
                    b.cyl((0, 0), 0.3, -0.12, 0.12, "Ink", segments=8)
        b.box((-0.5, -0.75, 0.25), (0.5, 0.8, 1.0), "Sun")
        b.box((-0.4, 0.1, 1.0), (0.4, 0.8, 1.15), "Ink")
        for px in (-0.4, 0.4):
            b.box((px - 0.04, -0.3, 1.0), (px + 0.04, -0.22, 2.1), "Anchor")
            b.box((px - 0.04, 0.68, 1.0), (px + 0.04, 0.76, 2.1), "Anchor")
        b.box((-0.45, -0.32, 2.1), (0.45, 0.78, 2.18), "Anchor")
        for px in (-0.48, 0.48):
            b.box((px - 0.06, -0.95, 0.05), (px + 0.06, -0.82, 2.4), "Anchor")
        b.box((-0.55, -0.97, 2.3), (0.55, -0.82, 2.4), "Anchor")
        for px in (-0.3, 0.3):
            b.box((px - 0.07, -1.95, 0.1), (px + 0.07, -0.95, 0.18), "Anchor")
    for (cx, cy, cz, s) in ((-5.6, -5.0, 0, 0.9), (-4.6, -5.1, 0, 0.9), (-5.1, -5.0, 0.9, 0.85), (-5.7, -3.9, 0, 0.8)):
        b.box((cx - s / 2, cy - s / 2, cz), (cx + s / 2, cy + s / 2, cz + s), {"top": "Earth", "side": "Earth"})
        b.box((cx - s / 2 - 0.02, cy - s / 2 - 0.02, cz + s * 0.42), (cx + s / 2 + 0.02, cy + s / 2 + 0.02, cz + s * 0.58), "Cream")
    for k in range(4):
        b.blob((-4.8 + k * 1.75, 5.8, 0.55), 0.62, "Leaf", subdivisions=1, jitter=0.12, seed=70 + k, scale=(1.5, 0.75, 0.85))
    tree(b, 4.4, 4.0, height=4.6, crown=1.3, seed=9)
    bush(b, 5.6, 2.4, r=0.55, colour="Lime", seed=75)
    return b.finish("building_workshop_small")


# --- 3D 06: hospital ------------------------------------------------------------------------------

def building_hospital_small():
    b = B()
    lot(b)
    x0, x1, y0, y1 = -6.0, 2.0, -0.8, 5.8
    floor, top = 3.4, 6.8

    # Paving: drop-off in front of the emergency wing, a path to the main entrance.
    paving(b, 1.8, -HALF, HALF, y0)
    paving(b, -0.2, -HALF, 1.8, y0)
    paving(b, -5.6, -2.9, -0.2, -2.1)

    # Main block: two storeys, Red floor band and Red roof slab.
    b.box((x0, y0, 0), (x1, y1, top), "Cream", skip=("bottom", "top"))
    b.box((x0 - 0.07, y0 - 0.07, floor - 0.2), (x1 + 0.07, y1 + 0.07, floor + 0.2), "Red")
    b.box((x0 - 0.3, y0 - 0.3, top), (x1 + 0.3, y1 + 0.3, top + 0.45), {"top": "Red", "side": "Red", "bottom": "Cream"})
    rt = top + 0.45

    # Ribbon windows, a timber brise-soleil, the main entrance, the large red cross.
    window(b, -5.6, -0.6, 1.0, 2.6, y0, mullions=4)
    window(b, -5.6, -0.6, 4.4, 6.0, y0, mullions=4)
    for k in range(8):
        x = -5.5 + k * 0.68
        b.box((x, y0 - 0.55, 4.15), (x + 0.1, y0 - 0.12, 6.3), "Earth", skip=("+y",))
    b.box((-5.7, y0 - 0.6, 6.3), (-0.5, y0 - 0.1, 6.42), "Earth")
    window(b, 0.0, 1.5, 0.08, 2.5, y0, mullions=1)
    b.box((-0.1, y0 - 1.2, 2.6), (1.6, y0, 2.75), {"top": "Red", "side": "Red", "bottom": "Cream"})
    b.box((-0.15, y0 - 0.08, 4.0), (1.75, y0, 6.2), "Cream")
    b.box((0.55, y0 - 0.2, 4.25), (1.05, y0 - 0.08, 5.95), "Red")
    b.box((0.0, y0 - 0.2, 4.85), (1.6, y0 - 0.08, 5.35), "Red")
    for z0_ in (1.0, 4.4):
        window_x(b, -0.4, 5.4, z0_, z0_ + 1.6, x0, mullions=3)
        window(b, -5.6, 1.6, z0_, z0_ + 1.6, y1, mullions=3, face=1)
    window_x(b, 4.0, 5.4, 4.4, 6.0, x1, mullions=1, face=1)

    # Roof: helipad and six solar panels.
    hx, hy = -3.5, 2.5
    b.cyl((hx, hy), 2.3, rt, rt + 0.1, "Cream", segments=8, rotation=math.pi / 8, skip=("bottom",))
    b.cyl((hx, hy), 2.0, rt + 0.1, rt + 0.13, "Anchor", segments=8, rotation=math.pi / 8, skip=("bottom",))
    for lo, hi in (((-0.85, -0.8), (-0.55, 0.8)), ((0.55, -0.8), (0.85, 0.8)), ((-0.55, -0.15), (0.55, 0.15))):
        b.box((hx + lo[0], hy + lo[1], rt + 0.13), (hx + hi[0], hy + hi[1], rt + 0.16), "Cream", skip=("bottom",))
    tilt = math.radians(25)
    for i in range(2):
        for j in range(3):
            px, py = -0.4 + i * 1.35, 0.6 + j * 1.75
            z_of = (lambda py_: (lambda x, y: rt + 0.35 + (y - (py_ - 0.6)) * math.tan(tilt)))(py)
            solar_panel(b, (px - 0.6, py - 0.6), (px + 0.6, py + 0.6), z_of, cols=2, rows=1, lift=0.0)
            b.box((px - 0.5, py + 0.45, rt), (px + 0.5, py + 0.55, z_of(0, py + 0.5)), "Anchor", skip=("bottom",))

    # Emergency wing: one storey, glass doors, Red drop-off canopy, green roof.
    ex0, ex1, ey1, ez = x1, 6.2, 4.0, 3.4
    b.box((ex0, y0, 0), (ex1, ey1, ez), "Cream", skip=("bottom", "top", "-x"))
    b.box((ex0, y0 - 0.15, ez), (ex1 + 0.15, ey1 + 0.15, ez + 0.3), {"top": "Leaf", "side": "Cream", "bottom": "Cream"})
    for k in range(3):
        bush(b, 3.2 + k * 1.2, 2.8, ez + 0.3, r=0.4, colour="Lime" if k % 2 else "Leaf", seed=80 + k)
    window(b, 3.0, 5.2, 0.08, 2.6, y0, mullions=1)
    window_x(b, 0.2, 3.2, 1.0, 2.6, ex1, mullions=2, face=1)
    b.box((2.4, -3.9, 2.9), (6.0, y0, 3.15), {"top": "Red", "side": "Red", "bottom": "Cream"})
    for x in (2.7, 5.7):
        b.cyl((x, -3.6), 0.09, PAVE_TOP, 2.9, "Cream", segments=6, skip=("bottom",))

    # Healing garden: a Glass winter pavilion, two trees, a bench.
    glass_room(b, -5.4, -5.6, -3.0, -3.6, LOT_TOP, 2.4, seed=31)
    b.box((-5.6, -5.8, 2.4), (-2.8, -3.4, 2.62), {"top": "Leaf", "side": "Earth", "bottom": "Earth"})
    tree(b, -1.5, -4.9, height=4.4, crown=1.2, seed=5)
    tree(b, -5.2, -1.7, height=3.8, crown=1.0, seed=6, colours=("Lime", "Leaf"), detail=1)
    b.box((-2.4, -2.0, 0.42), (-0.9, -1.55, 0.52), "Earth")
    b.box((-2.4, -1.6, 0.52), (-0.9, -1.5, 0.95), "Earth")
    for x in (-2.3, -1.1):
        b.box((x, -1.95, 0), (x + 0.12, -1.55, 0.42), "Anchor", skip=("bottom",))
    bush(b, 5.8, 5.2, r=0.6, seed=85)
    bush(b, 3.0, 5.4, r=0.5, colour="Lime", seed=86)
    return b.finish("building_hospital_small")


MODELS = [building_house_small, building_shop_small, building_workshop_small, building_hospital_small]


def roof_height(obj, x=0.0, y=0.0):
    """Highest point where a vertical line through (x, y) meets the object's mesh (the game's
    roof height for flame markers), or None."""
    from mathutils import Vector
    from mathutils.geometry import intersect_ray_tri
    best = None
    mesh = obj.data
    mesh.calc_loop_triangles()
    origin, down = Vector((x, y, 100.0)), Vector((0, 0, -1))
    for tri in mesh.loop_triangles:
        v = [obj.matrix_world @ mesh.vertices[i].co for i in tri.vertices]
        hit = intersect_ray_tri(v[0], v[1], v[2], down, origin, True)
        if hit is not None and (best is None or hit.z > best):
            best = hit.z
    return best


def build_all():
    lines = []
    for make in MODELS:
        build.clear_scene()
        obj = make()
        line = build.publish(obj, CATEGORY)
        if obj.name == "building_house_small":
            line += f"; roof height at origin {roof_height(obj):.3f} m"
        lines.append(line)
    for line in lines:
        print(line)
    return lines


if __name__ == "__main__":
    build_all()
