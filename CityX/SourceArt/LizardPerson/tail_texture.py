"""The tail's scales: rows round it, small plates down the sides and one wide band underneath, getting smaller toward the tip."""
import bpy, sys, numpy as np
S = sys.argv[sys.argv.index("--") + 1]; t = np.load(S + "/tail.npz"); s0, LEN = float(t["s0"]), float(t["LEN"]); W, H = 1024, 2048; rng = np.random.default_rng(5)
def ss(a, b, x): x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)
v = (np.arange(H) + .5) / H; s = s0 + v * (LEN - s0); g = np.interp(s, t["srow"], t["girth"]); r = np.maximum(g / (2 * np.pi), .008)
rows = [s0]
while rows[-1] < LEN: rows.append(rows[-1] + max(.013, .30 * float(np.interp(rows[-1], s, r)) * 1.0 + .004))
rows = np.array(rows); u = (np.arange(W) + .5) / W; off = np.abs(u - .5) * 2      # 0 on top, 1 underneath
BEL = .235; NC = 17; up = u[(u > BEL / 2) & (u < 1 - BEL / 2)]
col = np.where((u > BEL / 2) & (u < 1 - BEL / 2), np.floor((u - BEL / 2) / (1 - BEL) * NC), -1).astype(int); fu = np.clip((u - BEL / 2) / (1 - BEL) * NC - col, 0, 1)
jit = np.r_[rng.uniform(-.28, .28, NC), 0]; jit[NC // 2] = 0
fr = np.interp(s, rows, np.arange(len(rows)))                                    # row count along
F = fr[:, None] + jit[col][None, :]; row = np.floor(F).astype(int); fv = F - row; step = np.interp(s, rows[:-1], np.diff(rows))[:, None]
w = np.where(col >= 0, (1 - BEL) / NC, BEL)[None, :] * g[:, None]
ub = np.where(col < 0, np.where(u > .5, u - (1 - BEL / 2), u + BEL / 2) / BEL, fu); dx = np.minimum(ub, 1 - ub)[None, :] * w; dy = np.minimum(fv, 1 - fv) * step
rc = np.minimum(.36 * np.minimum(w, step), .017); qx, qy = np.maximum(rc - dx, 0), np.maximum(rc - dy, 0); b = np.where((qx > 0) & (qy > 0), rc - np.hypot(qx, qy), np.minimum(dx, dy))
size = np.minimum(w, step); gw = np.minimum(.0082, size * .20)
h = .95 * gw * .8 * (1 - np.exp(-(np.maximum(b, 0) / gw) ** 1.15)); dark = 1 - ss(.06, .70, b / gw)
hx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / (2 * g[:, None] / W); hy = np.gradient(h, axis=0) / ((LEN - s0) / H)
n = np.stack([-hx, -hy, np.ones_like(h)], 2); sl = np.hypot(hx, hy); k = np.minimum(sl, 1.3) / np.maximum(sl, 1e-9); n[..., :2] *= k[..., None]; n /= np.linalg.norm(n, axis=2)[..., None]
tone = rng.normal(0, 1, (len(rows) + 4, NC + 1))[np.clip(row + 1, 0, len(rows) + 3), col]
base, deep, pale = np.array([.135, .165, .075]), np.array([.030, .038, .018]), np.array([.36, .34, .19]); bel = (ss(.70, .82, off) * ss(s0 + .05, s0 + .30, s)[:, None])[..., None]
c = base * (1 + .16 * np.clip(tone, -2, 2))[..., None]; c = c * (1 - bel) + pale * (1 + .05 * np.clip(tone, -2, 2))[..., None] * bel; c = c * (1 - .82 * dark)[..., None] + deep * (.82 * dark)[..., None]; c = np.clip(c, 0, 1)
for name, x, sp in (("tail_colour", np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055), 'sRGB'), ("tail_normal", n * .5 + .5, 'Non-Color')):
    im = np.ones((H, W, 4), np.float32); im[..., :3] = x; i = bpy.data.images.new(name, W, H); i.colorspace_settings.name = sp; i.pixels.foreach_set(im.ravel()); i.filepath_raw = S + "/" + name + ".png"; i.file_format = 'PNG'; i.save()
print("tail rows", len(rows))
