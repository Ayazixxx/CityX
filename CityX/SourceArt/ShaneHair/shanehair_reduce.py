# THE SHANE HAIRSTYLE, cut down (owner, 2026-12-01: "make this a hairstyle in the game lower the face count to a reasonable amount"). The fbx came as one piece of
# 193,567 triangles. Decimates by collapsing edges, as the kick hair was, which keeps its triangles where the strands curve.
#   blender --background --factory-startup --python shanehair_reduce.py -- <source.fbx> <out.glb> <triangles> [<preview prefix>]
import math
import sys

import bpy
import mathutils

args = sys.argv[sys.argv.index("--") + 1:]
source, out, target = args[0], args[1], int(args[2])
preview = args[3] if len(args) > 3 else None

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=source)
for o in [o for o in bpy.context.scene.objects if o.type != "MESH"]:
    bpy.data.objects.remove(o)
hair = next(o for o in bpy.context.scene.objects if o.type == "MESH")
bpy.context.view_layer.objects.active = hair
hair.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
triangles = sum(len(p.vertices) - 2 for p in hair.data.polygons)
if target < triangles:
    decimate = hair.modifiers.new("Decimate", "DECIMATE")
    decimate.decimate_type = "COLLAPSE"
    decimate.ratio = target / triangles
    decimate.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=decimate.name)
for polygon in hair.data.polygons:
    polygon.use_smooth = True
print("wrote %d triangles" % sum(len(p.vertices) - 2 for p in hair.data.polygons))
bpy.ops.export_scene.gltf(filepath=out, export_format="GLB", export_materials="NONE", export_texcoords=False, export_normals=True, use_selection=False)

if preview:
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.show_cavity = True
    scene.render.resolution_x = scene.render.resolution_y = 600
    centre = sum((hair.matrix_world @ v.co for v in hair.data.vertices), mathutils.Vector()) / len(hair.data.vertices)
    camera = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(camera)
    scene.camera = camera
    for name, angle in (("front", -90), ("side", 0), ("back", 90), ("left", 180)):
        a = math.radians(angle)
        camera.location = centre + mathutils.Vector((math.cos(a), math.sin(a), 0.15)) * 1.6
        camera.rotation_euler = (centre - camera.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = "%s-%s.png" % (preview, name)
        bpy.ops.render.render(write_still=True)
