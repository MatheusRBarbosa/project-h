"""Ruins and collapse dust (3D 36, spec 065, D-140, D-173; D-162: effects may use any palette colour).

    ruin_rubble        the rubble pile a collapsed building leaves on its cell, whatever its type:
                       a dusty Earth patch on the lawn, a Cream and Earth debris heap, broken
                       Cream wall stubs with an empty window, tilted floor slabs with Anchor
                       bands, a fallen Anchor roof piece and a fallen solar panel, timber beams,
                       scattered chunks and a few weeds. About 12.8 x 12.8 x 2.9 m.
    ruin_burnt_house   the charred house a burnt house leaves: the house's footprint
                       (building_house_small, 8 x 6.4 m) with broken Ink walls, its left gable
                       still standing to 6.0 m, fallen rafters, an Anchor ash floor with Ink
                       cinders, and the yard tree burnt to a bare Ink trunk. About 12.8 x 12.8 x 6.0 m.
    effect_dust        the dust cloud over a collapse: an Empty root `effect_dust` (origin at the
                       centre of the base) and, as its children, nine puffs, six Cream and three
                       Earth. One animation "Scene", frames 1 to 49 at 24 fps, so the glTF keys run
                       from 1/24 s to 49/24 s and Godot imports it as 2.042 s with loop mode none:
                       the puffs burst out of the cell, rise and swell, then shrink to nothing by
                       the last frame, so freeing the node at the end shows no jump. One action
                       with a slot per puff, exported as one glTF animation.

All three on the 12.8 x 12.8 m lot of a building (within 13 x 13 m on its 20 m cell, D-104),
origin at the centre of the base, bottom at z = 0, front toward -Y (Godot +Z).

Run headless:  blender -b --factory-startup -P blender/effects/ruins.py
Or through rebuild_all.py, which calls build_all().
"""

import math
import random
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "tools"))
sys.path.insert(0, str(HERE.parent / "buildings"))
import importlib  # noqa: E402
import palette  # noqa: E402
import build  # noqa: E402
import buildings  # noqa: E402
import buildings_services  # noqa: E402
importlib.reload(palette)
importlib.reload(build)
importlib.reload(buildings)
importlib.reload(buildings_services)
from buildings import B, HALF, LOT_TOP, TAU, lot, bush, solar_panel  # noqa: E402
from buildings_services import beam, flat_poly  # noqa: E402

CATEGORY = "effects"
FPS = 24
DUST_FRAMES = (1, 49)      # 48 steps; keys at 1/24 .. 49/24 s, imported as 2.042 s
ANIMATION = "Scene"


class Free(B):
    """B without the lift to z = 0 (dust puffs are drawn round their own centre)."""

    def finish(self, name, collection=None):
        return build.Builder.finish(self, name, collection)


# --- shared pieces ------------------------------------------------------------------------------

def blotch(cx, cy, rx, ry, seed, n=9, jitter=0.18):
    """An irregular convex-ish patch outline (counter-clockwise), like cut paper."""
    rnd = random.Random(seed)
    return [(cx + rx * (1 + rnd.uniform(-jitter, jitter)) * math.cos(TAU * k / n + 0.2),
             cy + ry * (1 + rnd.uniform(-jitter, jitter)) * math.sin(TAU * k / n + 0.2)) for k in range(n)]


def mound(b, cx, cy, rx, ry, h, colour, seed, segments=9, top_colour=None):
    """A faceted debris heap: a jittered base ring, a jittered shoulder ring and an off-centre peak."""
    rnd = random.Random(seed)
    base, shoulder = [], []
    for k in range(segments):
        a = TAU * k / segments
        base.append((cx + rx * (1 + rnd.uniform(-0.15, 0.1)) * math.cos(a),
                     cy + ry * (1 + rnd.uniform(-0.15, 0.1)) * math.sin(a), LOT_TOP))
        a2 = a + math.pi / segments
        k2 = rnd.uniform(0.45, 0.62)
        shoulder.append((cx + rx * k2 * math.cos(a2), cy + ry * k2 * math.sin(a2), h * rnd.uniform(0.5, 0.68)))
    peak = (cx + rnd.uniform(-0.2, 0.2) * rx, cy + rnd.uniform(-0.2, 0.2) * ry, h)
    top = top_colour or colour
    for k in range(segments):
        j = (k + 1) % segments
        b.face([base[k], base[j], shoulder[k]], colour)
        b.face([base[j], shoulder[j], shoulder[k]], colour)
        b.face([shoulder[k], shoulder[j], peak], top)


def jagged_wall_x(b, x0, x1, y, t, heights, colour):
    """A broken wall along X (thickness t, from y to y + t) whose top steps through `heights`."""
    n = len(heights) - 1
    prof = [(x0, 0.0), (x1, 0.0)]
    for k in range(n, -1, -1):
        prof.append((x0 + (x1 - x0) * k / n, heights[k]))
    b.extrude(prof, "y", y, y + t, colour, skip=(0,))


def jagged_wall_y(b, y0, y1, x, t, heights, colour):
    """A broken wall along Y (thickness t, from x to x + t)."""
    n = len(heights) - 1
    prof = [(y0, 0.0), (y1, 0.0)]
    for k in range(n, -1, -1):
        prof.append((y0 + (y1 - y0) * k / n, heights[k]))
    b.extrude(prof, "x", x, x + t, colour, skip=(0,))


def tilted_box(b, centre, size, rz, ry, rx, colour):
    """A box of `size` centred on `centre`, turned rz about Z, then ry about Y, then rx about X."""
    sx, sy, sz = size
    with b.at(centre, rz=rz, ry=ry, rx=rx):
        b.box((-sx / 2, -sy / 2, -sz / 2), (sx / 2, sy / 2, sz / 2), colour)


# --- ruin_rubble ----------------------------------------------------------------------------------

def ruin_rubble():
    b = B()
    lot(b)
    r = math.radians
    # Dusty Earth patch on the lawn under the heap (cut paper).
    flat_poly(b, blotch(-0.2, 0.3, 5.2, 4.9, seed=3, n=11), LOT_TOP + 0.005, "Earth")

    # The heap: a broad Earth debris mound dusted Cream on top, and a smaller Cream one against it.
    mound(b, -0.6, 0.6, 4.3, 3.7, 1.75, "Earth", seed=11, segments=9, top_colour="Cream")
    mound(b, 2.2, -0.9, 2.5, 2.2, 1.15, "Cream", seed=12, segments=7)

    # Wall stubs: an L of Cream wall at the back left, with an empty window, and a low stub right.
    jagged_wall_x(b, -4.9, -0.6, 3.3, 0.3, [2.9, 2.6, 2.75, 1.7, 1.2, 0.55], "Cream")
    jagged_wall_y(b, 0.2, 3.6, -4.9, 0.3, [0.7, 1.4, 2.1, 2.9], "Cream")
    b.box((-3.7, 3.22, 1.0), (-2.3, 3.3, 2.3), "Ink", skip=("+y", "bottom"))               # empty window
    b.box((-3.85, 3.18, 0.88), (-2.15, 3.3, 1.0), "Cream", skip=("+y",))                     # sill
    jagged_wall_y(b, -2.0, 1.2, 4.2, 0.28, [1.5, 0.9, 1.2, 0.45], "Cream")
    b.box((-4.95, 3.25, 0), (-0.55, 3.65, 0.35), "Anchor", skip=("bottom",))                 # base band

    # Floor slabs lying tilted on the heap: Cream tops, Anchor slab bands.
    tilted_box(b, (0.3, 1.6, 1.55), (3.6, 2.4, 0.28), r(12), r(-17), r(6), {"top": "Cream", "side": "Anchor", "bottom": "Anchor"})
    tilted_box(b, (-2.6, -0.6, 1.0), (2.8, 2.2, 0.28), r(-20), r(22), r(-8), {"top": "Cream", "side": "Anchor", "bottom": "Anchor"})
    tilted_box(b, (2.6, 1.9, 0.6), (2.2, 1.6, 0.26), r(35), r(-10), r(-14), {"top": "Cream", "side": "Anchor", "bottom": "Anchor"})
    # A fallen Anchor roof piece and a fallen solar panel at the front.
    tilted_box(b, (-1.0, -2.9, 0.55), (3.0, 1.8, 0.3), r(8), r(6), r(24), {"top": "Anchor", "side": "Cream", "bottom": "Cream"})
    with b.at((2.9, -3.6, 0.35), rz=r(-24), rx=r(-14)):
        solar_panel(b, (-1.2, -0.75), (1.2, 0.75), lambda x, y: 0.0, cols=3, rows=2, lift=-0.1)

    # Timber beams sticking out of the heap.
    for p0, p1 in (((-3.4, 1.2, 0.1), (0.4, -0.4, 2.6)), ((1.4, 2.8, 0.1), (-0.8, 0.2, 2.2)),
                   ((3.9, -1.9, 0.1), (1.2, -0.2, 1.9)), ((-4.2, -2.4, 0.1), (-2.2, -1.4, 1.4))):
        beam(b, p0, p1, 0.14, "Earth", caps=True)

    # Scattered chunks round the heap.
    rnd = random.Random(21)
    for k, (x, y) in enumerate(((-5.2, -1.6), (-4.6, -4.6), (-2.6, -4.9), (0.9, -5.2), (4.6, -4.8),
                                (5.3, -1.2), (5.0, 2.6), (3.2, 4.6), (0.4, 4.9), (-5.4, 4.9))):
        s = rnd.uniform(0.45, 0.85)
        tilted_box(b, (x, y, LOT_TOP + s * 0.3), (s, s * rnd.uniform(0.7, 1.1), s * 0.6), rnd.uniform(0, 3),
                   rnd.uniform(-0.3, 0.3), rnd.uniform(-0.3, 0.3), "Earth" if k % 3 == 0 else "Cream")

    # Weeds already taking the lot back.
    for k, (x, y, rr) in enumerate(((-5.6, -3.2, 0.45), (5.6, 4.9, 0.55), (-5.5, 1.8, 0.4),
                                    (5.7, -3.0, 0.4), (-1.8, 5.6, 0.45))):
        bush(b, x, y, r=rr, colour="Leaf" if k % 2 else "Lime", seed=30 + k)
    return b.finish("ruin_rubble")


# --- ruin_burnt_house -----------------------------------------------------------------------------

def ruin_burnt_house():
    """The house of building_house_small burnt out: walls x -4..4, y -3..3.4, ridge along X."""
    b = B()
    lot(b)
    r = math.radians
    x0, x1, y0, y1 = -4.0, 4.0, -3.0, 3.4
    ridge_y, ridge_z, wall_top = 0.2, 6.0, 2.7

    # Scorched ground round the house and an Anchor ash floor inside it.
    flat_poly(b, blotch(0.0, 0.2, 5.9, 5.3, seed=7, n=10, jitter=0.12), LOT_TOP + 0.005, "Earth")
    b.box((x0, y0, 0), (x1, y1, 0.18), "Anchor", skip=("bottom",))

    # The left gable still stands, charred, with its round window burnt out.
    gable = [(y0, 0.0), (y1, 0.0), (y1, wall_top), (ridge_y, ridge_z), (y0, wall_top)]
    b.extrude(gable, "x", x0, x0 + 0.32, "Ink", skip=(0,))
    with b.at((x0, -0.3, 4.1), ry=-math.pi / 2):
        b.cyl((0, 0), 0.55, 0, 0.04, "Anchor", segments=8, skip=("bottom",))

    # Broken Ink walls: the front and the back step down to the right, the right wall is a stub.
    jagged_wall_x(b, x0 + 0.32, x1, y0, 0.3, [2.5, 2.2, 1.3, 1.6, 0.6, 0.9, 0.35], "Ink")
    jagged_wall_x(b, x0 + 0.32, x1, y1 - 0.3, 0.3, [2.6, 1.8, 2.1, 1.0, 0.5, 0.8, 0.3], "Ink")
    jagged_wall_y(b, y0 + 0.3, y1 - 0.3, x1 - 0.3, 0.3, [0.4, 0.9, 0.5, 0.25], "Ink")
    # The chunky Cream chimney survived, soot-blackened at the top and a little tilted.
    with b.at((-2.7, 2.0, 0), ry=math.radians(5)):
        b.box((-0.45, -0.45, 0.18), (0.45, 0.45, 3.9), "Cream", skip=("bottom",))
        b.box((-0.5, -0.5, 3.3), (0.5, 0.5, 3.95), "Ink")
    # Fallen Cream wall chunks along the front.
    tilted_box(b, (1.6, -3.7, 0.3), (1.6, 0.35, 0.9), r(-12), r(4), r(70), "Cream")
    tilted_box(b, (3.4, -2.2, 0.35), (1.2, 0.3, 0.8), r(60), r(-8), r(-65), "Cream")

    # The ridge beam, broken, from the gable top down onto the floor, and fallen rafters.
    beam(b, (x0 + 0.3, ridge_y, ridge_z - 0.35), (1.6, -0.6, 0.25), 0.16, "Ink", caps=True)
    beam(b, (x0 + 0.3, y1 - 0.4, wall_top - 0.1), (0.4, 1.2, 0.2), 0.13, "Ink", caps=True)
    beam(b, (-1.2, -2.6, 0.2), (2.8, 0.9, 0.9), 0.13, "Earth", caps=True)
    beam(b, (0.8, 2.9, 1.7), (3.2, 0.4, 0.2), 0.13, "Ink", caps=True)
    # A piece of roof slid down, and cinder heaps on the floor.
    tilted_box(b, (2.0, 1.6, 0.55), (2.4, 1.6, 0.22), r(-15), r(14), r(-10), {"top": "Anchor", "side": "Ink", "bottom": "Ink"})
    for k, (x, y, rr) in enumerate(((-1.8, 1.4, 0.7), (1.0, -1.6, 0.6), (-2.6, -1.6, 0.5))):
        b.blob((x, y, 0.18), rr, "Ink", subdivisions=1, jitter=0.2, seed=60 + k, scale=(1.3, 1.0, 0.45))

    # The yard tree, burnt to a bare Ink trunk with three stubby branches.
    tx, ty = -4.9, -4.8
    b.cyl((tx, ty), 0.2, 0, 2.6, "Ink", segments=5, radius_top=0.1, skip=("bottom",))
    for p1 in ((-5.7, -5.2, 3.6), (-4.2, -4.3, 3.8), (-4.8, -5.6, 3.3)):
        beam(b, (tx, ty, 2.2), p1, 0.07, "Ink")
    # Weeds at the lot's corners: life coming back.
    bush(b, 5.4, 5.1, r=0.5, colour="Lime", seed=71)
    bush(b, 5.6, -5.2, r=0.4, colour="Leaf", seed=72)
    return b.finish("ruin_burnt_house")


# --- effect_dust ----------------------------------------------------------------------------------

# (colour, heading deg, distance m, height m, size, seed)
DUST_PUFFS = [
    ("Cream", 0, 0.0, 2.6, 1.9, 81),
    ("Cream", 20, 3.3, 1.2, 1.5, 82),
    ("Earth", 75, 3.0, 0.8, 1.35, 83),
    ("Cream", 130, 3.4, 1.5, 1.5, 84),
    ("Cream", 185, 3.1, 1.0, 1.45, 85),
    ("Earth", 235, 3.3, 1.3, 1.3, 86),
    ("Cream", 290, 3.2, 0.9, 1.5, 87),
    ("Earth", 340, 1.8, 3.6, 1.25, 88),
    ("Cream", 160, 1.5, 4.2, 1.35, 89),
]
DUST_R = 1.4


def dust_state(u, heading, dist, height, size):
    """Location and scale of a puff at time u (0..1): bursts out and up with an ease-out, swells
    fast, then shrinks to nothing at u = 1."""
    e = 1.0 - (1.0 - u) ** 3.5
    a = math.radians(heading)
    loc = (dist * e * math.cos(a), dist * e * math.sin(a), 1.0 + height * e)
    grow = 0.55 + 0.45 * (1.0 - (1.0 - min(1.0, u * 3.0)) ** 3)
    fade = 1.0 - u ** 3.2
    return loc, max(0.001, size * grow * fade)


def effect_dust():
    """The Empty root and nine puff objects parented to it."""
    import bpy
    root = bpy.data.objects.get("effect_dust")
    if root is not None:
        bpy.data.objects.remove(root, do_unlink=True)
    root = bpy.data.objects.new("effect_dust", None)
    root.empty_display_type = "PLAIN_AXES"
    bpy.context.scene.collection.objects.link(root)
    puffs = []
    for i, (col, heading, dist, height, size, seed) in enumerate(DUST_PUFFS):
        pb = Free()
        pb.blob((0, 0, 0), DUST_R, col, subdivisions=1, jitter=0.2, seed=seed, scale=(1.0, 1.0, 0.85))
        pb.blob((0.55, 0.25, -0.3), DUST_R * 0.62, col, subdivisions=1, jitter=0.18, seed=seed + 9)
        obj = pb.finish(f"effect_dust_puff_{chr(ord('a') + i)}")
        obj.parent = root
        puffs.append((obj, heading, dist, height, size))
    return root, puffs


def animate_dust(puffs):
    import bpy
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.render.fps_base = 1.0
    scene.frame_start, scene.frame_end = DUST_FRAMES
    for old in list(bpy.data.actions):
        if old.users == 0 or old.name == ANIMATION:
            bpy.data.actions.remove(old)
    action = bpy.data.actions.new(ANIMATION)
    n = DUST_FRAMES[1] - DUST_FRAMES[0]
    for obj, heading, dist, height, size in puffs:
        ad = obj.animation_data_create()
        ad.action = action
        if ad.action_slot is None:
            ad.action_slot = action.slots.new(id_type="OBJECT", name=obj.name)
        for f in range(DUST_FRAMES[0], DUST_FRAMES[1] + 1):
            loc, s = dust_state((f - DUST_FRAMES[0]) / n, heading, dist, height, size)
            obj.location = loc
            obj.scale = (s, s, s)
            obj.keyframe_insert("location", frame=f)
            obj.keyframe_insert("scale", frame=f)
    scene.frame_set(DUST_FRAMES[0])
    return action


def dust_bounds(puffs):
    import bpy
    from mathutils import Vector
    scene = bpy.context.scene
    lo, hi = Vector((1e9,) * 3), Vector((-1e9,) * 3)
    for f in range(DUST_FRAMES[0], DUST_FRAMES[1] + 1):
        scene.frame_set(f)
        for obj in puffs:
            for v in obj.data.vertices:
                p = obj.matrix_world @ v.co
                lo = Vector(map(min, lo, p))
                hi = Vector(map(max, hi, p))
    scene.frame_set(DUST_FRAMES[0])
    return lo, hi


def build_dust():
    root, puffs = effect_dust()
    animate_dust(puffs)
    objs = [p[0] for p in puffs]
    objects = [root] + objs
    blend = build.save_blend(objects, build.BLEND_DIR / CATEGORY / "effect_dust.blend")
    glb = build.export_glb(objects, build.MODELS_DIR / CATEGORY / "effect_dust.glb", animations=True)
    lo, hi = dust_bounds(objs)
    size = hi - lo
    tris = sum(build.triangles(o) for o in objs)
    return (f"effect_dust: {size.x:.2f} x {size.y:.2f} x {size.z:.2f} m over the animation "
            f"(z {lo.z:.2f}..{hi.z:.2f}), {tris} tris, {len(objects)} objects, frames {DUST_FRAMES} at {FPS} fps "
            f"-> {blend.relative_to(build.ROOT)}, {glb.relative_to(build.ROOT)}")


def build_all():
    lines = []
    for make in (ruin_rubble, ruin_burnt_house):
        build.clear_scene()
        lines.append(build.publish(make(), CATEGORY))
    build.clear_scene()
    lines.append(build_dust())
    for line in lines:
        print(line)
    return lines


if __name__ == "__main__":
    build_all()
