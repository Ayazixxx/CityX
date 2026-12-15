"""The lizard's grin in our round head (owner, 2026-12-15: "make its resting face how it is on the lizard model just open and smiling"): lips, teeth and the dark
behind, off the model, on a jaw that turns about the ear-to-ear axis. Shut, the lips' dark edges meet as a smile line.
args: <teeth.npz, split.npz beside it> <Grin.bytes>"""
import sys, math, os, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import *
A, OUT = sys.argv[sys.argv.index("--") + 1:][:2]; Z = np.load(A)
up = np.polynomial.Polynomial(Z["up"]); gp, XC, XM = Z["gap"], float(Z["xc"]), float(Z["xm"])
upper = lambda x: up(x - XM)
def opening(x): s = np.clip((x - XM) / XC, -1, 1); return np.maximum(np.stack([np.clip(1 - s * s, 0, 1) ** .62 * s ** k for k in range(6)], -1) @ gp, 0)
JAW = opening(np.linspace(XM - XC, XM + XC, 400)).max(); print("GRIN the jaw turns", math.degrees(JAW), "degrees")
LINE = .0155; SHUT = 1 - 2 * LINE / JAW      # the dark edge of each lip, and how far the jaw shuts: till the two edges meet
def follows(x, f):
    """How much of the jaw's turn a place on the skin takes: all that the lip over it does, less and less down to under the head, where the paint comes to a point that must not turn up into view."""
    o = opening(x); low = upper(x) - o; return np.where((np.abs(x - XM) < XC) & (f < upper(x) - 1e-4), o / JAW * (1 - smooth((low - f) / math.radians(58))), 0)
def hole(x, f): return (np.abs(x - XM) < XC) & (f < upper(x)) & (f > upper(x) - opening(x))
def strip(x, f, w, r): return np.stack([x, f, np.broadcast_to(r, x.shape), 0 * x, w * JAW * SHUT], 1)      # w: its share of the jaw's turn
def shape(S): return at(S[:, 0], S[:, 1], S[:, 2])

lx = XM + XC * np.cos(np.linspace(math.pi, 0, 65)); ring = np.concatenate([np.stack([lx, upper(lx)], 1), np.stack([lx, upper(lx) - opening(lx)], 1)[1:-1][::-1]]); m = len(ring)
P, tri = skin_round(ring, hole); x, f = P[:, 0], np.arctan2(P[:, 1], P[:, 2]); w = follows(x, f); w[:65] = 0; w[65:m] = opening(ring[65:, 0]) / JAW; skin = strip(x, f, w, 1.0)

mid = at(np.array([XM]), upper(np.array([XM])) - JAW / 2)[0] * 2.5; inward = np.where(np.arange(m) < 65, 1.0, -1.0)      # a place well out in front of the mouth
rim = np.concatenate([strip(ring[:, 0], ring[:, 1], w[:m], 1.0)] + [strip(ring[:, 0], ring[:, 1] - inward * d * opening(ring[:, 0]) / JAW, w[:m], 1 - k) for d, k in ((LINE * .5, .003), (LINE, .010), (LINE * 1.05, .045))])
rim_tri = np.array([q for r in range(3) for k in range(m) for q in ((r * m + k, r * m + (k + 1) % m, (r + 1) * m + (k + 1) % m), (r * m + k, (r + 1) * m + (k + 1) % m, (r + 1) * m + k))])
gx = XM + XC * np.sin(np.linspace(-math.pi / 2, math.pi / 2, 41)); dark = np.concatenate([strip(gx, upper(gx) + .02 - (opening(gx) + .04) * t, t * opening(gx) / JAW, 1 - .03 - .20 * math.sin(math.pi * t) ** .6 * np.sqrt(np.clip(1 - ((gx - XM) / XC) ** 2, 0, 1))) for t in np.linspace(0, 1, 9)])
dark_tri = np.array([q for r in range(8) for k in range(40) for q in ((r * 41 + k, (r + 1) * 41 + k, (r + 1) * 41 + k + 1), (r * 41 + k, (r + 1) * 41 + k + 1, r * 41 + k + 1))]); parts = []
for S, T in ((rim, rim_tri), (dark, dark_tri)): T = outward(shape(S), T, mid); parts.append((S, normals(shape(S), T), T, 0))

# the teeth, off the model: its own heights, set in under the lips
lon, lat, deep, row = Z["lon"], Z["lat"], Z["deep"].copy(), Z["row"]; inside = np.isfinite(deep)
for _ in range(16):      # the roots carried on in behind the lips
    h = np.nan_to_num(deep, nan=0); k = np.isfinite(deep).astype(float); s0 = sum(np.roll(h, q, ax) for q in (-1, 1) for ax in (0, 1)); k0 = sum(np.roll(k, q, ax) for q in (-1, 1) for ax in (0, 1)); new = ~np.isfinite(deep) & (k0 > 0); deep[new] = s0[new] / k0[new]
def blur(a, n):
    for _ in range(2):
        for ax in (0, 1): a = np.mean([np.roll(a, k, ax) for k in range(-n, n + 1)], 0)
    return a
label = np.load(os.path.join(os.path.dirname(A), "split.npz"))["label"]; raw = Z["deep"]; M = 20; count = [0, 0]; ang = np.arange(M) / M * 2 * math.pi
tooth = np.array([(0, 1 + b, 1 + (b + 1) % M) for b in range(M)] + [q for r in range(2) for b in range(M) for q in ((1 + r * M + b, 1 + (r + 1) * M + b, 1 + (r + 1) * M + (b + 1) % M), (1 + r * M + b, 1 + (r + 1) * M + (b + 1) % M, 1 + r * M + (b + 1) % M))])
for k in range(1, label.max() + 1):
    own = blur((label == k).astype(float), 2) > .5
    if own.sum() < 420: continue
    jj, ii = np.nonzero(own); low = bool(jj.mean() < row[int(np.clip(ii.mean(), 0, len(row) - 1))]); front = np.nanpercentile(raw[own], 25); full = own.copy()
    for q in range(1, 24): full |= np.roll(own, -q if low else q, 0) & ~inside     # its root, carried on behind the lip
    full = blur(full.astype(float), 2) > .5; jj, ii = np.nonzero(full); cj, ci = jj.mean(), ii.mean(); sj, si = jj.std(), ii.std(); rad = []
    for a in ang:
        t = np.arange(0, 5, .03); y, x = np.round(cj + t * sj * np.sin(a)).astype(int), np.round(ci + t * si * np.cos(a)).astype(int); ok = (y >= 0) & (y < len(lat)) & (x >= 0) & (x < len(lon)); hit = np.zeros(len(t), bool); hit[ok] = full[y[ok], x[ok]]; rad.append(t[np.flatnonzero(hit).max()] if hit.any() else 0)
    rad = np.array(rad); rad = .25 * np.roll(rad, 1) + .5 * rad + .25 * np.roll(rad, -1); at_, deep_ = [(cj, ci)], [front]
    for scale, more in ((.55, .0015), (1, .0075), (.97, .034)):
        y, x = cj + rad * scale * sj * np.sin(ang), ci + rad * scale * si * np.cos(ang); shrink = np.maximum(np.hypot(y - cj, x - ci), 1e-6); g = 1 - 1.6 / np.maximum(shrink, 3.2) * (scale > .9); at_ += list(zip(cj + (y - cj) * g, ci + (x - ci) * g)); deep_ += [front + more] * M
    at_ = np.array(at_); la, lo = np.interp(at_[:, 0], np.arange(len(lat)), lat), np.interp(at_[:, 1], np.arange(len(lon)), lon); x, f = np.cos(la) * np.sin(lo), np.arctan2(np.sin(la), np.cos(la) * np.cos(lo)); mx = np.clip(x[0], XM - XC * .97, XM + XC * .97)
    lean = .022 + .036 * smooth((f - (upper(x) - opening(x))) / .24) if low else .030; S = strip(x, f, np.full(len(x), opening(np.array([mx]))[0] / JAW if low else 0.0), 1 - lean - np.array(deep_) * .6 / R)
    p = shape(S); T = tooth if (np.cross(p[tooth[:M, 1]] - p[0], p[tooth[:M, 2]] - p[0]) @ p[0]).sum() > 0 else tooth[:, ::-1]; parts.append((S, normals(p, T), T, 1)); count[low] += 1
print("GRIN teeth above and below", count); write(OUT, 1, skin, P, tri, parts)
