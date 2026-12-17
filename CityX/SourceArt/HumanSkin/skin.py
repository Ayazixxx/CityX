"""A human's skin, under the paint: soft lines and shallow dips where lines.py says (the chest, the belly, the collarbones, the back, the limbs).
No point of the body moves, so everything worn fits as it did: it is a picture the body's shader lays under the paint (CityXScales.hlsl), as a
cyclops's flesh is.

args: <work folder> <Assets/CityX/Character/Resources/Species>. Reads body.npz, tips.npz and raster.npz (SpeciesTools); writes HumanSkin.png."""
import bpy, os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.join(HERE, "..", "SpeciesTools")]
import places
from lines import LINES
W, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
def ss(p, q, x): x = np.clip((x - p) / (q - p), 0, 1); return x * x * (3 - 2 * x)

R = np.load(W + "/raster.npz"); tri, pos = R["tri"], R["pos"]; TRI = np.load(W + "/body.npz")["tri"].astype(np.int64)[:, [0, 2, 1]]; H_, W_ = tri.shape
surface = places.Body(np.load(W + "/tips.npz")["P"], TRI)
known = tri >= 0; yy, xx = np.nonzero(known & (tri < len(TRI))); p = pos[yy, xx].astype(np.float64); p[:, 0] = np.abs(p[:, 0]); n = len(p)      # only one half is written
STEP = .002      # how finely a line is followed, metres

ink, shadow, height = np.zeros(n), np.zeros(n), np.zeros(n)
for l in LINES:
    c = places.spline([surface.place(q) for q in l["places"]], 24); far = np.linalg.norm(np.diff(c, axis=0), axis=1).sum()
    c = places.spline(c, max(8, int(far / STEP))); c = np.array([surface.nearest(q) for q in c]); along = np.linspace(0, 1, len(c)); way = np.gradient(c, axis=0); way /= np.linalg.norm(way, axis=1)[:, None]
    reach = max(l["wide"] * 3, l["ledge"][1] if l["ledge"] else 0, l["shade"][1] if l["shade"] else 0) + .005
    by = np.nonzero(((p >= c.min(0) - reach) & (p <= c.max(0) + reach)).all(1))[0]; d, at = np.empty(len(by)), np.empty(len(by), int)
    for i in range(0, len(by), 100000):
        q = by[i:i + 100000]; far = np.linalg.norm(p[q, None] - c[None], axis=2); at[i:i + 100000] = far.argmin(1); d[i:i + 100000] = far.min(1)
    f0, f1 = l["fade"]; taper = (ss(0, f0, along[at]) if f0 else 1) * (ss(1, 1 - f1, along[at]) if f1 else 1); wide = l["wide"] * (.55 + .45 * taper)
    ink[by] = np.maximum(ink[by], l["dark"] * taper * ss(wide * 1.6, wide * .45, d)); height[by] -= l["deep"] * .001 * taper * np.exp(-(d / (wide * 1.5)) ** 2)
    over = p[by, 2] - c[at, 2]; level = np.hypot(way[at, 0], way[at, 1])      # a ledge and a shadow lie along a line that runs across, not one that climbs
    if l["ledge"]: mm, up = l["ledge"]; height[by] += mm * .001 * taper * level * ss(0, .012, over) * ss(up, up * .35, d)
    if l["shade"]: share, up, side = l["shade"]; shadow[by] = np.maximum(shadow[by], share * taper * level * ss(0, .006, side * over) * ss(up, 0, d))
    print("%-26s %4d points, %6d texels" % (l["name"], len(c), (d < l["wide"]).sum()))
dark = 1 - (1 - ink) * (1 - shadow)

# ---- how the dips and ledges turn the light: their slope along the picture's two directions, read between texels that are neighbours on the body too
def beside(ax, step):
    """Whether the texel one step along is its neighbour on the body, not only in the picture: the paint is cut into pieces that lie side by side."""
    return known & np.roll(known, step, ax) & (np.linalg.norm(pos - np.roll(pos, step, ax), axis=2) < .025)
NEAR = {(ax, step): beside(ax, step) for ax in (0, 1) for step in (1, -1)}
def evened(v, times):
    for _ in range(times):
        for ax in (1, 0): v = v * .5 + .25 * (np.where(NEAR[ax, 1], np.roll(v, 1, ax), v) + np.where(NEAR[ax, -1], np.roll(v, -1, ax), v))
    return v
high = np.zeros((H_, W_)); high[yy, xx] = height; high = evened(high, 4)
def slope(ax, per):
    ku, kd = NEAR[ax, -1], NEAR[ax, 1]; g = np.where(ku, np.roll(high, -1, ax) - high, 0) + np.where(kd, high - np.roll(high, 1, ax), 0)
    return np.nan_to_num((g / np.maximum(ku.astype(int) + kd, 1))[yy, xx] / per)
across, down = np.linalg.norm(R["dpu"][tri[yy, xx]], axis=1), np.linalg.norm(R["dpv"][tri[yy, xx]], axis=1)
t = np.stack([-slope(1, across), -slope(0, down)], 1); size = np.linalg.norm(t, axis=1); t *= (.8 * np.tanh(size / .8) / np.maximum(size, 1e-9))[:, None]; t /= np.sqrt(1 + (t ** 2).sum(1))[:, None]
# On top of the shoulders a texel of the paint is centimetres across: too coarse for a slope, which there comes out as speckles.
fine = np.zeros((H_, W_)); fine[yy, xx] = ss(.009, .006, np.nan_to_num(np.maximum(across, down), nan=1)); t *= evened(fine, 6)[yy, xx, None]

# ---- the picture: red and green how the skin slopes, blue how light it is (0.5: as the paint), alpha 1 (dry: no slime). Laid out as a cyclops's flesh is.
full = np.zeros((H_, W_, 4)); full[:] = .5, .5, .5, 1; full[yy, xx, :2] = t * .5 + .5; full[yy, xx, 2] = (1 - dark) * .5
half = (full[::2, ::2] + full[1::2, ::2] + full[::2, 1::2] + full[1::2, 1::2]) / 4
SIZE = 2048; BOX = (16, 16, 768, 1792); PAD = 14; atlas = np.zeros((SIZE, SIZE, 4)); atlas[:] = .5, .5, .5, 1
big = np.pad(half, ((PAD, PAD), (PAD, PAD), (0, 0)), 'edge'); big[PAD:-PAD, :PAD], big[PAD:-PAD, -PAD:] = half[:, -PAD:], half[:, :PAD]      # the paint goes round a limb and starts again
atlas[BOX[1] - PAD:BOX[1] + BOX[3] + PAD, BOX[0] - PAD:BOX[0] + BOX[2] + PAD] = big
i = bpy.data.images.new("HumanSkin", SIZE, SIZE, alpha=True); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'
i.pixels.foreach_set(atlas.astype(np.float32).ravel()); i.filepath_raw = OUT + "/HumanSkin.png"; i.file_format = 'PNG'; i.save()
print("darkest", dark.max(), "steepest", size.max())
