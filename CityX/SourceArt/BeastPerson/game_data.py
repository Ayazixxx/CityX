"""The Beast as the game reads it: not a second body, only what is different about our own one.

args: <work folder> <Assets/CityX/Character/Resources/Species>

  BeastBody.bytes   the locks of fur on the body: every triangle of one knows which of our skin's it stands on and is hidden with it under
                    clothes. No point of the skin itself is moved. A lock wears the paint of the skin at its foot.
  BeastHead.bytes   the locks on the head, about its middle: the game hangs them on the skull and leaves out those a face part or a hat
                    covers (HeadSpines). It has no skin to lie by: there each triangle names its lock instead.
  BeastPaint.bytes  the colours it starts with, as the creator saves paint: a dark coat, and its bare face, belly, hands and feet paler."""
import os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, "..", "SpeciesTools"))
import species_file, relief
W, OUT = sys.argv[sys.argv.index("--") + 1:][:2]; F, B, C = np.load(W + "/fur.npz"), np.load(W + "/body.npz"), np.load(W + "/coat.npz")
def to_unity(p): return np.stack([-p[:, 0], p[:, 2], -p[:, 1]], 1)
COAT, BARE_SKIN = np.array([62, 43, 31]) / 255, np.array([164, 140, 122]) / 255      # the Beast Titan's dark brown, and its grey-brown hide
NO_RELIEF = ((relief.SIZE - 88 + .5) / relief.SIZE,) * 2                              # a spot of the skin's picture with nothing drawn on it: a lock is plain

def locks(pos, nor, paint, tri, bones, weights):
    return dict(pos=to_unity(pos), nor=to_unity(nor), paint=paint, place=np.tile(NO_RELIEF, (len(pos), 1)), bones=bones, weights=weights), tri[:, [0, 2, 1]]
skin = F["skin"]; points, tri = locks(F["pos"], F["nor"], F["paint"], F["tri"], B["bones"][skin], species_file.weight_bytes(B["weights"][skin]))
species_file.write_body(OUT + "/BeastBody.bytes", len(B["co"]), len(B["tri"]), ([], np.zeros((0, 3)), np.zeros((0, 3))), [], {}, [], species_file.BONES, [(0, 0, 0)], points, tri, F["lies"])
stiff = np.zeros((len(F["head_pos"]), 4), int); whole = stiff.copy(); whole[:, 0] = 255
points, tri = locks(F["head_pos"], F["head_nor"], F["head_paint"], F["head_tri"], stiff, whole)
species_file.write_body(OUT + "/BeastHead.bytes", 0, 0, ([], np.zeros((0, 3)), np.zeros((0, 3))), [], {}, [], ["neck"], [(0, 0, 0)], points, tri, F["head_of"])

# ---- the paint: each texel the coat's colour or the bare skin's, by how furred it is; carried past the edge of what is drawn, so no seam takes in the other
furred = np.full(tuple(C["shape"]), np.nan); furred[C["yy"], C["xx"]] = C["furred"]
for _ in range(12):
    known = ~np.isnan(furred)
    for ax, step in ((0, 1), (0, -1), (1, 1), (1, -1)):
        beside = np.roll(furred, step, ax); fill = np.isnan(furred) & ~np.isnan(beside) & np.roll(known, step, ax); furred[fill] = beside[fill]
furred = np.nan_to_num(furred, nan=1.0); furred = relief.ss(.4, .6, (furred[::2, ::2] + furred[1::2, ::2] + furred[::2, 1::2] + furred[1::2, 1::2]) / 4)
species_file.write_paint(OUT + "/BeastPaint.bytes", BARE_SKIN + (COAT - BARE_SKIN) * furred[..., None])
