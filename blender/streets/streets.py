"""Street pieces (3D 09, 3D 10; D-138; spec 062): street_segment and street_crossing.

The game lays one segment on every 20 m joint of a street line and one crossing on every corner
where segments meet (Streets and avenues). Both pieces are flat slabs with their bottom at 0 and
their origin at the centre of the base.

street_segment (20 m along X, 7 m across Y):
    Anchor asphalt 5 m wide, top 0.020 m
    on each side a 1 m Cream sidewalk: a curb line 0.15 m wide at the asphalt edge, top 0.026 m,
        and the walk, top 0.024 m
    a dashed Cream centre line, top 0.022 m: dashes 1.25 m long, 0.15 m wide, repeating every
        2.5 m and starting 0.625 m in from each end, so segments laid end to end keep the rhythm
street_crossing (7 x 7 m):
    Anchor asphalt, top 0.029 m: covers the 3.5 m of each segment end that runs under it, 3 mm
        above the segment's curbs (0.026 m) so nothing flickers (spec 062 "Assets needed")
    four Cream sidewalk corners, 1 x 1 m, top 0.033 m
    zebra crossings on all four sides: 5 Cream stripes 0.5 m wide each, 1.1 m long, top 0.033 m
Every box starts at z = 0, so no face above the ground lies lower than the asphalt top.

Run headless:  blender -b -P blender/streets/streets.py
"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
import importlib  # noqa: E402
import palette  # noqa: E402
import build  # noqa: E402
importlib.reload(palette)
importlib.reload(build)

CATEGORY = "streets"

LENGTH = 20.0          # segment length (one grid joint)
WIDTH = 7.0            # street width (CityLayout.StreetWidth)
ASPHALT = 5.0          # asphalt width
CURB = 0.15            # curb line width, at the asphalt edge

SEG_ASPHALT_TOP = 0.020
SEG_DASH_TOP = 0.022
SEG_WALK_TOP = 0.024
SEG_CURB_TOP = 0.026

DASH_LENGTH = 1.25
DASH_PERIOD = 2.5
DASH_WIDTH = 0.15

CROSS_ASPHALT_TOP = 0.029
CROSS_TOP = 0.033      # sidewalk corners and zebra stripes

ZEBRA_STRIPES = 5
ZEBRA_WIDTH = 0.5
ZEBRA_PITCH = 1.0      # stripe centre to centre
ZEBRA_FROM = 2.3       # distance from the crossing centre where a stripe starts
ZEBRA_TO = 3.4         # ... and ends (0.1 m of asphalt left at the crossing's edge)


def street_segment():
    b = build.Builder()
    half_l, half_w, half_a = LENGTH / 2, WIDTH / 2, ASPHALT / 2
    b.box((-half_l, -half_a, 0), (half_l, half_a, SEG_ASPHALT_TOP), "Anchor")
    for s in (-1, 1):
        curb = sorted((s * half_a, s * (half_a + CURB)))
        walk = sorted((s * (half_a + CURB), s * half_w))
        b.box((-half_l, curb[0], 0), (half_l, curb[1], SEG_CURB_TOP), "Cream")
        b.box((-half_l, walk[0], 0), (half_l, walk[1], SEG_WALK_TOP), "Cream")
    count = int(round(LENGTH / DASH_PERIOD))
    for k in range(count):
        cx = -half_l + DASH_PERIOD * (k + 0.5)
        b.box((cx - DASH_LENGTH / 2, -DASH_WIDTH / 2, 0), (cx + DASH_LENGTH / 2, DASH_WIDTH / 2, SEG_DASH_TOP), "Cream")
    return b.finish("street_segment")


def street_crossing():
    b = build.Builder()
    half_w, half_a = WIDTH / 2, ASPHALT / 2
    b.box((-half_w, -half_w, 0), (half_w, half_w, CROSS_ASPHALT_TOP), "Anchor")
    for sx in (-1, 1):
        for sy in (-1, 1):
            xs = sorted((sx * half_a, sx * half_w))
            ys = sorted((sy * half_a, sy * half_w))
            b.box((xs[0], ys[0], 0), (xs[1], ys[1], CROSS_TOP), "Cream")
    offsets = [ZEBRA_PITCH * (i - (ZEBRA_STRIPES - 1) / 2) for i in range(ZEBRA_STRIPES)]
    for s in (-1, 1):
        across = sorted((s * ZEBRA_FROM, s * ZEBRA_TO))
        for o in offsets:
            lo, hi = o - ZEBRA_WIDTH / 2, o + ZEBRA_WIDTH / 2
            # Sides +-X (street along X): stripes run along X, side by side across Y.
            b.box((across[0], lo, 0), (across[1], hi, CROSS_TOP), "Cream")
            # Sides +-Y (street along Y): stripes run along Y, side by side across X.
            b.box((lo, across[0], 0), (hi, across[1], CROSS_TOP), "Cream")
    return b.finish("street_crossing")


MODELS = [street_segment, street_crossing]


def build_all():
    lines = []
    for make in MODELS:
        build.clear_scene()
        obj = make()
        lines.append(build.publish(obj, CATEGORY))
    for line in lines:
        print(line)
    return lines


if __name__ == "__main__":
    build_all()
