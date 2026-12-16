"""The skin over the bones: our body's points where bones.py puts them, and a picture of what is too fine for them.

args: <work folder> thin  writes tips.npz, our body thinned, for raster.py
      <work folder>       writes gaunt.npz (points, normals) and relief.npy (1792 x 768: how the surface bends across and along, how light it is, 1)"""
import os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import bones as G
a = sys.argv[sys.argv.index("--") + 1:]; W = a[0]; B = np.load(W + "/body.npz")
def blender(v): return np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1).astype(np.float64)
BONES, WEIGHTS = B["bones"].astype(int), B["weights"].astype(float); MAIN = BONES[np.arange(len(BONES)), WEIGHTS.argmax(1)]
if "thin" in a: p, n = G.thinned(blender(B["co"]), blender(B["no"]), BONES, WEIGHTS); np.savez(W + "/tips.npz", P=p, N=n); sys.exit()
R, nb = np.load(W + "/raster.npz"), len(BONES); P0, N0, T = R["P"][:nb], R["N"][:nb], R["T"][:len(B["tri"])]; LINE = .46
# A row of the body's paint is too tall to draw on at some places (the tops of the shoulders): there the points carry the bend, elsewhere the picture does.
drawn = G.ss(.012, .007, np.nan_to_num(np.linalg.norm(R["dpv"][:len(T)], axis=1) * 2, nan=1))
def bent(p, n, main, u, v):
    """The bend of the surface there along two ways on it."""
    e = .0015; return np.stack([-(G.shown(p + w * e, main)[0] - G.shown(p - w * e, main)[0]) / (2 * e) for w in (u, v)], 1)
def held(t): l = np.linalg.norm(t, axis=1); t = t * (.8 * np.tanh(l / .8) / np.maximum(l, 1e-9))[:, None]; return t / np.sqrt(1 + (t ** 2).sum(1))[:, None]
def unit(v): return v / np.maximum(np.linalg.norm(v, axis=1), 1e-12)[:, None]
at = np.zeros(nb); many = np.zeros(nb)
for k in range(3): np.add.at(at, T[:, k], drawn); np.add.at(many, T[:, k], 1)
_, same = np.unique(np.round(blender(B["co"]), 5), axis=0, return_inverse=True); same = same.ravel(); at = (np.bincount(same, at) / np.maximum(np.bincount(same, many), 1))[same]
h, _ = G.shown(P0, MAIN); u = unit(np.cross(N0, np.where(np.abs(N0[:, 2:]) < .9, [[0, 0, 1.]], [[1., 0, 0]]))); v = np.cross(N0, u); t = held(bent(P0, N0, MAIN, u, v)) * (1 - at)[:, None]
np.savez(W + "/gaunt.npz", P=P0 + N0 * h[:, None], N=unit(N0 + u * t[:, :1] + v * t[:, 1:])); print("in %.0f mm, out %.0f mm" % (h.min() * 1000, h.max() * 1000))

tri, (yy, xx) = R["tri"][::2, ::2], (None, None); yy, xx = np.nonzero((tri >= 0) & (tri < len(T))); f = tri[yy, xx]; p = R["pos"][::2, ::2][yy, xx].astype(float); bc = R["bc"][::2, ::2][yy, xx]
n = unit(N0[T[f, 0]] * (1 - bc.sum(1))[:, None] + N0[T[f, 1]] * bc[:, :1] + N0[T[f, 2]] * bc[:, 1:]); main = MAIN[T[f, 0]]
u = np.nan_to_num(R["dpu"][f]); u = unit(u - n * (u * n).sum(1)[:, None]); v = np.cross(n, u); v *= np.where((v * np.nan_to_num(R["dpv"][f])).sum(1) < 0, -1, 1)[:, None]
part = (at[T[f, 0]] * (1 - bc.sum(1)) + at[T[f, 1]] * bc[:, 0] + at[T[f, 2]] * bc[:, 1])[:, None]; t = held(bent(p, n, main, u, v)) * part; _, ink = G.shown(p, main)
im = np.zeros(tri.shape + (4,)); im[:] = .5, .5, .5, 1; known = np.zeros(tri.shape, bool); im[yy, xx, :2] = t * .5 + .5; im[yy, xx, 2] = .5 * (1 - LINE * ink * part[:, 0]); known[yy, xx] = True
for _ in range(10):          # past the edges of every piece, for the smaller sizes of the picture
    for ax, st in ((0, 1), (0, -1), (1, 1), (1, -1)): q, c = np.roll(im, st, ax), np.roll(known, st, ax); m = ~known & c; im[m] = q[m]; known = known | m
np.save(W + "/relief.npy", im); print("texels", len(yy))
