"""A human's skin, under the paint: soft lines and shallow dips where lines.py says (the chest, the belly, the collarbones, the back, the limbs).
No point of the body moves, so everything worn fits as it did: it is a picture the body's shader lays under the paint (CityXScales.hlsl), as a
cyclops's flesh is.

args: <work folder> <Assets/CityX/Character/Resources/Species>. Reads body.npz, tips.npz and raster.npz (SpeciesTools); writes HumanSkin.png."""
import os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.join(HERE, "..", "SpeciesTools")]
import places, relief
from relief import ss
from lines import LINES
W, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
skin = relief.Relief(W); TRI = np.load(W + "/body.npz")["tri"].astype(np.int64)[:, [0, 2, 1]]; surface = places.Body(np.load(W + "/tips.npz")["P"], TRI)
p = skin.at.copy(); p[:, 0] = np.abs(p[:, 0]); n = len(p)      # only one half is written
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

relief.save(OUT + "/HumanSkin.png", skin.picture(height, dark)); print("darkest", dark.max(), "steepest", skin.steepest.max())
