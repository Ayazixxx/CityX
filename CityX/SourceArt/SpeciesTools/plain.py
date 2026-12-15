"""Our own body with nothing moved, in the form raster.py and hands.py read a species' shape in (a lizard's has its fingertips drawn out there).

args: <work folder>, with our_body.py's body.npz in it. Writes tips.npz."""
import sys, numpy as np
W = sys.argv[sys.argv.index("--") + 1]; B = np.load(W + "/body.npz")
def blender(v): return np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1).astype(np.float64)
np.savez(W + "/tips.npz", P=blender(B["co"]), N=blender(B["no"]))
