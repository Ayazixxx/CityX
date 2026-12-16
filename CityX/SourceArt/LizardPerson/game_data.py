"""The lizard person as the game reads it: not a second body, only what is different about our own one.

args: <work folder> <Assets/CityX/Character/Resources/Species>

  LizardScales.png   the scales of the whole figure on one picture: red and green how the skin slopes, blue how light it is (0.5: as the paint).
                     The paint goes on top of it in the shader, so a lizard painted any colour still has its scales.
  LizardPaint.bytes  the colours it starts with, as the creator saves paint: green, a pale belly, the tail in a strip no other skin uses.
  LizardBelly.bytes  how far each place of that paint is belly and how far scales, for the bucket to blend two other colours by (BodyPaint.Belly.cs):
                     15 bits of how far, 1 that says it is the tail's, gzipped.
  LizardBody.bytes   the fingertips moved, the hands' own places on the scales picture, and the tail with its spikes and bones.
"""
import bpy, gzip, os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, "..", "SpeciesTools"))
import species_file
S, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
def ss(a, b, x): x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)
def to_unity(p): return np.stack([-p[:, 0], p[:, 2], -p[:, 1]], 1)
def picture(name):
    i = bpy.data.images.load(S + "/" + name); i.colorspace_settings.name = 'Non-Color'; w, h = i.size; a = np.empty(w * h * 4, np.float32); i.pixels.foreach_get(a); return a.reshape(h, w, 4)[..., :3].astype(np.float64)
def linear(c): return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def srgb(c): return np.where(c <= .0031308, c * 12.92, 1.055 * np.clip(c, 0, 1) ** (1 / 2.4) - .055)
def halved(a): return (a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4
BASE, PALE = np.array([.135, .165, .075]), np.array([.36, .34, .19])
SIZE = 2048; BODY, HANDS, TAIL, SPIKE = (16, 16, 768, 1792), (840, 16, 1024, 1024), (840, 1072, 1024, 512), (840, 1620, 64, 64)      # x, y, wide, high
STRIP = (512, 580)                                                                                          # the paint's rows no skin uses, the tail's


# ---- how light each place is against the flat colour under it
def belly(p): return ss(.10, .17, -p[..., 1]) * (1 - ss(.15, .225, np.abs(p[..., 0]))) * ss(.80, .95, p[..., 2]) * (1 - ss(1.78, 1.86, p[..., 2]))
def flat(share): return BASE * (1 - share)[..., None] + PALE * share[..., None]
def spread(tile, known, wrap_x, wrap_y, k=14):
    """Carried past the edge of what is drawn, so the smaller pictures made of this one take in no grey."""
    for _ in range(k):
        for ax, st in ((0, 1), (0, -1), (1, 1), (1, -1)):
            a, c = np.roll(tile, st, ax), np.roll(known, st, ax)
            m = ~known & c; tile[m] = a[m]; known |= m
    return tile, known
atlas = np.zeros((SIZE, SIZE, 3)); atlas[:] = .5, .5, .5
def lay(box, tone, normal, known, wrap_x=False, wrap_y=False, pad=14):
    x, y, w, h = box; tile = np.concatenate([normal[..., :2], np.clip(tone * .5, 0, 1)[..., None]], 2); assert tile.shape[:2] == (h, w), (tile.shape, box)
    tile, known = spread(tile, known.copy(), wrap_x, wrap_y); big = np.pad(tile, ((pad, pad), (pad, pad), (0, 0)), 'edge')
    if wrap_x: big[pad:-pad, :pad], big[pad:-pad, -pad:] = tile[:, -pad:], tile[:, :pad]
    if wrap_y: big[:pad, pad:-pad], big[-pad:, pad:-pad] = tile[-pad:], tile[:pad]
    tile[~known] = .5; atlas[y - pad:y + h + pad, x - pad:x + w + pad] = big
def tone_of(colour, under): return (linear(colour) / under).mean(-1)
R = np.load(S + "/raster.npz"); known = R["tri"] >= 0
lay(BODY, halved(tone_of(picture("lizard_colour.png"), flat(belly(R["pos"])))), halved(picture("lizard_normal.png")), known[::2, ::2] & known[1::2, 1::2], wrap_x=True)
Q = np.load(S + "/raster_hand.npz"); known = Q["tri"] >= 0
lay(HANDS, halved(tone_of(picture("lizardhand_colour.png"), flat(belly(Q["pos"])))), halved(picture("lizardhand_normal.png")), known[::2, ::2] & known[1::2, 1::2])
t = np.load(S + "/tail.npz"); s0, LEN = float(t["s0"]), float(t["LEN"]); tc, tn = picture("tail_colour.png"), picture("tail_normal.png"); th, tw = tc.shape[:2]
def under_tail(around, s): return ss(.70, .82, np.abs(around - .5) * 2) * ss(s0 + .05, s0 + .30, s)
share = under_tail(((np.arange(tw) + .5) / tw)[None, :], (s0 + (np.arange(th) + .5) / th * (LEN - s0))[:, None])
lay(TAIL, halved(tone_of(tc, flat(share))).T, halved(tn).transpose(1, 0, 2)[..., [1, 0, 2]], np.ones((512, 1024), bool), wrap_y=True)        # laid on its side: along the tail across the picture
x, y, w, h = SPIKE; atlas[y - 8:y + h + 8, x - 8:x + w + 8] = .5, .5, .37
im = np.ones((SIZE, SIZE, 4), np.float32); im[..., :3] = atlas; i = bpy.data.images.new("scales", SIZE, SIZE); i.colorspace_settings.name = 'Non-Color'; i.pixels.foreach_set(im.ravel()); i.filepath_raw = OUT + "/LizardScales.png"; i.file_format = 'PNG'; i.save()
def on(box, u, v): return np.stack([(box[0] + u * box[2]) / SIZE, (box[1] + v * box[3]) / SIZE], -1)

# ---- the paint it starts with
drawn = R["tri"] >= 0; pale = halved(np.where(drawn, belly(R["pos"]), 0.0)); paint = flat(pale)
rows = np.arange(STRIP[0] - 3, STRIP[1] + 3); around = np.clip((rows + .5 - STRIP[0]) / (STRIP[1] - STRIP[0]), 0, 1); along = (np.arange(768) + .5) / 768
below = under_tail(around[:, None], s0 + along[None, :] * (LEN - s0)); paint[rows] = flat(below)
species_file.write_paint(OUT + "/LizardPaint.bytes", srgb(paint))
covered = halved(drawn.astype(float)); pale, _ = spread(pale / np.maximum(covered, .25), covered > 0, True, False, 3)       # the edges of what is drawn whole: two bright colours would show a seam there
far = np.round(np.clip(pale, 0, 1) * 32767).astype("<u2"); far[rows] = np.round(below * 32767).astype("<u2") | 0x8000
open(OUT + "/LizardBelly.bytes", "wb").write(gzip.compress(far.tobytes(), 9, mtime=0))

# ---- our body: what is moved, and the hands' places on the scales
B, F, M = np.load(S + "/body.npz"), np.load(S + "/tips.npz"), np.load(S + "/handmesh.npz"); nb = len(B["co"]); tri = B["tri"]
co, no = to_unity(F["P"]), to_unity(F["N"]); moved = np.nonzero(np.linalg.norm(co - B["co"], axis=1) > 1e-5)[0]
extras, places, changed = species_file.own_places(tri, nb, M["pick"], on(HANDS, M["UV"][:, 0].astype(float), M["UV"][:, 1].astype(float)))
print("moved", len(moved), "points doubled", len(extras), "placed", len(places), "corners changed", len(changed))

# ---- the tail and its spikes
bpy.ops.wm.open_mainfile(filepath=S + "/lizard.blend"); rig = bpy.data.objects["LizardRig"].data; game = [b.name for b in rig.bones if not b.name.startswith("tail_") and b.name != "head"]
chain = ["tail_%d" % (k + 1) for k in range(8)]; names = game + chain
joints = to_unity(np.array([rig.bones[n].head_local for n in chain] + [rig.bones[chain[-1]].tail_local]))
points, triangles = [], []
srow = t["srow"]; ring = None
def add(o, place_of):
    me = o.data; nv = len(me.vertices); p = np.empty(nv * 3); me.vertices.foreach_get("co", p); p = p.reshape(-1, 3); lv = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", lv); assert len(lv) == len(me.polygons) * 3
    n = np.empty(len(lv) * 3); me.corner_normals.foreach_get("vector", n); n = n.reshape(-1, 3); paint_at, scale_at = place_of(me, p, lv); seen = {}; gn = [g.name for g in o.vertex_groups]; u, un = to_unity(p), to_unity(n); out = []
    for l, v in enumerate(lv.tolist()):
        key = (v, *np.round(paint_at[l], 5), *np.round(scale_at[l], 5)); j = seen.get(key)
        if j is None:
            w = sorted(((g.weight, names.index(gn[g.group])) for g in me.vertices[v].groups), reverse=True)[:4]; tot = sum(x for x, _ in w); w = [(x / tot, b) for x, b in w] + [(0, 0)] * (4 - len(w))
            b = [int(round(x * 255)) for x, _ in w]; b[0] += 255 - sum(b); j = seen[key] = len(points); points.append((*u[v], *un[l], *paint_at[l], *scale_at[l], [x for _, x in w], b))
        out.append(j)
    triangles.extend(np.array(out).reshape(-1, 3)[:, [0, 2, 1]].ravel().tolist())
tail = bpy.data.objects["LizardTail"]; spikes = bpy.data.objects["LizardSpikes"]
def strip(around, along): return np.stack([.004 + along * .992, (STRIP[0] + .5 + around * (STRIP[1] - STRIP[0] - 1)) / 1792], -1)
def of_tail(me, p, lv):
    uv = np.empty(len(lv) * 2, np.float32); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2).astype(float); return strip(uv[:, 0], uv[:, 1]), on(TAIL, uv[:, 1], uv[:, 0])
tv = np.empty(len(tail.data.vertices) * 3); tail.data.vertices.foreach_get("co", tv); tv = tv.reshape(-1, 3); tl = np.empty(len(tail.data.loops), np.int32); tail.data.loops.foreach_get("vertex_index", tl)
tuv = np.empty(len(tl) * 2, np.float32); tail.data.uv_layers.active.data.foreach_get("uv", tuv); tuv = tuv.reshape(-1, 2); ridge = np.abs(tuv[:, 0] - .5) < .005; rp, rs = tv[tl[ridge]], tuv[ridge, 1]
def of_spikes(me, p, lv):
    """A spike wears the paint of the ridge it stands on, a little of it either side."""
    q = p[lv]; at = np.array([rs[((rp - x) ** 2)[:, 1:].sum(1).argmin()] for x in q]); side = np.clip(q[:, 0] / .05, -1, 1) * .04
    return strip(.5 + side, np.clip(at, 0, 1)), np.tile(on(SPIKE, np.array(.5), np.array(.5)), (len(q), 1))
add(tail, of_tail); n_tail = len(triangles) // 3; add(spikes, of_spikes); print("tail points", len(points), "triangles", n_tail, "+ spikes", len(triangles) // 3 - n_tail); assert len(points) < 65536

all_ = [np.array([p[a:b] for p in points]) for a, b in ((0, 3), (3, 6), (6, 8), (8, 10))]
species_file.write_body(OUT + "/LizardBody.bytes", nb, len(tri), (moved, co[moved], no[moved]), extras, places, changed, game, joints,
                        dict(pos=all_[0], nor=all_[1], paint=all_[2], place=all_[3], bones=np.array([p[10] for p in points]), weights=np.array([p[11] for p in points])), triangles, [])
