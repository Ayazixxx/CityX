"""Pictures of the model. args: <work folder> <views, with commas> <name for the files; bend curls the tail>"""
import bpy, sys, math, numpy as np
from mathutils import Vector, Quaternion
a = sys.argv[sys.argv.index("--") + 1:]; S = a[0]; which = a[1].split(","); tag = a[2]
bpy.ops.wm.open_mainfile(filepath=S + "/lizard.blend"); sc = bpy.context.scene; rig = bpy.data.objects["LizardRig"]; rig.hide_render = True
for e in ('BLENDER_EEVEE_NEXT', 'BLENDER_EEVEE'):
    try: sc.render.engine = e; break
    except TypeError: pass
sc.view_settings.view_transform = 'Standard'
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; bg = next(x for x in w.node_tree.nodes if x.type == 'BACKGROUND'); bg.inputs[0].default_value = (.30, .34, .42, 1); bg.inputs[1].default_value = .8
for rot, en, c in (((50, 0, -35), 3.2, (1, .96, .9)), ((60, 0, 150), 1.6, (.7, .8, 1))):
    l = bpy.data.lights.new("s", 'SUN'); l.energy = en; l.color = c; l.angle = .1; o = bpy.data.objects.new("s", l); o.rotation_euler = [math.radians(x) for x in rot]; sc.collection.objects.link(o)
cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'
V = dict(front=((0, -1, .05), (0, 0, 1.3), 2.8, 700, 900), back=((0, 1, .12), (0, .3, 1.25), 2.9, 700, 900), side=((1, 0, .05), (0, .65, 1.3), 3.1, 1000, 900), q=((-.8, -1, .25), (0, .3, 1.25), 3.0, 900, 900), bq=((.9, 1, .4), (0, .6, 1.1), 3.1, 900, 900),
         face=((.25, -1, .1), (0, 0, 2.2), .95, 900, 900), headback=((-.6, 1, .25), (0, 0, 2.2), .95, 900, 900), hand=((1, -.35, .15), (.58, 0, .88), .42, 900, 900), handf=((.2, -1, .0), (.57, 0, .9), .42, 900, 900), root=((.7, 1, .5), (0, .35, .85), 1.0, 900, 900), chest=((.2, -1, .05), (0, 0, 1.45), 1.0, 900, 900), wrist=((.2, -1, .1), (.57, 0, 1.08), .22, 900, 900), root2=((.5, 1, .9), (0, .3, .95), .7, 900, 900), under=((.6, .8, -.9), (0, .4, .75), 1.1, 900, 900), thumbs=((-1, -.3, .1), (-.58, 0, .88), .42, 900, 900), bends=((1, .6, .5), (0, .9, .8), 2.9, 900, 900), tip=((1, .3, .5), (0, 1.5, .2), 1.0, 900, 900))
if tag == "bend":
    for i in range(8):
        pb = rig.pose.bones["tail_%d" % (i + 1)]; pb.rotation_mode = 'QUATERNION'; ax = pb.bone.matrix_local.to_3x3().inverted() @ Vector((0, 0, 1)); pb.rotation_quaternion = Quaternion(ax, math.radians(22))
for n in which:
    d, at, size, rx, ry = V[n]; d = Vector(d).normalized(); cam.location = Vector(at) + d * 6; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); cam.data.ortho_scale = size
    sc.render.resolution_x, sc.render.resolution_y = rx, ry; sc.render.filepath = S + "/liz_%s_%s.png" % (tag, n); bpy.ops.render.render(write_still=True)
