"""The clear-midday preview rig every model is judged under (blender-agent art direction).

    build_stage()          create (or rebuild) the rig in the collection `_preview`
    frame(objects)         aim the orthographic camera at objects and fit them
    render(path)           render the camera view to a PNG

The rig: EEVEE, Khronos PBR Neutral, look None, exposure -0.05, Fast GI on; key sun 3.3,
colour (1.00, 0.98, 0.95), angle 6 deg, elevation 66 deg, from the camera's front-left; fill sun
0.9, #BCD3EE, no shadows, from the camera's right; world ambient #C6DAF0 x 1.15; a sky-blue
gradient backdrop (#E4F3FC glow at the centre and bottom, through #A9D4F4, to #3F8FD6 at the top
corners) on an emission plane parented to the camera, invisible to shadow, diffuse and glossy
rays; an orthographic camera at azimuth 45 deg, elevation 33 deg (looking at the model's front,
-Y, and its right side, +X).

Everything it creates lives in `_preview`, which build.py never clears and never exports.
In-game lighting is set separately by the game agent.
"""

import math
from pathlib import Path

COLLECTION = "_preview"
AZIMUTH = 45.0          # degrees from the model's front (-Y) toward its right (+X)
ELEVATION = 33.0
KEY_ELEVATION = 66.0
KEY_FROM = -60.0        # key sun azimuth relative to the camera: ahead and to its left
FILL_FROM = 90.0        # fill sun: from the camera's right


def _srgb(hexcode):
    h = hexcode.lstrip("#")
    out = []
    for i in (0, 2, 4):
        c = int(h[i:i + 2], 16) / 255
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return (*out, 1.0)


def _collection():
    import bpy
    coll = bpy.data.collections.get(COLLECTION)
    if coll is None:
        coll = bpy.data.collections.new(COLLECTION)
    if coll.name not in bpy.context.scene.collection.children:
        bpy.context.scene.collection.children.link(coll)
    for obj in list(coll.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    return coll


def _direction(azimuth_deg, elevation_deg):
    """Unit vector from the target toward a point at this azimuth (0 = -Y, 90 = +X) and elevation."""
    from mathutils import Vector
    a, e = math.radians(azimuth_deg), math.radians(elevation_deg)
    return Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))


def _sun(coll, name, strength, colour, direction, angle_deg, shadow):
    import bpy
    data = bpy.data.lights.new(name, "SUN")
    data.energy = strength
    data.color = colour[:3]
    data.angle = math.radians(angle_deg)
    data.use_shadow = shadow
    obj = bpy.data.objects.new(name, data)
    coll.objects.link(obj)
    # A sun shines along its local -Z: point -Z away from `direction` (toward the scene).
    obj.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
    return obj


def _backdrop(coll, camera):
    import bpy
    mesh = bpy.data.meshes.new("_preview_backdrop")
    s = 1.0
    mesh.from_pydata([(-s, -s, 0), (s, -s, 0), (s, s, 0), (-s, s, 0)], [], [(0, 1, 2, 3)])
    mesh.uv_layers.new(name="UVMap")
    for loop, uv in zip(mesh.uv_layers[0].data, [(0, 0), (1, 0), (1, 1), (0, 1)]):
        loop.uv = uv
    obj = bpy.data.objects.new("_preview_backdrop", mesh)
    coll.objects.link(obj)
    obj.parent = camera
    obj.visible_shadow = False
    obj.visible_diffuse = False
    obj.visible_glossy = False

    mat = bpy.data.materials.new("_preview_backdrop")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    emit = nt.nodes.new("ShaderNodeEmission")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    length = nt.nodes.new("ShaderNodeVectorMath")
    length.operation = "LENGTH"
    scale = nt.nodes.new("ShaderNodeVectorMath")
    scale.operation = "MULTIPLY"
    scale.inputs[1].default_value = (1.0, 1.25, 0.0)
    shift = nt.nodes.new("ShaderNodeVectorMath")
    shift.operation = "SUBTRACT"
    shift.inputs[1].default_value = (0.5, 0.3, 0.0)      # glow centre: middle, a bit low
    uvn = nt.nodes.new("ShaderNodeTexCoord")
    nt.links.new(uvn.outputs["UV"], shift.inputs[0])
    nt.links.new(shift.outputs["Vector"], scale.inputs[0])
    nt.links.new(scale.outputs["Vector"], length.inputs[0])
    nt.links.new(length.outputs["Value"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], emit.inputs["Color"])
    nt.links.new(emit.outputs["Emission"], out.inputs["Surface"])
    els = ramp.color_ramp.elements
    els[0].position, els[0].color = 0.15, _srgb("#E4F3FC")
    els[1].position, els[1].color = 0.85, _srgb("#3F8FD6")
    mid = els.new(0.45)
    mid.color = _srgb("#A9D4F4")
    emit.inputs["Strength"].default_value = 1.0
    mesh.materials.append(mat)
    return obj


def build_stage():
    """Create the preview rig and render settings; returns the camera."""
    import bpy
    scene = bpy.context.scene
    coll = _collection()

    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        scene.render.engine = "BLENDER_EEVEE"
    scene.view_settings.view_transform = "Khronos PBR Neutral"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = -0.05
    scene.view_settings.gamma = 1.0
    scene.eevee.use_fast_gi = True
    scene.eevee.use_shadows = True
    scene.render.film_transparent = False

    world = scene.world or bpy.data.worlds.new("World")
    scene.world = world
    world.use_nodes = True
    bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs["Color"].default_value = _srgb("#C6DAF0")
    bg.inputs["Strength"].default_value = 1.15

    cam_data = bpy.data.cameras.new("_preview_camera")
    cam_data.type = "ORTHO"
    cam_data.clip_start = 0.01
    cam_data.clip_end = 1000
    camera = bpy.data.objects.new("_preview_camera", cam_data)
    coll.objects.link(camera)
    scene.camera = camera

    _sun(coll, "_preview_key", 3.3, (1.00, 0.98, 0.95), _direction(AZIMUTH + KEY_FROM, KEY_ELEVATION), 6.0, True)
    _sun(coll, "_preview_fill", 0.9, _srgb("#BCD3EE"), _direction(AZIMUTH + FILL_FROM, 30.0), 6.0, False)
    _backdrop(coll, camera)
    frame([o for o in scene.objects if o.type == "MESH" and o.name not in coll.objects])
    return camera


def frame(objects, margin=1.15, resolution=(1280, 960)):
    """Aim the preview camera at the world bounding box of `objects` and fit them."""
    import bpy
    from mathutils import Vector
    scene = bpy.context.scene
    camera = bpy.data.objects.get("_preview_camera") or build_stage()
    scene.render.resolution_x, scene.render.resolution_y = resolution
    pts = []
    for obj in objects:
        pts += [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    if not pts:
        pts = [Vector((-1, -1, 0)), Vector((1, 1, 2))]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    centre = (lo + hi) / 2
    radius = max((hi - lo).length / 2, 0.5)
    direction = _direction(AZIMUTH, ELEVATION)
    camera.location = centre + direction * (radius * 4 + 10)
    camera.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
    bpy.context.view_layer.update()
    # Fit: project the box corners on the camera plane.
    inv = camera.matrix_world.inverted()
    corners = [Vector((x, y, z)) for x in (lo.x, hi.x) for y in (lo.y, hi.y) for z in (lo.z, hi.z)]
    local = [inv @ c for c in corners]
    w = max(p.x for p in local) - min(p.x for p in local)
    h = max(p.y for p in local) - min(p.y for p in local)
    aspect = resolution[0] / resolution[1]
    camera.data.ortho_scale = max(w, h * aspect) * margin
    camera.data.clip_end = radius * 10 + 50
    backdrop = bpy.data.objects.get("_preview_backdrop")
    if backdrop is not None:
        d = camera.data.clip_end * 0.9
        size = camera.data.ortho_scale * 0.5
        backdrop.location = (0, 0, -d)
        backdrop.rotation_euler = (0, 0, 0)
        backdrop.scale = (size * 1.05, size * 1.05 / aspect, 1)
    return camera


def render(path):
    """Render the preview camera to `path` (PNG)."""
    import bpy
    scene = bpy.context.scene
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = str(Path(path))
    bpy.ops.render.render(write_still=True)
    return path


if __name__ == "__main__":
    build_stage()
