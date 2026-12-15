"""The Meshy figure's scales, one by one: every hill of its surface with a real valley round it, where it lies on our body."""
import sys, time, numpy as np, mathutils
S = sys.argv[sys.argv.index("--") + 1]
t0 = time.time()
d = np.load(S + "/liz_a.npz"); v, h, act = d["v"].astype(np.float64), d["h"].astype(np.float64), d["act"].astype(np.float64)
t = d["t"]; n = len(v)
R = np.load(S + "/raster.npz"); P, N = R["P"], R["N"]
tree = mathutils.kdtree.KDTree(len(P))
for i, p in enumerate(P): tree.insert(p, i)
tree.balance()
E = np.vstack([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]); D = np.vstack([E, E[:, ::-1]]); deg = np.bincount(D[:, 0], minlength=n)
k = h / (act + 3e-4)                       # every scale as tall as the next, deep plates and faint ones alike
for _ in range(10): k = .5 * k + .5 * np.bincount(D[:, 0], k[D[:, 1]], n) / deg
k += np.arange(n) * 1e-13
# each point climbs to the top of its hill
o = np.lexsort((k[D[:, 1]], D[:, 0])); last = np.cumsum(deg) - 1; best = D[o][last, 1]
up = np.where(k[best] > k, best, np.arange(n))
while True:
    j = up[up]
    if (j == up).all(): break
    up = j
# hills with no real valley between them are one scale
a, b = up[E[:, 0]], up[E[:, 1]]; m = a != b; sad = np.minimum(k[E[m, 0]], k[E[m, 1]]); a, b = a[m], b[m]
o = np.argsort(-sad); par = {}
def root(x):
    while par.get(x, x) != x: par[x] = par.get(par[x], par[x]); x = par[x]
    return x
DEPTH = .45
for x, y, s_ in zip(a[o].tolist(), b[o].tolist(), sad[o].tolist()):
    x, y = root(x), root(y)
    if x == y: continue
    if k[x] < k[y]: x, y = y, x
    if k[y] - s_ < DEPTH: par[y] = x
tops = np.unique(up); rt = {x: root(x) for x in tops.tolist()}
lut = np.arange(n); lut[tops] = [rt[x] for x in tops.tolist()]; lab = lut[up]
ids, inv = np.unique(lab, return_inverse=True)
fa = np.linalg.norm(np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]), axis=1) / 6
va = np.bincount(t.ravel(), np.repeat(fa, 3), n)
ar = np.bincount(inv, va); c = np.stack([np.bincount(inv, va * v[:, i]) for i in range(3)], 1) / ar[:, None]; ma = np.bincount(inv, va * act) / ar
mx = np.zeros(len(ids)); np.maximum.at(mx, inv, np.linalg.norm(v - c[inv], axis=1))
near = [tree.find(p) for p in c]; dist = np.array([x[2] for x in near]); idx = np.array([x[1] for x in near])
ok = (dist < .035) & (ar > 1e-4) & (ar < 9e-3) & (ma > .0007) & (np.pi * mx ** 2 / ar < 5)
print("hills", len(ids), "scales on the body", ok.sum(), "t", time.time() - t0)
np.savez(S + "/cells.npz", c=c[ok], on=P[idx[ok]], no=N[idx[ok]], ar=ar[ok], act=ma[ok])
