"""Smooth solid pieces for a machine: turned shapes and lofts with rounded edges, each with its bones, its paint and its own clean shading.
Blender's axes: x the body's left, y backward, z up."""
import numpy as np

TURN = 2 * np.pi


def ss(a, b, x):
    x = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)


def unit(v):
    v = np.asarray(v, float); return v / np.linalg.norm(v)


def rounded(points, radii, steps=2):
    """A profile with each corner turned into an arc: radii one for every point (0 keeps it sharp)."""
    p = [np.array(q, float) for q in points]; out = []
    for i, q in enumerate(p):
        r = radii[i] if np.ndim(radii) else radii
        if i == 0 or i == len(p) - 1 or r <= 0: out.append(q); continue
        a, b = p[i - 1] - q, p[i + 1] - q; la, lb = np.linalg.norm(a), np.linalg.norm(b); a, b = a / la, b / lb
        t = min(r, la * .49, lb * .49)
        for k in range(steps + 1):          # a quadratic bend from one side to the other: near enough an arc
            u = k / steps; out.append((1 - u) ** 2 * (q + a * t) + 2 * u * (1 - u) * q + u * u * (q + b * t))
    return np.array(out)


class Model:
    """The pieces, put together: points, normals, paint and bones for each, ready for the game."""

    def __init__(self): self.pieces = []

    def add(self, name, rings, bones, paint, colour, split=40.0, inward=False):
        """rings (m, n, 3): rings of n points, each joined to the next; the first and last close to a point. bones: {name: weight} or a function
        of the points giving one. paint: a function (points, faces' corners) -> places, or None for a cell of its own. colour: its name."""
        m, n = rings.shape[:2]; p = rings.reshape(-1, 3); i, j = np.meshgrid(np.arange(m - 1), np.arange(n), indexing="ij"); i, j = i.ravel(), j.ravel(); k = (j + 1) % n
        a, b, c, d = i * n + j, i * n + k, (i + 1) * n + k, (i + 1) * n + j
        f = np.vstack([np.stack([a, b, c], 1), np.stack([a, c, d], 1)])
        grid = np.vstack([np.stack([np.stack([i, j], 1), np.stack([i, j + 1], 1), np.stack([i + 1, j + 1], 1)], 1), np.stack([np.stack([i, j], 1), np.stack([i + 1, j + 1], 1), np.stack([i + 1, j], 1)], 1)])
        # points that coincide are one (a ring closed to a point)
        _, first, same = np.unique(np.round(p, 6), axis=0, return_index=True, return_inverse=True); f = first[same.ravel()][f]
        ok = (f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 2] != f[:, 0]); f, grid = f[ok], grid[ok]
        cross = np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]]); good = np.linalg.norm(cross, axis=1) > 1e-11; f, grid, cross = f[good], grid[good], cross[good]
        if np.einsum("ij,ij->", p[f[:, 0]] - p[f].mean((0, 1)), cross) * (-1 if inward else 1) < 0: f, grid, cross = f[:, ::-1], grid[:, ::-1], -cross      # facing out; the inside of a shell in
        face = cross / np.linalg.norm(cross, axis=1)[:, None]
        # each corner's normal: the faces round its point that are not across an edge, the bigger the more
        corner = f.ravel(); of = np.repeat(np.arange(len(f)), 3); order = np.argsort(corner, kind="stable"); start = np.searchsorted(corner[order], np.arange(len(p) + 1)); no = np.zeros((len(corner), 3)); lim = np.cos(np.radians(split))
        for v in np.unique(corner):
            c_ = order[start[v]:start[v + 1]]; g = of[c_]; near = face[g] @ face[g].T > lim
            for _ in range(4): near = near @ near          # a rounded edge is one smooth run, however far it turns
            no[c_] = near @ cross[g]
        no /= np.linalg.norm(no, axis=1)[:, None]
        w = bones(p) if callable(bones) else {k_: np.full(len(p), float(v_)) for k_, v_ in bones.items()}
        self.pieces.append(dict(name=name, p=p, f=f, no=no.reshape(-1, 3, 3), grid=grid, shape=(m, n), w=w, paint=paint, colour=colour)); return self

    def turned(self, name, at, axis, profile, bones, paint=None, colour="steel", n=24, front=(0, -1, 0), bend=None, split=40.0, inward=False):
        """A shape turned about a line: profile of (along, radius). front: where the first column of points is. bend(s, r, angle) -> s moves it along."""
        axis = unit(axis); x = np.array(front, float); x = x - axis * (x @ axis); x = unit(x) if np.linalg.norm(x) > 1e-6 else unit(np.cross(axis, [1, 0, 0.1])); y = np.cross(axis, x)
        t = np.arange(n) / n * TURN; s, r = profile[:, 0][:, None], np.maximum(profile[:, 1], 0)[:, None]; s = np.broadcast_to(s, (len(profile), n)); r = np.broadcast_to(r, s.shape)
        if bend is not None: s = bend(s, r, t[None, :])
        ring = np.asarray(at, float) + s[..., None] * axis + (r * np.cos(t))[..., None] * x + (r * np.sin(t))[..., None] * y
        return self.add(name, ring, bones, paint, colour, split, inward)

    def tube(self, name, points, radius, bones, colour="dark", n=9, ribs=0, rib=.16, steps=8):
        """A round hose along a curve through points, ribbed if asked."""
        q = np.array(points, float); steps = ribs * 6 + 1 if ribs else steps; u = np.linspace(0, 1, steps)
        c = curve(q, u); d = np.gradient(c, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; side = unit(np.cross(d[0], [.13, 1, .07])); rings = [np.repeat(c[:1], n, 0)]
        t = np.arange(n) / n * TURN
        for k in range(steps):
            side = unit(side - d[k] * (side @ d[k])); up = np.cross(d[k], side); r = radius * (1 + (rib * np.cos(u[k] * ribs * TURN) if ribs else 0)); rings.append(c[k] + r * (np.cos(t)[:, None] * side + np.sin(t)[:, None] * up))
        rings.append(np.repeat(c[-1:], n, 0)); return self.add(name, np.array(rings), bones, None, colour, 60)


def curve(q, u):
    """The Bezier curve through the control points q."""
    q = np.repeat(q[None], len(u), 0)
    while q.shape[1] > 1: q = q[:, :-1] * (1 - u)[:, None, None] + q[:, 1:] * u[:, None, None]
    return q[:, 0]


def disc(half, radius, edge=.005, boss=0.0, high=.004, ring=0.0):
    """A thick round plate's profile from its plain back to its face, which has a raised middle (boss) and a groove round it (ring)."""
    face = [(half, radius), (half, ring + .004), (half - .004, ring), (half, ring - .004), (half, boss + .002), (half + high, boss - .002), (half + high, 0)]
    return np.vstack([rounded([(-half, 0), (-half, radius), face[0], face[1]], [0, edge * .6, edge, 0], 2), face[2:]])
