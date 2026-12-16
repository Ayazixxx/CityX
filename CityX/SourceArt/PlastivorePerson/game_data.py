"""The Plastivore as the game reads it: not a second body, only what is different about our own one.

args: <work folder> <Assets/CityX/Character/Resources/Species>

  PlastivoreBody.bytes  every point of the skin where the bones put it. It has no parts of its own.
  PlastivoreBones.png   what the shader lays over the paint (CityXScales.hlsl): red and green how the surface bends over the bones, blue how light
                        it is (0.5: as the paint), alpha how dry (all of it).
Its starting paint, pink plastic, is in the game's code (SpeciesPaint).
"""
import bpy, os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, "..", "SpeciesTools"))
import species_file
W, OUT = sys.argv[sys.argv.index("--") + 1:][:2]; SIZE, AT, PAD, HEAD = 2048, 16, 14, 256          # HEAD: the paint's rows the head has
relief = np.load(W + "/relief.npy"); relief[:HEAD] = .5, .5, .5, 1; high, wide = relief.shape[:2]
big = np.pad(relief, ((PAD, PAD), (PAD, PAD), (0, 0)), 'edge'); big[PAD:-PAD, :PAD], big[PAD:-PAD, -PAD:] = relief[:, -PAD:], relief[:, :PAD]      # (it goes round the body and starts again)
atlas = np.zeros((SIZE, SIZE, 4)); atlas[:] = .5, .5, .5, 1; atlas[AT - PAD:AT + high + PAD, AT - PAD:AT + wide + PAD] = big
i = bpy.data.images.new("bones", SIZE, SIZE, alpha=True); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_set(atlas.astype(np.float32).ravel()); i.filepath_raw = OUT + "/PlastivoreBones.png"; i.file_format = 'PNG'; i.save()

B, S = np.load(W + "/body.npz"), np.load(W + "/gaunt.npz")
def to_unity(p): return np.stack([-p[:, 0], p[:, 2], -p[:, 1]], 1)
co, no = to_unity(S["P"]), to_unity(S["N"]); moved = np.nonzero((np.linalg.norm(co - B["co"], axis=1) > 1e-5) | (np.linalg.norm(no - B["no"], axis=1) > .01))[0]; print("moved", len(moved), "of", len(co))
none = dict(pos=np.zeros((0, 3)), nor=np.zeros((0, 3)), paint=np.zeros((0, 2)), place=np.zeros((0, 2)), bones=np.zeros((0, 4), int), weights=np.zeros((0, 4), int))
species_file.write_body(OUT + "/PlastivoreBody.bytes", len(co), len(B["tri"]), (moved, co[moved], no[moved]), [], {}, [], [], np.zeros((1, 3)), none, np.zeros((0, 3), int), [])
