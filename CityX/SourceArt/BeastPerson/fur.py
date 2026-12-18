"""A Beast's fur: curled locks standing all over its coat (coat.py), a hand's width apart, each on a triangle of our skin (hidden with it
under clothes), and on its head, all round the face; and along the edge of its bare belly a fringe of flat tufts hanging out over the
skin, so the coat ends in fur and not in a line (owner, 2026-12-17: "some fur bits hanging over just so its not such a hard line").

args: <work folder>, with our_body.py's body.npz and head.npz in it. Writes fur.npz (Blender's axes, metres):
  pos, nor, tri   the body's locks            lies   for each triangle, the one of our skin its lock stands on
  skin            for each point, the point of our skin it is held as        paint  for each point, where its lock's foot is in the paint
  head_pos, head_nor, head_tri, head_of, head_paint   the head's, about its middle: head_of names each triangle's lock
"""
import math, os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.join(HERE, "..", "SpeciesTools")]
import coat, places

W = sys.argv[sys.argv.index("--") + 1]
APART = .05                    # how far from each other the locks stand, metres
TRIED = 90000                  # how many places are tried for one
LONG, THICK = (.075, .11), (.023, .031)         # a lock: how long, how thick at its foot (it ends half as thick, blunt, as wool does)
LIFTS, CURLS = (45, 75), (130, 230)             # how steeply it leaves the skin, and how far round it curls on its way, degrees
SIDES, SPANS = 3, 3
SUNK = .005                    # how far under the skin it begins
EDGE = .6                      # how big a lock is at the coat's edge beside one in the middle of it
MANE = 1.3                     # and on top of the head and behind it
BY_THE_FACE = .45              # and beside the face and under it, so the face keeps its shape; over it the hair hangs down full length
OVER_THE_FACE = .35            # (over it: the bare skin lies this much the way down from the lock)
WELL_IN = .8                   # a lock stands only where the coat is this sure
IN_ITS_COLOUR = .85            # and one of the fringe where the paint at its foot is the coat's own colour, not the bare skin's beside it
# The fringe: where the coat has thinned this far toward the bare skin (1 to 0), this far from each other, and how one of them lies: a flat
# tuft, this many times as wide as a lock of the coat and that much thinner, of every size between these, leaving the skin low and curling
# little, so it lies out over the bare skin. It hangs down, and a little to the bare skin; where the bare skin is above it (under the
# belly) fur does not hang up, and it is a short tuft.
FRINGE, FRINGE_APART = (.5, .97), .03
FRINGE_FLAT, FRINGE_SIZES, FRINGE_LIFTS, FRINGE_CURLS = 1.7, (.7, 1.2), (18, 32), (45, 75)
FRINGE_TO_BARE, FRINGE_DOWN = .5, .8
TUFT_LONG, HANGS_UP = .5, -.3                   # a tuft beside a fringe lock, and how far against the way down the bare skin has to lie for one

rng = np.random.default_rng(20261217)
def unit(v): return v / np.linalg.norm(v, axis=-1, keepdims=True)
def blender(v): return np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1).astype(np.float64)


def lock(foot, out, size, to_bare=None):
    """One lock: leaves the skin leaning the way it hangs, and curls over. `to_bare`, for one of the fringe: which way along the skin the bare
    skin lies. Returns its points, which way each faces (as the skin under it: the coat is lit as one mass, and the game's black lines find no
    fold between two locks, only the coat's ragged outline), its triangles."""
    hang = np.array([rng.normal(0, .35), rng.normal(0, .35), -1.0]); hang -= out * (hang @ out)
    hang = unit(hang) if np.linalg.norm(hang) > .05 else unit(np.cross(out, [1.0, 0, 0]))
    long_, thick, lifts, curls, flat = rng.uniform(*LONG) * size, rng.uniform(*THICK) * size, LIFTS, CURLS, 1.0
    if to_bare is not None:
        up = to_bare @ hang < HANGS_UP; hang = unit(to_bare + hang * .15) if up else unit(FRINGE_TO_BARE * to_bare + FRINGE_DOWN * hang)
        long_, lifts, curls, flat = long_ * (TUFT_LONG if up else 1), FRINGE_LIFTS, FRINGE_CURLS, FRINGE_FLAT
    side = np.cross(out, hang); lift, curl = math.radians(rng.uniform(*lifts)), math.radians(rng.uniform(*curls))
    t = np.linspace(0, 1, SPANS + 1); heading = lift - curl * t; step = np.cos(heading)[:, None] * hang + np.sin(heading)[:, None] * out
    middle = foot - out * SUNK + np.r_[np.zeros((1, 3)), np.cumsum(.5 * (step[1:] + step[:-1]), axis=0)] * long_ / SPANS; radius = thick * (1 - .5 * t)
    turn = np.arange(SIDES) * 2 * math.pi / SIDES; across = np.cross(side, step)      # (the lock curls in the plane of `hang` and `out`: `side` is across it)
    ring = np.cos(turn)[None, :, None] * side[None, None, :] * flat + np.sin(turn)[None, :, None] * across[:, None, :] / flat
    pos = np.vstack([(middle[:, None, :] + ring * radius[:, None, None]).reshape(-1, 3), middle[-1] + step[-1] * radius[-1]]); tip = len(pos) - 1
    i = (np.arange(SPANS)[:, None] * SIDES + np.arange(SIDES)[None, :]).ravel(); j = (i // SIDES) * SIDES + (i % SIDES + 1) % SIDES
    tri = np.concatenate([np.stack([i, j, i + SIDES], 1), np.stack([j, j + SIDES, i + SIDES], 1), np.stack([SPANS * SIDES + np.arange(SIDES), SPANS * SIDES + (np.arange(SIDES) + 1) % SIDES, np.full(SIDES, tip)], 1)])
    within = np.concatenate([np.repeat(.5 * (middle[:-1] + middle[1:]), SIDES, 0)] * 2 + [np.repeat(middle[-1:], SIDES, 0)])      # the lock's middle beside each triangle
    faces = np.cross(pos[tri[:, 1]] - pos[tri[:, 0]], pos[tri[:, 2]] - pos[tri[:, 0]]); wrong = (faces * (pos[tri].mean(1) - within)).sum(1) < 0
    tri[wrong] = tri[wrong][:, [0, 2, 1]]; return pos, np.tile(out, (len(pos), 1)), tri


def apart(points, least):
    """Which of the points to keep, in the order given, so that none is nearer than `least` to one kept before it."""
    cells, kept = {}, []
    for n, p in enumerate(points):
        c = tuple(np.floor(p / least).astype(int)); near = [q for dx in (-1, 0, 1) for dy in (-1, 0, 1) for dz in (-1, 0, 1) for q in cells.get((c[0] + dx, c[1] + dy, c[2] + dz), ())]
        if all(np.linalg.norm(points[q] - p) >= least for q in near): cells.setdefault(c, []).append(n); kept.append(n)
    return np.array(kept, int)


class Grown:
    def __init__(self): self.pos, self.nor, self.tri, self.of, self.points = [], [], [], [], 0
    def add(self, made, number):
        pos, nor, tri = made; self.pos.append(pos); self.nor.append(nor); self.tri.append(tri + self.points); self.of.append((number, len(pos), len(tri))); self.points += len(pos)
    def arrays(self): return np.vstack(self.pos), np.vstack(self.nor), np.vstack(self.tri)
    def each_point(self, values): return np.concatenate([np.repeat(values[n][None], count, 0) for n, count, _ in self.of])
    def each_triangle(self, values): return np.concatenate([np.repeat(values[n][None], count, 0) for n, _, count in self.of])


def fringed(thinned, coloured, at):
    """Which places are the fringe's: where the coat has thinned toward the bare skin and is still its own colour, a fringe lock's width apart."""
    tried = np.nonzero((thinned > FRINGE[0]) & (thinned < FRINGE[1]) & (coloured > IN_ITS_COLOUR))[0]; return tried[apart(at[tried], FRINGE_APART)] if len(tried) else tried


# ---- the body's: places tried all over our skin, evenly by its area; those in the coat kept, a hand's width apart; then the belly's fringe
B = np.load(W + "/body.npz"); P, N, T = blender(B["co"]), blender(B["no"]), B["tri"].astype(np.int64); bare = coat.bare_of(B)
area = np.linalg.norm(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]), axis=1); on = rng.choice(len(T), TRIED, p=area / area.sum())
b = rng.dirichlet((1, 1, 1), TRIED); at = (P[T[on]] * b[:, :, None]).sum(1); out = unit((N[T[on]] * b[:, :, None]).sum(1)); hand = (bare[T[on]] * b).sum(1); furred = coat.on_body(at, hand)
tried = np.nonzero(furred > WELL_IN)[0]; kept = tried[apart(at[tried], APART)]; body = Grown()
for n in kept: body.add(lock(at[n], out[n], EDGE + (1 - EDGE) * coat.ss(WELL_IN, 1, furred[n])), n)
over_belly = fringed(np.where(hand < .2, coat.off_the_belly(at), 1), furred, at)
for n in over_belly: body.add(lock(at[n], out[n], rng.uniform(*FRINGE_SIZES), coat.toward_bare(coat.off_the_belly, at[n], out[n])), n)
pos, nor, tri = body.arrays(); lies = body.each_triangle(on); skin = body.each_point(T[on, b.argmax(1)]); paint = body.each_point((B["uv"][T[on]] * b[:, :, None]).sum(1))

# ---- the head's: evenly round a ball, all but the face and where the neck comes in; bigger on top of it and behind, short beside the face and under it
def round_the_ball(far):
    count = int(4 * math.pi * coat.HEAD_RADIUS ** 2 / far ** 2); k = np.arange(count) + .5; up = 1 - 2 * k / count; round_ = k * math.pi * (3 - math.sqrt(5))
    way = np.stack([np.sqrt(1 - up * up) * np.cos(round_), np.sqrt(1 - up * up) * np.sin(round_), up], 1); return way[up > -.82]
H = np.load(W + "/head.npz"); HP, HT = blender(H["co"]), H["tri"].astype(np.int64); skull = places.Body(HP, HT); head, head_paint = Grown(), []
def grow_on_the_head(way, size, to_bare=None):
    foot, _, on_it = skull.touch(way * coat.HEAD_RADIUS); a, b_, c = HP[HT[on_it]]; share = np.linalg.solve(np.stack([a - c, b_ - c, np.cross(a - c, b_ - c)], 1), foot - c)[:2]
    head_paint.append(H["uv"][HT[on_it]].T @ np.r_[share, 1 - share.sum()]); head.add(lock(way * coat.HEAD_RADIUS, way, size, to_bare), len(head_paint) - 1)
way = round_the_ball(APART * 1.1); spot = coat.HEAD_MIDDLE + way * coat.HEAD_RADIUS; near = coat.round_the_face(spot)
for n in np.nonzero(coat.on_head(spot) > WELL_IN)[0]:
    over = near[n] > 0 and coat.toward_bare(coat.off_the_face, spot[n], way[n])[2] < -OVER_THE_FACE
    grow_on_the_head(way[n], (1 + (MANE - 1) * coat.ss(-.2, .5, max(way[n, 2], way[n, 1]))) * (1 if over else 1 - (1 - BY_THE_FACE) * near[n]))
hpos, hnor, htri = head.arrays(); head_of = np.concatenate([np.full(t, i) for i, (_, _, t) in enumerate(head.of)])

np.savez(W + "/fur.npz", pos=pos, nor=nor, tri=tri, lies=lies, skin=skin, paint=paint, head_pos=hpos, head_nor=hnor, head_tri=htri, head_of=head_of, head_paint=head.each_point(np.array(head_paint)))
print("locks: body %d and %d of the fringe, head %d | body triangles %d, points %d | head triangles %d" % (len(kept), len(over_belly), len(head.of), len(tri), len(pos), len(htri)))
