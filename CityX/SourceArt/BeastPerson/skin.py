"""A Beast's skin, under its paint: its coat a fleece of small clumps, a dark crease between one and the next, and on its bare belly the lines
of a human's chest and belly (owner, 2026-12-17: "maybe make the ab and chest imprints from the human on the hairless tummy bit"). No point of
the body moves: it is a picture the body's shader lays under the paint (CityXScales.hlsl), drawn as a human's lines are.

args: <work folder> <Assets/CityX/Character/Resources/Species>. Reads body.npz, tips.npz, raster.npz (SpeciesTools); writes BeastSkin.png, and
coat.npz in the work folder: for every texel of the paint that lies on the body or the head, how furred it is (game_data.py colours it by that)."""
import os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.join(HERE, "..", "SpeciesTools"), os.path.join(HERE, "..", "HumanSkin")]
import places, relief, drawn_lines, coat
from lines import LINES
W, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
CLUMP = .021                          # how far across a clump of the fleece is, metres
RAISED, CREASE, CREST = .0032, .26, .07      # how far a clump stands out, the share of the paint's light a crease takes, and how much lighter a clump's top is


def noise(x):
    """Smooth random in 0 to 1 over space, one number a point."""
    i = np.floor(x).astype(np.int64); f = x - i; f = f * f * (3 - 2 * f); total = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                h = ((i[:, 0] + dx) * 73856093) ^ ((i[:, 1] + dy) * 19349663) ^ ((i[:, 2] + dz) * 83492791); h = (h * 2654435761 + 1013904223) & 0xFFFFFFFF; h = ((h ^ (h >> 15)) * 2246822519) & 0xFFFFFFFF
                total = total + (h / 4294967296.0) * np.where(dx, f[:, 0], 1 - f[:, 0]) * np.where(dy, f[:, 1], 1 - f[:, 1]) * np.where(dz, f[:, 2], 1 - f[:, 2])
    return total


skin = relief.Relief(W, head=True); B = np.load(W + "/body.npz"); p = skin.at; on_head = skin.of >= len(B["tri"])
bare = coat.bare_of(B); corners = np.where(on_head[:, None], 0, skin.corners[skin.of]); bc = skin.bc[skin.yy, skin.xx].astype(np.float64)
furred = np.where(on_head, coat.on_head(p), coat.on_body(p, (bare[corners] * np.stack([1 - bc.sum(1), bc[:, 0], bc[:, 1]], 1)).sum(1)))

# ---- the fleece: clumps where two noises are high, creases where they cross their middle
lumps = .65 * noise(p / CLUMP) + .35 * noise(p / (CLUMP * .5) + 7.3); crease = 1 - np.clip(np.abs(lumps - .5) / .09, 0, 1)
height = furred * RAISED * (lumps - .5) * 2; dark = furred * (CREASE * crease ** 2 - CREST * relief.ss(.55, .75, lumps))

# ---- the lines of a human's chest and belly, where it is bare (the hands and the feet have none)
TRI = B["tri"].astype(np.int64)[:, [0, 2, 1]]; surface = places.Body(np.load(W + "/tips.npz")["P"], TRI); half = p.copy(); half[:, 0] = np.abs(half[:, 0])
lined, dipped = drawn_lines.draw(half, surface, LINES); shows = (1 - furred) * ~on_head
relief.save(OUT + "/BeastSkin.png", skin.picture(height + shows * dipped, dark + shows * lined))
np.savez(W + "/coat.npz", furred=furred.astype(np.float32), yy=skin.yy, xx=skin.xx, shape=np.array(skin.tri.shape))
print("furred %.0f%% of the skin" % (100 * (furred > .5).mean()), "| steepest", skin.steepest.max())
