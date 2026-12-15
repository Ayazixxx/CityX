"""The hands' own unwrap: on the body's paint all four fingers lie on one strip, so scales painted there are the same on all."""
import bpy, sys, math, numpy as np
S = sys.argv[sys.argv.index("--") + 1]; R = np.load(S + "/raster.npz"); B = np.load(S + "/body.npz"); nb = int(R["nb"]); P, N = R["P"][:nb], R["N"][:nb]; T = R["T"][:len(B["tri"])]
main = B["bones"][np.arange(nb), B["weights"].argmax(1)]; arm = np.isin(main, list(range(4, 16)) + list(range(17, 29)))
hands = (arm[T].all(1) & (P[T][:, :, 2].max(1) < 1.13) & (np.abs(P[T][:, :, 0]).min(1) > .36))
# and every triangle that does not find itself on the body's paint, another lying over it there
UV, tri, pos = R["UV"], R["tri"], R["pos"]; H, Wd = tri.shape; lost = np.zeros(len(T), bool)
for b in ((1/3, 1/3, 1/3), (.8, .1, .1), (.1, .8, .1), (.1, .1, .8)):
    c = np.einsum('k,nkj->nj', np.array(b), P[T]); u = np.einsum('k,nkj->nj', np.array(b), UV[T]); y = np.clip((u[:, 1] * H).astype(int), 0, H - 1); x = np.mod(np.floor(u[:, 0] * Wd).astype(int), Wd); lost |= (tri[y, x] >= 0) & (np.linalg.norm(pos[y, x] - c, axis=1) > .008)
lost &= np.linalg.norm(P[T].mean(1) - [0, 0, 2.251], axis=1) > .34; v_ = np.zeros(nb, bool); v_[T[lost].ravel()] = True
pick = np.nonzero(hands | v_[T].any(1))[0]; print("hand tris", hands.sum(), "lost elsewhere", (lost & ~hands).sum()); t = T[pick]
_, ix, iv = np.unique(np.round(P, 5), axis=0, return_index=True, return_inverse=True); iv = iv.ravel(); used, w = np.unique(iv[t], return_inverse=True); w = w.reshape(-1, 3)
good = (w[:, 0] != w[:, 1]) & (w[:, 1] != w[:, 2]) & (w[:, 0] != w[:, 2]); pick, t, w = pick[good], t[good], w[good]
bpy.ops.wm.read_factory_settings(use_empty=True); me = bpy.data.meshes.new("h"); me.from_pydata(P[ix[used]].tolist(), [], w.tolist()); o = bpy.data.objects.new("h", me); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True)
assert len(me.polygons) == len(t); me.polygons.foreach_set("use_smooth", np.ones(len(t), bool)); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(70), island_margin=.004); bpy.ops.object.mode_set(mode='OBJECT')
uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers.active.data.foreach_get("uv", uv); vi = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", vi); assert (vi.reshape(-1, 3) == w).all()
vn = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("normal", vn); vn = vn.reshape(-1, 3)[w.ravel()]; nn = N[t.ravel()]; print("normals agree", (vn * nn).sum(1).mean())
np.savez(S + "/handmesh.npz", P=P[t.ravel()], N=nn, UV=uv.reshape(-1, 2), T=np.arange(len(t) * 3).reshape(-1, 3), pick=pick); print("hand tris", len(t), "uv", uv.min(), uv.max())
