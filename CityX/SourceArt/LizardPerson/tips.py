"""The fingertips drawn out to points: the finger's own skin, the same points and triangles, only moved."""
import sys, numpy as np
S = sys.argv[sys.argv.index("--") + 1]; B = np.load(S + "/body.npz"); W, BI = B["weights"], B["bones"]
def tb(v): return np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1).astype(np.float64)
P, N, T = tb(B["co"]), tb(B["no"]), B["tri"].astype(np.int64)[:, [0, 2, 1]]
inv = np.linalg.inv(B["bind"]); J = np.stack([-inv[:, 0, 3], -inv[:, 2, 3], inv[:, 1, 3]], 1); P0 = P.copy(); moved = np.zeros(len(P))
BACK, LONG, BEND = .7, 3.5, .34      # in finger radii: how far back the taper starts, its whole length, its curl toward the palm
for hand, first in ((5, 6), (18, 19)):
    for d in range(5):
        i = first + d * 2 + 1; mine = np.nonzero((W * (BI == i)).sum(1) > .5)[0]; q = P0[mine] - J[i]
        ax = q[np.linalg.norm(q, axis=1).argmax()]; ax = ax / np.linalg.norm(ax)
        for _ in range(4):           # through the middle of the finger, not its furthest point
            al = q @ ax; m = al > al.max() * .35; mid = q[m] - np.outer(al[m], ax); ax = ax * al.max() + mid.mean(0) * .6; ax /= np.linalg.norm(ax)
        al = q @ ax; c = q - np.outer(al, ax); band = (al > al.max() * .3) & (al < al.max() * .6); off = c[band].mean(0); rad = np.percentile(np.linalg.norm(c - off, axis=1)[band], 60)
        cap = al.max() - rad; a0 = cap - BACK * rad; on = al > a0; t = np.clip((al - cap) / rad, 0, 1)
        u = np.where(al < cap, (al - a0) / rad, BACK + np.arcsin(t)) / (BACK + np.pi / 2); u = np.clip(u, 0, 1)
        was = np.sqrt(np.maximum(1 - t ** 2, 1e-6)); k = np.where(u > .995, 1, (1 - u ** 1.6) / was)
        palm = np.array([-1.0 if hand == 5 else 1.0, 0, 0]); palm -= ax * (palm @ ax); palm /= np.linalg.norm(palm)
        new = off + (c - off) * np.minimum(k, 1.25)[:, None] + np.outer(a0 + LONG * rad * u, ax) + np.outer(BEND * rad * u ** 2, palm)
        P[mine[on]] = J[i] + new[on]; moved[mine[on]] = np.maximum(u[on], 1e-3); print("tip", i, "radius %.4f" % rad, "grown %.3f" % ((a0 + LONG * rad) - al.max()), "points", on.sum())
# the moved skin's own normals
_, iv = np.unique(np.round(P0, 5), axis=0, return_inverse=True); iv = iv.ravel(); f = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); n = np.zeros((iv.max() + 1, 3))
for k in range(3): np.add.at(n, iv[T[:, k]], f)
n = n[iv]; n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]; s = np.sign((n * N).sum(1).mean()); near = np.zeros(len(P), bool); hit = moved[T].max(1) > 0; near[T[hit].ravel()] = True
N[near] = s * n[near]; np.savez(S + "/tips.npz", P=P, N=N, moved=moved); print("sign", s, "points changed", near.sum())
