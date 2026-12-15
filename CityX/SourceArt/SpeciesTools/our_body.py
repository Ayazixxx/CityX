"""Our own body and head as plain arrays, for the models made on them: <work folder>/body.npz and head.npz.

args: <work folder>"""
import os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import unity_mesh
CHARACTER = os.path.join(HERE, "..", "..", "Assets", "CityX", "Character")
def save(work):
    for name, asset in (("body", "FusedBody.asset"), ("head", "Head.asset")):
        np.savez(os.path.join(work, name + ".npz"), **{k: v for k, v in unity_mesh.read(os.path.join(CHARACTER, asset)).items() if v is not None})
if __name__ == "__main__": save(sys.argv[sys.argv.index("--") + 1])
