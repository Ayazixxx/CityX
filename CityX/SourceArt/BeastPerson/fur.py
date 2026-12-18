"""A Beast's fur: curled locks standing all over its coat (coat.py), a hand's width apart, each on a triangle of our skin (hidden with it
under clothes), and on its head, all round the face.

args: <work folder>, with our_body.py's body.npz and head.npz in it. Writes fur.npz (Blender's axes, metres):
  pos, nor, tri   the body's locks            lies   for each triangle, the one of our skin its lock stands on
  skin            for each point, the point of our skin it is held as        paint  for each point, where its lock's foot is in the paint
  head_pos, head_nor, head_tri, head_of, head_paint   the head's, about its middle: head_of names each triangle's lock
"""
import math, os, sys, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import coat

W = sys.argv[sys.argv.index("--") + 1]
APART = .05                    # how far from each other the locks stand, metres
TRIED = 90000                  # how many places are tried for one
LONG, THICK = (.075, .11), (.023, .031)         # a lock: how long, how thick at its foot (it ends half as thick, blunt, as wool does)
LIFTS, CURLS = (45, 75), (130, 230)             # how steeply it leaves the skin, and how far round it curls on its way, degrees
SIDES, SPANS = 3, 3
SUNK = .005                    # how far under the skin it begins
SKIN_SHARE = 1.0               # how much of the light on a lock is the skin's under it: all of it, so the coat is lit as one mass, and the
                               # game's black lines find no folds between its locks, only its ragged outline
EDGE = .6                      # how big a lock is at the coat's edge beside one in the middle of it
MANE = 1.3                     # and on top of the head and behind it
WELL_IN = .8                   # a lock stands only where the coat is this sure: its foot is in the coat's own colour, not the bare skin's beside it

rng = np.random.default_rng(20261217)
def unit(v): return v / np.linalg.norm(v, axis=-1, keepdims=True)
def blender(v): return np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1).astype(np.float64)


def lock(foot, out, size):
    """One lock: leaves the skin leaning the way it hangs, and curls over. Returns its points, which way each faces, its triangles."""
    hang = np.array([rng.normal(0, .35), rng.normal(0, .35), -1.0]); hang -= out * (hang @ out)
    hang = unit(hang) if np.linalg.norm(hang) > .05 else unit(np.cross(out, [1.0, 0, 0])); side = np.cross(out, hang)
    long_ = rng.uniform(*LONG) * size; thick = rng.uniform(*THICK) * size; lift, curl = math.radians(rng.uniform(*LIFTS)), math.radians(rng.uniform(*CURLS))
    t = np.linspace(0, 1, SPANS + 1); heading = lift - curl * t; step = np.cos(heading)[:, None] * hang + np.sin(heading)[:, None] * out
    middle = foot - out * SUNK + np.r_[np.zeros((1, 3)), np.cumsum(.5 * (step[1:] + step[:-1]), axis=0)] * long_ / SPANS; radius = thick * (1 - .5 * t)
    turn = np.arange(SIDES) * 2 * math.pi / SIDES; across = np.cross(side, step)      # (the lock curls in the plane of `hang` and `out`: `side` is across it)
    ring = np.cos(turn)[None, :, None] * side[None, None, :] + np.sin(turn)[None, :, None] * across[:, None, :]
    pos = (middle[:, None, :] + ring * radius[:, None, None]).reshape(-1, 3); nor = unit(SKIN_SHARE * out + (1 - SKIN_SHARE) * ring.reshape(-1, 3))
    pos = np.vstack([pos, middle[-1] + step[-1] * radius[-1]]); nor = np.vstack([nor, unit(SKIN_SHARE * out + (1 - SKIN_SHARE) * step[-1])]); tip = len(pos) - 1
    i = (np.arange(SPANS)[:, None] * SIDES + np.arange(SIDES)[None, :]).ravel(); j = (i // SIDES) * SIDES + (i % SIDES + 1) % SIDES
    tri = np.concatenate([np.stack([i, j, i + SIDES], 1), np.stack([j, j + SIDES, i + SIDES], 1), np.stack([SPANS * SIDES + np.arange(SIDES), SPANS * SIDES + (np.arange(SIDES) + 1) % SIDES, np.full(SIDES, tip)], 1)])
    within = np.concatenate([np.repeat(.5 * (middle[:-1] + middle[1:]), SIDES, 0)] * 2 + [np.repeat(middle[-1:], SIDES, 0)])      # the lock's middle beside each triangle
    faces = np.cross(pos[tri[:, 1]] - pos[tri[:, 0]], pos[tri[:, 2]] - pos[tri[:, 0]]); wrong = (faces * (pos[tri].mean(1) - within)).sum(1) < 0
    tri[wrong] = tri[wrong][:, [0, 2, 1]]; return pos, nor, tri


def apart(points, least):
    """Which of the points to keep, in the order given, so that none is nearer than `least` to one kept before it."""
    cells, kept = {}, []
    for n, p in enumerate(points):
        c = tuple(np.floor(p / least).astype(int)); near = [q for dx in (-1, 0, 1) for dy in (-1, 0, 1) for dz in (-1, 0, 1) for q in cells.get((c[0] + dx, c[1] + dy, c[2] + dz), ())]
        if all(np.linalg.norm(points[q] - p) >= least for q in near): cells.setdefault(c, []).append(n); kept.append(n)
    return np.array(kept)


class Grown:
    def __init__(self): self.pos, self.nor, self.tri, self.of, self.points = [], [], [], [], 0
    def add(self, made, number):
        pos, nor, tri = made; self.pos.append(pos); self.nor.append(nor); self.tri.append(tri + self.points); self.of.append((number, len(pos), len(tri))); self.points += len(pos)
    def arrays(self): return np.vstack(self.pos), np.vstack(self.nor), np.vstack(self.tri)
    def each_point(self, values): return np.concatenate([np.repeat(values[n][None], count, 0) for n, count, _ in self.of])
    def each_triangle(self, values): return np.concatenate([np.repeat(values[n][None], count, 0) for n, _, count in self.of])


# ---- the body's: places tried all over our skin, evenly by its area; those in the coat kept, a hand's width apart
B = np.load(W + "/body.npz"); P, N, T = blender(B["co"]), blender(B["no"]), B["tri"].astype(np.int64); bare = coat.bare_of(B)
area = np.linalg.norm(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]), axis=1); on = rng.choice(len(T), TRIED, p=area / area.sum())
b = rng.dirichlet((1, 1, 1), TRIED); at = (P[T[on]] * b[:, :, None]).sum(1); out = unit((N[T[on]] * b[:, :, None]).sum(1)); furred = coat.on_body(at, (bare[T[on]] * b).sum(1))
tried = np.nonzero(furred > WELL_IN)[0]; kept = tried[apart(at[tried], APART)]; body = Grown()
for n in kept: body.add(lock(at[n], out[n], EDGE + (1 - EDGE) * coat.ss(WELL_IN, 1, furred[n])), n)
pos, nor, tri = body.arrays(); lies = body.each_triangle(on); skin = body.each_point(T[on, b.argmax(1)]); paint = body.each_point((B["uv"][T[on]] * b[:, :, None]).sum(1))

# ---- the head's: evenly round a ball, all but the face and where the neck comes in; bigger on top of it and behind
H = np.load(W + "/head.npz"); HP = blender(H["co"]); count = int(4 * math.pi * coat.HEAD_RADIUS ** 2 / (APART * 1.1) ** 2); k = np.arange(count) + .5
up = 1 - 2 * k / count; round_ = k * math.pi * (3 - math.sqrt(5)); way = np.stack([np.sqrt(1 - up * up) * np.cos(round_), np.sqrt(1 - up * up) * np.sin(round_), up], 1)
nearest = np.array([np.linalg.norm(HP - w * coat.HEAD_RADIUS, axis=1).argmin() for w in way])      # (the point of the skull whose paint a lock wears)
grows = (coat.on_head(coat.HEAD_MIDDLE + way) > WELL_IN) & (coat.on_head(coat.HEAD_MIDDLE + HP[nearest]) > WELL_IN) & (up > -.82); head = Grown()
for n in np.nonzero(grows)[0]: head.add(lock(way[n] * coat.HEAD_RADIUS, way[n], 1 + (MANE - 1) * coat.ss(-.2, .5, max(way[n, 2], way[n, 1]))), n)
hpos, hnor, htri = head.arrays()
head_of = np.concatenate([np.full(t, i) for i, (_, _, t) in enumerate(head.of)])

np.savez(W + "/fur.npz", pos=pos, nor=nor, tri=tri, lies=lies, skin=skin, paint=paint, head_pos=hpos, head_nor=hnor, head_tri=htri, head_of=head_of, head_paint=head.each_point(H["uv"][nearest]))
print("locks: body %d, head %d | body triangles %d, points %d | head triangles %d" % (len(kept), len(head.of), len(tri), len(pos), len(htri)))
