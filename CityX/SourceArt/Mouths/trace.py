"""The lips of the lizard model's mouth as two lines: for each place across (x, of a head of radius 1), the angle about the ear-to-ear axis of the upper and lower lip. args: <scan.npz> <out.npz>"""
import sys, math, numpy as np
A, OUT = sys.argv[sys.argv.index("--") + 1:][:2]; z = np.load(A); lon, lat, r, c = z["lon"], z["lat"], z["r"].astype(float), z["c"].astype(float)
def box(a, n):
    for ax in (0, 1):
        k = np.cumsum(np.concatenate([np.zeros_like(np.take(a, [0], ax)), np.pad(a, [(n, n) if i == ax else (0, 0) for i in (0, 1)], mode="edge")], ax), ax); m = a.shape[ax]
        a = (np.take(k, np.arange(m) + 2 * n + 1, ax) - np.take(k, np.arange(m), ax)) / (2 * n + 1)
    return a
green = box(np.minimum(c[:, :, 1], c[:, :, 0]) - c[:, :, 2], 3); mask = green < .035
up, lo = [], []
for i in range(len(lon)):
    if abs(math.degrees(lon[i])) > 62: continue
    col = mask[:, i]; e = np.flatnonzero(np.diff(np.r_[0, col.astype(int), 0])); runs = [(a, b) for a, b in zip(e[::2], e[1::2]) if b - a > 6 and math.degrees(lat[a]) > -62 and math.degrees(lat[min(b, len(lat) - 1)]) < 8]
    joined = []
    for a, b in runs:
        if joined and a - joined[-1][1] < 14: joined[-1] = (joined[-1][0], b)
        else: joined.append((a, b))
    if joined: a, b = max(joined, key=lambda q: q[1] - q[0]); up.append((lon[i], lat[b - 1])); lo.append((lon[i], lat[a]))
up, lo = np.array(up), np.array(lo); print("TRACE columns", len(up), "from", np.degrees(up[0, 0]), "to", np.degrees(up[-1, 0]))
for k in range(0, len(up), 40): print("TRACE lon %.1f upper %.1f lower %.1f" % tuple(np.degrees([up[k, 0], up[k, 1], lo[k, 1]])))
over = np.repeat(c[::-1][::-1][:, :, :], 1, 2).copy()
for p in (up, lo):
    i = np.searchsorted(lon, p[:, 0]); j = np.searchsorted(lat, p[:, 1]); 
    for q in (-1, 0, 1): over[np.clip(j + q, 0, len(lat) - 1), i] = (1, 1, 0)
np.savez(OUT, up=up, lo=lo)
import bpy
i = bpy.data.images.new("o", over.shape[1], over.shape[0]); i.pixels.foreach_set(np.concatenate([np.nan_to_num(over), np.ones(over.shape[:2] + (1,))], 2).astype(np.float32)[:, ::-1].ravel()); i.filepath_raw = OUT[:-4] + ".png"; i.file_format = 'PNG'; i.save()
