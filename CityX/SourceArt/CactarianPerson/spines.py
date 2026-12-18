"""A Cactarian's spines: clusters of them along the crests of its ribs, over the whole body and the head (owner, 2026-12-17: "a whole playermodel
made from cactus ... the same dimensions as the human but with the spikes added on top of it"; the head "no facial details", the pattern all round).
Where a cluster has no room there is something smaller (owner: "make spikes on his hands and parts of the body that have a lot of blank space like
around the shoulders. maybe try adding single prong spikes instead of clusters or some variation that fits better in some spots"): a tuft of three
or four on top of a shoulder, a single spine on the inside of an arm or a leg, under the arm and at an ankle, three on top of a foot, and single ones spread evenly over the back of a
hand and of its fingers ("a tad larger and more evenly distributed throughout the hand"). None on a palm or a sole.
The clusters are made as the owner's cactus armour's are ("the spikes look crappy try copying the spikes exactly from the armor model"): a brown
knob, and out of it five to seven thick round spines like a burst, one of them far longer than the rest, each dark at its foot and pale at its
tip. Their sizes are read off the armour, made as much bigger as our body is than its figure (README.md).

args: <work folder>. Reads body.npz and tips.npz (SpeciesTools); writes spines.npz: the body's spines (each
triangle knowing which of our skin's it stands on, so clothes hide it with that), the head's, about the head's middle (each triangle knowing
which cluster it is of), and where every cluster is."""
import math, os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.join(HERE, "..", "SpeciesTools")]
import places, ribs
from places import T, U, F, L, S, Z
W = sys.argv[sys.argv.index("--") + 1]; BODY = np.load(W + "/body.npz"); TRI = BODY["tri"].astype(np.int64)[:, [0, 2, 1]]; Q = np.load(W + "/tips.npz"); P0, N0 = Q["P"], Q["N"]; surface = places.Body(P0, TRI)
APART = .105            # from one cluster to the next along a rib, metres
SUNK = .004             # a spine's foot is this far under the skin, so none stands off it
SIDES = 6               # a spine is a cone of so many sides
KNOB = (.015, .008)     # what a cluster grows from: how far round, how high
LEADER = ((.085, .115), .0060, (38, 68))      # the long one: how long (from, to), how thick at the foot (half), how far it stands up off the skin, degrees
OTHERS = ((.040, .068), .0048, (18, 55))      # the rest
ALONE = ((.042, .062), .0050, (62, 88))       # a spine by itself: nearly straight out
ON_A_HAND = ((.040, .058), .0052, (35, 65))   # and one on a hand: leaning, or seen from beside the body it is a dot
# What stands at a place: how big it is beside the armour's, how many spines (from, to; the first is the long one), how big its knob, and how much
# room it takes: two things stand no nearer than their rooms together (where ribs run together, one of two clusters is left out).
BIG = dict(size=1.0, spines=(5, 7), first=LEADER, rest=OTHERS, knob=1.0, room=.035)      # a cluster on the trunk or the head
SMALL = dict(BIG, size=.82)                                                               # on a limb (thinner: longer ones would reach the body)
TUFT = dict(size=.62, spines=(3, 4), first=LEADER, rest=OTHERS, knob=.62, room=.026)
PRONG = dict(size=1.0, spines=(1, 1), first=ALONE, rest=ALONE, knob=.42, room=.020)
HAND = dict(size=1.0, spines=(1, 1), first=ON_A_HAND, rest=ON_A_HAND, knob=.36, room=.012)
HAND_APART = .034       # from one spine to the next on a hand
FOOT_SHADE = .2         # where along the spines' colours (dark at the knob, pale at the tip) a spine's foot is
rng = np.random.default_rng(7)

# ---- what stands where: (place, what), one half of the body, the clusters first: what comes later gives way to them
def rows(first, last, step, odd): return np.arange(first + (step / 2 if odd else 0), last + 1e-6, step)
ARM, LEG = ((U, .52), (F, .37)), ((L, .382), (S, .383))      # a limb's two parts, and how long each is, metres
def down(limb, round_, first, last, odd):
    """Places down a limb, from so far below its top joint to so far, evenly through the joint between its two parts (an elbow, a knee)."""
    (upper, long), (lower, rest) = limb; return [upper(round_, s / long) if s < long else lower(round_, (s - long) / rest) for s in rows(first, last, APART, odd)]
stand = []
for k in range(ribs.TRUNK // 2 + 1):
    round_ = k * 360 / ribs.TRUNK
    beside = 60 <= round_ <= 120      # (the side of the trunk: under the arm a cluster would run into it, so single spines; over the armpit it is the shoulder, front, back and cap)
    stand += [(T(round_, z), BIG if not beside or z < 1.45 else PRONG if z < 1.74 else SMALL) for z in rows(.80, 1.86, APART, k % 2)]
for round_ in (0, 60, 120, 180):
    stand += [(place, SMALL) for place in down(ARM, round_, .085, .85, round_ % 120 == 60)]
for k, round_ in enumerate((0, 45, 90, 135, 180, -45, -135)):      # (the front and outside of the thigh from where the trunk's rows end: the trunk's own come first)
    stand += [(place, SMALL) for place in down(LEG, round_, .275 if round_ < 0 else .176, .73, k % 2)]
# The back and the front of the shoulder, where it runs into the arm (owner: "more blank space on back of shoulders"): no line from the body's
# middle ends there (it comes out through the arm), so they are found straight from behind and from before.
shoulder = [(surface.ray((x, from_ * 1.0, z), (0, -from_, 0)), z) for from_ in (1, -1) for z in (1.85, 1.79, 1.73) for x in (.23, .27, .31, .35)]
stand += [(p, SMALL) for p, z in shoulder if abs(p[1]) > .04] + [(p + [0, 0, -.03], PRONG) for p, z in shoulder if abs(p[1]) > .04]      # clusters where they fit, a single spine between them where one does not
stand += [(Z(x, y), TUFT) for x, y in ((.34, 0), (.29, -.07), (.28, .05), (.22, -.03), (.23, .08))] + [(U(round_, .05), TUFT) for round_ in (0, 60, 120, 180)]      # the top of the shoulder, and its cap
stand += [(T(round_, z), TUFT) for round_, z in ((60, 1.79), (70, 1.85), (120, 1.79), (110, 1.85))]                                                # the front and the back of the shoulder, beside the neck
for round_ in (-60, -120): stand += [(place, PRONG) for place in down(ARM, round_, .18, .85, round_ == -60)]      # the inside of the arm, below the armpit
stand += [(place, PRONG) for place in down(LEG, -90, .283, .73, False)]                                           # the inside of the leg
stand += [(S(round_, .975), PRONG) for round_ in (0, 45, 90, 135, 180, -135, -45)]                                                                # round the ankle
# The back of the hand and of its fingers (the palm faces the thigh): of its points that face away from the body, always the one furthest from
# those already taken, until none is further than a spine's room.
most = BODY["bones"][np.arange(len(P0)), BODY["weights"].argmax(1)]; back = np.nonzero((most >= 5) & (most <= 15) & (N0[:, 0] > .35))[0]
taken = [back[np.linalg.norm(P0[back] - P0[back].mean(0), axis=1).argmin()]]; off = np.linalg.norm(P0[back] - P0[taken[0]], axis=1)
while off.max() >= HAND_APART: taken.append(back[off.argmax()]); off = np.minimum(off, np.linalg.norm(P0[back] - P0[taken[-1]], axis=1))
stand += [(P0[v], HAND) for v in taken]
stand += [(surface.ray((x, y, .25), (0, 0, -1)), PRONG) for x, y in ((.17, -.135), (.115, -.13), (.225, -.13))]      # the top of the foot, in front of the shin: straight down on it
found = []
for place, what in stand:
    p = surface.place(place) if isinstance(place, tuple) else place
    if all(np.linalg.norm(p - q) >= what["room"] + other["room"] for q, other in found): found.append((p, what))

# ---- a cluster: the knob, the long spine somewhere up along the rib, the rest spread round it. A spine alone is one of one.
def cluster(middle, out, what):
    size = what["size"]; knob = what["knob"] * size
    out = out / np.linalg.norm(out); up = np.array([0, 0, 1.0]) - out * out[2]; up = up / np.linalg.norm(up) if np.linalg.norm(up) > .05 else np.array([1.0, 0, 0]); across = np.cross(up, out)
    pos, nor, far, tri = [], [], [], []
    def cone(foot, tip, radius, shade):
        way = (tip - foot) / np.linalg.norm(tip - foot); a = np.cross(way, out if abs(way @ out) < .95 else up); a /= np.linalg.norm(a); b = np.cross(way, a); first = len(pos)
        for k in range(SIDES): r = a * math.cos(k * 2 * math.pi / SIDES) + b * math.sin(k * 2 * math.pi / SIDES); pos.append(foot + r * radius); nor.append(r + way * .25); far.append(shade[0])
        pos.append(tip); nor.append(way); far.append(shade[1]); tri.extend([(first + k, first + (k + 1) % SIDES, first + SIDES) for k in range(SIDES)])
    def spine(kind, round_):
        (short, long), thick, (low, high) = kind; lift = math.radians(rng.uniform(low, high)); length = rng.uniform(short, long) * size
        way = (up * math.cos(round_) + across * math.sin(round_)) * math.cos(lift) + out * math.sin(lift)
        cone(middle - out * SUNK + way * KNOB[0] * .3 * knob, middle + way * length, thick * size * rng.uniform(.9, 1.1), (FOOT_SHADE, 1.0))
    cone(middle - out * SUNK, middle + out * KNOB[1] * knob, KNOB[0] * knob, (0.0, .1))
    count = rng.integers(what["spines"][0], what["spines"][1] + 1); turn = rng.uniform(-1.2, 1.2); spine(what["first"], turn)
    for k in range(1, count): spine(what["rest"], turn + (k + rng.uniform(-.3, .3)) * 2 * math.pi / count)
    pos, nor, tri = np.array(pos), np.array(nor), np.array(tri); nor /= np.linalg.norm(nor, axis=1)[:, None]
    facing = np.cross(pos[tri[:, 1]] - pos[tri[:, 0]], pos[tri[:, 2]] - pos[tri[:, 0]]); wrong = (facing * nor[tri].sum(1)).sum(1) < 0      # every side faces the way its points' normals do
    tri[wrong] = tri[wrong][:, [0, 2, 1]]; return pos, nor, np.array(far), tri
class Grown:
    def __init__(self): self.pos, self.nor, self.far, self.tri, self.count, self.extra = [], [], [], [], 0, []
    def add(self, made, extra=None):
        pos, nor, far, tri = made; self.pos.append(pos); self.nor.append(nor); self.far.append(far); self.tri.append(tri + self.count); self.count += len(pos); self.extra.append((len(pos), len(tri), extra))
    def arrays(self): return np.vstack(self.pos), np.vstack(self.nor), np.concatenate(self.far), np.vstack(self.tri)

# ---- the body's: on both halves, each on the skin as it is there
body, where = Grown(), []
for p, what in found:
    for side in ((1,) if abs(p[0]) < .01 else (1, -1)):
        at, _, on = surface.touch(p * [side, 1, 1]); out = N0[TRI[on]].sum(0)      # (our body's own normals: they face out)
        near = TRI[on][np.linalg.norm(P0[TRI[on]] - at, axis=1).argmin()]; body.add(cluster(at, out, what), (on, near)); where.append(at)
pos, nor, far, tri = body.arrays(); lies = np.concatenate([np.full(t, e[0]) for _, t, e in body.extra]); skin = np.concatenate([np.full(v, e[1]) for v, _, e in body.extra])

# ---- the head's: a ball, its ribs running up to its top; the clusters thin out where the ribs run together
head, head_where = Grown(), []
for k in range(ribs.HEAD):
    round_ = math.radians(k * 360 / ribs.HEAD)
    for up in list(rows(-64.4, 62, math.degrees(APART / ribs.HEAD_RADIUS), k % 2)) + ([78] if k % 4 == 0 else []):
        if (up > 52 or up < -55) and k % 2: continue
        # Under the head the ribs run together again, and the shoulders are near: smaller there, and a single spine lowest of all.
        way = np.array([math.sin(round_) * math.cos(math.radians(up)), -math.cos(round_) * math.cos(math.radians(up)), math.sin(math.radians(up))]); what = BIG if up > -38 else TUFT if up > -55 else PRONG
        head.add(cluster(way * ribs.HEAD_RADIUS, way, what)); head_where.append(way * ribs.HEAD_RADIUS)
head.add(cluster(np.array([0, 0, ribs.HEAD_RADIUS]), np.array([0, 0, 1.0]), BIG)); head_where.append(np.array([0, 0, ribs.HEAD_RADIUS]))
hpos, hnor, hfar, htri = head.arrays(); of = np.concatenate([np.full(t, k) for k, (_, t, _) in enumerate(head.extra)])
np.savez(W + "/spines.npz", pos=pos, nor=nor, far=far, tri=tri, lies=lies, skin=skin, where=np.array(where), head_pos=hpos, head_nor=hnor, head_far=hfar, head_tri=htri, head_of=of, head_where=np.array(head_where))
print("clusters: body", len(where), "head", len(head_where), "| body triangles", len(tri), "points", len(pos), "| head triangles", len(htri), "points", len(hpos))
