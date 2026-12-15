"""Each tooth of the lizard model on its own: the heights flooded from the front of every tooth until they meet. args: <teeth.npz> <out.npz>"""
import sys, math, heapq, numpy as np
A, OUT = sys.argv[sys.argv.index("--") + 1:][:2]; Z = np.load(A); lon, lat, deep, row = Z["lon"], Z["lat"], Z["deep"], Z["row"]; H, Wd = deep.shape
def blur(a, ny, nx, times=2):
    for _ in range(times):
        for ax, n in ((0, ny), (1, nx)): a = np.mean([np.roll(a, k, ax) for k in range(-n, n + 1)], 0)
    return a
inside = np.isfinite(deep); D = np.where(inside, np.minimum(deep, .05), .05); up = np.arange(H)[:, None] >= row[None]; label = np.zeros((H, Wd), int); n = 0; info = []
for half in (up, ~up):
    m = inside & half & (D < .042); w = blur(m.astype(float), 7, 2); s = np.where(m, blur(np.where(m, D, 0), 7, 2) / np.maximum(w, 1e-6), 9.0)
    low = np.min([np.roll(np.roll(s, a, 0), b, 1) for a in range(-18, 19, 3) for b in range(-9, 10)], 0); core = np.min([np.roll(inside, k, 0) for k in range(-16, 17, 2)], 0).astype(bool); s = np.where(core, s, 9.0); low = np.min([np.roll(np.roll(s, a, 0), b, 1) for a in range(-18, 19, 3) for b in range(-9, 10)], 0); seeds = np.argwhere(core & m & (s <= low + 1e-9)); took = []
    for y, x in sorted(seeds.tolist(), key=lambda q: s[q[0], q[1]]):
        if all(abs(x - a[1]) > 13 or abs(y - a[0]) > 60 for a in took): took.append((y, x))
    f = blur(D, 3, 1) + .004 * (~np.min([np.roll(inside, k, 0) for k in range(-7, 8)], 0).astype(bool)); heap = []; L = np.zeros((H, Wd), int)
    for y, x in sorted(took, key=lambda q: q[1]): n += 1; L[y, x] = n; heapq.heappush(heap, (f[y, x], y, x)); info.append((n, x, y))
    while heap:
        v, y, x = heapq.heappop(heap)
        for a, b in ((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)):
            if 0 <= a < H and 0 <= b < Wd and m[a, b] and not L[a, b]: L[a, b] = L[y, x]; heapq.heappush(heap, (max(v, f[a, b]), a, b))
    label += L
for k, x, y in info: print("SPLIT", k, "at", x, H - y, "size", (label == k).sum())
np.savez(OUT, label=label); rng = np.random.default_rng(4); col = np.r_[[[0.02, .02, .02]], rng.uniform(.25, 1, (n, 3))]; v = col[label] * np.clip(1 - D / .07, .2, 1)[:, :, None]; v[~inside] = (.2, .3, .2)
import bpy
bpy.ops.wm.read_factory_settings(use_empty=True); y0, y1 = 130, 480; v = np.repeat(np.repeat(v[y0:y1, 95:895], 2, 0), 2, 1); i = bpy.data.images.new("o", v.shape[1], v.shape[0]); i.pixels.foreach_set(np.concatenate([v, np.ones(v.shape[:2] + (1,))], 2).astype(np.float32).ravel()); i.filepath_raw = OUT[:-4] + ".png"; i.file_format = 'PNG'; i.save()
