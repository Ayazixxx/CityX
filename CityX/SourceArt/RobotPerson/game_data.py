"""The robot as the game reads it. args: <work folder> <Assets/CityX/Character/Resources/Species>

  RobotBody.bytes    our skin drawn in to a thin core, and the shells and joints round it, each triangle knowing which of our skin's it lies by
                     (what clothes hide of a human they hide of a robot).
  RobotPaint.bytes   the colours it starts with, as the creator saves paint: shiny bare metal, the joints darker, black inside."""
import os, sys, numpy as np
from mathutils import kdtree
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, "..", "SpeciesTools"))
import species_file
W, OUT = sys.argv[sys.argv.index("--") + 1:][:2]; R, B = np.load(W + "/robot.npz"), np.load(W + "/body.npz")
NAMES = ("hips spine neck arm_l forearm_l hand_l index1_l index2_l middle1_l middle2_l ring1_l ring2_l little1_l little2_l thumb1_l thumb2_l arm_r forearm_r hand_r index1_r index2_r "
         "middle1_r middle2_r ring1_r ring2_r little1_r little2_r thumb1_r thumb2_r thigh_l shin_l foot_l thigh_r shin_r foot_r").split()
def to_unity(p): return np.stack([-p[:, 0], p[:, 2], -p[:, 1]], 1)

skin, skin_no = to_unity(R["skin"]), to_unity(R["skin_no"]); moved = np.nonzero(np.linalg.norm(skin - B["co"], axis=1) > 1e-5)[0]; tri = B["tri"].astype(int)
middle = B["co"][tri].mean(1).astype(float)
# which of our skin's triangles each of the parts' lies by: the nearest of the same stretch of the body, so no sleeve hides a piece of the trunk
STRETCH = np.array([dict(hips=0, spine=0, neck=0, arm=1, forearm=2, thigh=4, shin=5, foot=6).get(n.split("_")[0], 3) + 10 * n.endswith("_r") for n in NAMES])
def stretch(bones, weights, t): main = bones[np.arange(len(bones)), weights.argmax(1)]; return np.median(STRETCH[main[t]], axis=1).astype(int)
ours, theirs = stretch(B["bones"], B["weights"], tri), stretch(R["bon"], R["wei"], R["tri"].astype(int)); trees = {}
pos, part = to_unity(R["pos"]), R["tri"].astype(int)[:, [0, 2, 1]]; at = pos[part].mean(1)
for s in np.unique(theirs):
    of = np.nonzero(ours == s)[0]; tree = trees[s] = kdtree.KDTree(len(of)); [tree.insert(middle[i], i) for i in of]; tree.balance()
near = [trees[s].find(p) for s, p in zip(theirs, at)]; lies = np.array([n[1] for n in near])
print("moved", len(moved), "of", len(skin), "parts", len(pos), "points", len(part), "triangles; furthest from our skin %.3f m" % max(n[2] for n in near))
species_file.write_body(OUT + "/RobotBody.bytes", len(skin), len(tri), (moved, skin[moved], skin_no[moved]), [], {}, [], NAMES, [(0, 0, 0)],
                        dict(pos=pos, nor=to_unity(R["nor"]), paint=R["uv"], place=np.zeros((len(pos), 2)), bones=R["bon"], weights=species_file.weight_bytes(R["wei"])), part, lies)

# ---- the paint. What each piece is made of: its colour as seen, and how much metal, rubber, cloth and plastic
SHELL, STEEL, DARK, RUBBER, DEEP = range(5)
LOOK = {SHELL: ((.58, .61, .66), (1, 0, 0, 0)), STEEL: ((.40, .42, .46), (1, 0, 0, 0)), DARK: ((.20, .21, .24), (1, 0, 0, 0)), RUBBER: ((.11, .115, .125), (0, .6, 0, 0)), DEEP: ((.035, .035, .04), (0, 0, 0, 0))}
WIDE, HIGH = 768, 1792; made = np.full((HIGH, WIDE), DARK)                                        # between the shells: the core
uv, shell = R["uv"], R["col"] == SHELL; t = uv[R["tri"][shell]] * [WIDE, HIGH]; lit = np.zeros((HIGH, WIDE), bool)
for a, b, c in t:
    lo, hi = np.floor(np.minimum(np.minimum(a, b), c) - 1).astype(int), np.ceil(np.maximum(np.maximum(a, b), c) + 1).astype(int); den = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
    if abs(den) < 1e-9: continue
    x, y = np.meshgrid(np.arange(lo[0], hi[0]), np.arange(lo[1], hi[1])); w1 = ((x + .5 - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (y + .5 - a[1])) / den; w2 = ((b[0] - a[0]) * (y + .5 - a[1]) - (x + .5 - a[0]) * (b[1] - a[1])) / den
    m = (w1 >= -.02) & (w2 >= -.02) & (w1 + w2 <= 1.02); lit[np.clip(y[m], 0, HIGH - 1), x[m] % WIDE] = True
for _ in range(2): lit = lit | np.roll(lit, 1, 1) | np.roll(lit, -1, 1) | np.roll(lit, 1, 0) | np.roll(lit, -1, 0)      # a little past the edges, for the smaller pictures made of this one
made[lit] = SHELL; made[:HIGH // 7] = SHELL                                                        # the head
buv, held = B["uv"] * [WIDE, HIGH], R["keep"]; hand = buv[held > .5]                               # our own hands: the end of each arm's rows
for row in (3, 4):
    own = hand[(hand[:, 1] >= row * 256) & (hand[:, 1] < (row + 1) * 256)]; made[int(own[:, 1].min()) - 1:(row + 1) * 256] = SHELL
(low, high), (cw, ch) = R["strip"], R["cell"]; made[low:high] = DEEP
for k, what in enumerate(R["cells"]): x, y = k % (WIDE // cw) * cw, low + k // (WIDE // cw) * ch; made[y:y + ch, x:x + cw] = what
colour, finish = np.zeros((HIGH, WIDE, 3)), np.zeros((HIGH, WIDE, 4))
for what, (c, f) in LOOK.items(): colour[made == what] = c; finish[made == what] = f
species_file.write_paint(OUT + "/RobotPaint.bytes", colour, finish)
import bpy
i = bpy.data.images.new("p", WIDE, HIGH); i.pixels.foreach_set(np.dstack([colour, np.ones((HIGH, WIDE))]).astype(np.float32).ravel()); i.filepath_raw = W + "/shots/paint.png"; i.file_format = 'PNG'; i.save()
