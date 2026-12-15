"""What every mouth's script shares: the head's skin closed round its lips, and the file the game reads (Character/Body/MouthShape.cs).

A place on the head is (x, f): x of the unit sphere, f its angle round the ear-to-ear axis, which the jaw turns about. Changing either keeps a point on
the round head, so a moving mouth never dents it. Every point has where it rests (x, f, r: r a share of the head's 0.35 m) and how far it goes (dx, df)
when the mouth is as far from its rest as it gets."""
import gzip, math, struct, numpy as np
from mathutils import Vector
from mathutils.geometry import delaunay_2d_cdt
R, LATS, LONS, V0, V1 = .35, 24, 36, .00446429, .13839285      # HeadMesh: its size, its rows and columns, its row of the paint


def at(x, f, r=1.0): q = np.sqrt(np.maximum(1 - x * x, 0)); return np.stack([x, q * np.sin(f), q * np.cos(f)], -1) * np.asarray(r)[..., None]
def smooth(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)
def unit(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


def skin_round(lips, hole, grid_from=.42):
    """The head's skin with a hole the shape of lips, an (m, 2) ring of (x, f); hole(x, f) says what is inside it. Fine by the lips, then coarser, and the
    plain head's own points from grid_from radians on, so the paint lies there as it does on a head with no mouth. Gives points (the ring first), faces."""
    ring = at(lips[:, 0], lips[:, 1]); m = len(ring)
    t, p = np.meshgrid(np.arange(1, LATS) / LATS * math.pi, np.arange(LONS) / LONS * 2 * math.pi, indexing="ij"); t, p = t.ravel(), p.ravel()
    grid = np.vstack([[0, 1, 0], [0, -1, 0], np.stack([np.sin(t) * np.cos(p), np.cos(t), np.sin(t) * np.sin(p)], 1)]); grid[np.abs(grid) < 1e-9] = 0
    def near(q): return np.array([np.arccos(np.clip(ring @ a, -1, 1)).min() for a in q])
    grid = grid[(near(grid) > grid_from) & ~hole(grid[:, 0], np.arctan2(grid[:, 1], grid[:, 2]))]
    n = 60000; i = np.arange(n) + .5; y = 1 - 2 * i / n; a = math.pi * (1 + 5 ** .5) * i; fib = np.stack([np.sqrt(1 - y * y) * np.cos(a), y, np.sqrt(1 - y * y) * np.sin(a)], 1)
    d = near(fib); ok = (d > .020) & (d < grid_from + .03) & ~hole(fib[:, 0], np.arctan2(fib[:, 1], fib[:, 2])); fib, d = fib[ok], d[ok]; want = np.clip(.030 + .16 * d, .030, .105); P = np.vstack([ring, grid])
    for k in np.argsort(want + 1e-3 * np.random.default_rng(1).random(len(want))):
        if ((P - fib[k]) ** 2).sum(1).min() > want[k] ** 2: P = np.vstack([P, fib[k]])
    # laid flat from the point furthest from the mouth, joined up there, and that point put back
    far = m + int(np.argmin(P[m:] @ unit(ring.mean(0)))); away = P[far]; rest = np.array([k for k in range(len(P)) if k != far]); ex = unit(np.cross(away, [0, 0, 1.0]) + 1e-9); ey = np.cross(away, ex)
    flat = np.stack([P[rest] @ ex, P[rest] @ ey], 1) / (1 - P[rest] @ away)[:, None]
    _, _, tri, orig, _, _ = delaunay_2d_cdt([Vector(q) for q in flat], [(k, (k + 1) % m) for k in range(m)], [], 0, 1e-9); tri = np.array([[rest[orig[q][0]] for q in f] for f in tri])
    c = unit(P[tri].mean(1)); tri = tri[~(hole(c[:, 0], np.arctan2(c[:, 1], c[:, 2])) & (tri < m).all(1))]
    edges = {}
    for f in tri:
        for q in range(3): e = (int(f[q]), int(f[(q + 1) % 3])); edges[frozenset(e)] = edges.get(frozenset(e), 0) + 1
    tri = np.vstack([tri, [[*e, far] for e, k in edges.items() if k == 1 and max(e) >= m]]); tri = outward(P, tri); k = len(np.unique(tri)); assert k == len(P), (k, len(P))
    sides = np.sort(np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]], tri[:, [2, 0]]]), 1); _, used = np.unique(sides, axis=0, return_counts=True); assert (used == 1).sum() == m and used.max() == 2, "the skin is torn"
    return P, tri


def outward(P, tri, seen_from=None):
    """Wound to face out from the head's middle, or towards seen_from."""
    a, b, c = P[tri[:, 0]], P[tri[:, 1]], P[tri[:, 2]]; n = np.cross(b - a, c - a); mid = (a + b + c) / 3; out = mid if seen_from is None else seen_from - mid
    return np.where(((n * out).sum(1) < 0)[:, None], tri[:, ::-1], tri)


def normals(P, tri):
    n = np.zeros_like(P); f = np.cross(P[tri[:, 1]] - P[tri[:, 0]], P[tri[:, 2]] - P[tri[:, 0]])
    for k in range(3): np.add.at(n, tri[:, k], f)
    return unit(n)


def turned(n, angle):
    """n turned about the ear-to-ear axis, as raising f by angle turns a place."""
    s, c = np.sin(angle), np.cos(angle); return np.stack([n[:, 0], c * n[:, 1] + s * n[:, 2], c * n[:, 2] - s * n[:, 1]], 1)


def paint_places(P, tri):
    """For every corner its place in the paint: round the head and from the crown down. A face over the seam runs on past 1 (the paint repeats); a pole takes the middle of its face."""
    p = P[tri]; u = np.arctan2(p[..., 2], p[..., 0]) / (2 * math.pi) % 1; pole = np.hypot(p[..., 0], p[..., 2]) < 1e-6; far = np.where(pole, -1, u).max(1) - np.where(pole, 2, u).min(1) > .5
    u[far] = np.where(u[far] < .5, u[far] + 1, u[far])
    for f, q in zip(*np.nonzero(pole)): u[f, q] = np.delete(u[f], q).mean()
    return np.stack([u, V0 + np.arccos(np.clip(p[..., 1], -1, 1)) / math.pi * (V1 - V0)], -1)


def write(path, opens, skin, skin_normals, skin_tri, parts):
    """opens: 1 where the mouth rests open, else 0. skin: (n, 5) x f r dx df. parts: [(points, normals, faces, colour)], colour 0 the dark inside, 1 the teeth. Faces wound outwards, as kit.outward winds them, which is how Unity wants them."""
    place = paint_places(at(skin[:, 0], skin[:, 1]), skin_tri); key = np.round(np.concatenate([skin_tri[..., None], place * 1e5], -1)).astype(int).reshape(-1, 3)
    _, first, corner = np.unique(key, axis=0, return_index=True, return_inverse=True); which = skin_tri.ravel()[first]
    S, SN, SU, ST = skin[which], skin_normals[which], place.reshape(-1, 2)[first], corner.reshape(-1, 3); row = [("a", "<i2", 5), ("n", "<i2", 3)]
    def points(p, n, extra, kind):
        out = np.zeros(len(p), row + kind); q = p * [1, 1 / math.pi, 1, 1, 1 / math.pi]; assert np.abs(q).max() <= 1.0001; out["a"], out["n"] = np.round(np.clip(q, -1, 1) * 32767), np.round(np.clip(n, -1, 1) * 32767); out["e"] = extra; return struct.pack("<i", len(p)) + out.tobytes()
    def faces(t): assert t.max() < 65536; return struct.pack("<i", t.size) + t.astype("<u2").tobytes()
    P, N, C, T, n = [], [], [], [], 0
    for p, q, t, c in parts: P.append(p); N.append(q); C.append(np.full(len(p), c)); T.append(t + n); n += len(p)
    data = struct.pack("<i", opens) + points(S, SN, np.round(SU * 32768), [("e", "<u2", 2)]) + faces(ST) + points(np.concatenate(P), np.concatenate(N), np.concatenate(C), [("e", "u1")]) + faces(np.concatenate(T))
    data = b"MTH1" + gzip.compress(data, 9, mtime=0); open(path, "wb").write(data); print("MOUTH", path.replace("\\", "/").split("/")[-1], "skin", len(ST), "parts", sum(len(t) for _, _, t, _ in parts), "points", len(S) + n, len(data) // 1024, "KB")
