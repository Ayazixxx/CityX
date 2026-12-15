"""Where on the body every texel of its paint is. args: <work folder> [rest: without the hands' triangles | hand: the hands' own unwrap]"""
import sys, time, numpy as np
S = sys.argv[sys.argv.index("--") + 1]
def tb(v): return np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1)
B, H = np.load(S + "/body.npz"), np.load(S + "/head.npz")
nb = len(B["co"])
P = np.vstack([tb(B["co"]), tb(H["co"]) + [0, 0, 2.251]]).astype(np.float64)
N = np.vstack([tb(B["no"]), tb(H["no"])]).astype(np.float64)
UV = np.vstack([B["uv"], H["uv"]]).astype(np.float64)
T = np.vstack([B["tri"], H["tri"] + nb]).astype(np.int64)[:, [0, 2, 1]]
F = np.load(S + "/tips.npz"); P[:nb], N[:nb] = F["P"], F["N"]
W_, H_ = 1536, 3584; out = "/raster.npz"; HAND = "hand" in sys.argv
if HAND: M = np.load(S + "/handmesh.npz"); P, N, UV, T = M["P"], M["N"], M["UV"].astype(np.float64), M["T"]; nb = len(P); W_ = H_ = 2048; out = "/raster_hand.npz"
tri = np.full((H_, W_), -1, np.int32); bc = np.zeros((H_, W_, 2), np.float32)
pos = np.zeros((H_, W_, 3), np.float32)
uv = UV[T] * [W_, H_]
t0 = time.time()
lo, hi = np.floor(uv.min(1) - .5).astype(int), np.ceil(uv.max(1) + .5).astype(int)
own = np.zeros(len(T), bool)
if "rest" in sys.argv: own[np.load(S + "/handmesh.npz")["pick"]] = True      # these have a texture of their own
for i in np.nonzero(~own)[0]:
    a, b, c = uv[i]
    den = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
    if abs(den) < 1e-9: continue
    x = np.arange(lo[i, 0], hi[i, 0] + 1); y = np.arange(lo[i, 1], hi[i, 1] + 1)
    px, py = np.meshgrid(x + .5, y + .5)
    w1 = ((px - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (py - a[1])) / den
    w2 = ((b[0] - a[0]) * (py - a[1]) - (px - a[0]) * (b[1] - a[1])) / den
    m = (w1 >= -1e-4) & (w2 >= -1e-4) & (w1 + w2 <= 1 + 1e-4)
    if not m.any(): continue
    ix = (px[m] - .5).astype(int) % W_; iy = np.clip((py[m] - .5).astype(int), 0, H_ - 1)
    q = P[T[i, 0]] + w1[m][:, None] * (P[T[i, 1]] - P[T[i, 0]]) + w2[m][:, None] * (P[T[i, 2]] - P[T[i, 0]])
    tri[iy, ix] = i; pos[iy, ix] = q; bc[iy, ix, 0] = w1[m]; bc[iy, ix, 1] = w2[m]
print("raster", time.time() - t0, "covered", (tri >= 0).mean())
# how the paint's two directions run over the surface
e1, e2 = P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]
d1, d2 = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]
den = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]; den[np.abs(den) < 1e-9] = np.nan
dpu = (e1 * d2[:, 1:2] - e2 * d1[:, 1:2]) / den[:, None]; dpv = (e2 * d1[:, :1] - e1 * d2[:, :1]) / den[:, None]
np.savez(S + out, tri=tri, bc=bc, pos=pos, P=P, N=N, UV=UV, T=T, nb=nb, dpu=dpu, dpv=dpv)
