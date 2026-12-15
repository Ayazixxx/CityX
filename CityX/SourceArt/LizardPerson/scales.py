"""The scales: the Meshy figure's own where it has them, new ones grown between them everywhere else, drawn into a colour and a normal map.

args: <work folder> [hand: the hands' own texture]
"""
import bpy, sys, time, numpy as np, mathutils
S = sys.argv[sys.argv.index("--") + 1]
rng = np.random.default_rng(7); t0 = time.time()
HAND = "hand" in sys.argv; R = np.load(S + ("/raster_hand.npz" if HAND else "/raster.npz")); P, N, T, tri, bc, pos = R["P"], R["N"], R["T"], R["tri"], R["bc"], R["pos"]
C = np.load(S + "/cells.npz"); L = np.load(S + "/liz_a.npz")
def ss(a, b, x): x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)
def kd(p):
    k = mathutils.kdtree.KDTree(len(p))
    for i, q in enumerate(p): k.insert(q, i)
    k.balance(); return k
# which finger a place is on (-1: none), so no scale of one finger reaches over onto the next
BD = np.load(S + "/body.npz"); BP = np.load(S + "/raster.npz")["P"][:len(BD["co"])]; mb = BD["bones"][np.arange(len(BP)), BD["weights"].argmax(1)]
dg = np.full(len(BP), -1); fg = ((mb >= 6) & (mb <= 15)) | ((mb >= 19) & (mb <= 28)); dg[fg] = np.where(mb[fg] < 16, (mb[fg] - 6) // 2, 5 + (mb[fg] - 19) // 2); bt_ = kd(BP)
def digit(p): return np.array([dg[bt_.find(q)[1]] for q in p])
# ---- the scales kept from the model: not the face's (eyes, teeth, the cheeks squeezed round them), not the fingers'
on, size = C["on"].copy(), np.sqrt(C["ar"])
headed = on[:, 2] > 1.95
face_ok = (on[:, 2] > 2.40) & (on[:, 1] < -.05)
keep = np.where(headed, face_ok, ~((np.abs(on[:, 0]) > .44) & (on[:, 2] < 1.03))) & ~((on[:, 2] < .14))
# the neck's crease and the armpits are the smoothing's own marks
keep &= ~((on[:, 2] > 1.83) & ~headed)
on, size = on[keep], size[keep]
# how big a scale is at a place: as the model's nearest are, the left and right alike, the back as the front
def want(p):
    q = np.c_[np.abs(p[:, 0]), -np.abs(p[:, 1]), p[:, 2]]
    r = np.empty(len(p))
    for i, x in enumerate(q):
        f = szt.find_n(x, 7); r[i] = np.mean([sz[j[1]] for j in f])
    head = p[:, 2] > 1.97
    r = np.clip(r, .026, .056)
    up = ss(1.95, 2.45, p[:, 2]); r[head] = (.040 + .018 * up)[head]
    hand = (np.abs(p[:, 0]) > .44) & (p[:, 2] < 1.06); r[hand] = .021; dgt = np.zeros(len(p), int) - 1; dgt[hand] = digit(p[hand]); r[dgt >= 0] = .0155
    foot = p[:, 2] < .13; r[foot] = .027
    return r
sq = np.c_[np.abs(on[:, 0]), -np.abs(on[:, 1]), on[:, 2]]; sz = size; szt = kd(sq)
ar = np.linalg.norm(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]), axis=1)
def sample(n):
    k = rng.choice(len(T), n, p=ar / ar.sum()); a, b = rng.random(n), rng.random(n); f = a + b > 1; a[f], b[f] = 1 - a[f], 1 - b[f]
    p = P[T[k, 0]] + a[:, None] * (P[T[k, 1]] - P[T[k, 0]]) + b[:, None] * (P[T[k, 2]] - P[T[k, 0]]); return p
if HAND: T0 = T; R0 = np.load(S + "/raster.npz"); P, T, N0 = R0["P"], R0["T"], N; ar = np.linalg.norm(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]), axis=1)
cand = sample(120000)
if HAND: P, T = R["P"], T0
# not where body and head are inside each other
inside = (np.linalg.norm(cand - [0, 0, 2.251], axis=1) < .343); cand = cand[~inside]
r = want(cand); g = {}; G = .07
def cellof(p): return tuple(np.floor(p / G).astype(int))
pts, rad = [], []
def put(p, q): g.setdefault(cellof(p), []).append(len(pts)); pts.append(p); rad.append(q)
for p, q in zip(on, size): put(p, q)
fixed = len(pts)
for p, q in zip(cand, r):
    c = cellof(p); good = True
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            for dz in (-1, 0, 1):
                for j in g.get((c[0] + dx, c[1] + dy, c[2] + dz), ()):
                    if ((p - pts[j]) ** 2).sum() < (.5 * (q + rad[j]) * .92) ** 2: good = False; break
                if not good: break
            if not good: break
        if not good: break
    if good: put(p, q)
pts, rad = np.array(pts), np.array(rad); print("scales", fixed, "kept", len(pts) - fixed, "new", time.time() - t0)
for _ in range(6):
    k = kd(pts); a = np.fromiter((k.find(x)[1] for x in cand), int, len(cand)); w = 1 / r ** 2
    cnt = np.bincount(a, w, len(pts)); m = np.stack([np.bincount(a, w * cand[:, i], len(pts)) for i in range(3)], 1) / np.maximum(cnt, 1e-9)[:, None]
    mv = (np.arange(len(pts)) >= fixed) & (cnt > 0); pts[mv] = m[mv]
np.savez(S + "/seeds.npz", pts=pts, rad=rad, fixed=fixed)
# ---- every texel's scale
yy, xx = np.nonzero(tri >= 0); p = pos[yy, xx].astype(np.float64); k = kd(pts); K = 8
near = np.empty((len(p), K), np.int32)
for i, q in enumerate(p): near[i] = [f[1] for f in k.find_n(q, K)]
w = (.42 * rad) ** 2; sd = digit(pts); low = np.nonzero((np.abs(p[:, 0]) > .36) & (p[:, 2] < 1.13))[0]; td = np.full(len(p), -1); td[low] = digit(p[low])
pw = ((p[:, None] - pts[near]) ** 2).sum(2) - w[near]
other = (td[:, None] >= 0) & (sd[near] >= 0) & (sd[near] != td[:, None]); pw[other] = 1e3
first = pw.argmin(1); ci = near[np.arange(len(p)), first]; pi = pw[np.arange(len(p)), first]
gap = np.linalg.norm(pts[near] - pts[ci][:, None], axis=2); gap[gap < 1e-9] = np.inf
bj = np.where(np.isinf(gap), 9., (pw - pi[:, None]) / (2 * gap)); fine = np.minimum(1, rad[ci] / .030); RC = (.0034 * fine)[:, None]
b = np.maximum(-RC[:, 0] * np.log(np.exp(-np.minimum(bj / RC, 500)).sum(1) + 1e-300), 0)                       # the nearest border, its corners rounded off
H = .0052 * fine * (1 - np.exp(-(b / (.0082 * fine)) ** 1.15)); dark = 1 - ss(.07, 1, b / (.0056 * fine))
tone = np.random.default_rng(3).normal(0, 1, len(pts))[ci]
# ---- the chest and the belly: the model's own plates as they are
front = ss(.06, .12, -p[:, 1]) * (1 - ss(.205, .245, np.abs(p[:, 0]))) * ss(1.00, 1.06, p[:, 2]) * (1 - ss(1.78, 1.83, p[:, 2]))
q = np.nonzero(front > 0)[0]; lv, lh = L["v"], L["h"]
m = (lv[:, 1] < -.10) & (np.abs(lv[:, 0]) < .30) & (lv[:, 2] > .95) & (lv[:, 2] < 1.95); lv, lh = lv[m] * [1, 0, 1], lh[m]; lt = kd(lv)   # straight back from in front
rh = np.empty(len(q))
for i, j in enumerate(q):
    f = lt.find_n((p[j, 0], 0, p[j, 2]), 4); ww = np.array([1 / (x[2] + 1e-4) ** 2 for x in f]); rh[i] = (ww * [lh[x[1]] for x in f]).sum() / ww.sum()
fr = front[q]; H[q] = H[q] * (1 - fr) + np.clip(rh + .0028, -.004, .006) * fr; dark[q] = dark[q] * (1 - fr) + (1 - ss(-.0042, -.0006, rh)) * fr
Him = np.zeros(tri.shape, np.float32); Him[yy, xx] = H
# ---- normals: the height's slope over the surface, in the paint's own directions
n0 = (1 - bc.sum(2))[yy, xx][:, None] * N[T[tri[yy, xx], 0]] + bc[yy, xx, 0][:, None] * N[T[tri[yy, xx], 1]] + bc[yy, xx, 1][:, None] * N[T[tri[yy, xx], 2]]
n0 /= np.linalg.norm(n0, axis=1)[:, None]
cov = tri >= 0
def diff(im, ax):
    a, b_ = np.roll(im, -1, ax), np.roll(im, 1, ax); ca, cb = np.roll(cov, -1, ax), np.roll(cov, 1, ax)
    # a neighbour a long way off on the body is another island
    pa = np.linalg.norm(np.roll(pos, -1, ax) - pos, axis=2) < .03; pb = np.linalg.norm(np.roll(pos, 1, ax) - pos, axis=2) < .03
    ca &= pa; cb &= pb
    return np.where(ca & cb, (a - b_) / 2, np.where(ca, a - im, np.where(cb, im - b_, 0)))
hu, hv = diff(Him, 1)[yy, xx], diff(Him, 0)[yy, xx]
du, dv = np.nan_to_num(R["dpu"][tri[yy, xx]]), np.nan_to_num(R["dpv"][tri[yy, xx]])
E, F, G_ = (du * du).sum(1), (du * dv).sum(1), (dv * dv).sum(1); det = np.maximum(E * G_ - F * F, 1e-16)
grad = ((hu * G_ - hv * F) / det)[:, None] * du + ((hv * E - hu * F) / det)[:, None] * dv
gl = np.linalg.norm(grad, axis=1); grad *= (np.minimum(gl, 1.3) / np.maximum(gl, 1e-9))[:, None]
nn = n0 - grad; nn /= np.linalg.norm(nn, axis=1)[:, None]
tn = du - n0 * (du * n0).sum(1)[:, None]; tn /= np.maximum(np.linalg.norm(tn, axis=1), 1e-12)[:, None]
bt = np.cross(n0, tn); sg = np.sign((bt * dv).sum(1)); sg[sg == 0] = 1; bt *= sg[:, None]
ts = np.stack([(nn * tn).sum(1), (nn * bt).sum(1), (nn * n0).sum(1)], 1)
# ---- colour
base, deep, pale = np.array([.135, .165, .075]), np.array([.030, .038, .018]), np.array([.36, .34, .19])
belly = ss(.10, .17, -p[:, 1]) * (1 - ss(.15, .225, np.abs(p[:, 0]))) * ss(.80, .95, p[:, 2]) * (1 - ss(1.78, 1.86, p[:, 2]))
col = base * (1 + .16 * np.clip(tone, -2, 2))[:, None]; col = col * (1 - belly)[:, None] + pale * (1 + .05 * np.clip(tone, -2, 2))[:, None] * belly[:, None]
col = col * (1 - .82 * dark)[:, None] + deep * (.82 * dark)[:, None]; col = np.clip(col, 0, 1)
def spread(im, c, k=6):
    im, c = im.copy(), c.copy()
    for _ in range(k):
        for ax, st in ((0, 1), (0, -1), (1, 1), (1, -1)):
            a, cc = np.roll(im, st, ax), np.roll(c, st, ax); m = ~c & cc; im[m] = a[m]; c |= m
    return im
def save(name, vals, fill, space):
    im = np.empty(tri.shape + (4,), np.float32); im[..., 3] = 1; im[..., :3] = fill; im[yy, xx, :3] = vals; im[..., :3] = spread(im[..., :3], cov)
    i = bpy.data.images.new(name, tri.shape[1], tri.shape[0], float_buffer=False); i.colorspace_settings.name = space
    i.pixels.foreach_set(im.ravel()); i.filepath_raw = S + "/" + name + ".png"; i.file_format = 'PNG'; i.save()
pre = "lizardhand" if HAND else "lizard"; save(pre + "_colour", np.where(col <= .0031308, col * 12.92, 1.055 * col ** (1 / 2.4) - .055), .3, 'sRGB')
save(pre + "_normal", ts * .5 + .5, np.array([.5, .5, 1]), 'Non-Color')
print("done", time.time() - t0)
