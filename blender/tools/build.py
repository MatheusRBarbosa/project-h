"""Builder for Project H models: painted primitives merged into one flat-shaded mesh.

Every primitive takes a palette colour name (palette.COLOURS) or a dict of colours per part
(box: "top", "bottom", "side"; prism and cyl: "top", "bottom", "side"). Coordinates are Blender
metres, Z up, the front of a model toward -Y. The finished object has the shared materials
(`palette`, plus `glass` if a Glass face exists), one UV map (UVMap, exported as TEXCOORD_0) with
each face on the centre of its swatch, and flat shading.

    from build import Builder, clear_scene, export_glb, save_blend
    b = Builder()
    b.box((-1, -1, 0), (1, 1, 2), {"top": "Anchor", "side": "Cream"})
    obj = b.finish("my_model")

A model script (blender/<category>/<name>.py) defines build_all(), which builds each model,
saves blender/<category>/<name>.blend and exports game/assets/models/<category>/<name>.glb,
and calls it under `if __name__ == "__main__":` so it runs headless:

    blender -b -P blender/streets/streets.py
"""

import math
import random
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import palette  # noqa: E402

ROOT = palette.ROOT
BLEND_DIR = ROOT / "blender"
MODELS_DIR = ROOT / "game" / "assets" / "models"
KEEP_COLLECTION = "_preview"   # preview_stage.py's rig: never cleared, never exported


def _parts(colour, keys):
    if isinstance(colour, str):
        return {k: colour for k in keys}
    out = {}
    for k in keys:
        out[k] = colour.get(k) or colour.get("side") or colour.get("all")
    return out


class Builder:
    """Collects painted faces and turns them into one mesh object."""

    def __init__(self):
        import bmesh
        self.bm = bmesh.new()
        self.colours = []          # colour name per face, in creation order

    # -- low level ------------------------------------------------------------------------------

    def face(self, points, colour):
        """One face from points (counter-clockwise seen from outside)."""
        verts = [self.bm.verts.new(p) for p in points]
        f = self.bm.faces.new(verts)
        self.colours.append(colour)
        return f

    # -- primitives -----------------------------------------------------------------------------

    def box(self, lo, hi, colour, skip=()):
        """Axis-aligned box from corner lo to corner hi. `skip` may list faces to leave out
        ("top", "bottom", "-x", "+x", "-y", "+y")."""
        c = _parts(colour, ("top", "bottom", "side"))
        x0, y0, z0 = lo
        x1, y1, z1 = hi
        quads = {
            "top":    ([(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], c["top"]),
            "bottom": ([(x0, y0, z0), (x0, y1, z0), (x1, y1, z0), (x1, y0, z0)], c["bottom"]),
            "-y":     ([(x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)], c["side"]),
            "+y":     ([(x1, y1, z0), (x0, y1, z0), (x0, y1, z1), (x1, y1, z1)], c["side"]),
            "-x":     ([(x0, y1, z0), (x0, y0, z0), (x0, y0, z1), (x0, y1, z1)], c["side"]),
            "+x":     ([(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)], c["side"]),
        }
        for key, (pts, col) in quads.items():
            if key not in skip:
                self.face(pts, col)

    def prism(self, points, z0, z1, colour, skip=()):
        """A polygon (x, y points, counter-clockwise from above) extruded from z0 to z1."""
        c = _parts(colour, ("top", "bottom", "side"))
        n = len(points)
        if "top" not in skip:
            self.face([(x, y, z1) for x, y in points], c["top"])
        if "bottom" not in skip:
            self.face([(x, y, z0) for x, y in reversed(points)], c["bottom"])
        if "side" not in skip:
            for i in range(n):
                (ax, ay), (bx, by) = points[i], points[(i + 1) % n]
                self.face([(ax, ay, z0), (bx, by, z0), (bx, by, z1), (ax, ay, z1)], c["side"])

    def cyl(self, centre, radius, z0, z1, colour, segments=8, radius_top=None, rotation=0.0, skip=()):
        """A faceted cylinder (or cone frustum with radius_top) standing on z0."""
        cx, cy = centre
        rt = radius if radius_top is None else radius_top
        c = _parts(colour, ("top", "bottom", "side"))
        ang = [rotation + 2 * math.pi * i / segments for i in range(segments)]
        bottom = [(cx + radius * math.cos(a), cy + radius * math.sin(a), z0) for a in ang]
        if rt <= 1e-6:
            tip = (cx, cy, z1)
            for i in range(segments):
                self.face([bottom[i], bottom[(i + 1) % segments], tip], c["side"])
        else:
            top = [(cx + rt * math.cos(a), cy + rt * math.sin(a), z1) for a in ang]
            for i in range(segments):
                j = (i + 1) % segments
                self.face([bottom[i], bottom[j], top[j], top[i]], c["side"])
            if "top" not in skip:
                self.face(top, c["top"])
        if "bottom" not in skip:
            self.face(list(reversed(bottom)), c["bottom"])

    def blob(self, centre, radius, colour, subdivisions=1, jitter=0.15, seed=0, scale=(1, 1, 1)):
        """A faceted, jittered icosphere lump (tree crowns, bushes)."""
        import bmesh
        rnd = random.Random(seed)
        tmp = bmesh.new()
        bmesh.ops.create_icosphere(tmp, subdivisions=subdivisions, radius=radius)
        moved = {}
        for v in tmp.verts:
            k = 1.0 + rnd.uniform(-jitter, jitter)
            moved[v.index] = (centre[0] + v.co.x * k * scale[0],
                              centre[1] + v.co.y * k * scale[1],
                              centre[2] + v.co.z * k * scale[2])
        for f in tmp.faces:
            self.face([moved[v.index] for v in f.verts], colour)
        tmp.free()

    # -- result ---------------------------------------------------------------------------------

    def finish(self, name, collection=None):
        """Make the mesh object `name` (replacing one of that name) and return it."""
        import bpy
        pal, glass = palette.materials()
        old = bpy.data.objects.get(name)
        if old is not None:
            bpy.data.objects.remove(old, do_unlink=True)
        mesh = bpy.data.meshes.get(name)
        if mesh is not None:
            bpy.data.meshes.remove(mesh)
        mesh = bpy.data.meshes.new(name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        mesh.materials.append(pal)
        if "Glass" in self.colours:
            mesh.materials.append(glass)
        layer = mesh.uv_layers.new(name=palette.UV_MAP)
        for poly, colour in zip(mesh.polygons, self.colours):
            poly.material_index = 1 if colour == "Glass" else 0
            poly.use_smooth = False
            u, v = palette.uv(colour)
            for li in poly.loop_indices:
                layer.data[li].uv = (u, v)
        mesh.update()
        obj = bpy.data.objects.new(name, mesh)
        (collection or bpy.context.scene.collection).objects.link(obj)
        return obj


# --- scene and files ---------------------------------------------------------------------------

def clear_scene():
    """Remove every object except the preview rig, and orphan meshes."""
    import bpy
    keep = bpy.data.collections.get(KEEP_COLLECTION)
    kept = set(keep.all_objects) if keep else set()
    for obj in list(bpy.data.objects):
        if obj not in kept:
            bpy.data.objects.remove(obj, do_unlink=True)
    for mesh in list(bpy.data.meshes):
        if mesh.users == 0:
            bpy.data.meshes.remove(mesh)


def triangles(obj):
    """Triangle count of a mesh object, as exported."""
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)


def dimensions(obj):
    """(width X, depth Y, height Z) of the object's world bounding box, and its min/max corners."""
    from mathutils import Vector
    pts = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return hi - lo, lo, hi


def save_blend(objects, path):
    """Save a copy of the session as a .blend holding `objects` in its scene: every other object
    is unlinked for the save (the preview rig included) and put back afterwards. Paths relative.
    The open file keeps its own name."""
    import bpy
    path = Path(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    keep = set(objects)
    hidden_objects = [o for o in scene.collection.objects if o not in keep]
    hidden_collections = list(scene.collection.children)
    for o in hidden_objects:
        scene.collection.objects.unlink(o)
    for c in hidden_collections:
        scene.collection.children.unlink(c)
    try:
        for o in objects:
            if o.name not in scene.collection.objects:
                scene.collection.objects.link(o)
        bpy.ops.wm.save_as_mainfile(filepath=str(path), copy=True, relative_remap=True, compress=True)
    finally:
        for c in hidden_collections:
            scene.collection.children.link(c)
        for o in hidden_objects:
            scene.collection.objects.link(o)
    return path


def export_glb(objects, path, animations=False):
    """Export `objects` to a .glb with the conventions' settings: glTF binary, +Y up, modifiers
    applied, no cameras or lights, the palette texture embedded, TEXCOORD_0 only.
    With animations=True each action of the objects is exported as one glTF animation named
    after the action (name it "Scene" for the game), over the scene's frame range, sampled every
    frame, not slid to zero (frame 1 at 1/fps s)."""
    import bpy
    path = Path(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    for obj in bpy.context.view_layer.objects:
        obj.select_set(False)
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.gltf(
        filepath=str(path),
        export_format="GLB",
        use_selection=True,
        export_yup=True,
        export_apply=True,
        export_cameras=False,
        export_lights=False,
        export_materials="EXPORT",
        export_image_format="AUTO",
        export_texcoords=True,
        export_normals=True,
        export_tangents=False,
        export_vertex_color="NONE",
        export_attributes=False,
        export_extras=False,
        export_animations=animations,
        **({"export_animation_mode": "ACTIONS", "export_frame_range": True,
            "export_force_sampling": True, "export_anim_slide_to_zero": False}
           if animations else {}),
        export_skins=False,
        export_morph=False,
    )
    return path


def publish(obj, category):
    """Save blender/<category>/<name>.blend and export game/assets/models/<category>/<name>.glb.
    Returns a one-line report."""
    blend = save_blend([obj], BLEND_DIR / category / f"{obj.name}.blend")
    glb = export_glb([obj], MODELS_DIR / category / f"{obj.name}.glb")
    size, lo, hi = dimensions(obj)
    return (f"{obj.name}: {size.x:.3f} x {size.y:.3f} x {size.z:.3f} m "
            f"(z {lo.z:.3f}..{hi.z:.3f}), {triangles(obj)} tris -> "
            f"{blend.relative_to(ROOT)}, {glb.relative_to(ROOT)}")
