"""The Phantom as the game reads it: not a second body, only what is different about our own one.

args: <work folder> <Assets/CityX/Character/Resources/Species>

  PhantomBody.bytes   our legs gone (tail.py: each of their triangles has its three corners at one point, so it is nothing, and stays where it
                      was in the list: what clothes hide of our body they hide of this one), and the tail with its own bones. Its paint
                      runs from its top to its tip across the rows no skin uses, round it up them; its second coordinates are which of its
                      tongues a point is on with where across it, and how far down that tongue (CityXWisp.hlsl parts, waves and thins them by these).
  PhantomPaint.bytes  the colours it starts with, as the creator saves paint: pale all over, the tail going a little bluer to its tip."""
import os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, "..", "SpeciesTools"))
import species_file
W, OUT = sys.argv[sys.argv.index("--") + 1:][:2]; T, B = np.load(W + "/tail.npz"), np.load(W + "/body.npz")
def to_unity(p): return np.stack([-p[:, 0], p[:, 2], -p[:, 1]], 1)
PALE, TIP = np.array([214, 224, 236]) / 255, np.array([150, 174, 212]) / 255
STRIP = (512, 580)                                                      # the paint's rows no skin uses: the tail's, round it
ALONG = (.004, .992)                                                    # and how much of them across: its top to its tip (CityXWisp.hlsl knows both)
EDGE = .02                                                              # a tongue's two edges are this far inside its own share of the first coordinate, so that every point of it reads as on it

n = len(T["pos"]); first = B["tri"][T["gone"], 0]; corners = [(3 * t + k, v) for t, v in zip(T["gone"].tolist(), first.tolist()) for k in (1, 2)]
paint = np.stack([ALONG[0] + ALONG[1] * T["along"], (STRIP[0] + .5 + T["round"] * (STRIP[1] - STRIP[0] - 1)) / 1792], 1)
points = dict(pos=to_unity(T["pos"]), nor=to_unity(T["nor"]), paint=paint, place=np.stack([(T["tongue"] + EDGE + (1 - 2 * EDGE) * T["across"]) / (T["tongue"].max() + 1), T["down"]], 1), bones=T["bones"], weights=species_file.weight_bytes(T["weights"]))
species_file.write_body(OUT + "/PhantomBody.bytes", len(B["co"]), len(B["tri"]), ([], np.zeros((0, 3)), np.zeros((0, 3))), [], {}, corners, ["hips", "spine"], to_unity(T["joints"]),
                        points, T["tri"][:, [0, 2, 1]], [])

colour = np.zeros((1792, 768, 3)) + PALE; rows = np.arange(STRIP[0] - 3, STRIP[1] + 3); far = np.clip(((np.arange(768) + .5) / 768 - ALONG[0]) / ALONG[1], 0, 1) ** 1.5
colour[rows] = PALE + (TIP - PALE) * far[None, :, None]
species_file.write_paint(OUT + "/PhantomPaint.bytes", colour)
