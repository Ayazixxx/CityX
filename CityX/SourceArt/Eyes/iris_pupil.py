"""The detailed pupil of the premade eyes (owner, 2026-12-15: "a more detailed round pupil like the one the cyclops has"): the cyclops's iris, with its
glint drawn on, as big as it is on the white of a small eye. The picture is wider than any white (IrisPupil.Reach): red how light the iris is, green where the pupil is, blue
where the glint is, alpha where the iris is, so the game can colour each (Character/Body/IrisPupil.cs).

blender --background --factory-startup --python iris_pupil.py -- <iris.png>"""
import os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.append(HERE + "/../CyclopsPerson"); import iris as cyclops
OUT = sys.argv[sys.argv.index("--") + 1]
SIZE, WHITE, REACH = 256, .078, .11           # the round white's radius and how far the picture goes from the pupil's middle, metres
IRIS = .66 * WHITE / REACH                    # the iris's size to the picture's
GLINT, ROUND = (-.30 * WHITE / REACH, .34 * WHITE / REACH), .155 * WHITE / REACH   # where the glint is and how big, as whoever looks at the face sees it
y, x = np.mgrid[0:SIZE * 2, 0:SIZE * 2] + .5; x, y = x / SIZE - 1, y / SIZE - 1; r, soft = np.hypot(x, y) / IRIS, .012
tone, pupil = cyclops.draw(r, np.arctan2(y, x))
cyclops.save([tone, pupil, cyclops.ss(ROUND + soft, ROUND - soft, np.hypot(x - GLINT[0], y - GLINT[1])), cyclops.ss(1 + soft, 1 - soft, r)], SIZE, OUT)
