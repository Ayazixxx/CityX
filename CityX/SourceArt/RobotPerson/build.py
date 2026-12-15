"""The robot: our own body in smooth metal shells with joints that could work between them, after the owner's Meshy robot (its neck, shoulders,
elbows, hips, knees and ankles; none of its panel lines, vents or face).

args: <work folder>    reads body.npz (our body); writes robot.npz

The shells and joints are new pieces, each stiff on its bone and turning about the body's own joints. Our skin stays inside as a thin dark core,
so everything that needs the body's points (clothes, cuts, gloves) still finds them."""
import os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from solids import Model, TURN, curve, disc, rounded, ss, unit
W = sys.argv[sys.argv.index("--") + 1]; B = np.load(W + "/body.npz")
NAMES = ("hips spine neck arm_l forearm_l hand_l index1_l index2_l middle1_l middle2_l ring1_l ring2_l little1_l little2_l thumb1_l thumb2_l arm_r forearm_r hand_r index1_r index2_r "
         "middle1_r middle2_r ring1_r ring2_r little1_r little2_r thumb1_r thumb2_r thigh_l shin_l foot_l thigh_r shin_r foot_r").split()
inv = np.linalg.inv(B["bind"]); J = {n: np.array([-m[0, 3], -m[2, 3], m[1, 3]]) for n, m in zip(NAMES, inv)}
X, FRONT, UP = np.array([1., 0, 0]), np.array([0, -1., 0]), np.array([0, 0, 1.]); DOWN = -UP


# ---- where a point's paint is: the game's own unwrap of the body (PaintAtlas.cs)
def limb_paint(a, b, row):
    u = lambda v: np.stack([-v[..., 0], v[..., 2], -v[..., 1]], -1)
    a, b = u(np.array(a, float)), u(np.array(b, float)); ab = b - a; d = unit(ab); right = unit(np.array([1., 0, 0]) - d * d[0]); fwd = np.cross(right, d)
    def at(p):
        q = u(p); t = (q - a) @ ab / (ab @ ab); rad = q - a - np.clip(t, 0, 1)[..., None] * ab; th = np.arctan2(rad @ fwd, rad @ right) / TURN + .5; cap = .2
        v = np.where(t > 1, 1 - cap + (1 - np.exp(-np.maximum(t - 1, 0) / .22)) * cap, np.where(t < 0, cap * np.exp(np.minimum(t, 0) / .22), cap + np.clip(t, 0, 1) * (1 - 2 * cap)))
        return np.stack([th, row / 7 + 2 / 448 + v * (1 / 7 - 4 / 448)], -1)
    return at


TORSO = limb_paint(J["hips"], J["neck"], 1)
def arm_paint(side): return limb_paint([side * .35, 0, 1.9], [side * .58, 0, .88], 3 if side > 0 else 4)
def leg_paint(side): return limb_paint([side * .17, 0, .9], [side * .17, 0, .135], 5 if side > 0 else 6)


M = Model()
def shell(name, at, axis, s0, s1, radius, bones, paint, front=(0, -1, 0), cut0=None, cut1=None, reach=.12, n=32, wall=.016, edge=.007, rows=6):
    """A smooth limb shell between two open ends, each with a rounded lip and a dark inside; cut0, cut1 shape the ends round the limb."""
    s = np.linspace(s0, s1, rows + 2)[1:-1]; r0, r1 = radius(s0), radius(s1)
    body = np.vstack([[(s0 + .004, r0 - wall), (s0, r0 - wall + .002), (s0, r0)], np.stack([s, radius(s)], 1), [(s1, r1), (s1, r1 - wall + .002), (s1 - .004, r1 - wall)]])
    def bend(s, r, t):
        out = np.array(s, float)
        if cut0 is not None: out = out + cut0(r, t) * (1 - ss(s0, s0 + reach, s))
        if cut1 is not None: out = out + cut1(r, t) * ss(s1 - reach, s1, s)
        return out
    M.turned(name, at, axis, rounded(body, [0, .003, edge] + [0] * rows + [edge, .003, 0]), bones, paint, "shell", n, front, bend)
    inside(name + "_in0", at, axis, s0 + .002, .048, r0 - wall + .001, bones, front, cut0)
    inside(name + "_in1", at, axis, s1 - .002, -.048, r1 - wall + .001, bones, front, cut1)


def inside(name, at, axis, s, deep, r, bones, front=(0, -1, 0), cut=None, n=18):
    """The dark inside of an open end, so nobody looks through a shell: a cup deep metres into it."""
    M.turned(name, at, axis, np.array([(s, r), (s + deep, r - .004), (s + deep, 0)]), bones, None, "deep", n, front,
             (lambda s_, r_, t: s_ + cut(np.maximum(r_, .02), t)) if cut is not None else None, split=30, inward=True)


def band(name, at, axis, s, half, r, bones, paint=None, front=(0, -1, 0), cut=None, colour="steel", n=28, depth=.02, edge=.006):
    prof = rounded([(s - half, r - depth), (s - half, r), (s + half, r), (s + half, r - depth)], [0, edge, edge, 0])
    M.turned(name, at, axis, prof, bones, paint, colour, n, front, (lambda s_, r_, t: s_ + cut(r_, t)) if cut is not None else None)


def drum(name, at, axis, a, b, r, bones, colour="dark", n=20):
    M.turned(name, at, axis, rounded([(a, 0), (a, r), (b, r), (b, 0)], [0, .004, .004, 0], 1), bones, None, colour, n)


def bellows(name, at, axis, a, b, r, rib, each, bones, n=20):
    """A ringed sleeve between two heights along a line."""
    count = int(round((b - a) / each)); s = np.linspace(a, b, count * 6 + 1)
    M.turned(name, at, axis, np.vstack([[(a, 0)], np.stack([s, r + rib * np.cos((s - a) / each * TURN)], 1), [(b, 0)]]), bones, None, "rubber", n, split=70)


def ball(name, at, r, bones, colour, n=22, m=12, axis=(0, 0, 1)):
    a = np.linspace(0, np.pi, m); M.turned(name, at, axis, np.stack([-np.cos(a) * r, np.sin(a) * r], 1), bones, None, colour, n)


def forward(t): return np.maximum(np.cos(t), 0) ** 2        # 1 at the front of a limb (its first column), 0 from the sides back
def behind(t): return np.maximum(-np.cos(t), 0) ** 2
def handed_over(a, b, low, high):
    """The bones of a hose that joins two: at one end stiff on the one, at the other on the other."""
    a, b = np.array(a, float), np.array(b, float); d = b - a
    def at(p): t = ss(.15, .85, (p - a) @ d / (d @ d)); return {low: 1 - t, high: t}
    return at


# ================================================================ the body
def spine(p): t = ss(1.12, 1.62, p[:, 2]); return {"hips": 1 - t, "spine": t}
# half its width and depth at each height: our barrel of a chest, drawn in to a collar at the top and to a V between the legs below
zs = np.array([.665, .672, .70, .75, .81, .87, .93, .975, 1.02, 1.10, 1.25, 1.40, 1.55, 1.66, 1.74, 1.80, 1.84, 1.865, 1.875])
wide = np.array([.012, .030, .052, .085, .130, .178, .226, .256, .268, .268, .262, .260, .264, .272, .281, .286, .284, .270, .248])
deep = np.array([.060, .105, .150, .192, .222, .240, .250, .255, .258, .259, .259, .260, .260, .254, .238, .215, .192, .172, .158])
from_z = np.concatenate([np.linspace(.665, .70, 4), np.linspace(.73, .98, 9), np.linspace(1.04, 1.60, 9), np.linspace(1.65, 1.875, 11)])
def smooth_at(x, xs, ys):
    """A smooth line through the numbers above."""
    m = np.gradient(ys, xs); i = np.clip(np.searchsorted(xs, x) - 1, 0, len(xs) - 2); h = xs[i + 1] - xs[i]; t = (x - xs[i]) / h
    return (2 * t ** 3 - 3 * t ** 2 + 1) * ys[i] + (t ** 3 - 2 * t ** 2 + t) * h * m[i] + (-2 * t ** 3 + 3 * t ** 2) * ys[i + 1] + (t ** 3 - t ** 2) * h * m[i + 1]
N = 52; th = np.arange(N) / N * TURN; c, s = np.cos(th), np.sin(th)
def ring(z, a, b, power=2.25): return np.stack([np.sign(c) * np.abs(c) ** (2 / power) * a, np.sign(s) * np.abs(s) ** (2 / power) * b, np.full(N, z)], 1)
rings = [np.tile([0., 0, .660], (N, 1))] + [ring(z, smooth_at(z, zs, wide), smooth_at(z, zs, deep)) for z in from_z]
# the collar: a rounded lip round an oval opening, lower at the front, the neck standing in it; the shoulders rise beside it
for z, a, b in ((1.884, .196, .150), (1.889, .186, .142), (1.886, .177, .134), (1.876, .172, .130)): rings.append(ring(z, a, b, 2.1))
rings = np.array(rings)
def top(r): w = ss(1.72, 1.875, r[..., 2]); r[..., 2] += w * (.045 * ss(.15, .27, np.abs(r[..., 0])) - .060 * np.maximum(-s, 0) ** 1.5); return r
M.add("torso", top(rings), spine, TORSO, "shell", 50)
cup = top(np.array([ring(1.878, .173, .131, 2.1), ring(1.83, .165, .125, 2.1), ring(1.79, .15, .115, 2.1), np.tile([0., 0, 1.785], (N, 1))])); cup[2:, :, 2] = np.minimum(cup[2:, :, 2], 1.775)
M.add("collar_in", cup, {"spine": 1}, None, "deep", 30, inward=True)
# the neck: a ringed column and, leaning out to the head before and behind it, four ringed rods
def neck_bones(p): t = ss(1.80, 1.90, p[:, 2]); return {"spine": 1 - t, "neck": t}
bellows("neck", (0, 0, 0), UP, 1.760, 1.940, .070, .0055, .0225, neck_bones, 22)
for k, (x, y) in enumerate(((1, -1), (-1, -1), (1, 1), (-1, 1))):
    M.tube("neck_rod%d" % k, [(x * .040, y * .098, 1.760), (x * .075, y * .098, 1.86), (x * .110, y * .085, 1.96)], .0185, neck_bones, "steel", 9, 8, .13)

# ================================================================ the left side; the right is its mirror
half = len(M.pieces); S, E, H = J["arm_l"], J["forearm_l"], J["hand_l"]; P, K, A = J["thigh_l"], J["shin_l"], J["foot_l"]
d1, d2 = unit(E - S), unit(H - E); out = unit(np.cross(FRONT, d1)); out = out * np.sign(out[0]); len1, len2 = np.linalg.norm(E - S), np.linalg.norm(H - E)
ARM, FOREARM, HAND, THIGH, SHIN, FOOT = {"arm_l": 1}, {"forearm_l": 1}, {"hand_l": 1}, {"thigh_l": 1}, {"shin_l": 1}, {"foot_l": 1}
# ---- shoulder: a ball in a socket, a cap over it, and the pivot's plates in front and behind
C = S + d1 * .035; side = np.array([.268, 0, C[2]])
band("socket", side, X, .010, .016, .090, {"spine": 1}, n=28, depth=.022)
inside("socket_in", side, X, .020, -.012, .069, {"spine": 1})
ball("shoulder", C, .082, ARM, "dark", axis=(0, -1, 0))
for k, f in (("f", -1), ("b", 1)): M.turned("pivot_" + k, C + [0, f * .078, 0], [0, f, 0], disc(.010, .050, .005, .024, .004, .034), ARM, None, "steel", 22)
a = np.linspace(0, np.radians(64), 8); R = .0985; e = a[-1]
prof = np.vstack([np.stack([np.cos(a) * R, np.sin(a) * R], 1), [(np.cos(e) * R - .005, np.sin(e) * R - .003), (np.cos(e) * (R - .012), np.sin(e) * (R - .012)), (np.cos(e) * (R - .016) + .006, np.sin(e) * (R - .016) - .012)]])
M.turned("shoulder_cap", C, unit(out * .88 - d1 * .48), prof, ARM, None, "shell", 28, split=50)
# ---- the upper arm
def arm_r(s): return .0865 - .0065 * ss(.12, .43, s) + .003 * np.sin(np.clip((s - .1) / .33, 0, 1) * np.pi) - .016 * (1 - ss(.094, .150, s)) ** 2
shell("upper_arm", S, d1, .100, .440, arm_r, ARM, arm_paint(1), cut1=lambda r, t: -.034 * forward(t) - .010 * behind(t), reach=.14, rows=9)
# ---- elbow: a drum across the arm, held in a fork of four rods, the forearm's neck coming off it
drum("elbow_drum", E, out, -.056, .056, .042, FOREARM)
for k in (-1, 1):
    M.turned("elbow_plate%d" % k, E + out * k * .059, out * k, disc(.010, .049, .005, .022, .004, .033), FOREARM, None, "steel", 22)
    for f in (-1, 1):
        M.tube("elbow_fork%d%d" % (k, f), [E - d1 * .135 + out * k * .040 + FRONT * f * .032, E - d1 * .070 + out * k * .036 + FRONT * f * .034, E - d1 * .012 + out * k * .030 + FRONT * f * .030], .0105, ARM, "steel", 8, steps=5)
drum("elbow_neck", E, d2, 0, .10, .034, FOREARM, n=16)
# ---- the forearm, wider where it starts
def fore_r(s): return .0800 - .0150 * ss(.10, .31, s)
def scoop(r, t): return .026 * forward(t)
band("forearm_cuff", E, d2, .074, .015, .0835, FOREARM, arm_paint(1), cut=scoop, colour="shell", n=32, depth=.020); inside("forearm_cuff_in", E, d2, .061, .040, .0645, FOREARM, cut=scoop)
shell("forearm", E, d2, .0935, .318, fore_r, FOREARM, arm_paint(1), cut0=scoop, reach=.10)
# ---- wrist: a ringed sleeve the hand turns on
def wrist_bones(p): t = ss(-.050, -.012, (p - H) @ d2); return {"forearm_l": 1 - t, "hand_l": t}
bellows("wrist", E, d2, .285, .363, .0485, .004, .0156, wrist_bones, 18); band("wrist_ring", H, d2, -.0085, .0125, .0735, HAND, n=26, edge=.004)
# ---- fingers: a ring at each knuckle
for f in ("index", "middle", "ring", "little", "thumb"):
    a, b = J[f + "1_l"], J[f + "2_l"]; band(f + "_knuckle", b, b - a, 0, .0055, .0302 if f == "thumb" else .0282, {f + "1_l": .5, f + "2_l": .5}, colour="dark", n=14, depth=.008, edge=.003)

# ---- hip: a ball in the pelvis, the thigh's top cut to the line of the pelvis, short ringed rams across the gap
ball("hip", P - [0, 0, .004], .104, THIGH, "dark", 24, 13, (1, 0, 0))
def thigh_r(s): return .1345 - .0125 * ss(.05, .30, s)
shell("thigh", P, DOWN, .116, .268, thigh_r, THIGH, leg_paint(1), (1, 0, 0), lambda r, t: -.92 * r * np.cos(t), lambda r, t: 0 * t, reach=.17, n=36, rows=9)
for k, f in (("f", -1), ("b", 1)):
    a, b = np.array([.150, f * .110, .872]), np.array([.215, f * .074, .735]); M.tube("hip_ram_" + k, [a, (a + b) / 2, b], .0205, handed_over(a, b, "hips", "thigh_l"), "steel", 11, 6)
    a, b = np.array([.108, f * .098, .815]), np.array([.152, f * .070, .690]); M.tube("hip_ram2_" + k, [a, (a + b) / 2, b], .0165, handed_over(a, b, "hips", "thigh_l"), "rubber", 10, 5, .18)
# ---- knee: an axle across it with a plate each side, a cap in front, rods before and rams behind
def hem(r, t): return -.030 * behind(t) - .006 * forward(t)
band("thigh_cuff", P, DOWN, .291, .0155, .1235, THIGH, leg_paint(1), cut=hem, colour="shell", n=34, depth=.024); inside("thigh_cuff_in", P, DOWN, .304, -.040, .1005, THIGH, cut=hem)
drum("knee_axle", K, X, -.088, .088, .043, SHIN); BOTH = {"thigh_l": .5, "shin_l": .5}
u, v = np.linspace(-np.pi / 2, np.pi / 2, 11), np.arange(24) / 24 * TURN; p_ = lambda x: np.sign(x) * np.abs(x) ** .55
cap = np.stack([p_(np.cos(u))[:, None] * p_(np.cos(v)) * .046, np.repeat(p_(np.sin(u))[:, None] * -.026, 24, 1), p_(np.cos(u))[:, None] * p_(np.sin(v)) * .049], -1) + K + FRONT * .083
M.add("knee_cap", cap, BOTH, leg_paint(1), "shell", 60); drum("knee_arm", K, FRONT, 0, .075, .026, BOTH, n=14)
for k in (-1, 1):
    M.turned("knee_plate%d" % k, K + X * k * .091, X * k, disc(.0115, .055, .006, .026, .004, .039), SHIN, None, "steel", 24)
    M.tube("knee_rod%d" % k, [K + [k * .020, -.062, .105], K + [k * .020, -.074, .070], K + [k * .018, -.080, .034]], .0088, handed_over(K + [0, 0, .08], K + [0, 0, .03], "thigh_l", "shin_l"), "steel", 8, steps=6)
    M.tube("knee_ram%d" % k, [K + [k * .050, .052, .105], K + [k * .050, .060, 0], K + [k * .050, .052, -.105]], .0125, handed_over(K + [0, 0, .07], K - [0, 0, .07], "thigh_l", "shin_l"), "steel", 8, steps=13)
# ---- the shin
def dipped(r, t): return .020 * forward(t) + .032 * behind(t)
def shin_r(s): return .1165 + .003 * np.sin(np.clip((s - .1) / .13, 0, 1) * np.pi) - .0215 * ss(.13, .31, s)
band("shin_cuff", K, DOWN, .077, .0155, .1190, SHIN, leg_paint(1), cut=dipped, colour="shell", n=34, depth=.024); inside("shin_cuff_in", K, DOWN, .064, .042, .0965, SHIN, cut=dipped)
shell("shin", K, DOWN, .0975, .300, shin_r, SHIN, leg_paint(1), cut0=dipped, cut1=lambda r, t: -.012 * forward(t), reach=.10, n=34)
# ---- ankle: a ringed column into the foot's collar, a pivot plate each side
def ankle_bones(p): t = ss(.130, .190, p[:, 2]); return {"shin_l": t, "foot_l": 1 - t}
bellows("ankle", (A[0], 0, 0), UP, .105, .262, .0605, .005, .0224, ankle_bones)
for k in (-1, 1): M.turned("ankle_plate%d" % k, A + X * k * .088 - [0, 0, .012], X * k, disc(.0125, .046, .006, .022, .004, .033), FOOT, None, "steel", 22)
# ---- the foot: one smooth shoe of a shell
n = 40; heel, toe, r_h, r_t = .030, -.125, .090, .104                                          # the sole: a round heel and a wider round toe
t = np.linspace(0, TURN, 721)[:-1]; dirs = np.stack([np.sin(t), np.cos(t)], 1)
def sole_at(d):
    """How far the sole's edge is from under the ankle that way."""
    best = 0
    for y, r in [(heel + (toe - heel) * k, r_h + (r_t - r_h) * k) for k in np.linspace(0, 1, 25)]:
        b = y * d[1]; q = r * r - y * y + b * b; best = max(best, b + np.sqrt(q) if q > 0 else 0)
    return best
o = dirs * np.array([sole_at(d) for d in dirs])[:, None]; way = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(np.vstack([o, o[:1]]), axis=0), axis=1))]); want = np.arange(n) / n * way[-1]
outline = np.stack([np.interp(want, way, np.append(o[:, i], o[0, i])) for i in (0, 1)], 1); g = np.arange(n) / n * TURN
collar = np.stack([np.sin(g), np.cos(g)], 1) * .65 + .35 * outline / np.linalg.norm(outline, axis=1)[:, None]; collar *= (.083 / np.linalg.norm(collar, axis=1))[:, None]
ahead = np.clip(-outline[:, 1] / .229, 0, 1); rings = [np.tile([0, -.05, .0005], (n, 1))]                  # ahead: 1 at the toe
for k, z in ((.955, .0005), (.985, .003), (1.0, .010), (1.004, .022), (1.0, .036)): rings.append(np.c_[outline * k, np.full(n, z)])
for u in np.linspace(0, 1, 11)[1:]:
    rise = np.sin(u * np.pi / 2) ** .75 * (1 - ahead) + ahead * (.36 * np.sin(min(u * 2.2, 1) * np.pi / 2) ** .8 + .64 * ss(.35, 1.0, u)); bulge = 1 + .10 * np.sin(u * np.pi) * (1 - .4 * ahead)
    rings.append(np.c_[(outline * (1 - u) + collar * u) * bulge[:, None], .036 + .132 * rise])
for r, z in ((.079, .1715), (.073, .1705), (.069, .165)): rings.append(np.c_[collar / .083 * r, np.full(n, z)])
rings = np.array(rings); rings[..., 0] += A[0]; M.add("foot", rings, FOOT, leg_paint(1), "shell", 50); inside("foot_in", (A[0], 0, 0), UP, .166, -.040, .0695, FOOT)

# ---- the right side
for q in M.pieces[half:]:
    r = dict(q); r["name"] = q["name"] + "_r"; r["p"] = q["p"] * [-1, 1, 1]; r["f"] = q["f"][:, ::-1]; r["grid"] = q["grid"][:, ::-1]; r["no"] = q["no"][:, ::-1] * [-1, 1, 1]
    r["w"] = {(k[:-2] + "_r" if k.endswith("_l") else k): v for k, v in q["w"].items()}; r["mirror"] = True; M.pieces.append(r)
PAINT = {False: (arm_paint(1), leg_paint(1)), True: (arm_paint(-1), leg_paint(-1))}; LEG = ("thigh", "shin", "knee", "foot")

# ================================================================ points, paint and bones for the game
STRIP = (512, 580); CELL = (32, 17)                                              # the paint's rows no skin uses: a cell there for each joint's piece
COLOURS = ["shell", "steel", "dark", "rubber", "deep"]; cells, made = [], {k: [] for k in "pos nor uv wei bon tri col piece".split()}; count = 0
for i, q in enumerate(M.pieces):
    f, p = q["f"], q["p"]; m, n = q["shape"]; corner = f.ravel(); at = p[corner]
    if q["paint"] is not None:
        unwrap = TORSO if q["name"] == "torso" else PAINT["mirror" in q][q["name"].startswith(LEG)]
        g = unwrap(at); lean = unwrap(at + (np.repeat(p[f].mean(1), 3, 0) - at) * 1e-3); g[:, 0] += np.round(lean[:, 0] - g[:, 0]); g = g.reshape(-1, 3, 2); over = np.ptp(g[..., 0], axis=1) > .5; g[over, :, 0] += g[over, :, 0] < .5; g = g.reshape(-1, 2)
    else:
        same = [k for k, c_ in enumerate(cells) if c_ == "deep"] if q["colour"] == "deep" else []
        k = same[0] if same else len(cells); cells += [] if same else [q["colour"]]
        cx, cy = k % (768 // CELL[0]) * CELL[0], STRIP[0] + k // (768 // CELL[0]) * CELL[1]; assert cy + CELL[1] <= STRIP[1], "no cell left for " + q["name"]
        gr = q["grid"].reshape(-1, 2); g = np.stack([(cx + 2.5 + gr[:, 1] / n * (CELL[0] - 5)) / 768, (cy + 2.5 + gr[:, 0] / (m - 1) * (CELL[1] - 5)) / 1792], 1)
    W4, B4 = np.zeros((len(p), 4)), np.zeros((len(p), 4), int)
    for k, (b, w) in enumerate(q["w"].items()): W4[:, k] = w; B4[:, k] = NAMES.index(b)
    o = np.argsort(-W4, axis=1); W4, B4 = np.take_along_axis(W4, o, 1), np.take_along_axis(B4, o, 1); W4 /= W4.sum(1)[:, None]; B4[W4 == 0] = 0
    no = q["no"].reshape(-1, 3); _, first, whose = np.unique(np.c_[corner, np.round(no, 4), np.round(g, 6)], axis=0, return_index=True, return_inverse=True)
    for k, v in dict(pos=at[first], nor=no[first], uv=g[first], wei=W4[corner][first], bon=B4[corner][first], tri=whose.reshape(-1, 3) + count, col=np.full(len(f), COLOURS.index(q["colour"])), piece=np.full(len(f), i)).items(): made[k].append(v)
    count += len(first)
made = {k: np.concatenate(v) for k, v in made.items()}; print("pieces", len(M.pieces), "cells", len(cells), "points", count, "triangles", len(made["tri"]))
by = {}
for q in M.pieces: by[q["name"].replace("_r", "")] = by.get(q["name"].replace("_r", ""), 0) + len(q["f"])
print("biggest", sorted(by.items(), key=lambda kv: -kv[1])[:14])

# ================================================================ our skin: a thin core inside, the hands as they are
def tb(v): return np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1).astype(float)
Q, QN, T = tb(B["co"]), tb(B["no"]), B["tri"].astype(int)[:, [0, 2, 1]]
lines = [((0, 0, .90), (0, 0, 1.64), .26, .26, .17), ((-.32, 0, 1.84), (.32, 0, 1.84), .09, .09, .030), ((0, 0, 1.78), (0, 0, 1.94), .115, .115, .040)]      # from, to, our radius at each end, the core's
for x in (1, -1):
    m = np.array([x, 1, 1]); lines += [(S * m - [0, 0, .06], H * m, .09, .07, .030), (P * m, A * m, .135, .105, .034), ((x * .17, 0, .045), (x * .17, -.125, .045), .10, .10, .015)]
num, den = np.zeros_like(Q), np.zeros(len(Q)); share = []
for a, b, ra, rb, core in lines:
    a, b = np.array(a, float), np.array(b, float); d = b - a; t = np.clip((Q - a) @ d / (d @ d), 0, 1); on = a + t[:, None] * d; off = Q - on; far = np.linalg.norm(off, axis=1); w = np.exp(-np.clip(far - (ra + (rb - ra) * t), -.05, 1) / .018)
    num += w[:, None] * (on + off / np.maximum(far, 1e-6)[:, None] * np.minimum(far, core)[:, None]); den += w; share.append(w)
thin = num / np.maximum(den, 1e-30)[:, None]; share = np.array(share) / np.maximum(den, 1e-30)
for k, x in ((3, 1), (6, -1)):                                                    # where a limb leaves the trunk, and a foot its leg, the two are gathered in the middle of the joint
    for one, other, at in ((share[:3].sum(0), share[k], C), (share[:3].sum(0), share[k + 1], P), (share[k + 1], share[k + 2], A - [0, 0, .05])):
        w = np.clip(6 * one * other, 0, 1)[:, None]; thin = thin * (1 - w) + at * [x, 1, 1] * w
keep = np.zeros(len(Q))
for x in (1, -1):
    m = np.array([x, 1, 1]); along = (Q - E * m) @ (d2 * m); near = np.linalg.norm(np.cross(Q - E * m, d2 * m), axis=1) < .30; keep = np.maximum(keep, ss(.342, .360, along) * near * (Q[:, 0] * x > .35))
new = Q * keep[:, None] + thin * (1 - keep)[:, None]
_, iv = np.unique(np.round(Q, 5), axis=0, return_inverse=True); iv = iv.ravel(); fn = np.cross(new[T[:, 1]] - new[T[:, 0]], new[T[:, 2]] - new[T[:, 0]]); nn = np.zeros((iv.max() + 1, 3))
for k in range(3): np.add.at(nn, iv[T[:, k]], fn)
nn = nn[iv]; l = np.linalg.norm(nn, axis=1); nn = np.where(l[:, None] > 1e-12, nn / np.maximum(l, 1e-12)[:, None], QN); held = keep > .99; nn *= np.sign((nn[held] * QN[held]).sum(1).mean()); nn = np.where((keep > .999)[:, None], QN, nn)
np.savez(W + "/robot.npz", names=np.array([q["name"] for q in M.pieces]), skin=new, skin_no=nn, keep=keep, cells=np.array([COLOURS.index(c_) for c_ in cells]), strip=np.array(STRIP), cell=np.array(CELL), **made)
