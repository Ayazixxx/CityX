"""Places on our own body, by name, for what is drawn on it: a cyclops's muscles (CyclopsPerson/muscles.py), a human's lines (HumanSkin/skin.py).

A place is (which limb, round it, along it). Round: 0 the front, 90 outward, 180 the back, -90 inward. Only the left half is written;
the right is its mirror. Blender's axes: the body faces -Y, its left is +X.
    T(round, height)   the trunk             U, F, L, S(round, 0 to 1)   upper arm, forearm, thigh, shin, from joint to joint
    V(round, up)       the shoulder's cap    Z(x, y)  the shoulders from inside upward     B, I(y, height)  the hand's back, its palm
"""
import math, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ARM, ELBOW, WRIST = (.35, 0, 1.90), (.465, 0, 1.39), (.545, 0, 1.033)
HIP, KNEE, ANKLE = (.17, 0, .90), (.17, 0, .518), (.17, 0, .135)
LIMBS = dict(U=(ARM, ELBOW), F=(ELBOW, WRIST), L=(HIP, KNEE), S=(KNEE, ANKLE))


def T(a, z): return ("T", a, z)
def U(a, t): return ("U", a, t)
def F(a, t): return ("F", a, t)
def L(a, t): return ("L", a, t)
def S(a, t): return ("S", a, t)
def V(a, e): return ("V", a, e)
def Z(x, y): return ("Z", x, y)
def B(y, z): return ("B", y, z)
def I(y, z): return ("I", y, z)


class Body:
    """Our body's surface, asked where a place is: its points and triangles, in Blender's axes."""
    def __init__(self, points, triangles): self.bvh = BVHTree.FromPolygons(points.tolist(), triangles.tolist())

    def nearest(self, p): return np.array(self.bvh.find_nearest(Vector(p))[0])

    def touch(self, p):
        """The skin nearest to a point: where, which way it faces, and which of the triangles it is."""
        where, faces, which, _ = self.bvh.find_nearest(Vector(p)); return np.array(where), np.array(faces), which

    def ray(self, o, d):
        hit = self.bvh.ray_cast(Vector(o), Vector(d).normalized(), 2.0)[0]
        return np.array(hit) if hit is not None else self.nearest(o)

    def limb(self, j0, j1, deg, t):
        j0, j1 = np.array(j0, float), np.array(j1, float); ax = (j1 - j0) / np.linalg.norm(j1 - j0); out = np.array([1., 0, 0]); out -= ax * (out @ ax); out /= np.linalg.norm(out); r = math.radians(deg)
        return self.ray(j0 + (j1 - j0) * t, out * math.sin(r) + np.array([0, -1., 0]) * math.cos(r))

    def place(self, c):
        k, p, q = c; r = math.radians(p)
        if k == "T": return self.ray((0, 0, q), (math.sin(r), -math.cos(r), 0))
        if k in LIMBS: return self.limb(*LIMBS[k], p, q)
        if k == "V": e = math.radians(q); return self.ray((.35, 0, 1.86), (math.sin(r) * math.cos(e), -math.cos(r) * math.cos(e), math.sin(e)))
        if k == "Z": return self.ray((p, q, 1.80), (0, 0, 1))
        if k in "BI": return self.ray((.56, p, q), (1 if k == "B" else -1, 0, 0))
        if k == "G": return self.ray((p, q, .02), (0, 0, 1))


def spline(pts, n):
    """Through the points, evenly along it."""
    p = np.array(pts); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); out = []
    for i in range(1, len(p) - 2):
        t = np.linspace(0, 1, 24, endpoint=False)[:, None]; p0, p1, p2, p3 = p[i - 1:i + 3]
        out.append(.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t ** 2 + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    c = np.vstack(out + [p[-2:-1]]); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]; s = np.linspace(0, d[-1], n)
    return np.stack([np.interp(s, d, c[:, k]) for k in range(3)], 1)
