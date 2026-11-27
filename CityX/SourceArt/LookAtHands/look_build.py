# EVERYTHING FOR THE LOOK AT ITS HANDS, headless:
#   blender --background --factory-startup --python look_build.py -- [--sheets <out_dir>] [--export <json path>]
# Builds the body rig, loads Octaslash's pose solver, the planted feet and the punches' trunk (fist_pose.body_pose), bakes the move (look_pose.py), writes sheets of
# it at the recording's own frames (every fourth, numbered as the recording's are) from the front, as the recording was filmed, from the side and from above the
# shoulder, and the JSON BakedMotion reads (the game's copy is Character/Resources/Creator/LookAtHandsMotion.json).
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
OCTASLASH_NO_BAKE = True
run(os.path.join(OCTASLASH, "octaslash_pose.py"))
run(os.path.join(SOURCE_ART, "planted_feet.py"))
run(os.path.join(SOURCE_ART, "FistCombo", "fist_pose.py"))
run(os.path.join(HERE, "look_pose.py"))
FRAMES = bake_look()
# The rig comes with a sword in its hand; these hands are empty.
bpy.data.objects[SWORD].hide_render = True

if "--export" in args:
    EXPORT_PATH = args[args.index("--export") + 1]
    EXPORT_SEGMENTS = (LOOK_NAME,)
    run(os.path.join(OCTASLASH, "octaslash_export.py"))

if "--sheets" in args:
    run(os.path.join(FIREARMS, "firearm_render.py"))
    out_dir = args[args.index("--sheets") + 1]
    os.makedirs(out_dir, exist_ok=True)
    scene = bpy.context.scene
    CELL = (300, 430)
    _workbench(scene, size=CELL)
    floor = bpy.data.meshes.new("Floor")
    floor.from_pydata([(-12, -12, 0), (12, -12, 0), (12, 12, 0), (-12, 12, 0)], [], [(0, 1, 2, 3)])
    scene.collection.objects.link(bpy.data.objects.new("Floor", floor))
    # Blender axes: the character faces -Y, its right is -X, up is +Z.
    VIEWS = (
        ("front", Vector((0.0, -7.0, 1.9)), Vector((0.0, 0.0, 1.55)), 26.0),
        ("side", Vector((-7.0, -0.2, 1.7)), Vector((0.0, -0.2, 1.55)), 26.0),
        ("over", Vector((-1.5, -2.6, 3.4)), Vector((0.0, -0.3, 1.5)), 40.0),
    )
    COLUMNS = 10
    recorded = list(range(17, 162, 4)) + [169]            # the recording's frames, and the settle after it
    shot = os.path.join(out_dir, "_cell.png")
    for view, position, target, fov in VIEWS:
        rows = (len(recorded) + COLUMNS - 1) // COLUMNS
        sheet = numpy.zeros((CELL[1] * rows, CELL[0] * COLUMNS, 4), dtype=numpy.float32)
        for i, frame in enumerate(recorded):
            scene.frame_set(max(0, min(FRAMES - 1, int(round(_at(frame) * LOOK_FPS)))))
            bpy.context.view_layer.update()
            _camera(scene, position, target, fov)
            scene.render.filepath = shot
            bpy.ops.render.render(write_still=True)
            image = bpy.data.images.load(shot)
            pixels = numpy.array(image.pixels[:], dtype=numpy.float32).reshape(CELL[1], CELL[0], 4)
            bpy.data.images.remove(image)
            top = (rows - 1 - i // COLUMNS) * CELL[1]
            left = (i % COLUMNS) * CELL[0]
            sheet[top:top + CELL[1], left:left + CELL[0]] = pixels
        out = bpy.data.images.new(view, CELL[0] * COLUMNS, CELL[1] * rows, alpha=True)
        out.pixels = sheet.ravel()
        out.filepath_raw = os.path.join(out_dir, "look_" + view + ".png")
        out.file_format = 'PNG'
        out.save()
        print("sheet", out.filepath_raw, "the recording's frames:", " ".join(str(f) for f in recorded))
    if os.path.exists(shot):
        os.remove(shot)
