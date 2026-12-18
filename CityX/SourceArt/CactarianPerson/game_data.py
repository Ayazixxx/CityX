"""The Cactarian as the game reads it: not a second body, only what is different about our own one.

args: <work folder> <Assets/CityX/Character/Resources/Species>

  CactarianBody.bytes   the spines on the body: every triangle of one knows which of our skin's it stands on and is hidden with it under clothes.
                        No point of the skin itself is moved.
  CactarianHead.bytes   the spines on the head, about its middle: the game hangs them on the skull and leaves out the clusters a face part or a
                        hat covers (HeadSpines). It has no skin to lie by: there each triangle names its cluster instead.
  CactarianPaint.bytes  the colours it starts with, as the creator saves paint: cactus green all over, the spines' own in a strip no skin uses."""
import os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, "..", "SpeciesTools"))
import species_file, relief
W, OUT = sys.argv[sys.argv.index("--") + 1:][:2]; G, B = np.load(W + "/spines.npz"), np.load(W + "/body.npz")
def to_unity(p): return np.stack([-p[:, 0], p[:, 2], -p[:, 1]], 1)
GREEN = np.array([52, 118, 46]) / 255                                   # the owner's cactus armour's middle green
SPINE = ((0.0, (88, 66, 46)), (.2, (124, 102, 72)), (.55, (176, 160, 120)), (1.0, (220, 208, 172)))      # and its spines': the knob brown, a spine dark at its foot, tan, pale at its tip
STRIP = (512, 580)                                                      # the paint's rows no skin uses: the spines', foot to tip
BARE = ((relief.SIZE - 88 + .5) / relief.SIZE,) * 2                     # a spot of the skin's picture with nothing drawn on it: a spine has no ribs

def spines(pos, nor, far, tri, bones, weights):
    paint = np.stack([np.full(len(pos), .5), (STRIP[0] + 1 + far * (STRIP[1] - STRIP[0] - 2)) / 1792], 1)
    return dict(pos=to_unity(pos), nor=to_unity(nor), paint=paint, place=np.tile(BARE, (len(pos), 1)), bones=bones, weights=weights), tri[:, [0, 2, 1]]
skin = G["skin"]; points, tri = spines(G["pos"], G["nor"], G["far"], G["tri"], B["bones"][skin], species_file.weight_bytes(B["weights"][skin]))
species_file.write_body(OUT + "/CactarianBody.bytes", len(B["co"]), len(B["tri"]), ([], np.zeros((0, 3)), np.zeros((0, 3))), [], {}, [], species_file.BONES, [(0, 0, 0)], points, tri, G["lies"])
stiff = np.zeros((len(G["head_pos"]), 4), int); whole = stiff.copy(); whole[:, 0] = 255
points, tri = spines(G["head_pos"], G["head_nor"], G["head_far"], G["head_tri"], stiff, whole)
species_file.write_body(OUT + "/CactarianHead.bytes", 0, 0, ([], np.zeros((0, 3)), np.zeros((0, 3))), [], {}, [], ["neck"], [(0, 0, 0)], points, tri, G["head_of"])

paint = np.zeros((1792, 768, 3)) + GREEN; rows = np.arange(STRIP[0] - 3, STRIP[1] + 3); far = np.clip((rows + .5 - STRIP[0]) / (STRIP[1] - STRIP[0]), 0, 1)
paint[rows] = np.stack([np.interp(far, [s[0] for s in SPINE], [s[1][k] / 255 for s in SPINE]) for k in range(3)], 1)[:, None, :]
species_file.write_paint(OUT + "/CactarianPaint.bytes", paint)
