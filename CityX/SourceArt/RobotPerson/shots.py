"""Pictures of the robot, standing and bent. args: <work folder> <poses, with commas> <views, with commas> [skin: only what is inside]"""
import bpy, math, sys, numpy as np
from mathutils import Matrix, Vector
a = sys.argv[sys.argv.index("--") + 1:]; W = a[0]; poses, views = a[1].split(","), a[2].split(","); R, B, H = np.load(W + "/robot.npz"), np.load(W + "/body.npz"), np.load(W + "/head.npz")
NAMES = ("hips spine neck arm_l forearm_l hand_l index1_l index2_l middle1_l middle2_l ring1_l ring2_l little1_l little2_l thumb1_l thumb2_l arm_r forearm_r hand_r index1_r index2_r "
         "middle1_r middle2_r ring1_r ring2_r little1_r little2_r thumb1_r thumb2_r thigh_l shin_l foot_l thigh_r shin_r foot_r").split()
def upper(n):
    if n in ("neck", "arm_l", "arm_r"): return "spine"
    if n in ("spine", "thigh_l", "thigh_r"): return "hips"
    for low, high in (("forearm", "arm"), ("hand", "forearm"), ("shin", "thigh"), ("foot", "shin")):
        if n.startswith(low): return high + n[-2:]
    return n[:-3] + "1" + n[-2:] if n[-3] == "2" else "hand" + n[-2:]
inv = np.linalg.inv(B["bind"]); J = {n: Vector((-m[0, 3], -m[2, 3], m[1, 3])) for n, m in zip(NAMES, inv)}
# degrees about an axis of the body's own at rest: about x, a limb's front goes up for -
POSES = dict(stand={}, idle={"thigh_l": ("x", -14), "shin_l": ("x", 16), "thigh_r": ("y", 7)}, spread={"arm_l": ("y", -75), "arm_r": ("y", 75)},
    run={"arm_l": ("x", 45), "forearm_l": ("x", -95), "arm_r": ("x", -45), "forearm_r": ("x", -95), "thigh_l": ("x", -70), "shin_l": ("x", 85), "foot_l": ("x", 10), "thigh_r": ("x", 25), "shin_r": ("x", 45), "foot_r": ("x", 25), "spine": ("x", 8)},
    sit={"thigh_l": ("x", -90), "shin_l": ("x", 90), "thigh_r": ("x", -90), "shin_r": ("x", 90), "arm_l": ("x", -35), "forearm_l": ("x", -50), "arm_r": ("x", -35), "forearm_r": ("x", -50)},
    crouch={"spine": ("x", 20), "thigh_l": ("x", -105), "shin_l": ("x", 125), "foot_l": ("x", -20), "thigh_r": ("x", -60), "shin_r": ("x", 120), "foot_r": ("x", -30), "arm_l": ("x", -60), "forearm_l": ("x", -120), "arm_r": ("y", 100), "forearm_r": ("z", 70), "neck": ("z", 35)})
def posed(pose, p, n, w, b):
    M = {}
    for name in NAMES:
        ax, deg = POSES[pose].get(name, ("x", 0)); j = J[name]; m = Matrix.Translation(j) @ Matrix.Rotation(math.radians(deg), 4, ax.upper()) @ Matrix.Translation(-j); M[name] = M[upper(name)] @ m if name != "hips" else m
    A = np.array([np.array(M[x]) for x in NAMES]); B4 = (A[b] * w[..., None, None]).sum(1); return np.einsum("nij,nj->ni", B4[:, :3, :3], p) + B4[:, :3, 3], np.einsum("nij,nj->ni", B4[:, :3, :3], n), M["neck"]
def tb(v): return np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1).astype(float)
LOOK = dict(shell=((.80, .82, .85), 1, .20), steel=((.42, .44, .48), 1, .28), dark=((.16, .17, .19), 1, .35), rubber=((.045, .047, .052), .2, .5), deep=((.02, .02, .022), 0, .7)); ORDER = ["shell", "steel", "dark", "rubber", "deep"]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
for e in ('BLENDER_EEVEE_NEXT', 'BLENDER_EEVEE'):
    try: sc.render.engine = e; break
    except TypeError: pass
sc.view_settings.view_transform = 'Standard'; mats = []
for k in ORDER:
    m = bpy.data.materials.new(k); m.use_nodes = True; s = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); c, me, ro = LOOK[k]
    s.inputs['Base Color'].default_value = (*c, 1); s.inputs['Metallic'].default_value = me; s.inputs['Roughness'].default_value = ro; m.use_backface_culling = True; mats.append(m)
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; nt = w.node_tree; bg = next(x for x in nt.nodes if x.type == 'BACKGROUND'); tc, gr, cr = nt.nodes.new('ShaderNodeTexCoord'), nt.nodes.new('ShaderNodeSeparateXYZ'), nt.nodes.new('ShaderNodeValToRGB')
nt.links.new(tc.outputs['Generated'], gr.inputs[0]); mp = nt.nodes.new('ShaderNodeMapRange'); mp.inputs[1].default_value = -1; nt.links.new(gr.outputs['Z'], mp.inputs[0]); nt.links.new(mp.outputs[0], cr.inputs[0]); nt.links.new(cr.outputs[0], bg.inputs[0])
el = cr.color_ramp.elements; el[0].position = .0; el[0].color = (.06, .06, .07, 1); el[1].position = 1; el[1].color = (.75, .85, 1, 1)
for at, c in ((.47, (.13, .13, .15, 1)), (.53, (.55, .6, .7, 1)), (.75, (.22, .30, .45, 1))): x = el.new(at); x.color = c
for rot, en, c in (((45, 0, -35), 2.5, (1, .96, .9)), ((60, 0, 150), 1.2, (.7, .8, 1))):
    l = bpy.data.lights.new("s", 'SUN'); l.energy = en; l.color = c; l.angle = .1; o = bpy.data.objects.new("s", l); o.rotation_euler = [math.radians(x) for x in rot]; sc.collection.objects.link(o)
cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'
V = dict(front=((0, -1, .05), (0, 0, 1.3), 2.75, 700, 900), back=((0, 1, .12), (0, 0, 1.3), 2.75, 700, 900), side=((1, 0, .05), (0, 0, 1.3), 2.75, 700, 900), q=((.7, -1, .2), (0, 0, 1.3), 2.75, 700, 900), bq=((.8, 1, .35), (0, 0, 1.3), 2.75, 700, 900),
    neck=((.25, -1, .05), (0, 0, 1.84), .70, 800, 800), neckb=((-.3, 1, .35), (0, 0, 1.84), .70, 800, 800), shoulder=((.5, -1, .25), (.34, 0, 1.80), .55, 800, 800), elbow=((.9, -.6, .1), (.465, 0, 1.39), .5, 800, 800), elbowf=((0, -1, 0), (.465, 0, 1.39), .5, 800, 800),
    hip=((.15, -1, .0), (.08, 0, .84), .72, 800, 800), hips=((1, -.35, .1), (.1, 0, .84), .72, 800, 800), knee=((.5, -1, .1), (.17, 0, .517), .5, 800, 800), knees=((1, .25, .05), (.17, 0, .517), .5, 800, 800), ankle=((1, -.8, .35), (.17, -.05, .14), .55, 800, 800), hand=((1, -.5, .1), (.56, 0, .93), .42, 800, 800), thumb=((.6, -1, .1), (.55, -.1, .95), .25, 800, 800), sitfoot=((.8, -1, .5), (.17, -.45, .55), .55, 800, 800))
def mesh(name, p, n, t, idx=None):
    me = bpy.data.meshes.new(name); me.from_pydata(p.tolist(), [], t.tolist()); [me.materials.append(m) for m in mats]; me.polygons.foreach_set("use_smooth", [True] * len(t))
    if idx is not None: me.polygons.foreach_set("material_index", idx.tolist())
    me.update(); n = n / np.maximum(np.linalg.norm(n, axis=1), 1e-9)[:, None]; me.normals_split_custom_set_from_vertices(n.tolist()); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); return o
T = B["tri"].astype(int)[:, [0, 2, 1]]; hand = R["keep"][T].mean(1) > .5; hp, hn, ht = tb(H["co"]), tb(H["no"]), H["tri"][:, [0, 2, 1]].astype(int)
for pose in poses:
    p, n, head = posed(pose, R["skin"], R["skin_no"], B["weights"].astype(float), B["bones"].astype(int)); made = [mesh("core", p, n, T, np.where(hand, 0, 2))]
    if "skin" not in a:
        p, n, _ = posed(pose, R["pos"], R["nor"], R["wei"], R["bon"]); made.append(mesh("parts", p, n, R["tri"], R["col"])); m = np.array(head); made.append(mesh("head", (hp + [0, 0, 2.251]) @ m[:3, :3].T + m[:3, 3], hn @ m[:3, :3].T, ht))
    for v in views:
        d, at, size, rx, ry = V[v]; d = Vector(d).normalized(); cam.location = Vector(at) + d * 6; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); cam.data.ortho_scale = size
        sc.render.resolution_x, sc.render.resolution_y = rx, ry; sc.render.filepath = W + "/shots/r_%s_%s.png" % (pose, v); bpy.ops.render.render(write_still=True)
    for o in made: bpy.data.objects.remove(o)
