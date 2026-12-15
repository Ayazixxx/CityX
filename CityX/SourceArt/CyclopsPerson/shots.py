"""Pictures of the cyclops in Blender. args: <work folder> <views, with commas> [look: the way the eye turns, degrees round,up]"""
import bpy, math, sys, numpy as np
from mathutils import Euler, Matrix, Vector
DULL = .45      # how much of the slime's bend the plain light takes: CITYX_SLIME_DULL
a = sys.argv[sys.argv.index("--") + 1:]; W = a[0]; views = a[1].split(","); turn = [float(x) for x in a[2].split(",")] if len(a) > 2 else (0, 0)
B, M, H = np.load(W + "/body.npz"), np.load(W + "/meat.npz"), np.load(W + "/handmesh.npz"); T = B["tri"].astype(int)[:, [0, 2, 1]]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
for e in ('BLENDER_EEVEE_NEXT', 'BLENDER_EEVEE'):
    try: sc.render.engine = e; break
    except TypeError: pass
sc.view_settings.view_transform = 'Standard'; w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; bg = next(x for x in w.node_tree.nodes if x.type == 'BACKGROUND'); bg.inputs[0].default_value = (.42, .48, .56, 1); bg.inputs[1].default_value = .75
for rot, en, c in (((48, 0, -35), 3.4, (1, .96, .9)), ((60, 0, 150), 1.4, (.7, .8, 1))):
    l = bpy.data.lights.new("s", 'SUN'); l.energy = en; l.color = c; l.angle = .1; o = bpy.data.objects.new("s", l); o.rotation_euler = [math.radians(x) for x in rot]; sc.collection.objects.link(o)
def picture(name): i = bpy.data.images.load(W + "/" + name); i.colorspace_settings.name = 'sRGB'; return i
def material(name, colour, relief=None):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; s = next(x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'); s.inputs['Roughness'].default_value = .38
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = picture(colour)
    if relief:       # the ripples of the slime: the picture's red and green, as the game reads them
        i = bpy.data.images.load(W + "/" + relief); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'; n = i.size[0] * i.size[1]; q = np.empty(n * 4, np.float32); i.pixels.foreach_get(q); q = q.reshape(n, 4); b = q[:, :2] * 2 - 1; q[:, 2] = .5 + .5 * np.sqrt(np.maximum(1 - (b ** 2).sum(1), 0)); f = bpy.data.images.new(name + "bend", *i.size, float_buffer=True, alpha=True); f.alpha_mode = 'CHANNEL_PACKED'; f.colorspace_settings.name = 'Non-Color'; f.pixels.foreach_set(q.ravel()); bent = nt.nodes.new('ShaderNodeTexImage'); bent.image = f; k = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(bent.outputs[0], k.inputs['Color']); d_ = nt.nodes.new('ShaderNodeNormalMap'); d_.inputs['Strength'].default_value = DULL; nt.links.new(bent.outputs[0], d_.inputs['Color']); nt.links.new(d_.outputs[0], s.inputs['Normal'])
    # two tones, as the game shades
    s.inputs['Base Color'].default_value = (.8, .8, .8, 1); s.inputs['Roughness'].default_value = 1; out = next(x for x in nt.nodes if x.type == 'OUTPUT_MATERIAL'); g = nt.nodes.new('ShaderNodeShaderToRGB'); r = nt.nodes.new('ShaderNodeValToRGB'); x = nt.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1; e = nt.nodes.new('ShaderNodeEmission')
    r.color_ramp.elements[0].position = .46; r.color_ramp.elements[0].color = (.42, .40, .46, 1); r.color_ramp.elements[1].position = .52; nt.links.new(s.outputs[0], g.inputs[0]); nt.links.new(g.outputs[0], r.inputs[0]); nt.links.new(r.outputs[0], x.inputs[6]); nt.links.new(t.outputs[0], x.inputs[7]); nt.links.new(x.outputs[2], e.inputs[0]); nt.links.new(e.outputs[0], out.inputs[0])
    if relief:       # CityXScales.hlsl's slime: a crisp wet streak on the upper side of every muscle, a thin red one below
        def vec(op, a_, b_): n = nt.nodes.new('ShaderNodeVectorMath'); n.operation = op; [nt.links.new(v, n.inputs[j]) if hasattr(v, 'links') else setattr(n.inputs[j], 'default_value', v) for j, v in enumerate((a_, b_)) if v is not None]; return n.outputs['Value' if op == 'DOT_PRODUCT' else 'Vector']
        def num(op, *v): n = nt.nodes.new('ShaderNodeMath'); n.operation = op; [nt.links.new(q_, n.inputs[j]) if hasattr(q_, 'links') else setattr(n.inputs[j], 'default_value', q_) for j, q_ in enumerate(v)]; return n.outputs[0]
        def step(v, at, w_): n = nt.nodes.new('ShaderNodeMapRange'); n.interpolation_type = 'SMOOTHSTEP'; nt.links.new(v, n.inputs[0]); n.inputs[1].default_value, n.inputs[2].default_value = at - w_, at + w_; return n.outputs[0]
        eye = nt.nodes.new('ShaderNodeNewGeometry').outputs['Incoming']; nn = k.outputs[0]; side = vec('NORMALIZE', vec('CROSS_PRODUCT', (0, 0, 1), eye), None); over = vec('CROSS_PRODUCT', eye, side); wet = num('SUBTRACT', 1, bent.outputs['Alpha'])
        def glint(u_, s_, at, w_): return step(vec('DOT_PRODUCT', nn, vec('NORMALIZE', vec('ADD', eye, vec('ADD', vec('MULTIPLY', over, (u_,) * 3), vec('MULTIPLY', side, (s_,) * 3))), None)), at, w_)
        for v, c_ in ((num('MULTIPLY', wet, glint(.50, -.34, .972, .006)), (1, .93, .91)), (num('MULTIPLY', wet, glint(-.42, .55, .985, .004)), (.80, .085, .07))):
            add = nt.nodes.new('ShaderNodeMix'); add.data_type = 'RGBA'; nt.links.new(v, add.inputs[0]); add.inputs[7].default_value = (*c_, 1); nt.links.new(e.inputs[0].links[0].from_socket, add.inputs[6]); nt.links.new(add.outputs[2], e.inputs[0])
    return m
def mesh(name, p, n, t, uv, m):
    me = bpy.data.meshes.new(name); me.from_pydata(p.tolist(), [], t.tolist()); me.materials.append(m); me.polygons.foreach_set("use_smooth", [True] * len(t)); l = me.uv_layers.new(); l.data.foreach_set("uv", uv.astype(np.float32).ravel()); me.update(); me.normals_split_custom_set_from_vertices(n.tolist()); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); return o
pick = H["pick"]; rest = np.ones(len(T), bool); rest[pick] = False; uv = B["uv"].astype(float)
def wrapped(u): u = u.copy(); far = u[..., 0].max(1) - u[..., 0].min(1) > .5; u[far, :, 0] = np.where(u[far, :, 0] < .5, u[far, :, 0] + 1, u[far, :, 0]); return u
mesh("body", M["P"], M["N"], T[rest], wrapped(uv[T[rest]]), material("meat", "meat_colour.png", "meat_relief.png"))
t = T[pick]; mesh("hands", M["P"][t.ravel()], M["N"][t.ravel()], np.arange(len(t) * 3).reshape(-1, 3), H["UV"].reshape(-1, 3, 2), material("hand", "meat_hand_colour.png", "meat_hand_relief.png"))
def flat(name, colour, image=None):
    """A colour, or a picture, in the same two tones."""
    m = material(name, "meat_colour.png"); nt = m.node_tree; x = next(n for n in nt.nodes if n.type == 'MIX'); [nt.links.remove(l) for l in list(x.inputs[7].links)]; x.inputs[7].default_value = (*colour, 1)
    if image is not None: t = nt.nodes.new('ShaderNodeTexImage'); t.image = image; nt.links.new(t.outputs[0], x.inputs[7])
    return m
shade = bpy.data.images.new("shade", 4, 64, float_buffer=True); shade.colorspace_settings.name = 'Non-Color'; g = np.linspace(0, 1, 64)[:, None, None]; g = np.array([.50, .016, .016]) * (1 - g) + np.array([.36, .010, .030]) * g; shade.pixels.foreach_set(np.concatenate([np.broadcast_to(g, (64, 4, 3)), np.ones((64, 4, 1))], 2).astype(np.float32).ravel())
E = np.load(W + "/eye.npz"); mesh("veins", E["pos"], E["nor"], E["tri"], np.stack([np.full(E["tri"].shape, .5), E["far"][E["tri"]] * .9 + .05], 2), flat("vein", (1, 1, 1), shade))
i = bpy.data.images.load(W + "/iris.png"); i.colorspace_settings.name = 'Non-Color'; n = i.size[0]; q = np.empty(n * n * 4, np.float32); i.pixels.foreach_get(q); q = q.reshape(n, n, 4); c = np.array([.10, .42, .85]) * q[..., :1] * 1.15; c = c * (1 - q[..., 1:2]); q[..., :3] = c; j = bpy.data.images.new("seen", n, n, float_buffer=True); j.colorspace_settings.name = 'Non-Color'; j.pixels.foreach_set(q.ravel())
A, RINGS, SEGS = math.radians(32), 14, 64; p, uv, t = [], [], []
for r in range(RINGS + 1):
    x = r / RINGS; a_ = A * x; R_ = .35 + .0015 + .015 * (1 - x * x)
    for s in range(SEGS): b = 2 * math.pi * s / SEGS; p.append((R_ * math.sin(a_) * math.cos(b), -R_ * math.cos(a_), R_ * math.sin(a_) * math.sin(b))); uv.append((.5 + .5 * x * math.cos(b), .5 + .5 * x * math.sin(b)))
for r in range(RINGS):
    for s in range(SEGS): k, l = r * SEGS + s, r * SEGS + (s + 1) % SEGS; t += [(k, l, l + SEGS), (k, l + SEGS, k + SEGS)]
p, uv, t = np.array(p), np.array(uv), np.array(t); nn = p / np.linalg.norm(p, axis=1)[:, None]; spin = np.array(Matrix.Rotation(math.radians(turn[0]), 3, 'Z') @ Matrix.Rotation(math.radians(-turn[1]), 3, 'X')); mesh("iris", p @ spin.T + [0, 0, 2.251], nn @ spin.T, t, uv[t], flat("iris", (1, 1, 1), j))
bpy.ops.mesh.primitive_uv_sphere_add(segments=96, ring_count=64, radius=.35, location=(0, 0, 2.251)); bpy.ops.object.shade_smooth(); bpy.context.object.data.materials.append(flat("eye", (.90, .88, .85)))
cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'
V = dict(front=((0, -1, .05), (0, 0, 1.3), 2.75, 700, 900), back=((0, 1, .08), (0, 0, 1.3), 2.75, 700, 900), side=((1, 0, .05), (0, 0, 1.3), 2.75, 700, 900), q=((.7, -1, .15), (0, 0, 1.3), 2.75, 700, 900), bq=((.8, 1, .25), (0, 0, 1.3), 2.75, 700, 900),
    chest=((.15, -1, .05), (0, 0, 1.5), 1.0, 900, 900), upback=((.2, 1, .1), (0, 0, 1.5), 1.0, 900, 900), arm=((1, -.5, .1), (.45, 0, 1.45), .95, 800, 900), legs=((.3, -1, .05), (.1, 0, .5), 1.0, 900, 900), legsb=((.4, 1, .1), (.1, 0, .5), 1.0, 900, 900), hand=((1, -.35, .15), (.58, 0, .9), .45, 900, 900), palm=((-1, -.5, .1), (.55, 0, .9), .45, 900, 900), eye=((.25, -1, .0), (0, 0, 2.15), 1.0, 900, 900), under=((.3, -1, -.35), (0, 0, 2.05), .8, 900, 900), eyeb=((-.5, 1, .25), (0, 0, 2.15), 1.0, 900, 900), foot=((.5, -1, .7), (.17, -.08, .12), .5, 900, 900))
for n in views:
    d, at, size, rx, ry = V[n]; d = Vector(d).normalized(); cam.location = Vector(at) + d * 6; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); cam.data.ortho_scale = size
    sc.render.resolution_x, sc.render.resolution_y = rx, ry; sc.render.filepath = W + "/shots/c_%s.png" % n; bpy.ops.render.render(write_still=True)
