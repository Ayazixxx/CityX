# EVERYTHING FOR THE BAT'S CLIPS, headless:
#   blender --background --factory-startup --python bat_build.py -- [--sheets <out_dir>] [--export <json path>] [--only <move>,<move>] [--every <frames>] [--views side,behind] [--cell <pixels>]
# Builds the body rig, puts the bat in its hands as the game holds it (bat_hold.py), loads Octaslash's pose solver, the planted feet and the shared keys' helpers,
# bakes the two swings (bat_pose.py), writes a sheet of each swing's moments from the side, from the front and from behind (where the game's camera is), and the JSON
# BakedMotion reads (the game's copy is Character/Resources/Bat/BatMotion.json). --every writes a sheet of every so many frames instead of the keys' moments.
import os
import sys

import bpy
import numpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE_ART = os.path.dirname(HERE)
OCTASLASH = os.path.join(SOURCE_ART, "Octaslash")
FIREARMS = os.path.join(SOURCE_ART, "Firearms")
REPO = os.path.dirname(os.path.dirname(SOURCE_ART))
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def run(path):
    exec(compile(open(path).read(), path, "exec"), globals())


bpy.ops.wm.read_factory_settings(use_empty=True)
run(os.path.join(OCTASLASH, "octaslash_rig.py"))
run(os.path.join(HERE, "bat_hold.py"))
OCTASLASH_NO_BAKE = True
run(os.path.join(OCTASLASH, "octaslash_pose.py"))
run(os.path.join(SOURCE_ART, "planted_feet.py"))
run(os.path.join(SOURCE_ART, "FistCombo", "fist_pose.py"))
run(os.path.join(SOURCE_ART, "Chain", "chain_pose.py"))
run(os.path.join(HERE, "bat_pose.py"))
SPANS = bake_bat()

if "--export" in args:
    EXPORT_PATH = args[args.index("--export") + 1]
    EXPORT_SEGMENTS = ORDER_OF_BAT_MOVES
    run(os.path.join(OCTASLASH, "octaslash_export.py"))

if "--sheets" in args:
    run(os.path.join(FIREARMS, "firearm_render.py"))
    out_dir = args[args.index("--sheets") + 1]
    only = args[args.index("--only") + 1].split(",") if "--only" in args else None
    every = int(args[args.index("--every") + 1]) if "--every" in args else 0
    os.makedirs(out_dir, exist_ok=True)
    scene = bpy.context.scene
    CELL = int(args[args.index("--cell") + 1]) if "--cell" in args else 430
    _workbench(scene, size=(CELL, CELL))
    floor = bpy.data.meshes.new("Floor")
    floor.from_pydata([(-12, -12, 0), (12, -12, 0), (12, 12, 0), (-12, 12, 0)], [], [(0, 1, 2, 3)])
    scene.collection.objects.link(bpy.data.objects.new("Floor", floor))
    # Blender axes: the character faces -Y, its right is -X, up is +Z. Each view looks at the body where the step has carried it.
    VIEWS = (
        ("side", Vector((-9.0, -0.3, 1.6)), Vector((0.0, -0.3, 1.35)), 36.0),
        ("front", Vector((3.0, -8.4, 1.9)), Vector((0.0, 0.0, 1.35)), 36.0),
        ("behind", Vector((-0.87, 6.6, 3.1)), Vector((0.0, -0.8, 1.4)), 44.0),
    )
    COLUMNS = 6
    shot = os.path.join(out_dir, "_cell.png")
    views = args[args.index("--views") + 1].split(",") if "--views" in args else None
    VIEWS = tuple(v for v in VIEWS if views is None or v[0] in views)
    for name, (first, last, move) in SPANS.items():
        if only is not None and name not in only:
            continue
        if every > 0:
            marks = [f / float(FPS) for f in range(0, last - first + 1, every)]
        else:
            # The keys' own moments and the strike between them, then through what is left.
            strike = move["contact"] - move["held"]
            back = move["seconds"] - move["settled"]
            marks = [0.0, move["wound"] * 0.5, move["wound"], move["held"], move["held"] + strike * 0.45, move["held"] + strike * 0.75, move["contact"],
                     (move["contact"] + move["followed"]) * 0.5, move["followed"], move["settled"], move["settled"] + back * 0.5, move["seconds"]]
        for page in range(0, len(marks), COLUMNS):
            row_marks = marks[page:page + COLUMNS]
            sheet = numpy.zeros((CELL * len(VIEWS), CELL * COLUMNS, 4), dtype=numpy.float32)
            for column, seconds in enumerate(row_marks):
                scene.frame_set(first + min(last - first, int(round(seconds * FPS))))
                bpy.context.view_layer.update()
                at = bpy.data.objects[RIG].location.copy()
                for row, (view, position, target, fov) in enumerate(VIEWS):
                    _camera(scene, position + at, target + at, fov)
                    scene.render.filepath = shot
                    bpy.ops.render.render(write_still=True)
                    image = bpy.data.images.load(shot)
                    pixels = numpy.array(image.pixels[:], dtype=numpy.float32).reshape(CELL, CELL, 4)
                    bpy.data.images.remove(image)
                    top = (len(VIEWS) - 1 - row) * CELL
                    sheet[top:top + CELL, column * CELL:(column + 1) * CELL] = pixels
            label = name + "_%02d" % (page // COLUMNS)
            out = bpy.data.images.new(label, CELL * COLUMNS, CELL * len(VIEWS), alpha=True)
            out.pixels = sheet.ravel()
            out.filepath_raw = os.path.join(out_dir, label + ".png")
            out.file_format = 'PNG'
            out.save()
            print("sheet", out.filepath_raw, "moments (s):", " ".join("%.2f" % s for s in row_marks))
    if os.path.exists(shot):
        os.remove(shot)
