"""The face of the owner's lizard model laid flat: how far out its surface stands, its colour. args: <textured fbx> <colour png> <out npz>"""
import bpy, sys, math, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
FBX, PNG, OUT = sys.argv[sys.argv.index("--") + 1:][:3]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=FBX)
o = max((x for x in bpy.data.objects if x.type == 'MESH'), key=lambda x: len(x.data.vertices)); me = o.data
v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", v); m = np.array(o.matrix_world); v = v.reshape(-1, 3).astype(float) @ m[:3, :3].T + m[:3, 3]
me.calc_loop_triangles(); k = len(me.loop_triangles); t = np.empty(k * 3, np.int32); me.loop_triangles.foreach_get("vertices", t); t = t.reshape(-1, 3); lo = np.empty(k * 3, np.int32); me.loop_triangles.foreach_get("loops", lo); lo = lo.reshape(-1, 3)
uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
v *= 2.602 / (v[:, 2].max() - v[:, 2].min()); v[:, 2] -= v[:, 2].min()
for _ in range(2):
    head = v[v[:, 2] > 2.0]; x = np.linalg.lstsq(np.c_[2 * head, np.ones(len(head))], (head ** 2).sum(1), rcond=None)[0]; v += np.array([0, 0, 2.251]) - x[:3]
print("SCAN points", len(v), "triangles", k, "head radius", np.sqrt(x[3] + (x[:3] ** 2).sum()))
keep = (v[t][:, :, 2].min(1) > 1.85) & (v[t][:, :, 1].min(1) < .1); t, lo = t[keep], lo[keep]; used, inv = np.unique(t, return_inverse=True); p = v[used] - [0, 0, 2.251]; t = inv.reshape(-1, 3)
tree = BVHTree.FromPolygons(p.tolist(), t.tolist())
img = bpy.data.images.load(PNG); w, h = img.size; px = np.empty(w * h * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(h, w, 4)[:, :, :3]; print("SCAN picture", w, h)
lon = np.radians(np.arange(-75, 75.01, .15)); lat = np.radians(np.arange(-70, 35.01, .15)); r = np.full((len(lat), len(lon)), np.nan, np.float32); c = np.zeros((len(lat), len(lon), 3), np.float32)
for j, b in enumerate(lat):
    for i, a in enumerate(lon):      # character's right is +x in our own frame: from the front, the picture's left
        d = Vector((-math.cos(b) * math.sin(a), -math.cos(b) * math.cos(a), math.sin(b))); q, n, f, _ = tree.ray_cast(d * .6, -d)
        if q is None: continue
        r[j, i] = q.length; A, B, C = (p[x] for x in t[f]); n = np.cross(B - A, C - A); g = np.array(q); area = n @ n
        w0, w1 = np.cross(C - B, g - B) @ n / area, np.cross(A - C, g - C) @ n / area; u = uv[lo[f]]; s = u[0] * w0 + u[1] * w1 + u[2] * (1 - w0 - w1); c[j, i] = px[int(s[1] % 1 * h) % h, int(s[0] % 1 * w) % w]
np.savez_compressed(OUT, lon=lon, lat=lat, r=r, c=c); print("SCAN", r.shape, np.nanmin(r), np.nanmax(r))
def save(name, a):
    a = np.nan_to_num(a); a = a if a.ndim == 3 else np.repeat(a[:, :, None], 3, 2); i = bpy.data.images.new(name, a.shape[1], a.shape[0]); i.pixels.foreach_set(np.concatenate([a, np.ones(a.shape[:2] + (1,))], 2).astype(np.float32)[:, ::-1].ravel()); i.filepath_raw = OUT[:-4] + "_" + name + ".png"; i.file_format = 'PNG'; i.save()
save("depth", np.clip((r - .25) / .12, 0, 1)); save("colour", c)
