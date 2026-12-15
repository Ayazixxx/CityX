"""The eyeball, and the veins that hold it to the neck (owner, 2026-12-15: "add some little veins at the bottom of the eyeball connecting the head and
the eyeball"). The ball is our own head and turns on its own; the veins lie on it all the way, from where
the neck hides them up (owner: "connected to the eyeball not hovering and not going through it"), and it turns under them.

args: <work folder>. Writes eye.npz (the veins' points, triangles, and how far out along them: 0 the root, 1 the tips) and iris.png: red how light the iris is, green where the pupil is, so the game can
colour each."""
import bpy, math, sys, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
W = sys.argv[sys.argv.index("--") + 1]; M = np.load(W + "/meat.npz"); TRI = np.load(W + "/body.npz")["tri"].astype(np.int64)[:, [0, 2, 1]]; bvh = BVHTree.FromPolygons(M["P"].tolist(), TRI.tolist())
MIDDLE, RADIUS = np.array([0, 0, 2.251]), .35; rng = np.random.default_rng(7); pos, nor, tri, far = [], [], [], []
STEP, ROOM = .0045, .0052      # how finely a vein grows, and the bare eye it leaves between itself and the next (metres)
IN_GAME = np.array([0, .069, -.013])      # how far the game's poses set the head back and down from where the model has it
BOTTOM = math.radians(11)      # where they start, under the ball: deep in the neck in any pose
FLAT, SUNK_IN = .70, .05       # a vein's height to its width, and how far its middle stands off the ball, to its width: it lies on it, half in the white
TOP = math.radians(45)         # and how far up from the bottom: the iris stops over them when the eye looks down (EyeTurn.NearestUnder)
def unit(v): return v / np.linalg.norm(v)
def on_ball(round_, up): return np.array([math.sin(up) * math.sin(round_), -math.sin(up) * math.cos(round_), -math.cos(up)])      # up: from the bottom
def leaves_flesh(round_):
    """How far up the ball its surface comes out of the neck and shoulders."""
    for up in np.radians(np.arange(62, 14, -1)):
        if bvh.ray_cast(Vector(MIDDLE + IN_GAME + RADIUS * on_ball(round_, up)), Vector((0, 0, 1)), 1.0)[0] is not None: return up
    return math.radians(15)

# ---- they grow like vessels: thick out of the flesh, forking into thinner ones, winding a little, and turning away from each other instead of crossing
grown, taken, whose = [], np.zeros((0, 3)), np.zeros(0, int)
def grow(at, way, thick, long, level, mother, sunk):
    """One vein over the ball from a place, the way it sets out, and what forks off it."""
    global taken, whose
    me = len(grown); grown.append(None); line, p1, p2, bend = [at], rng.uniform(0, 6.3), rng.uniform(0, 6.3), rng.uniform(.8, 1.25); n = max(4, int(long / STEP)); forks, side = [], rng.choice([-1, 1]); seen = n - sunk; next_ = sunk + int(seen * rng.uniform(.22, .34))
    for k in range(1, n):
        u = line[-1]; up = unit(np.array([0, 0, 1.0]) - u * u[2]); across = np.cross(u, way); s = k * STEP
        turn = bend * (.085 * math.sin(p1 + s * 95) + .050 * math.sin(p2 + s * 210)); push = np.zeros(3)
        if len(taken):
            d = (u - taken) * RADIUS; l = np.linalg.norm(d, axis=1); other = (whose != me) & ((whose != mother) | (k > 5)); near = other & (l < ROOM * 2.4)
            if near.any(): push = (d[near] / np.maximum(l[near], 1e-5)[:, None] * (1 - l[near] / (ROOM * 2.4))[:, None]).sum(0)
            if k > 5 and (other & (l < ROOM)).any(): break
        way = unit(way + across * turn + up * .05 + push * .30); way = unit(way - u * (way @ u)); line.append(unit(u * RADIUS + way * STEP)); way = unit(way - line[-1] * (way @ line[-1]))
        if k == next_ and level < 3 and n - k > 5: forks.append((k, line[-1], way, side)); side = -side; next_ += max(4, int(seen * rng.uniform(.17, .28)))
    line = np.array(line); over = np.nonzero(line[:, 2] > -math.cos(TOP))[0]; line = line[:over[0]] if len(over) and over[0] > 4 else line; m = len(line); x = np.clip((np.arange(m) - sunk) / max(1, m - 1 - sunk), 0, 1); r = thick * (1 - x) ** 1.15 + .0006 * (1 - x ** 6)      # (owner: "thin out towards the ends": all the way, to a point)
    if level == 0: r = r * (1 + .7 * np.exp(-np.maximum(np.arange(m) - sunk, 0) * STEP / .009))      # it spreads where it goes into the flesh
    grown[me] = (line, r, level, sunk); taken, whose = np.vstack([taken, line]), np.r_[whose, np.full(m, me)]
    for k, p, w_, s in forks:
        if k >= m - 3: continue
        a = s * math.radians(rng.uniform(28, 46)); grow(p, unit(w_ * math.cos(a) + np.cross(p, w_) * math.sin(a)), r[k] * rng.uniform(.62, .78), STEP * (n - k) * rng.uniform(.62, .95), level + 1, me, 0)
COUNT = 22
for k in rng.permutation(COUNT):
    big = k % 2 == 0; round_ = 2 * math.pi * (k + rng.uniform(-.2, .2)) / COUNT; root = leaves_flesh(round_); sunk = int((root - BOTTOM) * RADIUS / STEP); at = on_ball(round_, BOTTOM); up = unit(np.array([0, 0, 1.0]) - at * at[2]); a = rng.uniform(-.12, .12)
    grow(at, unit(up * math.cos(a) + np.cross(at, up) * math.sin(a)), rng.uniform(.0088, .0108) if big else rng.uniform(.0054, .0068), sunk * STEP + (rng.uniform(.125, .175) if big else rng.uniform(.060, .095)), 0, -1, sunk)

# ---- and their skin: flat cords lying half in the white of the eye
for line, r, level, sunk in grown:
    m = len(line); keep = np.unique(np.r_[np.arange(0, m, 2), m - 1]); sides = (6, 4, 4, 3)[level]; p = MIDDLE + line * (RADIUS + r * SUNK_IN)[:, None]; t = np.gradient(p, axis=0); first = len(pos)
    for i in keep:
        d = unit(t[i]); out = unit(line[i] - d * (line[i] @ d)); side = np.cross(d, out)
        for q in 2 * math.pi * np.arange(sides) / sides: pos.append(p[i] + (out * math.cos(q) * FLAT + side * math.sin(q)) * r[i]); nor.append(unit(out * math.cos(q) + side * math.sin(q) * FLAT)); far.append(min(1, level * .34 + .34 * max(0, i - sunk) / max(1, m - sunk)))
    for i in range(len(keep) - 1):
        for k in range(sides): a, b = first + i * sides + k, first + i * sides + (k + 1) % sides; tri.extend([(a, b, a + sides), (b, b + sides, a + sides)])
np.savez(W + "/eye.npz", pos=np.array(pos), nor=np.array(nor), tri=np.array(tri), far=np.array(far)); print("veins", len(grown), "points", len(pos), "triangles", len(tri))

# ---- the iris, drawn flat as the meat is: a dark rim, a light ring round the pupil, a few strokes
SIZE = 256; y, x = np.mgrid[0:SIZE * 2, 0:SIZE * 2] + .5; x, y = x / SIZE - 1, y / SIZE - 1; r, q = np.hypot(x, y), np.arctan2(y, x)
def ss(p, q_, v): v = np.clip((v - p) / (q_ - p), 0, 1); return v * v * (3 - 2 * v)
tone = np.full(r.shape, .62); R = np.random.default_rng(8)
for k in range(30):      # spokes out of the pupil, pointed at both ends
    c = 2 * math.pi * (k + R.uniform(-.25, .25)) / 30; a, b = R.uniform(.42, .50), R.uniform(.66, .86); z = np.clip((r - a) / (b - a), 0, 1); d = np.abs((q - c + math.pi) % (2 * math.pi) - math.pi) * r; tone = np.where((r > a) & (r < b), np.maximum(tone, .62 + .34 * ss(.006, -.004, d - .030 * np.sin(math.pi * z) ** .7)), tone)
tone = np.maximum(tone, .62 + .34 * ss(.475, .455, r)); tone *= 1 - .68 * ss(.865, .885, r); pupil = ss(.405, .385, r); im = np.stack([tone, pupil, np.zeros_like(r)], 2); im = (im[::2, ::2] + im[1::2, ::2] + im[::2, 1::2] + im[1::2, 1::2]) / 4
o = np.ones((SIZE, SIZE, 4), np.float32); o[..., :3] = im; i = bpy.data.images.new("iris", SIZE, SIZE); i.colorspace_settings.name = 'Non-Color'; i.pixels.foreach_set(o.ravel()); i.filepath_raw = W + "/iris.png"; i.file_format = 'PNG'; i.save()
