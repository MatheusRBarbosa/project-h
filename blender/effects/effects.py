"""Effect models (D-162: effects may use any palette colour).

    site_construction   the construction site shown for 4 s before a new building appears
                        (3D 38, spec 064): bare earth, a foundation slab, Cream hoarding with a
                        hazard band, columns and beams, scaffolding, a site office, stacks of
                        timber and blocks, and a 12 m Sun tower crane whose jib swings +-25 deg.
    marker_no_signal    the badge floating over a house without telecom signal (3D 34, spec 037,
                        D-160): a round badge 2.4 m across, a Cream face with a Coral rim, three
                        Anchor Wi-Fi arcs and a dot, crossed by a Coral slash. Origin at the
                        badge centre, standing upright in the XZ plane, its face toward -Y
                        (Godot +Z), so a billboard that copies the camera's basis shows its face.
                        The game floats its centre 12 m above the house's cell.
    effect_fire         the flame marker on a burning house (3D 35, specs 041 and 042, D-161):
                        a static ember bed (the root object `effect_fire`) and, as its children,
                        five Red outer flames, three Coral middle flames, a tall Sun core and
                        three Cream smoke puffs. About 4.7 x 4.9 m and 10.7 m to the top of the
                        smoke at scale 1, origin at the centre of its base (z = 0, nothing
                        below). One animation "Scene", frames 0 to 24 at 24 fps (keys 0 to 1 s,
                        frame 24 = frame 0): the flames flicker (scale) and the puffs rise, grow
                        and thin out, each a third of a loop apart, so it loops without a jump.
                        One action with a slot per animated part, exported as one glTF animation.

The site stands on the 12.8 x 12.8 m lot of a building (it must fit its 20 m cell like the
buildings, D-104), origin at the centre of the base, bottom at z = 0, front toward -Y (Godot +Z).
It is two objects: the static site `site_construction` and its child `site_construction_jib`,
the crane's slewing part (jib, counter-jib, cab, hook and load), whose pivot is the top of the
mast. The jib's swing is the scene's only animation, exported as "Scene": frames 1 to 97 at
24 fps, -25 deg -> +25 deg -> -25 deg with eased ends, so it loops without a jump. The glTF keys
run from 1/24 s to 97/24 s, so Godot imports it as 4.04 s with loop mode none; the game sets the
loop when it loads the site.

Run headless:  blender -b --factory-startup -P blender/effects/effects.py
Or through rebuild_all.py, which calls build_all().
"""

import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "tools"))
sys.path.insert(0, str(HERE.parent / "buildings"))
import importlib  # noqa: E402
import palette  # noqa: E402
import build  # noqa: E402
import buildings  # noqa: E402
importlib.reload(palette)
importlib.reload(build)
importlib.reload(buildings)
from buildings import B  # noqa: E402

CATEGORY = "effects"
HALF = 6.4                 # half the lot side (12.8 m)
GROUND = 0.06              # bare earth top
TAU = 2 * math.pi

# Crane
MAST_XY = (-4.4, 4.3)      # mast centre, back-left corner of the lot
MAST_TOP = 12.0            # the 12 m tower; the slewing part's pivot
MAST_W = 0.9
JIB_HEADING = -42.0        # rest heading of the jib (deg from +X): toward the front-right
SWING = 25.0               # +- degrees
JIB_LEN = 10.6
COUNTER_LEN = 2.05
FRAMES = (1, 97)           # 96 frames at 24 fps = one 4 s swing
FPS = 24
ANIMATION = "Scene"        # the action's name, which is the glTF animation's name


class Free(B):
    """B without the lift to z = 0 (the jib hangs its cable below its pivot)."""

    def finish(self, name, collection=None):
        return build.Builder.finish(self, name, collection)


# --- static site --------------------------------------------------------------------------------

def hoarding(b):
    """Cream hoarding round the lot, 2 m high, with a gate gap at the front and a Sun/Ink
    hazard band on its outer face."""
    t, h = 0.12, 2.0
    e = HALF - 0.05
    gate = (-0.9, 1.9)
    runs = [  # (axis, fixed, a0, a1, outward sign)
        ("x", -e, -e, gate[0], -1), ("x", -e, gate[1], e, -1),
        ("x", e, -e, e, 1),
        ("y", -e, -e + t, e - t, -1), ("y", e, -e + t, e - t, 1),
    ]
    for axis, fixed, a0, a1, s in runs:
        if axis == "x":      # runs along X, wall at y = fixed, thickness inward
            lo = (a0, min(fixed, fixed - s * t), 0)
            hi = (a1, max(fixed, fixed - s * t), h)
        else:
            lo = (min(fixed, fixed - s * t), a0, 0)
            hi = (max(fixed, fixed - s * t), a1, h)
        b.box(lo, hi, {"top": "Cream", "side": "Cream"}, skip=("bottom",))
        # hazard band: alternating Sun and Ink quads just outside the outer face
        z0, z1 = 1.35, 1.7
        seg = 0.8
        n = max(1, round((a1 - a0) / seg))
        w = (a1 - a0) / n
        o = fixed + s * 0.015
        for k in range(n):
            u0, u1 = a0 + k * w, a0 + (k + 1) * w
            col = "Sun" if k % 2 == 0 else "Ink"
            if axis == "x":
                pts = [(u0, o, z0), (u1, o, z0), (u1, o, z1), (u0, o, z1)]
                if s > 0:
                    pts = list(reversed(pts))
            else:
                pts = [(o, u0, z0), (o, u1, z0), (o, u1, z1), (o, u0, z1)]
                if s < 0:
                    pts = list(reversed(pts))
            b.face(pts, col)
    # gate posts (Coral) and an open gate leaf folded against the hoarding
    for gx in gate:
        b.box((gx - 0.14, -e - 0.05, 0), (gx + 0.14, -e + 0.2, 2.3), {"top": "Coral", "side": "Coral"},
              skip=("bottom",))
    b.box((-0.9 - 0.1, -e + 0.2, 0.1), (-0.9 + 0.02, -e + 1.6, 1.9), "Cream", skip=("bottom",))


def structure(b):
    """Foundation slab, a first floor of columns and slab, a second floor of columns and beams
    in progress."""
    x0, x1, y0, y1 = -3.0, 4.4, -2.6, 3.4
    b.box((x0, y0, 0), (x1, y1, 0.4), {"top": "Cream", "side": "Anchor"}, skip=("bottom",))
    xs = (x0 + 0.3, 0.7, x1 - 0.3)
    ys = (y0 + 0.3, 0.4, y1 - 0.3)
    c = 0.22
    f1 = 3.4
    for x in xs:
        for y in ys:
            b.box((x - c, y - c, 0.4), (x + c, y + c, f1), "Cream", skip=("bottom", "top"))
    b.box((x0 + 0.05, y0 + 0.05, f1), (x1 - 0.05, y1 - 0.05, f1 + 0.28), {"top": "Cream", "side": "Anchor"})
    # second floor: columns of uneven height (some still being poured)
    f2 = 6.4
    tops = {(0, 0): 5.2, (1, 0): f2, (2, 0): f2, (0, 1): f2, (1, 1): 5.6, (2, 1): f2,
            (0, 2): f2, (1, 2): f2, (2, 2): f2}
    for i, x in enumerate(xs):
        for j, y in enumerate(ys):
            b.box((x - c, y - c, f1 + 0.28), (x + c, y + c, tops[(i, j)]), "Cream", skip=("bottom",))
    # steel beams (Anchor) along the back and right edges and across the middle, at the top
    bz0, bz1 = f2 - 0.32, f2
    b.box((xs[0] - c, ys[2] - 0.16, bz0), (xs[2] + c, ys[2] + 0.16, bz1), "Anchor")
    b.box((xs[2] - 0.16, ys[0] - c, bz0), (xs[2] + 0.16, ys[2] + c, bz1), "Anchor")
    b.box((xs[0] - 0.16, ys[1], bz0), (xs[0] + 0.16, ys[2] + c, bz1), "Anchor")
    b.box((xs[1] + c, ys[1] - 0.16, bz0), (xs[2] - c, ys[1] + 0.16, bz1), "Anchor")
    return x0, x1, y0, y1


def scaffolding(b, x0, x1, y0):
    """Timber-decked scaffold along the front of the structure: Anchor poles, Earth planks, Sun
    toe rails, one diagonal brace."""
    ya, yb = y0 - 1.15, y0 - 0.2
    p = 0.07
    px = (x0 - 0.2, 0.75, x1 + 0.2)
    for x in px:
        for y in (ya, yb):
            b.box((x - p, y - p, GROUND), (x + p, y + p, 7.3), "Anchor", skip=("bottom",))
    for z in (3.2, 6.2):
        b.box((px[0] - 0.15, ya - 0.1, z), (px[-1] + 0.15, yb + 0.1, z + 0.12),
              {"top": "Earth", "side": "Earth"})
        b.box((px[0] - 0.1, ya - p, z + 1.0), (px[-1] + 0.1, ya + p, z + 1.12), "Sun", skip=("+y",))
    # diagonal brace across the left bay
    span = px[1] - px[0]
    ang = math.atan2(3.0, span)
    length = math.hypot(span, 3.0)
    with b.at(((px[0] + px[1]) / 2, ya - 0.1, 0.2 + 1.5), ry=-ang):
        b.box((-length / 2, -0.04, -0.05), (length / 2, 0.04, 0.05), "Anchor", skip=("+y",))


def site_office(b):
    """A Coral site cabin by the gate, Cream roof band, Ink window and door, a small solar
    panel on its roof."""
    x0, x1, y0, y1 = -6.05, -3.35, -6.05, -4.45
    h = 2.6
    b.box((x0, y0, GROUND), (x1, y1, h), {"top": "Cream", "side": "Coral"}, skip=("bottom",))
    b.box((x0 - 0.08, y0 - 0.08, h - 0.3), (x1 + 0.08, y1 + 0.08, h + 0.05), {"top": "Cream", "side": "Cream"})
    # window and door on the side toward the site (+Y) and a window toward the gate (+X)
    buildings.window(b, -5.7, -4.6, 1.1, 2.0, y1, mullions=1, face=1)
    b.box((-4.25, y1, GROUND), (-3.6, y1 + 0.08, 2.1), "Ink", skip=("-y", "bottom"))
    buildings.window_x(b, -5.6, -4.9, 1.1, 2.0, x1, mullions=0, face=1)
    # solar panel, tilted toward the front
    buildings.solar_panel(b, (-5.8, -5.85), (-3.6, -4.65), lambda x, y: h + 0.15 + 0.35 * (y + 5.85),
                          cols=2, rows=1)
    for x in (-5.6, -3.8):
        b.box((x - 0.05, -4.8, h + 0.05), (x + 0.05, -4.7, h + 0.55), "Anchor", skip=("bottom",))


def stacks(b):
    """A pallet of Cream blocks, a stack of Earth timber, a pallet of Anchor-and-Cream blocks."""
    def pallet(x, y, w, d):
        b.box((x - w / 2, y - d / 2, GROUND), (x + w / 2, y + d / 2, 0.2), "Earth", skip=("bottom",))

    # timber: three layers of planks, front right
    x0, x1 = 2.4, 5.6
    for k, z in enumerate((GROUND, 0.32, 0.58)):
        n = 3 if k < 2 else 2
        for i in range(n):
            y = -5.7 + i * 0.36 + (0.18 if k == 2 else 0)
            b.box((x0 + 0.1 * k, y, z), (x1 - 0.15 * k, y + 0.3, z + 0.26), "Earth",
                  skip=("bottom",) if k == 0 else ())
    # block pallets, right side
    pallet(5.0, -2.6, 1.3, 1.3)
    b.box((4.45, -3.15, 0.2), (5.55, -2.05, 1.05), {"top": "Cream", "side": "Cream"}, skip=("bottom",))
    b.box((4.6, -3.0, 1.05), (5.4, -2.2, 1.45), {"top": "Cream", "side": "Cream"}, skip=("bottom",))
    pallet(5.1, -0.6, 1.2, 1.2)
    b.box((4.6, -1.1, 0.2), (5.6, -0.1, 0.85), {"top": "Anchor", "side": "Anchor"}, skip=("bottom",))
    # shrubs kept by the hoarding at the back right
    buildings.bush(b, 5.4, 5.3, GROUND, r=0.7, colour="Leaf", seed=4)
    buildings.bush(b, 4.5, 5.6, GROUND, r=0.5, colour="Lime", seed=9)


def mast(b):
    """The 12 m Sun mast: footing, four corner chords and girts every 1.6 m."""
    mx, my = MAST_XY
    h = MAST_W / 2
    b.box((mx - 1.0, my - 1.0, 0), (mx + 1.0, my + 1.0, 0.45), {"top": "Anchor", "side": "Anchor"}, skip=("bottom",))
    c = 0.11
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = mx + sx * (h - c), my + sy * (h - c)
            b.box((x - c, y - c, 0.45), (x + c, y + c, MAST_TOP), "Sun", skip=("bottom", "top"))
    g = 0.07
    z = 0.45
    while z < MAST_TOP - 0.5:
        z += 1.6
        zz = min(z, MAST_TOP - 0.15)
        b.box((mx - h, my - h, zz - g), (mx + h, my - h + 2 * g, zz + g), "Sun", skip=("+y",))
        b.box((mx - h, my + h - 2 * g, zz - g), (mx + h, my + h, zz + g), "Sun", skip=("-y",))
        b.box((mx - h, my - h + 2 * g, zz - g), (mx - h + 2 * g, my + h - 2 * g, zz + g), "Sun", skip=("+x", "-y", "+y"))
        b.box((mx + h - 2 * g, my - h + 2 * g, zz - g), (mx + h, my + h - 2 * g, zz + g), "Sun", skip=("-x", "-y", "+y"))
    b.box((mx - h, my - h, MAST_TOP - 0.15), (mx + h, my + h, MAST_TOP), "Anchor", skip=("bottom",))


def site_static():
    b = B()
    b.box((-HALF, -HALF, 0), (HALF, HALF, GROUND), {"top": "Earth", "side": "Earth"}, skip=("bottom",))
    hoarding(b)
    x0, x1, y0, y1 = structure(b)
    scaffolding(b, x0, x1, y0)
    site_office(b)
    stacks(b)
    mast(b)
    return b.finish("site_construction")


# --- crane's slewing part (local frame: pivot at the mast top, jib along +X) --------------------

def site_jib():
    b = Free()
    # slewing ring and the cab beside the mast
    b.cyl((0, 0), 0.6, 0, 0.35, "Anchor", segments=8, skip=("bottom",))
    b.box((-0.45, -1.25, -0.35), (0.75, -0.5, 1.0), {"top": "Sun", "side": "Cream"})
    b.box((0.75, -1.2, 0.2), (0.79, -0.55, 0.85), "Ink")                      # front window
    b.box((-0.1, -1.29, 0.2), (0.6, -1.25, 0.85), "Ink")                      # side window
    # jib: a triangular Sun truss, base 0.8 wide, 0.8 deep, apex chord on top
    z0 = 0.35
    prof = [(-0.4, z0), (0.4, z0), (0.0, z0 + 0.8)]
    b.extrude([(y, z) for y, z in prof], "x", 0.5, JIB_LEN, "Sun")
    # counter-jib with its Anchor counterweight
    b.box((-COUNTER_LEN, -0.4, z0), (-0.5, 0.4, z0 + 0.35), {"top": "Sun", "side": "Sun"})
    b.box((-COUNTER_LEN, -0.5, z0 - 0.75), (-COUNTER_LEN + 1.0, 0.5, z0 + 0.6), "Anchor")
    # A-frame apex and Ink tie lines to both jibs
    apex = 3.5
    b.cyl((0, 0), 0.4, z0, apex, "Sun", segments=4, radius_top=0.12, rotation=math.pi / 4)

    def tie(x_end, z_end):
        dx, dz = x_end, z_end - apex
        length = math.hypot(dx, dz)
        ang = math.atan2(dz, dx)
        with b.at((dx / 2, 0, apex + dz / 2), ry=-ang):
            b.box((-length / 2, -0.035, -0.035), (length / 2, 0.035, 0.035), "Ink", skip=())
    tie(JIB_LEN * 0.62, z0 + 0.8)
    tie(-COUNTER_LEN + 0.3, z0 + 0.35)
    # trolley, cable, Coral hook block and a hanging bundle of timber
    tx = JIB_LEN * 0.55
    b.box((tx - 0.35, -0.5, z0 - 0.3), (tx + 0.35, 0.5, z0), "Anchor")
    hook_top = -3.8
    b.box((tx - 0.04, -0.04, hook_top), (tx + 0.04, 0.04, z0 - 0.3), "Ink", skip=("top", "bottom"))
    b.box((tx - 0.25, -0.2, hook_top - 0.5), (tx + 0.25, 0.2, hook_top), "Coral")
    for sy in (-0.45, 0.45):
        with b.at((tx, 0, hook_top - 0.5), rx=math.atan2(sy, 0.6)):
            b.box((-0.025, -0.025, -0.65), (0.025, 0.025, 0.0), "Ink", skip=("top", "bottom"))
    b.box((tx - 0.9, -0.6, hook_top - 1.55), (tx + 0.9, 0.6, hook_top - 1.1), "Earth")
    return b.finish("site_construction_jib")


def animate(jib):
    import bpy
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.render.fps_base = 1.0
    scene.frame_start, scene.frame_end = FRAMES
    base = math.radians(JIB_HEADING)
    mid = (FRAMES[0] + FRAMES[1]) // 2
    jib.animation_data_clear()
    for old in list(bpy.data.actions):          # leftovers of earlier runs
        if old.users == 0 or old.name == ANIMATION:
            bpy.data.actions.remove(old)
    jib.animation_data_create().action = bpy.data.actions.new(ANIMATION)
    for frame, deg in ((FRAMES[0], -SWING), (mid, SWING), (FRAMES[1], -SWING)):
        jib.rotation_euler = (0.0, 0.0, base + math.radians(deg))
        jib.keyframe_insert("rotation_euler", index=2, frame=frame)
    scene.frame_set(FRAMES[0])


def site_construction():
    import bpy
    site = site_static()
    jib = site_jib()
    jib.parent = site
    jib.location = (MAST_XY[0], MAST_XY[1], MAST_TOP)
    animate(jib)
    bpy.context.view_layer.update()
    return site, jib


def swept_bounds(site, jib):
    """World bounding box over the whole swing (sampled every 4 frames)."""
    import bpy
    from mathutils import Vector
    scene = bpy.context.scene
    lo = Vector((1e9,) * 3)
    hi = Vector((-1e9,) * 3)
    for frame in range(FRAMES[0], FRAMES[1] + 1, 2):
        scene.frame_set(frame)
        for obj in (site, jib):
            for v in obj.data.vertices:
                p = obj.matrix_world @ v.co
                lo = Vector(map(min, lo, p))
                hi = Vector(map(max, hi, p))
    scene.frame_set(FRAMES[0])
    return lo, hi



# --- 3D 34: no-signal marker --------------------------------------------------------------------

BADGE_R = 1.2              # 2.4 m across
BADGE_SEGMENTS = 16


def marker_no_signal():
    """The no-signal badge. Drawn in a local frame turned so local +Z points to -Y (the face)
    and local +Y points up."""
    b = Free()
    with b.at((0, 0, 0), rx=math.pi / 2):
        b.cyl((0, 0), BADGE_R, -0.12, 0.12, "Coral", segments=BADGE_SEGMENTS, rotation=0.0)
        b.cyl((0, 0), 1.0, 0.12, 0.15, "Cream", segments=BADGE_SEGMENTS, rotation=0.0, skip=("bottom",))
        b.cyl((0, 0), 1.0, -0.15, -0.12, "Cream", segments=BADGE_SEGMENTS, rotation=0.0, skip=("top",))
        # three Wi-Fi arcs and a dot, Anchor, around a centre low on the face
        cy, z0, z1 = -0.5, 0.15, 0.21
        for r_in, r_out in ((0.27, 0.41), (0.54, 0.68), (0.81, 0.95)):
            n = 5
            angs = [math.radians(42 + (138 - 42) * k / n) for k in range(n + 1)]
            ins = [(r_in * math.cos(a), cy + r_in * math.sin(a)) for a in angs]
            outs = [(r_out * math.cos(a), cy + r_out * math.sin(a)) for a in angs]
            for k in range(n):
                (ax, ay), (bx, by) = ins[k], ins[k + 1]
                (cx, cy2), (dx, dy) = outs[k], outs[k + 1]
                b.face([(ax, ay, z1), (cx, cy2, z1), (dx, dy, z1), (bx, by, z1)], "Anchor")
                b.face([(cx, cy2, z0), (dx, dy, z0), (dx, dy, z1), (cx, cy2, z1)], "Anchor")
                b.face([(bx, by, z0), (ax, ay, z0), (ax, ay, z1), (bx, by, z1)], "Anchor")
            for (ix, iy), (ox, oy) in ((ins[0], outs[0]), (outs[-1], ins[-1])):
                b.face([(ix, iy, z0), (ix, iy, z1), (ox, oy, z1), (ox, oy, z0)], "Anchor")
        b.cyl((0, cy), 0.15, z0, z1, "Anchor", segments=8, skip=("bottom",))
        # the Coral slash, from the upper left to the lower right
        with b.at((0, 0, 0), rz=-math.pi / 4):
            b.box((-1.02, -0.13, 0.12), (1.02, 0.13, 0.28), "Coral", skip=("bottom",))
    return b.finish("marker_no_signal")


# --- 3D 35: fire effect -------------------------------------------------------------------------

FIRE_FRAMES = (0, 24)      # 24 frames at 24 fps = a 1 s loop; frame 24 repeats frame 0
SMOKE_LOW, SMOKE_RISE = 5.0, 5.6
PUFF_R = 1.15


def flame_mesh(b, base_r, bulge_r, height, seed, segments=6):
    """A faceted teardrop flame standing on its local origin: narrow foot, a bulge at a third of
    its height, a waist, a point. Radii jittered a little per vertex."""
    import random
    rnd = random.Random(seed)
    rings = [(0.0, base_r), (0.3 * height, bulge_r), (0.62 * height, 0.55 * bulge_r)]
    pts = []
    for r_i, (z, r) in enumerate(rings):
        off = (r_i % 2) * math.pi / segments
        pts.append([(r * (1 + rnd.uniform(-0.1, 0.1)) * math.cos(off + TAU * k / segments),
                     r * (1 + rnd.uniform(-0.1, 0.1)) * math.sin(off + TAU * k / segments), z)
                    for k in range(segments)])
    tip = (rnd.uniform(-0.1, 0.1) * bulge_r, rnd.uniform(-0.1, 0.1) * bulge_r, height)
    return pts, tip


def add_flame(b, base_r, bulge_r, height, colour, seed, segments=6):
    rings, tip = flame_mesh(b, base_r, bulge_r, height, seed, segments)
    n = segments
    b.face(list(reversed(rings[0])), colour)
    for lo, hi in zip(rings, rings[1:]):
        for k in range(n):
            j = (k + 1) % n
            b.face([lo[k], lo[j], hi[j], hi[k]], colour)
    for k in range(n):
        b.face([rings[-1][k], rings[-1][(k + 1) % n], tip], colour)


# (name, colour, (x, y) of the foot, lean deg, base_r, bulge_r, height, seed, flicker phase)
FLAMES = [
    ("effect_fire_red_a", "Red", (1.55, 0.0), 18, 0.45, 1.0, 3.0, 11, 0.00),
    ("effect_fire_red_b", "Red", (0.48, 1.47), 16, 0.45, 0.95, 2.5, 12, 0.21),
    ("effect_fire_red_c", "Red", (-1.25, 0.91), 19, 0.45, 1.05, 3.2, 13, 0.47),
    ("effect_fire_red_d", "Red", (-1.25, -0.91), 16, 0.45, 0.95, 2.6, 14, 0.66),
    ("effect_fire_red_e", "Red", (0.48, -1.47), 18, 0.45, 1.0, 2.9, 15, 0.83),
    ("effect_fire_coral_a", "Coral", (0.68, 0.39), 9, 0.38, 0.78, 4.2, 21, 0.12),
    ("effect_fire_coral_b", "Coral", (-0.68, 0.39), 10, 0.38, 0.72, 3.7, 22, 0.55),
    ("effect_fire_coral_c", "Coral", (0.0, -0.78), 9, 0.38, 0.75, 4.0, 23, 0.36),
    ("effect_fire_core", "Sun", (0.0, 0.0), 0, 0.36, 0.85, 5.4, 31, 0.74),
]
PUFFS = [("effect_fire_smoke_a", 0.0, (0.25, 0.15), 41), ("effect_fire_smoke_b", 1 / 3, (-0.3, 0.2), 42),
         ("effect_fire_smoke_c", 2 / 3, (0.1, -0.3), 43)]


def fire_flicker(t, phase):
    """Height and width scale of a flame at loop time t (0..1): whole-number frequencies, so the
    loop closes."""
    sz = 1.0 + 0.12 * math.sin(TAU * (2 * t + phase)) + 0.06 * math.sin(TAU * (5 * t + 2 * phase))
    sxy = 1.0 - 0.45 * (sz - 1.0)
    return sxy, sz


def puff_state(t, drift):
    """Height, drift and size of a smoke puff at its own life time t (0..1): born small in the
    flames, rising and growing, then thinning out to nothing just before the end, so the jump
    back to the start is never seen."""
    u = min(1.0, t * FIRE_FRAMES[1] / (FIRE_FRAMES[1] - 1))
    z = SMOKE_LOW + SMOKE_RISE * u
    s = max(0.01, 1.35 * math.sin(math.pi * u) ** 0.8)
    return (drift[0] * u * 2.0, drift[1] * u * 2.0, z), s


def effect_fire():
    """The flame marker: a static ember bed (the root `effect_fire`) and, as its children, five
    Red outer flames, three Coral middle flames, a Sun core and three Cream smoke puffs, each a
    separate object so the "Scene" animation can flicker and lift them."""
    import bpy
    b = B()
    for k, (x, y, r, col) in enumerate(((0.0, 0.0, 1.5, "Red"), (0.7, 0.5, 0.8, "Coral"), (-0.6, -0.4, 0.75, "Coral"),
                                        (-0.3, 0.8, 0.6, "Sun"), (0.6, -0.7, 0.6, "Red"))):
        b.blob((x, y, 0.0), r, col, subdivisions=1, jitter=0.2, seed=50 + k, scale=(1.0, 1.0, 0.35))
    root = b.finish("effect_fire")

    parts = []
    for name, col, (x, y), lean, base_r, bulge_r, h, seed, phase in FLAMES:
        fb = Free()
        add_flame(fb, base_r, bulge_r, h, col, seed)
        obj = fb.finish(name)
        obj.parent = root
        obj.location = (x, y, 0.15)
        heading = math.atan2(y, x) if (x or y) else 0.0
        # lean outward: turn about the horizontal axis at right angles to the foot's heading
        obj.rotation_mode = "ZYX"
        obj.rotation_euler = (0.0, math.radians(lean), heading)
        parts.append((obj, "flame", phase))
    for name, phase, drift, seed in PUFFS:
        pb = Free()
        pb.blob((0, 0, 0), PUFF_R, "Cream", subdivisions=1, jitter=0.18, seed=seed, scale=(1.0, 1.0, 0.85))
        pb.blob((0.45, 0.2, -0.25), PUFF_R * 0.6, "Cream", subdivisions=1, jitter=0.15, seed=seed + 5)
        obj = pb.finish(name)
        obj.parent = root
        parts.append((obj, "puff", phase, drift))
    return root, parts


def animate_fire(parts):
    """One action "Scene" with a slot per animated part, keyed on every frame of the loop."""
    import bpy
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.render.fps_base = 1.0
    scene.frame_start, scene.frame_end = FIRE_FRAMES
    for old in list(bpy.data.actions):
        if old.users == 0 or old.name == ANIMATION:
            bpy.data.actions.remove(old)
    action = bpy.data.actions.new(ANIMATION)
    n = FIRE_FRAMES[1] - FIRE_FRAMES[0]
    for part in parts:
        obj, kind = part[0], part[1]
        ad = obj.animation_data_create()
        ad.action = action
        if ad.action_slot is None:
            ad.action_slot = action.slots.new(id_type="OBJECT", name=obj.name)
        for f in range(FIRE_FRAMES[0], FIRE_FRAMES[1] + 1):
            t = (f - FIRE_FRAMES[0]) / n
            if kind == "flame":
                sxy, sz = fire_flicker(t, part[2])
                obj.scale = (sxy, sxy, sz)
                obj.keyframe_insert("scale", frame=f)
            else:
                life = (t + part[2]) % 1.0
                loc, s = puff_state(life, part[3])
                obj.location = loc
                obj.scale = (s, s, s)
                obj.keyframe_insert("location", frame=f)
                obj.keyframe_insert("scale", frame=f)
    scene.frame_set(FIRE_FRAMES[0])
    return action


def fire_bounds(objects):
    """World bounding box over the whole loop (every frame)."""
    import bpy
    from mathutils import Vector
    scene = bpy.context.scene
    lo = Vector((1e9,) * 3)
    hi = Vector((-1e9,) * 3)
    for frame in range(FIRE_FRAMES[0], FIRE_FRAMES[1] + 1):
        scene.frame_set(frame)
        for obj in objects:
            for v in obj.data.vertices:
                p = obj.matrix_world @ v.co
                lo = Vector(map(min, lo, p))
                hi = Vector(map(max, hi, p))
    scene.frame_set(FIRE_FRAMES[0])
    return lo, hi


def build_fire():
    root, parts = effect_fire()
    animate_fire(parts)
    objects = [root] + [p[0] for p in parts]
    blend = build.save_blend(objects, build.BLEND_DIR / CATEGORY / f"{root.name}.blend")
    glb = build.export_glb(objects, build.MODELS_DIR / CATEGORY / f"{root.name}.glb", animations=True)
    lo, hi = fire_bounds(objects)
    size = hi - lo
    tris = sum(build.triangles(o) for o in objects)
    return (f"{root.name}: {size.x:.2f} x {size.y:.2f} x {size.z:.2f} m over the loop "
            f"(x {lo.x:.2f}..{hi.x:.2f}, y {lo.y:.2f}..{hi.y:.2f}, z {lo.z:.2f}..{hi.z:.2f}), "
            f"{tris} tris, {len(objects)} objects -> {blend.relative_to(build.ROOT)}, {glb.relative_to(build.ROOT)}")


def build_all():
    build.clear_scene()
    site, jib = site_construction()
    blend = build.save_blend([site, jib], build.BLEND_DIR / CATEGORY / f"{site.name}.blend")
    glb = build.export_glb([site, jib], build.MODELS_DIR / CATEGORY / f"{site.name}.glb", animations=True)
    lo, hi = swept_bounds(site, jib)
    size = hi - lo
    tris = build.triangles(site) + build.triangles(jib)
    line = (f"{site.name}: {size.x:.2f} x {size.y:.2f} x {size.z:.2f} m with the swing "
            f"(x {lo.x:.2f}..{hi.x:.2f}, y {lo.y:.2f}..{hi.y:.2f}, z {lo.z:.2f}..{hi.z:.2f}), "
            f"{tris} tris -> {blend.relative_to(build.ROOT)}, {glb.relative_to(build.ROOT)}")
    lines = [line]
    build.clear_scene()
    marker = marker_no_signal()
    lines.append(build.publish(marker, CATEGORY))
    build.clear_scene()
    lines.append(build_fire())
    for line in lines:
        print(line)
    return lines


if __name__ == "__main__":
    build_all()
