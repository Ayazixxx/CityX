# THE VAULT CLIPS, headless:
#   blender --background --factory-startup --python vault_build.py -- [--render <out_dir>] [--export <json path>] [--every N] [--only clip]
#                                                                         [--clips a,b]   (bake only these: quicker while one is being made)
# Builds the body rig, loads Octaslash's pose solver and the get-up's keys and curves, bakes the vaults (vault_pose.py), writes check renders
# (the reference obstacle shown where the body passes it) and the JSON BakedMotion reads (the game's copy is
# Character/Resources/Vault/VaultMotion.json).
import os
import sys

import bpy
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
run(os.path.join(SOURCE_ART, "GetUp", "getup_pose.py"))
run(os.path.join(HERE, "vault_pose.py"))
if "--clips" in args:
    wanted = args[args.index("--clips") + 1].split(",")
    CLIPS = tuple(c for c in CLIPS if c[0] in wanted)
GETUP_VERBOSE = "--verbose" in args
SPANS = bake_getups()
bpy.data.objects[SWORD].hide_render = True
scene = bpy.context.scene
for name, (first, last, keys) in SPANS.items():
    for event, seconds in keys.move.events:
        scene.timeline_markers.new("ev_" + event, frame=first + int(round(seconds * FPS)))
    print("%-9s %s" % (name, "; ".join("%s %.3f at %.2f (%s)" % ((k.replace("inside, ", ""),) + v) for k, v in sorted(vault_checks(keys).items()))))

if "--export" in args:
    EXPORT_PATH = args[args.index("--export") + 1]
    EXPORT_SEGMENTS = tuple(name for name, _ in CLIPS)
    run(os.path.join(OCTASLASH, "octaslash_export.py"))

if "--render" in args:
    run(os.path.join(FIREARMS, "firearm_render.py"))
    out_dir = args[args.index("--render") + 1]
    os.makedirs(out_dir, exist_ok=True)
    _workbench(scene, size=(420, 340))
    floor = bpy.data.meshes.new("Floor")
    floor.from_pydata([(-12, -12, 0), (12, -12, 0), (12, 12, 0), (-12, 12, 0)], [], [(0, 1, 2, 3)])
    scene.collection.objects.link(bpy.data.objects.new("Floor", floor))
    # The clip's reference obstacle, a box, moved back each frame by as far as the game would have carried the body on (the clip is
    # baked with that travel taken out). Blender axes: the character faces -Y, its right is -X, up is +Z.
    w = 1.6
    box = bpy.data.meshes.new("Obstacle")
    box.from_pydata([(-w, -0.5, 0), (w, -0.5, 0), (w, 0.5, 0), (-w, 0.5, 0), (-w, -0.5, 1), (w, -0.5, 1), (w, 0.5, 1), (-w, 0.5, 1)], [],
                    [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)])
    obstacle = bpy.data.objects.new("Obstacle", box)
    scene.collection.objects.link(obstacle)

    def views(look):
        return {
            "side": (Vector((-6.5 - look, -0.4, 0.5 + look)), Vector((0.0, -0.4, look)), 36.0),
            "front": (Vector((2.6, -6.0 - look, 1.2 + look)), Vector((0.0, -0.3, look)), 36.0),
            "back": (Vector((-2.2, 5.6 + look, 1.6 + look)), Vector((0.0, -0.5, look)), 36.0),
        }
    step = int(args[args.index("--every") + 1]) if "--every" in args else 4
    only = args[args.index("--only") + 1] if "--only" in args else None
    for name, (first, last, keys) in SPANS.items():
        if only is not None and name != only:
            continue
        move = keys.move
        obstacle.scale = Vector((1.0, move.thick, move.top))
        frames = list(range(first, last + 1, step))
        if frames[-1] != last:
            frames.append(last)
        for i, f in enumerate(frames):
            scene.frame_set(f)
            obstacle.location = Vector((0.0, -(move.at - move.travelled((f - first) / float(FPS))), 0.0))
            bpy.context.view_layer.update()
            for view, (position, target, fov) in views(move.look).items():
                _camera(scene, position, target, fov)
                scene.render.filepath = os.path.join(out_dir, "%s_%s_%02d.png" % (name, view, i))
                bpy.ops.render.render(write_still=True)
    print("rendered to", out_dir)
