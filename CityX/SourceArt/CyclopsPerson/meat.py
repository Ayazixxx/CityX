"""The flesh as points moved and pictures: what flesh.py found, turned into the body's shape, flat colours, and a relief with the lines in it.

args: <work folder> [draft]. Writes meat.npz (points, normals), meat_colour.png, meat_relief.png, and the hands' own relief, meat_hand_relief.png."""
import bpy, math, os, sys, numpy as np
a = sys.argv[sys.argv.index("--") + 1:]; W = a[0]; DRAFT = "draft" in a
BODY, Q = np.load(W + "/body.npz"), np.load(W + "/tips.npz"); P0, N0, TRI = Q["P"], Q["N"], BODY["tri"].astype(np.int64)[:, [0, 2, 1]]; nb = len(P0)
def ss(p, q, x): x = np.clip((x - p) / (q - p), 0, 1); return x * x * (3 - 2 * x)
def lin(*c): c = np.array(c) / 255; return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def srgb(c): return np.where(c <= .0031308, c * 12.92, 1.055 * np.clip(c, 0, 1) ** (1 / 2.4) - .055)

# ---- how far the skin goes in or out, metres: no further out than clothes have room for, and little on hands and feet
def stands(p, h):
    x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]; slim = np.maximum(ss(1.09, 1.00, z) * ss(.40, .46, x), ss(.17, .09, z)); d = (h - (13 - 6.5 * slim)) * 1.25; d = np.where(d > 0, 10 * np.tanh(d / 10), 16 * np.tanh(d / 16))
    return d * (1 - .62 * slim) * .001 * (1 - ss(1.93, 2.02, z) * (x < .2))
V = np.load(W + "/flesh_points.npz"); _, first, same = np.unique(np.round(P0, 5), axis=0, return_index=True, return_inverse=True); same = same.ravel(); w = same[TRI]; ns = len(first); h = V["height"][first].copy()
E = np.vstack([w[:, [0, 1]], w[:, [1, 2]], w[:, [2, 0]]]); E = np.unique(np.sort(E, 1), axis=0); E = E[E[:, 0] != E[:, 1]]; deg = np.bincount(E.ravel(), minlength=ns)
def evened(v, k):
    for _ in range(k): v = v * .5 + .5 * (np.bincount(E[:, 0], v[E[:, 1]], ns) + np.bincount(E[:, 1], v[E[:, 0]], ns)) / np.maximum(deg, 1)
    return v
d = evened(stands(P0[first], h), 5); n0 = np.zeros((ns, 3)); np.add.at(n0, same, N0); n0 /= np.maximum(np.linalg.norm(n0, axis=1), 1e-9)[:, None]; pw = P0[first] + n0 * d[:, None]
def faced(p):
    f = np.cross(p[w[:, 1]] - p[w[:, 0]], p[w[:, 2]] - p[w[:, 0]]); n = np.zeros((ns, 3)); [np.add.at(n, w[:, k], f) for k in range(3)]; n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]; return n * np.sign((n * n0).sum(1).mean())
turn = faced(pw) - faced(P0[first]); turn = np.stack([evened(turn[:, k], 2) for k in range(3)], 1)      # our body's own smooth shading, turned as the muscles turn it
P, N = pw[same], N0 + turn[same]; N /= np.linalg.norm(N, axis=1)[:, None]; np.savez(W + "/meat.npz", P=P, N=N); print("in", d.min(), "out", d.max())

# ---- the pictures
MEAT, GAP, CORD = lin(200, 36, 32), lin(158, 22, 24), lin(224, 62, 50)      # flat, and all of it red (owner): the game's own light does the rest
def spread(im, known, wrap, k=16):
    for _ in range(k):
        for ax, st in ((0, 1), (0, -1), (1, 1), (1, -1)):
            q, c = np.roll(im, st, ax), np.roll(known, st, ax); m = ~known & c; im[m] = q[m]; known = known | m
    return im
def save(name, im):
    q = np.ones(im.shape[:2] + (4,), np.float32); q[..., :im.shape[2]] = im; i = bpy.data.images.new(name, im.shape[1], im.shape[0], alpha=im.shape[2] == 4); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_set(q.ravel()); i.filepath_raw = W + "/" + name + ".png"; i.file_format = 'PNG'; i.save()
def halved(q): return (q[::2, ::2] + q[1::2, ::2] + q[::2, 1::2] + q[1::2, 1::2]) / 4
# the slime on it (owner, 2026-12-15: "make the meat have a shine too it like its slimey"): a wet coat drawn tight over each muscle, running down it in soft ripples. It
# is the shape of the light only: the shader lays a wet glint along it (CityXScales.hlsl), and the picture's alpha says where it is dry.
def slime(p, edge, ink):
    q = np.random.default_rng(21); x, y, z = p[:, 0], p[:, 1], p[:, 2]; bend = .020 * np.sin(z * 17 + 1.3) + .012 * np.sin(z * 41 + x * 9); v = np.zeros(len(p))
    for k in range(9): a, f = q.uniform(0, 2 * np.pi), 2 * np.pi / q.uniform(.045, .100); v += np.sin((math.cos(a) * (x + bend) + math.sin(a) * (y + bend)) * f + z * f * q.uniform(-.42, .42) + q.uniform(0, 6.3))
    return .00085 * v + .0150 * (1 - np.exp(-np.maximum(edge, 0) / .026)) - .0012 * ss(.004, -.001, ink)
def draw(flesh, raster, name, hand):
    F, R = np.load(W + flesh), np.load(W + raster); yy, xx = F["yy"], F["xx"]; pos = R["pos"][yy, xx]; k = 2 if DRAFT else 1; H_, W_ = R["tri"].shape[0] // k, R["tri"].shape[1] // k
    bare = F["who"] < 0; line = np.where(bare, 0, 1 - ss(.0024, .0066, F["edge"])); line = np.maximum(line, 1 - ss(-.0024, .0026, F["ink"]))
    known = np.zeros((H_, W_), bool); known[yy // k, xx // k] = True; full = np.zeros((H_, W_)); full[yy // k, xx // k] = slime(pos.astype(float), np.where(bare, .05, F["edge"]), F["ink"]); tri = R["tri"][yy, xx]
    for _ in range(5):
        for ax in (1, 0): a_, b_ = np.roll(full, 1, ax), np.roll(full, -1, ax); full = full * .5 + .25 * (np.where(np.roll(known, 1, ax), a_, full) + np.where(np.roll(known, -1, ax), b_, full))
    def slope(ax, per):
        up, dn = np.roll(full, -1, ax), np.roll(full, 1, ax); ku, kd = np.roll(known, -1, ax) & known, np.roll(known, 1, ax) & known; g = np.where(ku, up - full, 0) + np.where(kd, full - dn, 0); c = ku.astype(int) + kd; return np.nan_to_num((g / np.maximum(c, 1))[yy // k, xx // k] / (per * k))
    tall = np.linalg.norm(R["dpv"][tri], axis=1) * 2; wet = ss(.011, .006, np.nan_to_num(tall, nan=1)) * np.where(bare, 1, ss(.0050, .0105, F["edge"])) * ss(-.001, .003, F["ink"])       # a row of the skin on top of the shoulders is too tall to draw it
    t = np.stack([-slope(1, np.linalg.norm(R["dpu"][tri], axis=1)), -slope(0, np.linalg.norm(R["dpv"][tri], axis=1))], 1) * (.6 if hand else 1); l = np.linalg.norm(t, axis=1); t *= (.8 * np.tanh(l / .8) / np.maximum(l, 1e-9))[:, None]; t /= np.sqrt(1 + (t ** 2).sum(1))[:, None]
    tone = np.where(bare, 1, np.where(F["shine"] > 0, 1 + .36 * ss(0, .0045, F["shine"]), 1 - .22 * ss(.0165, .0120, F["edge"]))); tone = tone * (1 - line) + .36 * line; c = np.where(F["cord"][:, None] > 0, CORD, MEAT); open_ = bare & (pos[:, 2] > .16) & ((np.abs(pos[:, 0]) < .40) | (pos[:, 2] > 1.04)); c = np.where(open_[:, None], GAP, c)
    def image(v, fill):
        q = np.zeros((H_, W_, v.shape[1])) + fill; q[yy // k, xx // k] = v; q = spread(q, known.copy(), not hand); q = q if DRAFT else halved(q)
        for _ in range(0 if hand else 1): q = q * .5 + .25 * (np.roll(q, 1, 0) + np.roll(q, -1, 0))      # a row of the skin is twice as tall as it is wide: level lines would come out as steps
        return q
    return image(c, MEAT), image(np.c_[t * .5 + .5, tone * .5, 1 - wet], np.array([.5, .5, .5, 1]))
colour, relief = draw("/flesh.npz", "/raster.npz", "body", False); np.save(W + "/meat_colour.npy", colour); save("meat_colour", srgb(colour * (relief[..., 2:3] * 2))); save("meat_relief", relief)
if os.path.exists(W + "/flesh_hand.npz"): colour, relief = draw("/flesh_hand.npz", "/raster_hand.npz", "hand", True); np.save(W + "/meat_hand_colour.npy", colour); save("meat_hand_colour", srgb(colour * (relief[..., 2:3] * 2))); save("meat_hand_relief", relief)
