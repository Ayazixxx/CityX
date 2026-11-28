# THE OWNER'S BRICK (Meshy, 2026-11-27: "you can use this for the brick model"; then "lower the face count to a reasonable amount"), brought down
# from Meshy's 638,798 triangles to about TARGET for a thing in the hand (docs/BRICK_AND_ROCK.md). Its shape only: the game paints it one clay
# colour, and it came with no texture.
#
#   blender --background --factory-startup --python CityX/SourceArt/Brick/brick_trim.py -- <meshy .fbx> <out .obj>
#
# The .obj goes to Assets/CityX/Weapons/Stones/Source/; ThrowingStoneBuilder fits it to the brick's size and place in the hand (StoneShape.Fitted).
import sys

import bpy

# Owner: "try to get it as low as possible while maintaining the brick shape". A brick is a box: what is left of Meshy's is the chips on its
# edges that change its outline.
TARGET = 240

args = sys.argv[sys.argv.index("--") + 1:]
source, out = args[0], args[1]
if len(args) > 2:
    TARGET = int(args[2])

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=source)
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
bpy.context.view_layer.objects.active = meshes[0]
for o in meshes:
    o.select_set(True)
if len(meshes) > 1:
    bpy.ops.object.join()
brick = bpy.context.view_layer.objects.active
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

before = sum(len(p.vertices) - 2 for p in brick.data.polygons)
# A first cut to ROUGH (a dissolve over Meshy's whole 638,798 takes many minutes), then its flat faces merged (they need almost nothing),
# then the rest collapsed down to the count.
ROUGH = 20000
rough = brick.modifiers.new("rough", "DECIMATE")
rough.decimate_type = "COLLAPSE"
rough.ratio = min(1.0, ROUGH / max(before, 1))
bpy.ops.object.modifier_apply(modifier="rough")
planar = brick.modifiers.new("flat", "DECIMATE")
planar.decimate_type = "DISSOLVE"
planar.angle_limit = 0.035
bpy.ops.object.modifier_apply(modifier="flat")
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.quads_convert_to_tris()
bpy.ops.object.mode_set(mode="OBJECT")
now = len(brick.data.polygons)
if now > TARGET:
    collapse = brick.modifiers.new("down", "DECIMATE")
    collapse.decimate_type = "COLLAPSE"
    collapse.ratio = TARGET / now
    bpy.ops.object.modifier_apply(modifier="down")
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.quads_convert_to_tris()
bpy.ops.object.mode_set(mode="OBJECT")
after = len(brick.data.polygons)
# Its edges hard, its faces smooth: smoothed all over, the few triangles' normals bent across the brick's corners and its faces looked smudged.
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.shade_smooth_by_angle(angle=0.35)
bpy.ops.wm.obj_export(filepath=out, export_selected_objects=False, export_uv=False, export_materials=False, export_normals=True,
                      export_triangulated_mesh=True)
print("BRICK: %d triangles -> %d, %s" % (before, after, out))
