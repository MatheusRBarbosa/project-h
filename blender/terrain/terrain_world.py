"""The world around the grid (3D 30, 3D 33; D-139, D-164; spec 063): terrain_world.

One mesh, a 1,080 m square (X and Y from -540 to 540, Blender Z up), origin at its centre on the
ground plane (z = 0). The game places it at (0, -0.02, 0), scale 1, not turned, as decoration only.

    flat core     X and Y within +-420 (FLAT): every vertex at z = 0, every face Lime (D-164).
                  Irregularly triangulated: 168 points on its border, a few jittered inside.
    hill ring     the 120 m around it: low hills up to about 34 to 39 m rising from the core's
                  edge, irregularly triangulated. Faces are coloured by slope: Earth where steeper
                  than 28 deg or below -0.3 m (and along every shore), Leaf elsewhere; a face whose
                  vertices are all at height 0 is Lime, like the core.
    water         a 40 m river along the +Y side (Godot -Z), from the west cut edge into a lake of
                  radius 44 m in the (+X, +Y) corner (Godot (+X, -Z)). Flat Anchor water at
                  WATER = -0.6 m, Lime lily pads floating on it.
    trees         90 trees on the ring (TREES): round trees (Earth trunk, one or two faceted Leaf or
                  Lime lumps) and cypress cones; the tallest cypress stands on the highest hilltop.
    cut edge      a diorama cut on all four sides, Earth over Anchor with a jagged seam, down to
                  BOTTOM = -34 m, and an Anchor bottom face.

Nothing lies within +-420 but the flat Lime core: no hill, tree, water or lily pad vertex.
Built from a fixed seed, so every run gives the same model.

Run headless:  blender -b -P blender/terrain/terrain_world.py
"""

import math
import random
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
import importlib  # noqa: E402
import palette  # noqa: E402
import build  # noqa: E402
importlib.reload(palette)
importlib.reload(build)

CATEGORY = "terrain"
NAME = "terrain_world"
SEED = 63

HALF = 540.0             # the model's half size
FLAT = 420.0             # the flat core's half size
BOTTOM = -34.0           # the bottom of the cut edge
WATER = -0.6             # water level
CORE_STEP = 20.0         # spacing of the points on the core's border
CORE_INNER = 28          # jittered points inside the core
RING_SPACING = 13.0      # minimum distance between points of the hill ring
EDGE_STEP = 12.0         # spacing of the points along the cut edge
SHORE_STEP = 8.0         # spacing of the points along the shores

RIVER_HALF = 20.0        # the river is 40 m wide
LAKE_CENTRE = (486.0, 480.0)
LAKE_RADIUS = 44.0

STEEP = math.radians(28.0)
TREES = 90
TREE_TOP = 48.2          # the tallest cypress, on the highest hilltop, ends here
LILY_PADS = 30


# --- shapes ------------------------------------------------------------------------------------

def river_centre(x):
    """Y of the river's centre line at X (the river runs along +Y, inside the ring)."""
    return 468.0 + 7.0 * math.sin(x / 85.0 + 1.0)


def lake_radius(angle):
    return LAKE_RADIUS + 3.5 * math.sin(3 * angle + 0.7) + 2.0 * math.sin(5 * angle + 2.1)


def river_sdf(x, y):
    if x > LAKE_CENTRE[0]:
        return 1e9
    return abs(y - river_centre(x)) - RIVER_HALF


def lake_sdf(x, y):
    dx, dy = x - LAKE_CENTRE[0], y - LAKE_CENTRE[1]
    return math.hypot(dx, dy) - lake_radius(math.atan2(dy, dx))


def water_sdf(x, y):
    """Below 0 in the water, about the distance to the shore outside it."""
    return min(river_sdf(x, y), lake_sdf(x, y))


def ring_distance(x, y):
    """How far outside the flat core a point lies (0 on its border)."""
    return max(abs(x), abs(y)) - FLAT


def smoothstep(a, b, t):
    if t <= a:
        return 0.0
    if t >= b:
        return 1.0
    t = (t - a) / (b - a)
    return t * t * (3 - 2 * t)


def make_hills(rnd):
    """Hill bumps (x, y, radius, height) around the ring. The river side (+Y) keeps only low ones
    between the river and the edge."""
    hills = []
    perimeter = 8 * HALF
    count = 34
    for i in range(count):
        s = (i + rnd.uniform(-0.3, 0.3)) / count * perimeter
        side, t = divmod(s, 2 * HALF)
        t -= HALF
        depth = rnd.uniform(55.0, 112.0)              # distance outside the core
        coord = FLAT + depth
        x, y = [(t, -coord), (coord, t), (-t, coord), (-coord, -t)][int(side)]
        if y > FLAT and water_sdf(x, y) < 70:
            # river side: a low hill between the river and the edge, if there is room
            if y < 505 or lake_sdf(x, y) < 25:
                continue
            hills.append((x, min(y, 528.0), rnd.uniform(28.0, 40.0), rnd.uniform(5.0, 11.0)))
            continue
        hills.append((x, y, rnd.uniform(70.0, 100.0), rnd.uniform(16.0, 31.0)))
    # the big ones: peaks of 34 to 39 m
    big = [h for h in hills if h[3] > 17]
    rnd.shuffle(big)
    for k, h in enumerate(big[:7]):
        hills[hills.index(h)] = (h[0], h[1], max(h[2], 90.0), 34.0 + 5.0 * k / 6)
    return hills


def height(x, y, hills, rnd):
    """Terrain height of a point of the ring."""
    d = ring_distance(x, y)
    w = water_sdf(x, y)
    if w <= 1e-9:
        return WATER
    ramp = smoothstep(0.0, 45.0, d)
    dry = smoothstep(0.0, 30.0, w)
    h = 0.0
    for hx, hy, r, hh in hills:
        q = math.hypot(x - hx, y - hy) / r
        if q < 1.0:
            h = max(h, hh * (1 - q * q) ** 2)
    base = 3.0 * smoothstep(0.0, 30.0, d)
    h = max(h, base) * ramp * dry
    h += 0.7 * smoothstep(0.0, 5.0, w) * smoothstep(0.0, 6.0, d)    # a low bank, never ground level
    if h > 2.0:
        h += rnd.uniform(-0.7, 0.7)
    return h


# --- points ------------------------------------------------------------------------------------

class Poisson:
    """Points at least `r` apart, on a hash grid."""

    def __init__(self, r):
        self.r = r
        self.cell = r
        self.grid = {}
        self.points = []

    def key(self, x, y):
        return (int(math.floor(x / self.cell)), int(math.floor(y / self.cell)))

    def free(self, x, y, r=None):
        r = r or self.r
        kx, ky = self.key(x, y)
        reach = int(math.ceil(r / self.cell))
        for i in range(kx - reach, kx + reach + 1):
            for j in range(ky - reach, ky + reach + 1):
                for px, py in self.grid.get((i, j), ()):
                    if (px - x) ** 2 + (py - y) ** 2 < r * r:
                        return False
        return True

    def add(self, x, y):
        self.grid.setdefault(self.key(x, y), []).append((x, y))
        self.points.append((x, y))


def core_border():
    pts = []
    n = int(round(2 * FLAT / CORE_STEP))
    for i in range(n):
        t = -FLAT + i * CORE_STEP
        pts += [(t, -FLAT), (FLAT, t), (-t, FLAT), (-FLAT, -t)]
    return pts


def outer_border(rnd):
    pts = []
    n = int(round(2 * HALF / EDGE_STEP))
    for i in range(n):
        t = -HALF + i * EDGE_STEP
        if i:
            t += rnd.uniform(-0.3, 0.3) * EDGE_STEP
        pts += [(t, -HALF), (HALF, t), (-t, HALF), (-HALF, -t)]
    # the river's two banks where it meets the west cut edge
    yc = river_centre(-HALF)
    pts += [(-HALF, yc - RIVER_HALF), (-HALF, yc + RIVER_HALF)]
    return pts


def shore_points(offset):
    """Points along the water's edge pushed `offset` metres outward (0: the edge itself)."""
    pts = []
    x = -HALF + (1.0 if offset else 0.0)
    while x < LAKE_CENTRE[0]:
        for s in (-1, 1):
            y = river_centre(x) + s * (RIVER_HALF + offset)
            if lake_sdf(x, y) > offset - 0.5:
                pts.append((x, y))
        x += SHORE_STEP
    n = int(2 * math.pi * (LAKE_RADIUS + offset) / SHORE_STEP)
    for i in range(n):
        a = 2 * math.pi * i / n
        r = lake_radius(a) + offset
        x, y = LAKE_CENTRE[0] + r * math.cos(a), LAKE_CENTRE[1] + r * math.sin(a)
        if river_sdf(x, y) > offset - 0.5:
            pts.append((x, y))
    return [p for p in pts if abs(p[0]) <= HALF - 2 and abs(p[1]) <= HALF - 2 and ring_distance(*p) > 3]


def all_points(rnd, hills):
    """Every 2D point of the surface, and the indices of the core's border (for the constraint)."""
    pois = Poisson(RING_SPACING)
    border = core_border()
    for p in border:
        pois.add(*p)
    for p in outer_border(rnd):
        pois.add(*p)
    for p in shore_points(0.0) + shore_points(6.0):
        if pois.free(*p, r=SHORE_STEP * 0.6):
            pois.add(*p)
    for hx, hy, _r, _h in hills:                          # every hilltop is a vertex
        if pois.free(hx, hy, r=6.0):
            pois.add(hx, hy)
    # jittered points inside the core
    added = 0
    while added < CORE_INNER:
        x, y = rnd.uniform(-FLAT + 30, FLAT - 30), rnd.uniform(-FLAT + 30, FLAT - 30)
        if pois.free(x, y, r=90.0):
            pois.add(x, y)
            added += 1
    # the ring, dart throwing
    tries = 0
    while tries < 60000:
        tries += 1
        x, y = rnd.uniform(-HALF, HALF), rnd.uniform(-HALF, HALF)
        if ring_distance(x, y) < 6.0 or abs(x) > HALF - 4 or abs(y) > HALF - 4:
            continue
        if pois.free(x, y):
            pois.add(x, y)
    return pois.points, len(border)


# --- the surface -------------------------------------------------------------------------------

def surface(rnd, hills):
    """Triangulate the points and lift them. Returns (verts3d, triangles)."""
    from mathutils import Vector
    from mathutils.geometry import delaunay_2d_cdt
    pts, nb = all_points(rnd, hills)
    # the core's border as a constrained loop; core_border() interleaves its four sides
    side = [[i for i in range(nb) if i % 4 == k] for k in range(4)]
    order = side[0] + side[1] + side[2] + side[3]
    edges = [(order[i], order[(i + 1) % nb]) for i in range(nb)]
    lifted = [0.0 if ring_distance(x, y) <= 1e-6 else height(x, y, hills, rnd) for x, y in pts]
    out_v, _e, faces, orig, _oe, _of = delaunay_2d_cdt([Vector(p) for p in pts], edges, [], 0, 1e-5)
    verts = []
    for v, src in zip(out_v, orig):
        # keep the input point's exact position and height (the triangulation may nudge it)
        if src:
            x, y = pts[src[0]]
            verts.append((x, y, lifted[src[0]]))
        else:
            verts.append((v.x, v.y, 0.0 if ring_distance(v.x, v.y) <= 1e-6 else height(v.x, v.y, hills, rnd)))
    tris = []
    for f in faces:
        a, b, c = (verts[i] for i in f)
        cross = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        tris.append(tuple(f) if cross > 0 else (f[0], f[2], f[1]))
    return verts, tris


def face_colour(pts):
    zs = [p[2] for p in pts]
    if all(abs(z) < 1e-6 for z in zs):
        return "Lime"
    if all(abs(z - WATER) < 1e-6 for z in zs):
        return "Anchor"
    if any(abs(z - WATER) < 1e-6 for z in zs) or sum(zs) / 3 < -0.3:
        return "Earth"
    (ax, ay, az), (bx, by, bz), (cx, cy, cz) = pts
    ux, uy, uz = bx - ax, by - ay, bz - az
    vx, vy, vz = cx - ax, cy - ay, cz - az
    nx, ny, nz = uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx
    slope = math.acos(max(-1.0, min(1.0, nz / math.sqrt(nx * nx + ny * ny + nz * nz))))
    return "Earth" if slope > STEEP else "Leaf"


def cut_edge(b, verts, rnd):
    """The diorama cut: Earth from the surface down to a jagged seam, Anchor below to BOTTOM."""
    def param(x, y):
        # counter-clockwise from above, starting at (-HALF, -HALF)
        if abs(y + HALF) < 1e-3:
            return x + HALF
        if abs(x - HALF) < 1e-3:
            return 2 * HALF + y + HALF
        if abs(y - HALF) < 1e-3:
            return 4 * HALF + HALF - x
        return 6 * HALF + HALF - y

    ring = sorted({(round(v[0], 4), round(v[1], 4)): v for v in verts
                   if abs(abs(v[0]) - HALF) < 1e-3 or abs(abs(v[1]) - HALF) < 1e-3}.values(),
                  key=lambda v: param(v[0], v[1]))
    seams = []
    for i, v in enumerate(ring):
        zig = 9.0 + 4.0 * math.sin(i * 0.37) + (6.0 if i % 3 == 0 else 0.0) * rnd.uniform(0.3, 1.0)
        seams.append(min(v[2] - 2.0, -zig))
    for i in range(len(ring)):
        a, c = ring[i], ring[(i + 1) % len(ring)]
        sa, sc = seams[i], seams[(i + 1) % len(ring)]
        b.face([(a[0], a[1], sa), (c[0], c[1], sc), c, a], "Earth")
        b.face([(a[0], a[1], BOTTOM), (c[0], c[1], BOTTOM), (c[0], c[1], sc), (a[0], a[1], sa)], "Anchor")
    b.face([(-HALF, -HALF, BOTTOM), (-HALF, HALF, BOTTOM), (HALF, HALF, BOTTOM), (HALF, -HALF, BOTTOM)], "Anchor")


# --- trees and lily pads -----------------------------------------------------------------------

def ground_at(bvh, x, y):
    from mathutils import Vector
    hit = bvh.ray_cast(Vector((x, y, 200.0)), Vector((0, 0, -1)))
    if hit[0] is None:
        return None, None
    return hit[0].z, hit[1]


def round_tree(b, x, y, z, size, rnd):
    trunk = 3.6 * size
    b.cyl((x, y), 0.55 * size, z - 1.0, z + trunk, "Earth", segments=4, radius_top=0.3 * size,
          rotation=rnd.uniform(0, math.pi), skip=("top", "bottom"))
    crown = rnd.choice(["Leaf", "Leaf", "Lime"])
    r = 3.4 * size
    b.blob((x, y, z + trunk + r * 0.7), r, crown, subdivisions=1, jitter=0.18, seed=rnd.randrange(1 << 30),
           scale=(1, 1, 0.9))
    if rnd.random() < 0.6:
        a = rnd.uniform(0, 2 * math.pi)
        b.blob((x + 1.6 * size * math.cos(a), y + 1.6 * size * math.sin(a), z + trunk + r * 0.35), r * 0.7,
               crown, subdivisions=1, jitter=0.2, seed=rnd.randrange(1 << 30))
    return z + trunk + r * 1.7


def cypress(b, x, y, z, tall, rnd):
    b.cyl((x, y), 0.4, z - 1.0, z + 1.6, "Earth", segments=4, rotation=rnd.uniform(0, math.pi),
          skip=("top", "bottom"))
    b.cyl((x, y), tall * 0.2, z + 1.2, z + tall, "Leaf", segments=6, radius_top=0.0,
          rotation=rnd.uniform(0, math.pi))
    return z + tall


def place_trees(b, bvh, hills, rnd):
    """TREES trees in groves on the ring, off the water and the steepest slopes. Returns the top."""
    top = 0.0
    placed = []
    peak = max(hills, key=lambda h: h[3])
    z, _n = ground_at(bvh, peak[0], peak[1])
    top = max(top, cypress(b, peak[0], peak[1], z, min(11.0, TREE_TOP - z), rnd))
    placed.append((peak[0], peak[1]))
    groves = []
    while len(groves) < 16:
        x, y = rnd.uniform(-HALF + 15, HALF - 15), rnd.uniform(-HALF + 15, HALF - 15)
        if ring_distance(x, y) > 25 and water_sdf(x, y) > 15:
            groves.append((x, y))
    tries = 0
    while len(placed) < TREES and tries < 20000:
        tries += 1
        gx, gy = groves[tries % len(groves)]
        x, y = gx + rnd.gauss(0, 22), gy + rnd.gauss(0, 22)
        if ring_distance(x, y) < 14 or abs(x) > HALF - 6 or abs(y) > HALF - 6 or water_sdf(x, y) < 9:
            continue
        if any((x - px) ** 2 + (y - py) ** 2 < 8.0 ** 2 for px, py in placed):
            continue
        z, normal = ground_at(bvh, x, y)
        if z is None or normal.z < math.cos(math.radians(32)):
            continue
        if rnd.random() < 0.35 or z > 22:
            top = max(top, cypress(b, x, y, z, min(rnd.uniform(8.0, 10.5), TREE_TOP - 1.0 - z), rnd))
        else:
            top = max(top, round_tree(b, x, y, z, rnd.uniform(0.9, 1.25), rnd))
        placed.append((x, y))
    return len(placed), top


def lily_pads(b, rnd):
    count = 0
    tries = 0
    pads = []
    while count < LILY_PADS and tries < 20000:
        tries += 1
        if rnd.random() < 0.5:
            a, rr = rnd.uniform(0, 2 * math.pi), rnd.uniform(0, LAKE_RADIUS - 8)
            x, y = LAKE_CENTRE[0] + rr * math.cos(a), LAKE_CENTRE[1] + rr * math.sin(a)
        else:
            x = rnd.uniform(-HALF + 10, LAKE_CENTRE[0])
            y = river_centre(x) + rnd.choice((-1, 1)) * rnd.uniform(8, 16)
        r = rnd.uniform(2.5, 4.2)
        if water_sdf(x, y) > -(r + 1.5) or ring_distance(x, y) < 10:
            continue
        if any((x - px) ** 2 + (y - py) ** 2 < (r + pr + 1.0) ** 2 for px, py, pr in pads):
            continue
        pads.append((x, y, r))
        notch = rnd.uniform(0, 2 * math.pi)
        pts = [(x, y, WATER + 0.06)]
        for k in range(8):
            ang = notch + 0.35 + (2 * math.pi - 0.7) * k / 7
            pts.append((x + r * math.cos(ang), y + r * math.sin(ang), WATER + 0.06))
        b.face(pts, "Lime")
        count += 1
    return count


# --- the model ---------------------------------------------------------------------------------

def terrain_world():
    import bmesh
    from mathutils.bvhtree import BVHTree
    rnd = random.Random(SEED)
    hills = make_hills(rnd)
    verts, tris = surface(rnd, hills)

    b = build.Builder()
    tmp = bmesh.new()
    tv = [tmp.verts.new(v) for v in verts]
    for t in tris:
        pts = [verts[i] for i in t]
        b.face(pts, face_colour(pts))
        tmp.faces.new([tv[i] for i in t])
    tmp.normal_update()
    bvh = BVHTree.FromBMesh(tmp)
    cut_edge(b, verts, rnd)
    trees, top = place_trees(b, bvh, hills, rnd)
    pads = lily_pads(b, rnd)
    tmp.free()
    obj = b.finish(NAME)
    obj["trees"] = trees
    obj["lily_pads"] = pads
    obj["tree_top"] = top
    return obj


def build_all():
    build.clear_scene()
    obj = terrain_world()
    report = build.publish(obj, CATEGORY)
    report += f", {obj['trees']} trees, {obj['lily_pads']} lily pads, water {WATER} m"
    print(report)
    return [report]


if __name__ == "__main__":
    build_all()
