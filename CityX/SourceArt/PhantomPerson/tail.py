"""The Phantom's lower half: our trunk running on into a tail that sweeps back and curls, in place of the legs, wisps leaving it all the way down.

args: <work folder>, with our_body.py's body.npz in it. Writes tail.npz (Blender's axes: the body faces -Y, its left is +X, metres):
  gone            the triangles of our body that go: the legs, and the hips under the tail's top
  pos, nor, tri   the tail and its wisps
  along, round    where on the tail each point is, 0 to 1 both: how far down it, and how far round it (a wisp's: the tail's skin it lies over)
  flutter, phase  how far a point of a wisp is from where the wisp leaves the tail, 0 to 1 (0 all over the tail itself), and the wisp's own
                  place in the beat, 0 to 1: the game waves the wisps by these, and thins them away (CityXWisp.hlsl)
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
# "make it connected to the body ... it looks like a separate object").
THICK = [(0, TRUNK - SUNK), (.014, TRUNK + .001), (.07, TRUNK + .001), (.14, .252), (.25, .224), (.40, .186), (.55, .15), (.70, .114), (.82, .08), (.92, .044), (1, .004)]
# How far out from that line the wisps may stand, at most: nothing is wider than the trunk (the owner again: "i dont want the lower half to
# be wider than waist, it kinda reads as a skirt"), and high up they lie in the tail's own skin, coming out of it only as it thins under them.
WITHIN = [(0, TRUNK + .001), (.14, TRUNK + .001), (.30, .25), (.50, .215), (.70, .17), (.90, .115), (1, .07)]
AROUND, ALONG = 40, 64
BONES = 8
FIRST_JOINT = .125             # how far along the first of its own bones begins: above it the tail is held as the trunk is

# The wisps, tongues as of a flame turned down: where each leaves the tail and how far down the tail it would reach laid straight (how
# far along the tail, both), where round it (0 the front, 90 its left, 180 the back) and how far it winds round on its way (degrees), how
# wide it is at its widest (metres across), how far off the tail's skin it has come before its end (metres), and how far round that end
# curls outward, as smoke does (degrees; 0: only flicked out, as are those under the tail's sweep, which would curl down to the ground).
WISPS = [
    (.04, .40, 25, 14, .190, .022, 0), (.06, .52, 80, -10, .170, .060, 150), (.03, .37, 132, 12, .150, .045, 0), (.07, .58, 180, 8, .180, .085, 170),
    (.04, .40, -128, -14, .150, .055, 110), (.06, .49, -75, 10, .165, .060, 0), (.03, .36, -22, -8, .185, .020, 0),
    (.22, .60, 52, 16, .135, .030, 0), (.26, .70, 150, -12, .115, .070, 0), (.24, .60, -105, 14, .120, .055, 140), (.28, .68, -30, -10, .130, .028, 0),
    (.25, .66, 100, 10, .105, .055, 0), (.23, .64, -160, -8, .110, .065, 180),
    (.42, .84, 110, 18, .080, .050, 150), (.45, .88, -150, -16, .075, .045, 120), (.44, .80, 10, 12, .085, .030, 0), (.48, .90, -60, -14, .070, .038, 0),
    (.46, .86, 170, 10, .075, .050, 165),
    (.62, .97, 60, 20, .055, .030, 0), (.65, .98, -120, -18, .050, .035, 140), (.63, .96, 180, 14, .055, .045, 160),
]
WISP_AROUND, WISP_ALONG = 12, 26
WISP_FLAT = .62                # how thick a wisp is, of its width
WISP_SUNK = .8                 # how far under the tail's skin its middle line begins, of its own half thickness
WISP_FLICK = 14                # how many degrees further out its very tip is flicked, curled or not
WISP_CURLS_FROM = .64          # how far along a wisp its curl begins
GOLDEN = .6180339887           # each wisp's place in the beat is this much on from the last one's: no two near each other are in step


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


def tube(line, thick, around, across, flat=1.0):
    """A tube about a line, round or flattened to `flat` of its width (the wide way is `across`), its seam doubled. Returns its points, which
    way each faces, its triangles, and how far along and how far round each point is, 0 to 1."""
    n = len(line); run, a, b = frames(line, across); far = np.r_[0, np.cumsum(np.linalg.norm(np.diff(line, axis=0), axis=1))]; slope = np.gradient(thick, far); far = far / far[-1]
    turn = np.linspace(0, 2 * math.pi, around + 1); out = np.cos(turn)[None, :, None] * a[:, None, :] + flat * np.sin(turn)[None, :, None] * b[:, None, :]
    faces = np.cos(turn)[None, :, None] * a[:, None, :] * flat + np.sin(turn)[None, :, None] * b[:, None, :]             # (an oval's skin faces more to its flat sides)
    pos = line[:, None, :] + out * thick[:, None, None]; nor = unit(unit(faces) - slope[:, None, None] * run[:, None, :])
    i = np.arange(n - 1)[:, None] * (around + 1) + np.arange(around)[None, :]; i = i.ravel()
    tri = np.concatenate([np.stack([i, i + 1, i + around + 1], 1), np.stack([i + 1, i + around + 2, i + around + 1], 1)])
    pos, nor = pos.reshape(-1, 3), nor.reshape(-1, 3); outward = np.cross(pos[tri[:, 1]] - pos[tri[:, 0]], pos[tri[:, 2]] - pos[tri[:, 0]])
    assert ((outward * nor[tri[:, 0]]).sum(1) > 0).mean() > .97      # (all but a tight curl's inside)
    return pos, nor, tri, np.repeat(far, around + 1), np.tile(turn / (2 * math.pi), n)


# ---- the tail: round it, 0 is the body's left, a quarter its front
line = spline(MIDDLE, ALONG); along = np.r_[0, np.cumsum(np.linalg.norm(np.diff(line, axis=0), axis=1))]; length = along[-1]; along /= length
thick = np.interp(along, [t[0] for t in THICK], [t[1] for t in THICK])
pos, nor, tri, far, around = tube(line, thick, AROUND, (1, 0, 0)); run, left, front = frames(line, (1, 0, 0))
def on_tail(s): k = np.interp(s, along, np.arange(ALONG)); i = int(min(k, ALONG - 2)); f = k - i; return [x[i] * (1 - f) + x[i + 1] * f for x in (line, run, left, front, thick)]

# ---- its own bones: joints evenly along it, each point on the two it lies between; above them, on the trunk's own (0 the hips, 1 the spine)
B = np.load(W + "/body.npz"); high = B["co"][:, 1]; share = np.zeros((len(high), 35))
for k in range(4): np.add.at(share, (np.arange(len(high)), B["bones"][:, k]), B["weights"][:, k])
trunk = np.nonzero((share[:, ARMS].sum(1) == 0) & (share[:, LEGS].sum(1) == 0) & (high > 1.0) & (high < 1.4))[0]; trunk = trunk[np.argsort(high[trunk])]
joint_at = np.linspace(FIRST_JOINT, 1, BONES + 1); joints = np.stack([np.interp(joint_at, along, line[:, k]) for k in range(3)], 1)
nodes = np.r_[joint_at[0] - .5 * (joint_at[1] - joint_at[0]), .5 * (joint_at[:-1] + joint_at[1:])]       # where each bone holds a point alone: the trunk above the first joint, then the middle of each bone
assert TOP - nodes[0] * length < SKIN_GONE
def held(s, z):
    """The four bones that hold each point most, and by how much: `s` how far down the tail it is, `z` how high."""
    k = np.clip(np.interp(s, nodes, np.arange(BONES + 1)), 0, BONES); lo = np.minimum(np.floor(k).astype(int), BONES - 1); f = k - lo; n = np.arange(len(s))
    by = np.zeros((len(s), 2 + BONES)); by[n, 1 + lo] += 1 - f; by[n, 2 + lo] += f                         # (column 1 for now: the trunk as one)
    spine = np.interp(z, high[trunk], share[trunk, 1]) * ss(SKIN_GONE, SKIN_ENDS, z); by[:, 0] = by[:, 1] * (1 - spine); by[:, 1] *= spine
    most = np.argsort(-by, axis=1)[:, :4]; return most, np.take_along_axis(by, most, 1)
bones, weights = held(far, pos[:, 2])

# ---- the wisps: each begins under the tail's skin, comes out of it and runs on down it just off its skin, winding a little, its tip flicked out or curled
parts = [(pos, nor, tri, far, around, np.zeros(len(pos)), np.zeros(len(pos)), bones, weights)]
for number, (s0, s1, round_, wind, wide, off, curl) in enumerate(WISPS):
    t = np.linspace(0, 1, WISP_ALONG); angle = np.radians(round_ + wind * t); long_ = (s1 - s0) * length; pace = long_ / (WISP_ALONG - 1)
    leans = np.arcsin(off / long_) + np.radians(WISP_FLICK * ss(.7, 1, t) ** 2 + curl * ss(WISP_CURLS_FROM, 1, t) ** 1.5)      # how far out of the tail's own way it points
    ran = np.r_[0, np.cumsum(.5 * (np.cos(leans[1:]) + np.cos(leans[:-1])))] * pace; rose = np.r_[0, np.cumsum(.5 * (np.sin(leans[1:]) + np.sin(leans[:-1])))] * pace
    s = np.clip(s0 + ran / length, 0, .995)
    half = .5 * wide * (ss(-.25, .22, t) * (1 - t) ** .8 + .012)                                         # a leaf: widest a fifth of the way down, then drawn out to a point
    middle, down, l, f, r = [np.array(x) for x in zip(*[on_tail(x) for x in s])]; out = unit(f * np.cos(angle)[:, None] + l * np.sin(angle)[:, None])
    sunk = WISP_SUNK * WISP_FLAT * half.max() * (1 - ss(0, .3, t)); stand = r - sunk + rose
    within = np.interp(s, [w[0] for w in WITHIN], [w[1] for w in WITHIN]); stand = np.minimum(stand, np.sqrt(np.maximum(within ** 2 - half ** 2, 0)) - WISP_FLAT * half)
    p, n, f3, own, turn = tube(middle + out * stand[:, None], half, WISP_AROUND, np.cross(down[0], out[0]), WISP_FLAT)
    here = np.interp(own, t, s); wb, ww = held(here, p[:, 2]); width = np.repeat(half / (2 * math.pi * np.maximum(r, .02)), WISP_AROUND + 1)
    lies_over = (.25 - np.repeat(angle, WISP_AROUND + 1) / (2 * math.pi) + width * np.cos(turn * 2 * math.pi)) % 1.0       # (round the tail, its front is a quarter)
    parts.append((p, n, f3 + sum(len(x[0]) for x in parts), here, lies_over, own, np.full(len(p), (number + 1) * GOLDEN % 1.0), wb, ww))
pos, nor, tri, far, around, flutter, phase, bones, weights = [np.concatenate([x[k] for x in parts]) for k in range(9)]

# ---- what of our own body goes: every triangle with a corner a leg bone holds, or under the tail's top (the hands hang lower than that, beside it)
goes = (share[:, ARMS].sum(1) == 0) & ((share[:, LEGS].sum(1) > 0) | (high < GONE_BELOW)); gone = np.nonzero(goes[B["tri"]].any(1))[0]; assert high[B["tri"][gone]].max() < TOP - .02

np.savez(W + "/tail.npz", gone=gone, pos=pos, nor=nor, tri=tri, along=far, round=around, flutter=flutter, phase=phase, bones=bones, weights=weights, joints=joints)
print("tail %.2f m long, %d points, %d triangles (%d wisps); %d of our body's triangles gone" % (length, len(pos), len(tri), len(WISPS), len(gone)))
