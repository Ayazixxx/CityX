# A hairstyle cut for wearing under the fitted cap (owner, 2026-12-01, of the bob cut: "make a like just above where there bottom of the hat wraps
# around the head and delete everything above"). The cap's band runs round the head 10 cm above its centre in front and 5 cm below it behind
# (FittedCapBuilder.BandFront/BandBack): very nearly a tilted plane, so the hair is cut clean along that plane, MARGIN above it, and the top thrown away.
# Works on HairUnderCap.blend, whose objects are in the head's frame (Blender axes: face to -y, up z), and keeps the uncut hair hidden beside it.
#   blender --background <HairUnderCap.blend> --python cut_under_cap.py -- <style> <margin metres> <band or level> [<picture prefix>]
# "level" (owner, the same night: "i meant everything beneath a line horizontally ... i want the front part visible underneath all the hair
# visible under the hat") cuts flat across the head instead, margin above the band at the front, so the hair under the brim stays.
import sys

import bmesh
import bpy
import mathutils

args = sys.argv[sys.argv.index("--") + 1:]
style, margin, mode = args[0], float(args[1]), args[2]
pictures = args[3] if len(args) > 3 else None

BAND_FRONT, BAND_BACK, CROWN_RADIUS = 0.10, -0.05, 0.362
normal = mathutils.Vector((0.0, (BAND_FRONT - BAND_BACK) / (2.0 * CROWN_RADIUS), 1.0)).normalized()
point = mathutils.Vector((0.0, 0.0, (BAND_FRONT + BAND_BACK) * 0.5)) + normal * margin
if mode == "level":
    normal = mathutils.Vector((0.0, 0.0, 1.0))
    point = mathutils.Vector((0.0, 0.0, BAND_FRONT + margin))

hair = bpy.data.objects[style + "_hair"]
original = bpy.data.objects.get(style + "_hair_original")
if original is None:
    original = hair.copy()
    original.data = hair.data.copy()
    original.name = style + "_hair_original"
    hair.users_collection[0].objects.link(original)
else:
    hair.data = original.data.copy()   # cut again from the uncut hair
original.hide_set(True)
original.hide_render = True

mesh = bmesh.new()
mesh.from_mesh(hair.data)
before = len(mesh.faces)
bmesh.ops.bisect_plane(mesh, geom=mesh.verts[:] + mesh.edges[:] + mesh.faces[:], plane_co=point, plane_no=normal, clear_outer=True)
print("CUT %s: %d faces -> %d" % (style, before, len(mesh.faces)))
mesh.to_mesh(hair.data)
mesh.free()
hair.data.update()
bpy.ops.wm.save_mainfile()

if pictures:
    scene = bpy.context.scene
    camera = scene.camera
    centre = hair.location.copy()
    cap = bpy.data.objects[style + "_cap"]
    for name, offset, with_cap in (("front", (1.0, -1.6, 0.4), True), ("back", (-1.0, 1.6, 0.3), True), ("straight", (0.0, -1.9, 0.15), True),
                                   ("below", (0.6, -1.4, -0.9), True), ("nocap", (1.0, -1.6, 0.4), False)):
        cap.hide_render = not with_cap
        camera.location = centre + mathutils.Vector(offset)
        camera.rotation_euler = (centre - camera.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = "%s-%s.png" % (pictures, name)
        bpy.ops.render.render(write_still=True)
    cap.hide_render = False
