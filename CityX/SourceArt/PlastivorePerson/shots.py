"""Pictures of it in Blender, in the game's two tones. args: <work folder> <views, with commas> [plain: only thinned]"""
import bpy, math, sys, numpy as np
from mathutils import Vector
a = sys.argv[sys.argv.index("--") + 1:]; W, VIEWS = a[0], a[1].split(","); PLAIN = "plain" in a
B, H, S = np.load(W + "/body.npz"), np.load(W + "/head.npz"), np.load(W + ("/tips.npz" if PLAIN else "/gaunt.npz"))
def tb(v): return np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1).astype(float)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
for e in ('BLENDER_EEVEE_NEXT', 'BLENDER_EEVEE'):
    try: sc.render.engine = e; break
    except TypeError: pass
sc.view_settings.view_transform = 'Standard'; wd = bpy.data.worlds.new("w"); sc.world = wd; wd.use_nodes = True; bg = next(x for x in wd.node_tree.nodes if x.type == 'BACKGROUND'); bg.inputs[0].default_value = (.42, .48, .56, 1); bg.inputs[1].default_value = .75
for rot, en in (((48, 0, -35), 3.4), ((60, 0, 150), 1.0)):
    l = bpy.data.lights.new("s", 'SUN'); l.energy = en; l.angle = .1; o = bpy.data.objects.new("s", l); o.rotation_euler = [math.radians(v) for v in rot]; sc.collection.objects.link(o)
r = np.load(W + "/relief.npy"); r[..., 2], tone = .5 + .5 * np.sqrt(np.maximum(1 - ((r[..., :2] * 2 - 1) ** 2).sum(2), 0)), r[..., 2] * 2
if PLAIN: r[..., :3] = .5, .5, 1; tone[:] = 1
def image(name, q): i = bpy.data.images.new(name, q.shape[1], q.shape[0], float_buffer=True, alpha=True); i.colorspace_settings.name = 'Non-Color'; i.pixels.foreach_set(q.astype(np.float32).ravel()); return i
m = bpy.data.materials.new("m"); m.use_nodes = True; nt = m.node_tree; N_ = nt.nodes.new; link = nt.links.new; s = next(v for v in nt.nodes if v.type == 'BSDF_PRINCIPLED'); s.inputs['Base Color'].default_value = (.8, .8, .8, 1); s.inputs['Roughness'].default_value = 1
bend = N_('ShaderNodeTexImage'); bend.image = image("bend", r); k = N_('ShaderNodeNormalMap'); link(bend.outputs[0], k.inputs['Color']); link(k.outputs[0], s.inputs['Normal'])
light = N_('ShaderNodeTexImage'); light.image = image("tone", np.concatenate([np.repeat(tone[..., None], 3, 2), np.ones(tone.shape + (1,))], 2))
g, q, x, e = N_('ShaderNodeShaderToRGB'), N_('ShaderNodeValToRGB'), N_('ShaderNodeMix'), N_('ShaderNodeEmission'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1; out = next(v for v in nt.nodes if v.type == 'OUTPUT_MATERIAL')
q.color_ramp.elements[0].position = .46; q.color_ramp.elements[0].color = (.36, .08, .22, 1); q.color_ramp.elements[1].position = .50; q.color_ramp.elements[1].color = (.90, .24, .52, 1)
link(s.outputs[0], g.inputs[0]); link(g.outputs[0], q.inputs[0]); link(q.outputs[0], x.inputs[6]); link(light.outputs[0], x.inputs[7]); link(x.outputs[2], e.inputs[0]); link(e.outputs[0], out.inputs[0])
def mesh(name, p, n, t, uv):
    uv = uv[t].astype(float); far = uv[..., 0].max(1) - uv[..., 0].min(1) > .5; uv[far, :, 0] = np.where(uv[far, :, 0] < .5, uv[far, :, 0] + 1, uv[far, :, 0])
    me = bpy.data.meshes.new(name); me.from_pydata(p.tolist(), [], t.tolist()); me.materials.append(m); me.polygons.foreach_set("use_smooth", [True] * len(t)); l = me.uv_layers.new(); l.data.foreach_set("uv", uv.astype(np.float32).ravel()); me.update(); me.normals_split_custom_set_from_vertices(n.tolist()); sc.collection.objects.link(bpy.data.objects.new(name, me))
mesh("body", S["P"], S["N"], B["tri"].astype(int)[:, [0, 2, 1]], B["uv"]); mesh("head", tb(H["co"]) + [0, 0, 2.251], tb(H["no"]), H["tri"].astype(int)[:, [0, 2, 1]], H["uv"])
cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; sc.render.resolution_x, sc.render.resolution_y = 560, 720
V = dict(front=((0, -1, .05), (0, 0, 1.3), 2.75), back=((.15, 1, .08), (0, 0, 1.3), 2.75), side=((1, 0, .05), (0, 0, 1.3), 2.75), q=((.7, -1, .12), (0, 0, 1.3), 2.75), chest=((.35, -1, .05), (0, 0, 1.45), 1.15), upback=((.4, 1, .1), (0, 0, 1.45), 1.15))
for v in VIEWS:
    d, at, size = V[v]; d = Vector(d).normalized(); cam.location = Vector(at) + d * 6; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); cam.data.ortho_scale = size
    sc.render.filepath = "%s/shots/%s%s.png" % (W, "thin_" if PLAIN else "", v); bpy.ops.render.render(write_still=True)
