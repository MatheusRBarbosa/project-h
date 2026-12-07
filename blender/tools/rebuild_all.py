"""Regenerate the palette and re-export every model from its script.

Rebuilds blender/palette/palette.png and palette.blend, then runs build_all() of every model
script blender/<category>/*.py (every folder but tools, palette, art-direction and briefs), which
saves blender/<category>/<name>.blend and exports game/assets/models/<category>/<name>.glb.

Headless, from the repository root:
    /path/to/blender -b --factory-startup -P blender/tools/rebuild_all.py
    /path/to/blender -b --factory-startup -P blender/tools/rebuild_all.py -- streets   (only these categories)

Then import in Godot:
    ./game/tools/godot.sh --headless --path game --import
"""

import runpy
import sys
from pathlib import Path

TOOLS = Path(__file__).resolve().parent
BLENDER = TOOLS.parent
SKIP = {"tools", "palette", "art-direction", "briefs"}

sys.path.insert(0, str(TOOLS))
import palette  # noqa: E402


def scripts(only=None):
    found = []
    for folder in sorted(p for p in BLENDER.iterdir() if p.is_dir() and p.name not in SKIP):
        if only and folder.name not in only:
            continue
        found += sorted(folder.glob("*.py"))
    return found


def main(only=None):
    print("palette:", palette.write_blend())
    report = []
    for script in scripts(only):
        module = runpy.run_path(str(script), run_name="__rebuild__")
        if "build_all" not in module:
            print(f"skip {script.relative_to(BLENDER)}: no build_all()")
            continue
        print(f"== {script.relative_to(BLENDER)}")
        report += module["build_all"]() or []
    print(f"rebuilt {len(report)} models")
    return report


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    main(set(argv) or None)
