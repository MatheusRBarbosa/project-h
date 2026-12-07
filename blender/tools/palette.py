"""Project H palette: the colour list, the palette texture and the shared materials.

The palette (Art style and model conventions, D-136, D-146, D-148, D-150, D-151, D-154):
a 64 x 64 px texture of 4 x 4 swatches of 16 px, read left to right, top to bottom.

    Row 1: Anchor, Leaf,   Earth, Lime
    Row 2: Cream,  Coral,  Ink,   Glass
    Row 3: Sky,    Indigo, Plum,  Amber
    Row 4: Sun,    Red,    Aqua,  Rose

Files:
    blender/palette/palette.png    the texture (write_png() rebuilds it from COLOURS)
    blender/palette/palette.blend  the shared materials `palette` and `glass` (write_blend())

Every model samples the texture through the material `palette`: each face's UVs sit on the
centre of one swatch, so the face takes that flat colour. `glass` is the same image with
alpha 0.45, blended, used only where something must show through.

Use inside Blender:
    paint(obj, "Cream")             every face of obj Cream
    paint(obj, "Anchor", faces=[0]) only face 0

write_png() runs outside Blender too (plain Python, no bpy needed):
    python3 blender/tools/palette.py
"""

import struct
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]          # repository root
PALETTE_DIR = ROOT / "blender" / "palette"
PALETTE_PNG = PALETTE_DIR / "palette.png"
PALETTE_BLEND = PALETTE_DIR / "palette.blend"

# Order is the swatch order: index i is row i // 4, column i % 4, from the top left.
COLOURS = {
    "Anchor": "#2E5B5E",
    "Leaf":   "#4E8C57",
    "Earth":  "#B07D5F",
    "Lime":   "#B4C97A",
    "Cream":  "#F0E5CB",
    "Coral":  "#E0715A",
    "Ink":    "#20292B",
    "Glass":  "#9CC7B8",
    "Sky":    "#5BA4D4",
    "Indigo": "#4A63A6",
    "Plum":   "#8A6BB0",
    "Amber":  "#E8923F",
    "Sun":    "#F2C94C",
    "Red":    "#D94B45",
    "Aqua":   "#3FB6C0",
    "Rose":   "#E68AA0",
}

GRID = 4                 # swatches per row and per column
SWATCH = 16              # pixels per swatch side
SIZE = GRID * SWATCH     # 64 px

MATERIAL = "palette"
GLASS_MATERIAL = "glass"
GLASS_ALPHA = 0.45
ROUGHNESS = 0.9
SPECULAR = 0.1
UV_MAP = "UVMap"


def rgb8(name):
    """The colour as three 0-255 integers (sRGB)."""
    h = COLOURS[name].lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def uv(name):
    """UV coordinates (u, v) of the centre of the colour's swatch (v counted from the bottom)."""
    index = list(COLOURS).index(name)
    row, col = divmod(index, GRID)
    return ((col + 0.5) / GRID, 1.0 - (row + 0.5) / GRID)


# --- the texture ------------------------------------------------------------------------------

def write_png(path=PALETTE_PNG):
    """Rebuild the palette texture from COLOURS: an 8-bit RGB PNG, SIZE x SIZE px."""
    names = list(COLOURS)
    rows = []
    for y in range(SIZE):
        line = bytearray([0])                       # filter type 0 for this scanline
        for x in range(SIZE):
            line += bytes(rgb8(names[(y // SWATCH) * GRID + x // SWATCH]))
        rows.append(bytes(line))

    def chunk(kind, data):
        body = kind + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", struct.pack(">IIBBBBB", SIZE, SIZE, 8, 2, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(b"".join(rows), 9))
    png += chunk(b"IEND", b"")
    path = Path(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(png)
    return path


# --- the materials (Blender only) ---------------------------------------------------------------

def _image():
    import bpy
    for image in bpy.data.images:
        if Path(bpy.path.abspath(image.filepath)).resolve() == PALETTE_PNG.resolve():
            image.reload()
            return image
    if not PALETTE_PNG.exists():
        write_png()
    image = bpy.data.images.load(str(PALETTE_PNG))
    image.name = "palette.png"
    return image


def _build_material(name, alpha):
    import bpy
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    tex = nodes.new("ShaderNodeTexImage")
    out.location, bsdf.location, tex.location = (300, 0), (0, 0), (-350, 0)
    tex.image = _image()
    tex.interpolation = "Closest"
    links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    bsdf.inputs["Roughness"].default_value = ROUGHNESS
    bsdf.inputs["Specular IOR Level"].default_value = SPECULAR
    bsdf.inputs["Alpha"].default_value = alpha
    if alpha < 1.0:
        mat.surface_render_method = "BLENDED"
        mat.use_backface_culling = False
    else:
        mat.surface_render_method = "DITHERED"
        mat.use_backface_culling = True      # single-sided in the glTF: normals face out
    mat.diffuse_color = (*[c / 255 for c in rgb8("Glass" if alpha < 1 else "Cream")], alpha)
    return mat


def materials():
    """The shared materials (palette, glass) in the open file: reused if there, else appended
    from palette.blend, else built from scratch."""
    import bpy
    have = {m.name for m in bpy.data.materials}
    if MATERIAL not in have and PALETTE_BLEND.exists():
        with bpy.data.libraries.load(str(PALETTE_BLEND), link=False) as (src, dst):
            dst.materials = [m for m in src.materials if m in (MATERIAL, GLASS_MATERIAL)]
    pal = bpy.data.materials.get(MATERIAL) or _build_material(MATERIAL, 1.0)
    glass = bpy.data.materials.get(GLASS_MATERIAL) or _build_material(GLASS_MATERIAL, GLASS_ALPHA)
    return pal, glass


def write_blend(path=PALETTE_BLEND):
    """Rebuild palette.png and palette.blend (the materials `palette` and `glass`)."""
    import bpy
    write_png()
    pal = _build_material(MATERIAL, 1.0)
    glass = _build_material(GLASS_MATERIAL, GLASS_ALPHA)
    bpy.data.libraries.write(str(path), {pal, glass}, fake_user=True, path_remap="RELATIVE_ALL")
    return path


def paint(obj, colour, faces=None):
    """Point the UVs of `faces` (indices; default every face) of a mesh object at a swatch and
    give them the shared material (`glass` for "Glass", `palette` otherwise)."""
    pal, glass = materials()
    mesh = obj.data
    mat = glass if colour == "Glass" else pal
    if mat.name not in [m.name for m in mesh.materials if m]:
        mesh.materials.append(mat)
    slot = [m.name if m else None for m in mesh.materials].index(mat.name)
    layer = mesh.uv_layers.get(UV_MAP) or mesh.uv_layers.new(name=UV_MAP)
    for other in [l for l in mesh.uv_layers if l.name != UV_MAP]:
        mesh.uv_layers.remove(other)
    u, v = uv(colour)
    for index in (range(len(mesh.polygons)) if faces is None else faces):
        poly = mesh.polygons[index]
        poly.material_index = slot
        for li in poly.loop_indices:
            layer.data[li].uv = (u, v)


if __name__ == "__main__":
    print(write_png())
