"""A human's skin, under the paint: soft lines and shallow dips where lines.py says (the chest, the belly, the collarbones, the back, the limbs).
No point of the body moves, so everything worn fits as it did: it is a picture the body's shader lays under the paint (CityXScales.hlsl), as a
cyclops's flesh is.

args: <work folder> <Assets/CityX/Character/Resources/Species>. Reads body.npz, tips.npz and raster.npz (SpeciesTools); writes HumanSkin.png."""
import os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.join(HERE, "..", "SpeciesTools")]
import places, relief, drawn_lines
from lines import LINES
W, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
skin = relief.Relief(W); TRI = np.load(W + "/body.npz")["tri"].astype(np.int64)[:, [0, 2, 1]]; surface = places.Body(np.load(W + "/tips.npz")["P"], TRI)
p = skin.at.copy(); p[:, 0] = np.abs(p[:, 0])      # only one half is written
dark, height = drawn_lines.draw(p, surface, LINES)

relief.save(OUT + "/HumanSkin.png", skin.picture(height, dark)); print("darkest", dark.max(), "steepest", skin.steepest.max())
