# THE TWIN ROCKET PACK (owner, 2026-11-30, Meshy's "Twin Rocket Pack": "i want to change the jetpack model we have to the mesh file attached ... also
# lower the meshy model to a reasonable face count"; docs/JETPACK_MODEL.md).
#
# Meshy's model is 1,517,662 triangles with a 2048 texture. The game draws it in three plain colours instead (the cel look), so:
#   * a first cut to ROUGH triangles, each face given the colour its texture shows at its middle (red nose cones, silver tanks and brackets, dark
#     rings), a lone face among others of another colour taken over by them;
#   * the rest collapsed down to TARGET, each face of that given the colour of the rough face nearest it;
#   * split into three parts by colour, each its own mesh: Shell (silver), Cones (red), Rings (dark).
# Laid in the jetpack's frame: its middle at the origin, standing HEIGHT metres tall up +Z (the game's +Y), the way Meshy made it round: that puts
# the bracket between the tanks, with the open "gate" in it, at the back, away from the wearer (owner: "i want the side with the metal "gate" to be
# facing backwards not pressing up against his back"; measured on the body by JetpackStrapsPlayTests).
#
# "C:/Program Files/Blender Foundation/Blender 4.2/blender.exe" --background --factory-startup --python CityX/SourceArt/Jetpack/jetpack_build.py --
#     <Meshy .fbx> <Meshy texture .png> --export CityX/Assets/CityX/Weapons/Jetpack/Jetpack.glb [--render <folder>]
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

args = sys.argv[sys.argv.index("--") + 1:]
SOURCE, TEXTURE = args[0], args[1]
EXPORT = args[args.index("--export") + 1] if "--export" in args else None
RENDER = args[args.index("--render") + 1] if "--render" in args else None

HEIGHT = 0.85      # nose tip to nozzle on the 2.6 m body, metres: the cones beside the head, the nozzles at the small of the back (the owner's picture)
ROUGH = 60000
TARGET = 4500      # a prop's budget is 5,000 (tools/model_qa.py)
PARTS = (("Shell", (0.74, 0.75, 0.78, 1.0)), ("Cones", (0.85, 0.05, 0.05, 1.0)), ("Rings", (0.08, 0.08, 0.09, 1.0)))
SHELL, CONES, RINGS = 0, 1, 2


def colour_class(rgb):
    r, g, b = rgb
    if r > 0.45 and g < 0.3 and b < 0.3:
        return CONES
    if max(r, g, b) < 0.28:
        return RINGS
    return SHELL


def decimate_to(obj, triangles):
    now = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    if now <= triangles:
        return
    mod = obj.modifiers.new("down", "DECIMATE")
    mod.decimate_type = "COLLAPSE"
    mod.ratio = triangles / now
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier="down")
    triangulate(obj)


def triangulate(obj):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(obj.data)
    bm.free()


def take_over_lone_faces(obj, classes, passes):
    """A face whose neighbours across its edges mostly have another colour takes theirs: specks of texture bleed are not kept as colour."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.faces.ensure_lookup_table()
    for _ in range(passes):
        was = classes.copy()
        for f in bm.faces:
            counts = [0, 0, 0]
            for e in f.edges:
                for g in e.link_faces:
                    if g.index != f.index:
                        counts[was[g.index]] += 1
            best = int(np.argmax(counts))
            if counts[best] >= 2 and counts[was[f.index]] <= 1:
                classes[f.index] = best
    bm.free()
    return classes


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SOURCE)
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
bpy.context.view_layer.objects.active = meshes[0]
for o in meshes:
    o.select_set(True)
if len(meshes) > 1:
    bpy.ops.object.join()
pack = bpy.context.view_layer.objects.active
pack.data.transform(pack.matrix_world)
pack.matrix_world = Matrix.Identity(4)
before = sum(len(p.vertices) - 2 for p in pack.data.polygons)

# ---- the rough cut, coloured from the texture ----
decimate_to(pack, ROUGH)
image = bpy.data.images.load(TEXTURE)
w, h = image.size
pixels = np.array(image.pixels[:], dtype=np.float32).reshape(h, w, 4)
uv_layer = pack.data.uv_layers.active.data
rough_classes = np.zeros(len(pack.data.polygons), dtype=np.int64)
for p in pack.data.polygons:
    u = sum(uv_layer[li].uv[0] for li in p.loop_indices) / p.loop_total
    v = sum(uv_layer[li].uv[1] for li in p.loop_indices) / p.loop_total
    x = min(w - 1, max(0, int((u % 1.0) * w)))
    y = min(h - 1, max(0, int((v % 1.0) * h)))
    rough_classes[p.index] = colour_class(pixels[y, x, :3])
rough_classes = take_over_lone_faces(pack, rough_classes, 2)
bm = bmesh.new()
bm.from_mesh(pack.data)
rough_tree = BVHTree.FromBMesh(bm)
bm.free()

# ---- down to the count, each face the colour of the rough face nearest it ----
decimate_to(pack, TARGET)
classes = np.zeros(len(pack.data.polygons), dtype=np.int64)
for p in pack.data.polygons:
    _, _, index, _ = rough_tree.find_nearest(p.center)
    classes[p.index] = rough_classes[index] if index is not None else SHELL
classes = take_over_lone_faces(pack, classes, 1)

# ---- the jetpack's frame: middle at the origin, HEIGHT tall ----
co = np.array([v.co[:] for v in pack.data.vertices])
lo, hi = co.min(axis=0), co.max(axis=0)
middle = Vector(((lo + hi) * 0.5).tolist())
scale = HEIGHT / float(hi[2] - lo[2])
pack.data.transform(Matrix.Scale(scale, 4) @ Matrix.Translation(-middle))

# ---- three parts ----
for name, colour in PARTS:
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = colour
    m.diffuse_color = colour
pack.data.materials.clear()
for name, _ in PARTS:
    pack.data.materials.append(bpy.data.materials[name])
for p in pack.data.polygons:
    p.material_index = int(classes[p.index])
bpy.ops.object.select_all(action="DESELECT")
pack.select_set(True)
bpy.context.view_layer.objects.active = pack
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.separate(type="MATERIAL")
bpy.ops.object.mode_set(mode="OBJECT")
parts = []
for obj in [o for o in bpy.context.scene.objects if o.type == "MESH"]:
    name = obj.data.materials[0].name if obj.data.materials else "Shell"
    obj.name = name
    obj.data.name = name
    obj.data.shade_smooth()
    if hasattr(obj.data, "set_sharp_from_angle"):
        obj.data.set_sharp_from_angle(angle=math.radians(35.0))
    # Texture coordinates, as every model here has (tools/model_qa.py): drawn in a plain colour now, it can still be given a texture.
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")
    parts.append(obj)

total = 0
for obj in parts:
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    total += tris
    pts = np.array([v.co[:] for v in obj.data.vertices])
    print(f"PART {obj.name}: {tris} triangles, x {pts[:,0].min():+.3f}..{pts[:,0].max():+.3f} y {pts[:,1].min():+.3f}..{pts[:,1].max():+.3f} "
          f"z {pts[:,2].min():+.3f}..{pts[:,2].max():+.3f}")
print(f"JETPACK: {before} triangles -> {total}, scale {scale:.4f}")

if EXPORT:
    os.makedirs(os.path.dirname(os.path.abspath(EXPORT)), exist_ok=True)
    for obj in bpy.context.scene.objects:
        obj.select_set(obj in parts)
    bpy.ops.export_scene.gltf(filepath=os.path.abspath(EXPORT), export_format="GLB", use_selection=True, export_apply=True,
                              export_yup=True, export_normals=True, export_texcoords=True, export_materials="EXPORT")
    print("EXPORTED", EXPORT)

if RENDER:
    os.makedirs(RENDER, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.light = "STUDIO"
    scene.render.resolution_x, scene.render.resolution_y = 700, 700
    scene.world = bpy.data.worlds.new("w")
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = HEIGHT * 1.15
    # "wearer" and "behind": from the two broad sides (-Y and +Y).
    for name, eye in (("wearer", (0.0, -3.0, 0.4)), ("behind", (0.0, 3.0, 0.4)), ("side", (3.0, 0.0, 0.4)), ("above", (0.0, 0.6, 3.0))):
        cam.location = eye
        cam.rotation_euler = (Vector((0.0, 0.0, 0.0)) - Vector(eye)).to_track_quat("-Z", "Z" if name != "above" else "Y").to_euler()
        scene.render.filepath = os.path.join(RENDER, f"jetpack_{name}.png")
        bpy.ops.render.render(write_still=True)
