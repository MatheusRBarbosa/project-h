# Art style and model conventions

For the blender-agent. The mood (low poly, cozy, solarpunk) is the user's decision. The numbers below are starting defaults chosen at setup so models are consistent from the first one; revise them here when the user decides otherwise.

## Mood

Low poly, cozy, solarpunk: nature and technology living together. Greenery on and around buildings, solar and wind, soft rounded shapes over hard industrial ones, warm daylight.

## Geometry

- Flat shading. Faceted surfaces are the look, so no smoothing and no subdivision at export.
- Readable silhouette from a city-builder camera distance. Skip detail that disappears at that distance.
- Triangle budgets (defaults): small prop up to 300, tree or vegetation up to 500, building up to 1,500, landmark up to 3,000.
- No n-gons in the export, no loose vertices, no interior faces, normals facing out.

## Scale and orientation

- 1 Blender unit = 1 metre = 1 Godot unit.
- Origin at the centre of the base, on the ground plane, so a model placed at `y = 0` sits on the ground.
- Front of the model faces Blender −Y, which becomes Godot +Z after glTF export.
- Apply rotation and scale before export.

## Colour

- One shared palette material sampled from a small palette texture, instead of one material per colour.
- No image textures beyond the palette unless a spec asks for them.
- Palette direction: leafy greens, warm off-whites, terracotta, sky blue, sun yellow as accent. Avoid pure black and saturated neon.

## Files and names

- Source: `assets-src/<category>/<name>.blend`
- Export: `game/assets/models/<category>/<name>.glb` (glTF binary, +Y up, apply modifiers, no cameras or lights)
- Names in `snake_case`, category first for variants: `building_house_small`, `tree_oak_a`, `prop_bench`.
- One asset per file. Variants get a letter suffix (`_a`, `_b`).
