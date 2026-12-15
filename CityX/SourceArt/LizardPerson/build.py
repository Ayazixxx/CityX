"""The lizard person put together: our body and head, the tail, its spikes, the game's bones and the tail's own.

args: <work folder> [measure: only the tail's measurements, which its texture is drawn from]
"""
import bpy, bmesh, sys, math, numpy as np, mathutils
from mathutils import Vector
from mathutils.bvhtree import BVHTree
S = sys.argv[sys.argv.index("--") + 1]
def ss(a, b, x): x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)
R = np.load(S + "/raster.npz"); P, N, T, UV, nb = R["P"].copy(), R["N"], R["T"], R["UV"], int(R["nb"])
B = np.load(S + "/body.npz"); W, BI = B["weights"], B["bones"]
D = ["index", "middle", "ring", "little", "thumb"]
NAMES = ["hips", "spine", "neck"]
for s in "lr":
    NAMES += ["arm_" + s, "forearm_" + s, "hand_" + s] + [d + k + "_" + s for d in D for k in "12"]
NAMES += ["thigh_l", "shin_l", "foot_l", "thigh_r", "shin_r", "foot_r"]
inv = np.linalg.inv(B["bind"]); J = np.stack([-inv[:, 0, 3], -inv[:, 2, 3], inv[:, 1, 3]], 1)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
# ---- the figure
def images(n, colour, normal, rough=.62, strength=1.0):
    m = bpy.data.materials.new(n); m.use_nodes = True; nt = m.node_tree; bs = next(x for x in nt.nodes if x.type == "BSDF_PRINCIPLED"); bs.inputs["Roughness"].default_value = rough
    if isinstance(colour, str):
        im = bpy.data.images.load(S + "/" + colour); tx = nt.nodes.new("ShaderNodeTexImage"); tx.image = im; nt.links.new(tx.outputs[0], bs.inputs["Base Color"])
        im = bpy.data.images.load(S + "/" + normal); im.colorspace_settings.name = "Non-Color"; tx = nt.nodes.new("ShaderNodeTexImage"); tx.image = im
        nm = nt.nodes.new("ShaderNodeNormalMap"); nm.inputs[0].default_value = strength; nt.links.new(tx.outputs[0], nm.inputs[1]); nt.links.new(nm.outputs[0], bs.inputs["Normal"])
    else: bs.inputs["Base Color"].default_value = (*colour, 1)
    return m
skin = images("LizardSkin", "lizard_colour.png", "lizard_normal.png")
def mesh_of(name, p, t, uv, mats, matidx=None, weld=True):
    key = np.round(p, 5); uq, ix, iv = np.unique(key, axis=0, return_index=True, return_inverse=True); iv = iv.ravel()
    t2 = iv[t]; good = (t2[:, 0] != t2[:, 1]) & (t2[:, 1] != t2[:, 2]) & (t2[:, 0] != t2[:, 2]); t, t2 = t[good], t2[good]
    me = bpy.data.meshes.new(name); me.vertices.add(len(ix)); me.vertices.foreach_set("co", p[ix].astype(np.float32).ravel())
    me.loops.add(len(t) * 3); me.loops.foreach_set("vertex_index", t2.ravel().astype(np.int32)); me.polygons.add(len(t)); me.polygons.foreach_set("loop_start", np.arange(0, len(t) * 3, 3, dtype=np.int32))
    me.update(calc_edges=True); l = me.uv_layers.new(name="UVMap"); l.data.foreach_set("uv", uv[t].astype(np.float32).ravel())
    for m in mats: me.materials.append(m)
    if matidx is not None: me.polygons.foreach_set("material_index", matidx[good].astype(np.int32))
    me.polygons.foreach_set("use_smooth", np.ones(len(t), bool)); me.validate(); me.update()
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); return o, ix
bt, ht = T[:len(B["tri"])], T[len(B["tri"]):] - nb
HM = np.load(S + '/handmesh.npz'); rest = np.ones(len(bt), bool); rest[HM['pick']] = False; handskin = images('LizardHandSkin', 'lizardhand_colour.png', 'lizardhand_normal.png')
# the body's triangles in two lots, the hands' with their own unwrap
corner = HM['T'] + nb; allP = np.vstack([P[:nb], P[bt[HM['pick']].ravel()]]); allUV = np.vstack([UV[:nb], HM['UV']]); back = np.r_[np.arange(nb), bt[HM['pick']].ravel()]; allT = np.vstack([bt[rest], corner]); lot = np.r_[np.zeros(rest.sum(), int), np.ones(len(corner), int)]
body, bix = mesh_of("LizardBody", allP, allT, allUV, [skin, handskin], lot); bix = back[bix]; body.data.normals_split_custom_set_from_vertices(N[bix].tolist())     # the game's own shading, which runs smooth over the wrist
head, hix = mesh_of("LizardHead", P[nb:], ht, UV[nb:], [skin])
# ---- the tail
LEN, N_B, SEG = 2.1, 8, 40
TH = math.radians(47)
fs = np.linspace(0, LEN, 600); pitch = -TH * (1 - ss(.22 * LEN, .74 * LEN, fs)) + math.radians(14) * ss(.80 * LEN, LEN, fs)
ds = fs[1] - fs[0]; cy = .08 + np.r_[0, np.cumsum(np.cos(pitch[:-1]) * ds)]; cz = 1.0 + np.r_[0, np.cumsum(np.sin(pitch[:-1]) * ds)]
def rad_at(s): return .158 * (1 - (np.clip(s, 0, LEN) / LEN) ** 1.3) + .010
def axis(s):
    y, z, a = np.interp(s, fs, cy), np.interp(s, fs, cz), np.interp(s, fs, pitch)
    return np.array([0, y, z]), np.array([0, math.cos(a), math.sin(a)]), np.array([0, -math.sin(a), math.cos(a)])
print("tail lowest %.3f, reaches y %.2f, tip z %.2f" % ((cz - rad_at(fs)).min(), cy[-1], cz[-1]))
bv = BVHTree.FromObject(body, bpy.context.evaluated_depsgraph_get())
S1 = .44; FIL = 12; phi = np.linspace(0, 2 * np.pi, SEG + 1)      # 0 underneath (the seam), pi on top
rings, srow = [], []
c1, t1, up1 = axis(S1); r1 = rad_at(S1); A, Q, NQ, Dd = [], [], [], []
for f in phi:
    d = np.array([math.sin(f), 0, 0]) - up1 * math.cos(f); a = c1 + d * r1
    far = c1 + d * r1 * 1.45; h = bv.ray_cast(Vector(far), Vector(-t1)); 
    if h[0] is None: h = bv.find_nearest(Vector(a - t1 * .2))
    q, nq = np.array(h[0]), np.array(h[1]); dq = d - nq * (d @ nq); dq /= np.linalg.norm(dq); A.append(a); Q.append(q); NQ.append(nq); Dd.append(dq)
A, Q, NQ, Dd = map(np.array, (A, Q, NQ, Dd)); span = np.linalg.norm(A - Q, axis=1)
for k in range(FIL):
    x = k / FIL; b0, b1, b2, b3 = (1 - x) ** 3, 3 * x * (1 - x) ** 2, 3 * x * x * (1 - x), x ** 3
    p = b0 * (Q - NQ * .004) + b1 * (Q - Dd * (span * .30)[:, None] + NQ * .006) + b2 * (A - t1 * (span * .55)[:, None]) + b3 * A
    rings.append(p); srow.append(S1 - (1 - x) * span.mean())
s = S1
while s < LEN - .012:
    c, t, up = axis(s); r = rad_at(s); rings.append(c + r * (np.outer(np.sin(phi), [1, 0, 0]) - np.outer(np.cos(phi), up))); srow.append(s); s += max(.010, .16 * r + .008)
c, t, up = axis(LEN); rings.append(np.repeat((c + t * .004)[None], SEG + 1, 0)); srow.append(LEN)
srow = np.array(srow); s0 = srow[0]; print("rings", len(rings), "s0", s0)
tp = np.concatenate(rings); n_ = SEG + 1; tv = (srow - s0) / (LEN - s0)
tuv = np.stack([np.tile(phi / (2 * np.pi), len(rings)), np.repeat(tv, n_)], 1); tt = []
for k in range(len(rings) - 1):
    for j in range(SEG):
        a, b, c_, d = k * n_ + j, k * n_ + j + 1, (k + 1) * n_ + j + 1, (k + 1) * n_ + j; tt += [(a, b, c_), (a, c_, d)]
tt = np.array(tt); tailskin = skin if "measure" in sys.argv else images("LizardTail", "tail_colour.png", "tail_normal.png")
tail, tix = mesh_of("LizardTail", tp, tt, tuv, [tailskin])
np.savez(S + "/tail.npz", s0=s0, LEN=LEN, srow=srow, girth=np.array([np.linalg.norm(np.diff(r, axis=0), axis=1).sum() for r in rings]))
if "measure" in sys.argv: sys.exit(0)
# ---- its spikes: one row down the middle of its back, each a little smaller than the one before
sv, st, ss_ = [], [], []; LEV = 6; RND = 14; cnt = 0
top = np.array([r[SEG // 2] for r in rings]); 
run = np.r_[0, np.cumsum(np.linalg.norm(np.diff(top, axis=0), axis=1))]; along = .035      # the real length along its back
while along < run[-1] - .03:
    sd = float(np.interp(along, run, srow)); r = float(rad_at(max(sd, S1))); grow = .42 + .58 * float(ss(0, .34, np.array(along)))
    hgt = (.016 + .60 * r) * grow; half = max(.016, hgt * .50); along += half
    p = np.array([np.interp(along, run, top[:, i]) for i in range(3)]); q = np.array([np.interp(along + .015, run, top[:, i]) for i in range(3)]); q2 = np.array([np.interp(along - .015, run, top[:, i]) for i in range(3)])
    t = q - q2; t /= np.linalg.norm(t); up = np.array([0, -t[2], t[1]]); s = float(np.interp(along, run, srow))
    o = len(sv)
    for k in range(LEV):
        x = k / (LEV - 1); w = math.sqrt(max(0, 1 - x ** 2.2)) * (1 - .25 * x); c = p - up * hgt * .16 + up * hgt * 1.16 * x + t * half * .75 * x ** 1.6
        for j in range(RND):
            a = 2 * math.pi * j / RND; sv.append(c + t * half * 1.06 * w * math.cos(a) + np.array([1, 0, 0]) * half * .46 * w * math.sin(a)); ss_.append(s)
        if k:
            for j in range(RND):
                j2 = (j + 1) % RND; a, b, c2, d = o + (k - 1) * RND + j, o + (k - 1) * RND + j2, o + k * RND + j2, o + k * RND + j; st += [(a, c2, b), (a, d, c2)]
    along += half; cnt += 1
sv = np.array(sv); st = np.array(st); spikemat = images("LizardSpikes", (.10, .125, .05), None, .5)
spikes, spx = mesh_of("LizardSpikes", sv, st, np.zeros((len(sv), 2)), [spikemat]); print("spikes", cnt)
bm = bmesh.new(); bm.from_mesh(spikes.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(spikes.data); bm.free()
for o in (tail,):
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
# the tail's root takes the shading of the skin it grows out of
tail.data.update(); tn = np.empty(len(tail.data.vertices) * 3, np.float32); tail.data.vertices.foreach_get('normal', tn); tn = tn.reshape(-1, 3).astype(float); kr = mathutils.kdtree.KDTree(nb)
for i in range(nb): kr.insert(P[i], i)
kr.balance(); rf = np.clip((tix // n_) / (FIL * .8), 0, 1); rf = rf * rf * (3 - 2 * rf)
for i in np.nonzero(rf < 1)[0]: tn[i] = tn[i] * rf[i] + N[kr.find(tp[tix[i]])[1]] * (1 - rf[i])
tail.data.normals_split_custom_set_from_vertices((tn / np.linalg.norm(tn, axis=1)[:, None]).tolist())
# ---- the skeleton: the game's, and the tail's own on the hips
data = bpy.data.armatures.new("LizardRig"); rig = bpy.data.objects.new("LizardRig", data); sc.collection.objects.link(rig); bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT')
PAR = {"spine": "hips", "neck": "spine", "head": "neck"}
for x in "lr": PAR.update({"arm_" + x: "spine", "forearm_" + x: "arm_" + x, "hand_" + x: "forearm_" + x, "thigh_" + x: "hips", "shin_" + x: "thigh_" + x, "foot_" + x: "shin_" + x, **{d + "1_" + x: "hand_" + x for d in D}, **{d + "2_" + x: d + "1_" + x for d in D}})
at = {n: J[i] for i, n in enumerate(NAMES)}; at["head"] = np.array([0, 0, 2.251]); kids = {}
for c_, p_ in PAR.items(): kids.setdefault(p_, []).append(c_)
for n in at:
    e = data.edit_bones.new(n); e.head = at[n]; k = [c_ for c_ in kids.get(n, []) if c_ not in ("thigh_l", "thigh_r", "arm_l", "arm_r")]
    e.tail = at[k[0]] if len(k) == 1 else (at["spine"] if n == "hips" else Vector(at[n]) + Vector((0, 0, .1) if n in ("head", "spine") else ((0, -.15, 0) if "foot" in n else (0, 0, -.05))))
for c_, p_ in PAR.items(): data.edit_bones[c_].parent = data.edit_bones[p_]
TS = np.linspace(.22, LEN, N_B + 1); prev = "hips"
for i in range(N_B):
    e = data.edit_bones.new("tail_%d" % (i + 1)); e.head = axis(TS[i])[0]; e.tail = axis(TS[i + 1])[0]; e.parent = data.edit_bones[prev]; e.use_connect = i > 0; prev = e.name
bpy.ops.object.mode_set(mode='OBJECT'); data.display_type = 'STICK'
def tail_share(sx):
    """Weights over the tail's bones at a length along it: bone to bone, half and half at each joint."""
    w = np.zeros((len(sx), N_B)); mid = (TS[:-1] + TS[1:]) / 2
    f = np.clip(np.interp(sx, mid, np.arange(N_B)), 0, N_B - 1); i = np.floor(f).astype(int); fr = f - i; fr = fr * fr * (3 - 2 * fr); w[np.arange(len(sx)), i] += 1 - fr; w[np.arange(len(sx)), np.minimum(i + 1, N_B - 1)] += fr; return w
kdt = mathutils.kdtree.KDTree(nb)
for i in range(nb): kdt.insert(P[i], i)
kdt.balance()
def skin_to(o, names, w):
    for j, n in enumerate(names):
        g = o.vertex_groups.new(name=n)
        for i in np.nonzero(w[:, j] > .002)[0]: g.add([int(i)], float(w[i, j]), 'REPLACE')
    o.parent = rig; o.modifiers.new("Rig", 'ARMATURE').object = rig
wb = np.zeros((nb, len(NAMES)))
for k in range(4): np.add.at(wb, (np.arange(nb), BI[:, k]), W[:, k])
skin_to(body, NAMES, wb[bix]); skin_to(head, ["head"], np.ones((len(hix), 1)))
def tail_weights(p, sx):
    f = ss(s0, S1 - .04, sx); near = np.array([wb[kdt.find(q)[1]] for q in p]); return np.hstack([near * (1 - f)[:, None], tail_share(sx) * f[:, None]])
TN = NAMES + ["tail_%d" % (i + 1) for i in range(N_B)]
sx = np.repeat(srow, n_); skin_to(tail, TN, tail_weights(tp[tix], sx[tix]))
# a spike is stiff: all of it takes its root's weights
sarr = np.array(ss_); rootp = np.stack([np.interp(sarr, srow, top[:, i]) for i in range(3)], 1); skin_to(spikes, TN, tail_weights(rootp, sarr)[spx])
for o in (body, head, tail, spikes): print(o.name, "tris", len(o.data.polygons), "verts", len(o.data.vertices))
bpy.ops.wm.save_as_mainfile(filepath=S + "/lizard.blend")
