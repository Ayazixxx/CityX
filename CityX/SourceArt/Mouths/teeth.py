"""The teeth of the lizard model, evened out to stand inside a round head: how deep each lies under the front of its row, and which row it is of. args: <scan.npz> <trace.npz> <out.npz>"""
import sys, math, numpy as np
A, T, OUT = sys.argv[sys.argv.index("--") + 1:][:3]; z = np.load(A); lon, lat, r, c = z["lon"], z["lat"], z["r"].astype(float), z["c"].astype(float); q = np.load(T)
def line(p):   # a lip as (x, angle about the ear-to-ear axis), strays left out
    p = p[(np.abs(np.degrees(p[:, 0])) < 59)]; x = np.cos(p[:, 1]) * np.sin(p[:, 0]); return np.stack([x, np.arctan2(np.sin(p[:, 1]), np.cos(p[:, 1]) * np.cos(p[:, 0]))], 1)
U, L = line(q["up"]), line(q["lo"]); XC = .5 * (U[:, 0].max() - U[:, 0].min()) + .006; XM = .5 * (U[:, 0].max() + U[:, 0].min()); print("TEETH corners at x", XM - XC, XM + XC)
u = np.polynomial.Polynomial.fit(U[:, 0] - XM, U[:, 1], 6, domain=[-XC, XC]); s = (L[:, 0] - XM) / XC; gap = u(L[:, 0] - XM) - L[:, 1]; ok = np.abs(s) < .97
basis = lambda s: np.stack([np.clip(1 - s * s, 0, 1) ** .62 * s ** k for k in range(6)], 1); g = np.linalg.lstsq(basis(s[ok]), gap[ok], rcond=None)[0]
upper = lambda x: u(x - XM); opening = lambda x: np.maximum(basis((x - XM) / XC) @ g, 0)
for x in np.linspace(XM - XC, XM + XC, 9): print("TEETH x %.3f upper %.1f opening %.1f" % (x, math.degrees(upper(np.array([x]))[0]), math.degrees(opening(np.array([x]))[0])))
print("TEETH lips missed by at most", np.degrees(np.abs(upper(U[:, 0]) - U[:, 1]).max()), np.degrees(np.abs(basis(s[ok]) @ g - gap[ok]).max()), "degrees")
a, b = np.meshgrid(lon, lat); X = np.cos(b) * np.sin(a); F = np.arctan2(np.sin(b), np.cos(b) * np.cos(a)); inside = (np.abs(X - XM) < XC) & (F < upper(X.ravel()).reshape(X.shape) - .012) & (F > upper(X.ravel()).reshape(X.shape) - opening(X.ravel()).reshape(X.shape) + .012)
def slide(a, n, f):
    for ax in (0, 1): a = f([np.roll(a, k, ax) for k in range(-n, n + 1, max(1, n // 12))], 0)
    return a
R = np.where(inside & np.isfinite(r), r, 0); top = slide(R, 48, np.max); w = (top > 0).astype(float); env = top.copy()
for _ in range(3): env, w = slide(env * 1.0, 36, np.mean), slide(w * 1.0, 36, np.mean)
env = env / np.maximum(w, 1e-6); deep = np.where(inside, env - R, np.nan); print("TEETH depth", np.nanpercentile(deep, [1, 10, 25, 50, 75, 90, 99]))
# the way between the rows: from corner to corner through the deepest of it
cost = np.where(inside, np.exp(-np.nan_to_num(deep) / .012), 50.0); n = cost.shape[1]; best = cost[:, 0].copy(); back = []
for i in range(1, n):
    m = np.stack([np.roll(best, k) + .02 * abs(k) for k in range(-4, 5)]); k = m.argmin(0); back.append(k - 4); best = m.min(0) + cost[:, i]
j = int(best.argmin()); row = [j]
for k in back[::-1]: j = (j - k[j]) % len(lat); row.append(j)
row = np.array(row[::-1]); np.savez(OUT, lon=lon, lat=lat, deep=deep, inside=inside, row=row, c=c, up=u.convert().coef, gap=g, xc=XC, xm=XM)
v = np.repeat(np.clip(1 - np.nan_to_num(deep, nan=.06) / .06, 0, 1)[:, :, None], 3, 2); v[~inside] = (.2, .3, .2); j = np.arange(len(lat))[:, None]; v[(np.abs(j - row[None]) < 2) & inside] = (1, .2, 0)
import bpy
i = bpy.data.images.new("o", v.shape[1], v.shape[0]); i.pixels.foreach_set(np.concatenate([v, np.ones(v.shape[:2] + (1,))], 2).astype(np.float32)[:, ::-1].ravel()); i.filepath_raw = OUT[:-4] + ".png"; i.file_format = 'PNG'; i.save()
