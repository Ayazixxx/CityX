"""A Cactarian's skin, under its paint: the grooves between its ribs, a shade darker, and a small pale cushion where each cluster of spines stands.
No point of the body moves (the ribs are "slight indent lines", owner): it is a picture the body's shader lays under the paint (CityXScales.hlsl),
drawn as a human's lines are (../SpeciesTools/relief.py).

args: <work folder> <Assets/CityX/Character/Resources/Species>. Reads body.npz, raster.npz (SpeciesTools) and spines.npz (spines.py); writes CactarianSkin.png."""
import os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.join(HERE, "..", "SpeciesTools")]
import relief, ribs, species_file
from relief import ss
W, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
DEEP, WIDE = .0045, .011              # a groove: how deep, and how wide its dip, metres
SHADE, LINE, LIT = .30, .007, .07     # the share of the paint's light a groove takes, half its dark line's width, and how much lighter a crest is
CUSHION, RAISED, PALE = .013, .002, .16      # under a cluster: how far round it, how far out, how much lighter

skin = relief.Relief(W, head=True); B = np.load(W + "/body.npz"); p = skin.at; n = len(p); on_head = skin.of >= len(B["tri"])
# How much of each texel is trunk, arm and leg: by the bones its skin goes with, so the ribs of one fade into the next's at a shoulder or a hip.
# A hand and a foot are none of them: smooth.
part = np.array([dict(hips=0, spine=0, neck=0, arm=1, forearm=1, thigh=2, shin=2).get(name.split("_")[0], 3) for name in species_file.BONES])
share = np.zeros((len(B["co"]), 4)); [np.add.at(share, (np.arange(len(share)), part[B["bones"][:, k]]), B["weights"][:, k]) for k in range(4)]
corners = skin.corners[skin.of]; corners = np.where(on_head[:, None], 0, corners); bc = skin.bc[skin.yy, skin.xx].astype(np.float64); b = np.stack([1 - bc.sum(1), bc[:, 0], bc[:, 1]], 1)
mine = (share[corners] * b[:, :, None]).sum(1); mine[on_head] = 0

height, dark = np.zeros(n), np.zeros(n)
def ribbed(weight, angle, radius, count, fade=1.0):
    global height, dark
    off, across = ribs.groove(angle, radius, count); weight = weight * fade
    height -= weight * DEEP * np.exp(-(off / WIDE) ** 2); dark += weight * (SHADE * ss(LINE * 2.2, LINE * .5, off) - LIT * ss(.45, .0, across))
ribbed(mine[:, 0], *ribs.upright(p), ribs.TRUNK)
ribbed(mine[:, 1], *ribs.arm(p), ribs.ARMS)
ribbed(mine[:, 2], *ribs.leg(p), ribs.LEGS)
round_, out = ribs.upright(p - ribs.HEAD_MIDDLE); ribbed(on_head.astype(float), round_, out, ribs.HEAD, ss(.05, .16, out))      # (at the top of the head they run together: no groove there)

# ---- the cushions: for each cluster, the texels a finger's width round it (found by height first: there are millions of texels)
G = np.load(W + "/spines.npz"); where = np.vstack([G["where"], G["head_where"] + ribs.HEAD_MIDDLE]); order = np.argsort(p[:, 2]); high = p[order, 2]
for c in where:
    near = order[np.searchsorted(high, c[2] - CUSHION):np.searchsorted(high, c[2] + CUSHION)]; d = np.linalg.norm(p[near] - c, axis=1); k = d < CUSHION; near, d = near[k], d[k]
    dome = ss(CUSHION, CUSHION * .35, d); height[near] += RAISED * dome; dark[near] = dark[near] * (1 - dome) - PALE * dome
relief.save(OUT + "/CactarianSkin.png", skin.picture(height, dark)); print("grooves to", height.min(), "darkest", dark.max(), "lightest", dark.min(), "steepest", skin.steepest.max())
