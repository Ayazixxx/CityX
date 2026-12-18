"""The Phantom's lower half: our trunk running on into ONE tail that sweeps back and curls, in place of the legs, and comes apart into tongues, as a
flame's, that the game thins away to nothing (CityXWisp.hlsl).

One skin, with nothing lying over anything else: the first tail was a tube with 21 wisps laid on it, and where it began to be seen through, every
wisp behind another showed through it at once (owner, 2026-12-18: "theres a visible line when it goes from solid to partly transparent", and of
the enemy's, one body worn away: "the wraith's bottom looks better").

args: <work folder>, with our_body.py's body.npz in it. Writes tail.npz (Blender's axes: the body faces -Y, its left is +X, metres):
  gone            the triangles of our body that go: the legs, and the hips under the tail's top
  pos, nor, tri   the tail
  along, round    where on the tail each point is, 0 to 1 both: how far down it, and how far round it
  tongue, across  which of its tongues a point is on (the tail is cut along the lines between them from its top, so that a point is on one), and
                  where across that one, 0 its one edge to 1 its other
  down            how far down its own tongue a point is: 0 down to where the tongues part, 1 at the tongue's tip
  bones, weights  the four bones that hold a point most: 0 our hips, 1 our spine, 2 and up the tail's own
  joints          the tail's own bones' joints and, last, its tip
"""
import math, sys, numpy as np

W = sys.argv[sys.argv.index("--") + 1]

TRUNK = .26                    # our trunk is a round column this thick where the tail leaves it
TOP, SUNK = 1.20, .004         # the tail begins inside the trunk, this much under its skin, and is out of it two fingers lower
GONE_BELOW = 1.10              # our own skin ends here, and a little higher where a leg bone pulls at it
SKIN_ENDS = 1.125              # down to here the tail lies over the trunk's own skin, and is held by the hips and the spine exactly as that is
SKIN_GONE = 1.09               # (a breath bends the trunk: held by the hips alone, the skin came out through the tail in a dotted line); no spine by here
LEGS = slice(29, 35)           # the leg bones' numbers, ARMS the arms' and hands'
ARMS = slice(3, 29)

# The tail's middle line, top to tip: down, then back in a sweep, its end curled up.
MIDDLE = [(0, 0, TOP), (0, 0, 1.00), (0, .02, .82), (0, .085, .645), (0, .21, .49), (0, .37, .38), (0, .55, .315), (0, .73, .30), (0, .875, .345), (0, .945, .43), (0, .925, .51), (0, .86, .53)]
# How thick it is along that line (how far along, its radius): a hair over the trunk's own skin where it covers that skin's end, then the
# trunk's own line carried straight on down before it thins, so it is one body with it and not a thing hung under it (owner, 2026-12-17:
# "make it connected to the body ... it looks like a separate object"). Nothing of it is wider than the trunk (the owner again: "i dont want
# the lower half to be wider than waist, it kinda reads as a skirt"). Below where the tongues part this is how far they stand from the middle
# line, which thins more slowly than they do: they end as tongues, each to its own point, and not all on one.
THICK = [(0, TRUNK - SUNK), (.014, TRUNK + .001), (.07, TRUNK + .001), (.14, .252), (.25, .228), (.40, .196), (.55, .166), (.70, .136), (.85, .106), (1, .078)]
SMOOTHED_FROM = (.08, .14)     # below here the corners of that line are rounded off (above, it is fitted to the trunk's skin to a millimetre)
SMOOTHED_OVER = .03
ALONG, ACROSS = 96, 10         # rows down the tail (one falls where the tongues part), and columns across each tongue
BONES = 8
FIRST_JOINT = .125             # how far along the first of its own bones begins: above it the tail is held as the trunk is

PARTS = .40                    # how far along the tail its tongues part
# The tongues, round the tail from its left by way of its front: how far along the tail each ends, and how far its tip stands off the tail's
# line (+) or is tucked in toward it (-), as a share of how thick the tail is there. Long by short, so no two ends are side by side.
TONGUES = [(.80, -.30), (1.00, .10), (.70, -.45), (.92, -.12), (.76, .16), (.97, -.28), (.86, -.40)]
TWIST = 40                     # degrees the tongues wind round the tail from its top to its tip
# The tail is fluted before it parts, a hollow down it between each two tongues, so the eye is led to where each begins: how deep the hollow
# is, as a share of how thick the tail is, where the tongues part and at the tail's tip. Hollows only: nothing stands out past the tail's own line.
FLUTED_FROM, FLUTE, FLUTE_AT_TIP = .08, .09, .2

K = len(TONGUES)


def ss(a, b, x): x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)
def unit(v): return v / np.linalg.norm(v, axis=-1, keepdims=True)


def spline(pts, n):
    """Through the points, evenly along it."""
    p = np.array(pts, float); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); out = []
    for i in range(1, len(p) - 2):
        t = np.linspace(0, 1, 32, endpoint=False)[:, None]; p0, p1, p2, p3 = p[i - 1:i + 3]
        out.append(.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t ** 2 + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    c = np.vstack(out + [p[-2:-1]]); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]; s = np.linspace(0, d[-1], n)
    return np.stack([np.interp(s, d, c[:, k]) for k in range(3)], 1)


def frames(line, across):
    """A frame at each point of a line that never spins about it: which way it runs, and two ways across (the first starting as `across`)."""
    run = unit(np.gradient(line, axis=0)); a = np.array(across, float); out = []
    for t in run:
        a = unit(a - t * (a @ t)); out.append(a)
    a = np.array(out); return run, a, np.cross(run, a)


# ---- the tail's middle line, finely, with a frame at each point of it (its left, and its front), and how thick the tail is there
FINE = 1536
line = spline(MIDDLE, FINE); fine = np.linspace(0, 1, FINE); length = np.linalg.norm(np.diff(line, axis=0), axis=1).sum(); _, left, front = frames(line, (1, 0, 0))
thick = np.interp(fine, [t[0] for t in THICK], [t[1] for t in THICK]); n = int(SMOOTHED_OVER * FINE) | 1
rounded = np.convolve(np.pad(thick, n // 2, mode="edge"), np.ones(n) / n, mode="valid"); thick += (rounded - thick) * ss(*SMOOTHED_FROM, fine)
def at(s, what): return np.stack([np.interp(s, fine, what[:, k]) for k in range(3)], -1)


def skin(s, turn, tongue):
    """The tail's skin `s` along it and `turn` round it (radians; 0 its left, a quarter turn its front), as tongue number `tongue` has it: every
    tongue has the same skin down to where they part."""
    ends, lift = np.array(TONGUES)[tongue].T; down = np.clip((s - PARTS) / (ends - PARTS), 0, 1)
    across = (turn - np.radians(TWIST) * s) * K / (2 * math.pi) - tongue                    # 0 one edge of the tongue, 1 its other
    hollow = (FLUTE * ss(FLUTED_FROM, PARTS, s) + (FLUTE_AT_TIP - FLUTE) * ss(PARTS, 1, s)) * np.cos(math.pi * across) ** 2     # deepest at the tongue's two edges
    far = np.interp(s, fine, thick) * (1 - hollow) * (1 + lift * ss(0, 1, down) * down)
    return at(s, line) + (np.cos(turn)[..., None] * unit(at(s, left)) + np.sin(turn)[..., None] * unit(at(s, front))) * far[..., None]


# ---- its points: a strip of skin for each tongue, from the tail's top to the tongue's tip
rows = np.linspace(0, 1, ALONG); assert np.abs(rows - PARTS).min() < 1e-9; EPS = 1e-3; parts = []; count = 0
for number, (ends, _) in enumerate(TONGUES):
    s = rows[:int(np.searchsorted(rows, ends - 1e-9)) + 1]; col = np.linspace(0, 1, ACROSS + 1)
    S, C = np.meshgrid(s, col, indexing="ij"); S, C = S.ravel(), C.ravel(); turn = (number + C) * 2 * math.pi / K + np.radians(TWIST) * S; k = np.full(len(S), number)
    p = skin(S, turn, k); lo, hi = np.clip(S - EPS, 0, 1), np.clip(S + EPS, 0, 1)
    nor = unit(np.cross(skin(S, turn + EPS, k) - skin(S, turn - EPS, k), skin(hi, turn, k) - skin(lo, turn, k))); nor *= np.sign((nor * (p - at(S, line))).sum(1))[:, None]
    i = (np.arange(len(s) - 1)[:, None] * (ACROSS + 1) + np.arange(ACROSS)[None, :]).ravel()
    f = np.concatenate([np.stack([i, i + 1, i + ACROSS + 1], 1), np.stack([i + 1, i + ACROSS + 2, i + ACROSS + 1], 1)])
    faces = np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]]); assert ((faces * nor[f[:, 0]]).sum(1) > 0).mean() > .99      # (all but the inside of a tucked tip, where nothing is drawn)
    parts.append((p, nor, f + count, S, (number + C) / K, k, C, np.clip((S - PARTS) / (ends - PARTS), 0, 1))); count += len(p)
pos, nor, tri, far, around, tongue, across, down = [np.concatenate([x[k] for x in parts]) for k in range(8)]

# ---- its own bones: joints evenly along it, each point on the two it lies between; above them, on the trunk's own (0 the hips, 1 the spine)
B = np.load(W + "/body.npz"); high = B["co"][:, 1]; share = np.zeros((len(high), 35))
for k in range(4): np.add.at(share, (np.arange(len(high)), B["bones"][:, k]), B["weights"][:, k])
trunk = np.nonzero((share[:, ARMS].sum(1) == 0) & (share[:, LEGS].sum(1) == 0) & (high > 1.0) & (high < 1.4))[0]; trunk = trunk[np.argsort(high[trunk])]
joint_at = np.linspace(FIRST_JOINT, 1, BONES + 1); joints = np.stack([np.interp(joint_at, fine, line[:, k]) for k in range(3)], 1)
nodes = np.r_[joint_at[0] - .5 * (joint_at[1] - joint_at[0]), .5 * (joint_at[:-1] + joint_at[1:])]       # where each bone holds a point alone: the trunk above the first joint, then the middle of each bone
assert TOP - nodes[0] * length < SKIN_GONE
k = np.clip(np.interp(far, nodes, np.arange(BONES + 1)), 0, BONES); lo = np.minimum(np.floor(k).astype(int), BONES - 1); f = k - lo; n = np.arange(len(far))
by = np.zeros((len(far), 2 + BONES)); by[n, 1 + lo] += 1 - f; by[n, 2 + lo] += f                         # (column 1 for now: the trunk as one)
spine = np.interp(pos[:, 2], high[trunk], share[trunk, 1]) * ss(SKIN_GONE, SKIN_ENDS, pos[:, 2]); by[:, 0] = by[:, 1] * (1 - spine); by[:, 1] *= spine
bones = np.argsort(-by, axis=1)[:, :4]; weights = np.take_along_axis(by, bones, 1)

# ---- what of our own body goes: every triangle with a corner a leg bone holds, or under the tail's top (the hands hang lower than that, beside it)
goes = (share[:, ARMS].sum(1) == 0) & ((share[:, LEGS].sum(1) > 0) | (high < GONE_BELOW)); gone = np.nonzero(goes[B["tri"]].any(1))[0]; assert high[B["tri"][gone]].max() < TOP - .02

np.savez(W + "/tail.npz", gone=gone, pos=pos, nor=nor, tri=tri, along=far, round=around, tongue=tongue, across=across, down=down, bones=bones, weights=weights, joints=joints)
out = np.linalg.norm(pos - at(far, line), axis=1)
print("tail %.2f m long, %d points, %d triangles (%d tongues); widest %.3f; lowest %.3f; %d of our body's triangles gone" % (length, len(pos), len(tri), K, out.max(), pos[:, 2].min(), len(gone)))
