"""The muscles drawn: how far each place of the body stands in or out, the lines between them and the strokes along them.

args: <work folder> [hand: the hands' own unwrap]. Reads what SpeciesTools make of our body (tips.npz, raster.npz); writes flesh.npz, or flesh_hand.npz"""
import bpy, math, os, sys, time, numpy as np
from mathutils import Vector, kdtree
from mathutils.bvhtree import BVHTree
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import muscles as M
a = sys.argv[sys.argv.index("--") + 1:]; W = a[0]; HAND = "hand" in a; t0 = time.time()
BODY = np.load(W + "/body.npz"); Q = np.load(W + "/tips.npz"); P0, N0, TRI = Q["P"], Q["N"], BODY["tri"].astype(np.int64)[:, [0, 2, 1]]
bvh = BVHTree.FromPolygons(P0.tolist(), TRI.tolist())
def ss(p, q, x): x = np.clip((x - p) / (q - p), 0, 1); return x * x * (3 - 2 * x)

# ---- the table's places, on the body
def ray(o, d):
    hit = bvh.ray_cast(Vector(o), Vector(d).normalized(), 2.0)[0]
    return np.array(hit if hit is not None else bvh.find_nearest(Vector(o))[0])
def limb(j0, j1, deg, t):
    j0, j1 = np.array(j0, float), np.array(j1, float); ax = (j1 - j0) / np.linalg.norm(j1 - j0); out = np.array([1., 0, 0]); out -= ax * (out @ ax); out /= np.linalg.norm(out); r = math.radians(deg)
    return ray(j0 + (j1 - j0) * t, out * math.sin(r) + np.array([0, -1., 0]) * math.cos(r))
def place(c):
    k, p, q = c; r = math.radians(p)
    if k == "T": return ray((0, 0, q), (math.sin(r), -math.cos(r), 0))
    if k in "UFLS": return limb(*dict(U=(M.ARM, M.ELBOW), F=(M.ELBOW, M.WRIST), L=(M.HIP, M.KNEE), S=(M.KNEE, M.ANKLE))[k], p, q)
    if k == "V": e = math.radians(q); return ray((.35, 0, 1.86), (math.sin(r) * math.cos(e), -math.cos(r) * math.cos(e), math.sin(e)))
    if k == "Z": return ray((p, q, 1.80), (0, 0, 1))
    if k in "BI": return ray((.56, p, q), (1 if k == "B" else -1, 0, 0))
    if k == "G": return ray((p, q, .02), (0, 0, 1))
def spline(pts, n):
    """Through the points, evenly along it."""
    p = np.array(pts); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); out = []
    for i in range(1, len(p) - 2):
        t = np.linspace(0, 1, 24, endpoint=False)[:, None]; p0, p1, p2, p3 = p[i - 1:i + 3]
        out.append(.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t ** 2 + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    c = np.vstack(out + [p[-2:-1]]); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]; s = np.linspace(0, d[-1], n)
    return np.stack([np.interp(s, d, c[:, k]) for k in range(3)], 1)
NS, NU = 72, 25; built = []
for m in M.MUSCLES:
    rails = np.stack([spline([place(c) for c in r], NS) for r in m["rails"]]); u = np.linspace(0, 1, NU); g = np.empty((NU, NS, 3)); k = np.linspace(0, 1, len(rails))
    for s in range(NS): g[:, s] = np.stack([np.interp(u, k, rails[:, s, j]) for j in range(3)], 1) if len(rails) == 2 else spline(rails[:, s], NU)
    g = np.array([bvh.find_nearest(Vector(p))[0] for p in g.reshape(-1, 3)]).reshape(NU, NS, 3)
    for _ in range(8):       # the creases of the armpit and the hip would crumple it
        g[:, 1:-1] = (g[:, :-2] + 2 * g[:, 1:-1] + g[:, 2:]) / 4; g[1:-1] = (g[:-2] + 2 * g[1:-1] + g[2:]) / 4
    gu, gs = np.gradient(g, u, axis=0), np.gradient(g, np.linspace(0, 1, NS), axis=1); wide = np.linalg.norm(gu, axis=2).mean(0); long = np.linalg.norm(gs, axis=2).mean()
    tree = kdtree.KDTree(NU * NS); [tree.insert(p, i) for i, p in enumerate(g.reshape(-1, 3))]; tree.balance()
    built.append(dict(m, g=g.reshape(-1, 3), gu=gu.reshape(-1, 3), gs=gs.reshape(-1, 3), wide=wide, long=long, tree=tree, lo=g.min((0, 1)) - .012, hi=g.max((0, 1)) + .012, seed=len(built)))
print("muscles", len(built), "%.0f s" % (time.time() - t0))

# ---- what lies under a place: height (millimetres), how far it is from its muscle's edge and from the nearest stroke (metres), whether it is a cord
def strokes_of(m):
    """Where its strokes are: how far across, from where to where along it, how thick."""
    r = np.random.default_rng(100 + m["seed"]); n = m["strokes"]; at = (np.arange(n) + 1) / (n + 1) + r.uniform(-.05, .05, n) / max(n, 1); first = r.uniform(.14, .38, n); return [(q, a, min(.88, a + r.uniform(.34, .52)), r.uniform(.0040, .0054)) for q, a in zip(at, first)]
def flesh(p):
    p = p.copy(); p[:, 0] = np.abs(p[:, 0]); n = len(p); best, edge, ink, cord, who, shine = np.full(n, 3.0), np.full(n, .05), np.full(n, .05), np.zeros(n), np.full(n, -1), np.full(n, -1.0)
    for m in built:
        c = np.nonzero(((p >= m["lo"]) & (p <= m["hi"])).all(1))[0]
        if not len(c): continue
        find = m["tree"].find; near = np.fromiter((find(x)[1] for x in p[c].tolist()), np.int64, len(c)); d = p[c] - m["g"][near]; gu, gs = m["gu"][near], m["gs"][near]
        uu, vv, uv = (gu * gu).sum(1), (gs * gs).sum(1), (gu * gs).sum(1); du, dv = (d * gu).sum(1), (d * gs).sum(1); det = np.maximum(uu * vv - uv * uv, 1e-14)
        u = (near // NS) / (NU - 1) + (du * vv - dv * uv) / det; s = (near % NS) / (NS - 1) + (dv * uu - du * uv) / det
        on = (u > 0) & (u < 1) & (s > 0) & (s < 1) & (np.linalg.norm(d, axis=1) < .02); c, u, s = c[on], u[on], s[on]
        if not len(c): continue
        wide = np.interp(s, np.linspace(0, 1, NS), m["wide"]); ends = np.minimum(s, 1 - s) * m["long"]; e = np.minimum(np.minimum(u, 1 - u) * wide, ends)
        h = m["layer"] + m["bulge"] * np.maximum(1 - np.abs(2 * u - 1) ** m["square"], 0) ** .62 * (np.sin(np.pi * s) ** .55 * .72 + .28) * (ss(0, .014, ends) * .85 + .15)
        near_ink = np.full(len(c), .05)
        for q, a, b, thick in strokes_of(m):
            x = np.clip((s - a) / (b - a), 0, 1); near_ink = np.minimum(near_ink, np.where((s > a) & (s < b), np.abs(u - q) * wide - thick * np.sin(np.pi * x) ** .7, .05))
        # the light a cartoonist puts on a muscle: one clean patch, off its middle, toward the top and the front
        n_ = m["strokes"]; at, share = (.42, .20) if not n_ else ((n_ // 2 + .5) / (n_ + 1), .30 / (n_ + 1)); a, b = (.20, .62) if m["square"] < 3 else (.16, .46); share = share if m["square"] < 3 else .30
        half = np.clip(wide * share, .004, .030); x = np.clip((s - a) / (b - a), 0, 1); lit = np.where((s > a) & (s < b) & (not m["cord"]), half * np.sin(np.pi * x) ** .6 - np.abs(u - at) * wide, -1.0); lit = np.where(near_ink < .0055, -1.0, lit)
        win = h > best[c]; w = c[win]; best[w], edge[w], ink[w], cord[w], who[w], shine[w] = h[win], e[win], near_ink[win], m["cord"], m["seed"], lit[win]
    return dict(height=best, edge=edge, ink=ink, cord=cord, who=who, shine=shine)
if not HAND:
    v = flesh(P0); np.savez(W + "/flesh_points.npz", **v); print("points %.0f s" % (time.time() - t0), "bare", (v["who"] < 0).mean())
R = np.load(W + ("/raster_hand.npz" if HAND else "/raster.npz")); tri, pos = R["tri"], R["pos"]; step = 2 if "draft" in a else 1; yy, xx = np.nonzero(tri >= 0)
if "draft" in a: k = (yy % 2 == 0) & (xx % 2 == 0); yy, xx = yy[k], xx[k]
body = tri[yy, xx] < len(TRI) if not HAND else np.ones(len(yy), bool); yy, xx = yy[body], xx[body]
out = flesh(pos[yy, xx].astype(np.float64)); np.savez(W + ("/flesh_hand.npz" if HAND else "/flesh.npz"), yy=yy, xx=xx, **out); print("texels", len(yy), "%.0f s" % (time.time() - t0), "bare", (out["who"] < 0).mean())
