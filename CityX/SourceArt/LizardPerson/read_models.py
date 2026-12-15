"""Our own body and head, and the Meshy figure, read into plain arrays; the Meshy figure laid over our body; and how high its scales stand.

args: <work folder> <the Meshy fbx>
"""
import os, sys, numpy as np, bpy
S, SOURCE = sys.argv[sys.argv.index("--") + 1:][:2]
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import unity_mesh
CHARACTER = os.path.join(HERE, "..", "..", "Assets", "CityX", "Character")
for name, asset in (("body", "FusedBody.asset"), ("head", "Head.asset")):
    np.savez(S + "/" + name + ".npz", **{k: v for k, v in unity_mesh.read(os.path.join(CHARACTER, asset)).items() if v is not None})

bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=SOURCE)
o = next(x for x in bpy.data.objects if x.type == 'MESH'); o.select_set(True); bpy.context.view_layer.objects.active = o
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
v = np.empty(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get("co", v); v = v.reshape(-1, 3).astype(np.float64)
o.data.calc_loop_triangles(); t = np.empty(len(o.data.loop_triangles) * 3, np.int32); o.data.loop_triangles.foreach_get("vertices", t); t = t.reshape(-1, 3)
v *= 2.602 / (v[:, 2].max() - v[:, 2].min()); v[:, 2] -= v[:, 2].min(); n = len(v)
# its head is a ball as ours is: the two laid over each other by it
for _ in range(2):
    head = v[v[:, 2] > 2.0]; x = np.linalg.lstsq(np.c_[2 * head, np.ones(len(head))], (head ** 2).sum(1), rcond=None)[0]; v += np.array([0, 0, 2.251]) - x[:3]
print("the Meshy figure's head: radius %.3f (ours .350), stands from %.3f to %.3f" % (np.sqrt(x[3] + (x[:3] ** 2).sum()), v[:, 2].min(), v[:, 2].max()))

# the height of its scales: how far the surface stands off the same surface with its small shapes smoothed away
e = np.vstack([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]); e = np.vstack([e, e[:, ::-1]]); deg = np.bincount(e[:, 0], minlength=n)
def smooth(x, k):
    for _ in range(k): x = np.stack([np.bincount(e[:, 0], x[e[:, 1], i], n) for i in range(x.shape[1])], 1) / deg[:, None]
    return x
low = smooth(v, 160); fn = np.cross(low[t[:, 1]] - low[t[:, 0]], low[t[:, 2]] - low[t[:, 0]])
vn = np.stack([np.bincount(t.ravel(), np.repeat(fn[:, i], 3), n) for i in range(3)], 1); vn /= np.linalg.norm(vn, axis=1)[:, None] + 1e-12
h = ((v - low) * vn).sum(1); h -= smooth(h[:, None], 160)[:, 0]          # the smoothing shrinks: its own slow part taken off too
np.savez(S + "/liz_a.npz", v=v.astype(np.float32), t=t, h=h.astype(np.float32), act=np.sqrt(smooth((h * h)[:, None], 120)[:, 0]).astype(np.float32))
