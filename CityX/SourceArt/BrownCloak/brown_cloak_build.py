# THE BROWN CLOAK, made here from nothing, headless (owner, 2026-12-17: "redo the brown cloak ... its a super outdated model and was made for the
# godot version, remake it in t pose position so the arms bend cleanly without stretching", "trim the extra fabric that is leftover material from
# the round face", "use the model you have ingame as a reference and rebuild it", "make it wrap around cleanly toward the bottom"; docs/BROWN_CLOAK.md).
#
#   blender --background --factory-startup --python brown_cloak_build.py -- <folder for HoodedCloak.json> [--render <folder>] [--blend <file>]
#
# One sheet of quads, in rings: the robe from the hem to the collar, a sleeve out of a hole on each side of it, and a hood whose rows run along the
# face's opening. Made with THE ARMS STRAIGHT OUT, weighted by where each ring lies along the arm, and put to the arms-down pose the game binds
# garments in by that same skinning undone: lifted, the arms show the armpits as they were made, and down, the cloth folds away inside them.
# Metres on the game's 2.6 m body. Blender's axes: +x the body's left, -y its front, z up.
import os
import sys

import bpy
import numpy as np
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE_ART = os.path.dirname(HERE)
args = sys.argv[sys.argv.index("--") + 1:]
OUT = os.path.abspath(args[0])
RENDER = os.path.abspath(args[args.index("--render") + 1]) if "--render" in args else None
BLEND = os.path.abspath(args[args.index("--blend") + 1]) if "--blend" in args else None

# --- the body it is made round (BodyRig) ---
SHOULDER = np.array([0.35, 0.0, 1.9])
HAND = np.array([0.58, 0.0, 0.88])
ARM = float(np.linalg.norm(HAND - SHOULDER))       # shoulder to hand; the elbow is half way
ELBOW_X = SHOULDER[0] + 0.5 * ARM
HANG = float(np.degrees(np.arctan2(SHOULDER[2] - HAND[2], HAND[0] - SHOULDER[0])))   # from straight out down to how the arms are bound
HEAD = np.array([0.0, 0.0, 2.251])

# --- the robe ---
COLUMNS = 56                # round the robe, the first straight in front
HEM_Z = 0.15
ROWS = [0.15, 0.22, 0.31, 0.41, 0.52, 0.63, 0.74, 0.85, 0.96, 1.07, 1.18, 1.29, 1.39, 1.48, 1.56, 1.63, 1.69]
ARMHOLE_ROWS = [1.735, 1.78, 1.825, 1.865, 1.90, 1.93]   # the armhole is cut between ROWS' last and these' last
ARMHOLE_HALF = 5            # ... and this many columns either side of straight out
YOKE_ROWS = 4               # from the armhole's top in to the collar
# (height, half width, half depth)
CUT = np.array([(0.10, 0.500, 0.425), (0.45, 0.460, 0.390), (0.85, 0.400, 0.345), (1.15, 0.355, 0.318), (1.50, 0.318, 0.295), (1.70, 0.312, 0.285),
                (1.80, 0.305, 0.262), (1.88, 0.290, 0.228), (1.94, 0.262, 0.205), (2.00, 0.215, 0.185)])
SQUARE = 2.3                # a superellipse's power: 2 is an ellipse, more is squarer
FOLDS, FOLD_DEPTH, FOLDS_FROM = 8, 0.022, 1.15   # soft folds in the skirt, none above FOLDS_FROM

# --- the collar, where hood and robe meet: lower in front ---
COLLAR_FRONT = (-0.235, 1.850)     # (y, z)
COLLAR_BACK = (0.215, 1.975)
COLLAR_HALF_WIDTH = 0.225
COLLAR_RISES = 1.35         # how soon it is at its height behind
THROAT_COLUMNS = 3          # either side of the front, these columns are the bare throat between the hood's two ends

# --- the sleeves, straight out ---
CUFF_X = 1.292              # at the stem of the thumb, where the hoodie's cuffs end (owner, 2026-12-17)
CUFF_SLANT = 0.015          # the back of the cuff reaches this much further than its front
SLEEVE_RINGS = [0.415, 0.445, 0.48, 0.52, 0.57, 0.625, 0.685, 0.745, 0.80, 0.84, 0.875, 0.91, 0.95, 1.00, 1.065, 1.14, 1.22, CUFF_X]
# (x, half width to the front, to the back, up, down): wide at the cuff, behind the hand, where a hanging sleeve falls when the arm comes up
SLEEVE = np.array([(0.20, 0.120, 0.120, 0.060, 0.120), (0.35, 0.122, 0.122, 0.080, 0.120), (0.48, 0.124, 0.126, 0.098, 0.118), (0.62, 0.124, 0.130, 0.106, 0.114),
                   (0.87, 0.126, 0.153, 0.112, 0.116), (1.10, 0.134, 0.205, 0.124, 0.124), (1.30, 0.182, 0.250, 0.140, 0.140)])
ROUND_OFF = 0.16            # how wide the bend is where a sleeve leaves the robe

# --- the hood ---
HOOD_ROWS = 22
# It lies on the head as soft cloth does (owner, 2026-12-17: "way too big hovering over the head"; the drawing: close round the face, a soft point on
# top): this far from the head's middle to the side, behind and up (the head is a ball of 0.35, turning about that middle: a close hood is never
# turned into), and drawn up to a point there, this high and this wide (radians), a little behind the crown.
HOOD_HALF = np.array([0.392, 0.405, 0.385])
HOOD_PEAK, HOOD_PEAK_WIDE, HOOD_PEAK_AT = 0.055, 0.50, np.array([0.0, 0.16, 1.0])
HOOD_FOLDS, HOOD_FOLD_DEPTH = 9, 0.009         # soft folds behind, where it is gathered in to the neck
# The face's opening, right half from just over the throat (the collar's own points) to the crown: (x, y, z). From FREE_FROM up it lies on the hood.
OPENING = np.array([(0.135, -0.240, 1.915), (0.220, -0.240, 1.985), (0.300, -0.215, 2.080), (0.340, -0.195, 2.190), (0.342, -0.190, 2.310),
                    (0.310, -0.198, 2.420), (0.242, -0.212, 2.515), (0.160, -0.226, 2.580), (0.078, -0.236, 2.620), (0.000, -0.240, 2.635)])
FREE_FROM = (1.95, 2.10)
# ... and half way back, from the throat past the ear over the crown: only the ways from the head's middle count, the cloth lies where the hood is.
MIDDLE = np.array([(0.185, -0.190, 1.930), (0.280, -0.080, 2.000), (0.350, -0.010, 2.110), (0.385, 0.030, 2.250), (0.360, 0.060, 2.410),
                   (0.270, 0.080, 2.540), (0.140, 0.095, 2.620), (0.000, 0.100, 2.645)])
HOOD_OVER_ROBE = 0.010      # it lies this far off the shoulders ...
HOOD_MAY_SINK = 0.05        # ... but over its last rows may go this much deeper, to come to its own edge
HOOD_LIP = (0.070, 0.020, 0.085)   # that edge lies over the seam on the shoulders: this far out, and down, in front and behind ...
HOOD_LIP_BESIDE = 0.085     # ... and at the sides this far out
HOOD_LIP_FROM = 8           # ... beginning at nothing at the throat, over this many columns
HOOD_LIP_OFF = (-0.008, 0.010)      # in front it is sunk in the robe (on it, it stood off it in slits), behind it lies on it
ROBE_MIDDLE = np.array([0.0, 0.0, 1.70])      # (inside the robe: away from here is out of it)
HOOD_SETS_IN = 0.30         # the share of the way back over which it leaves the opening's own line
HOOD_FALLS_FROM = 0.10      # so far above level with the head's middle (radians) ...
HOOD_FALLS = 0.10           # ... the cloth begins to fall toward the shoulders: this share of the way from round the head to straight down

# --- the sewn edges: turned in this far, then this deep ---
EDGE_THICK, EDGE_DEEP = 0.014, 0.040

CLEAR = 0.020                         # the cloth from the skin, at the shoulders and chest
LAID_FROM, LAID_ROUNDS = (1.50, 1.70), 6      # ... from between these heights up, evened out so many times
TRUNK_OF_ARM_FROM = (1.64, 1.80)      # the robe's own cloth follows an arm only round the shoulder, between these heights
SHOULDER_BLEND = (0.21, 0.54)         # ... and passes from body to arm between these distances out
ELBOW_BLEND = 0.11
WAIST_BLEND = (1.25, 1.60)            # hips to spine
# The skirt's points, each a bone (the game's RobeSkirt hangs them): as many round as its Columns, the first in front, a ring at each height, and the
# waist they hang from, as far over the first ring as that is over the second.
STRANDS, STRAND_RINGS = 12, [1.06, 0.835, 0.61, 0.38, 0.15]
STRANDS_FROM = 2 * STRAND_RINGS[0] - STRAND_RINGS[1]
# The hood's lower edge moves as the robe under it does. Over these heights above the collar it goes over to the collar's bone, which goes where the
# head goes and turns only as the neck does, and more slowly to the head's own: over a short way the cloth crumpled at the nape as the head tipped.
HOOD_ON_COLLAR, HOOD_ON_HEAD = (-0.06, 0.12), (0.02, 0.38)


def run(path):
    globals()["__file__"] = path
    exec(compile(open(path).read(), path, "exec"), globals())


def step(t):
    t = np.clip(t, 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def cut_at(table, x):
    """The columns of a table after its first, read between its rows along a smooth curve (Catmull-Rom)."""
    x = np.atleast_1d(np.asarray(x, dtype=float))
    keys, values = table[:, 0], table[:, 1:]
    slopes = np.gradient(values, keys, axis=0)
    i = np.clip(np.searchsorted(keys, x) - 1, 0, len(keys) - 2)
    h = (keys[i + 1] - keys[i])[:, None]
    t = np.clip((x - keys[i]) / (keys[i + 1] - keys[i]), 0.0, 1.0)[:, None]
    a, b, ma, mb = values[i], values[i + 1], slopes[i] * h, slopes[i + 1] * h
    return (2 * t**3 - 3 * t**2 + 1) * a + (t**3 - 2 * t**2 + t) * ma + (3 * t**2 - 2 * t**3) * b + (t**3 - t**2) * mb


# --- the robe and sleeves as one solid: below 0 inside, 0 on the cloth ---
def fold_at(angle, z):
    """How far the skirt's soft folds stand out."""
    return FOLD_DEPTH * np.cos(FOLDS * angle) * step((FOLDS_FROM - z) / (FOLDS_FROM - HEM_Z))


def robe_solid(p):
    a, b = cut_at(CUT, p[:, 2]).T
    angle = np.arctan2(p[:, 0] / a, -p[:, 1] / b)
    reach = (np.abs(p[:, 0] / a) ** SQUARE + np.abs(p[:, 1] / b) ** SQUARE) ** (1.0 / SQUARE)
    return (reach - 1.0) * 0.5 * (a + b) - fold_at(angle, p[:, 2])


def sleeve_solid(p):
    x = np.abs(p[:, 0])
    front, back, up, down = cut_at(SLEEVE, x).T
    wide, high = np.where(p[:, 1] < 0.0, front, back), np.where(p[:, 2] < SHOULDER[2], down, up)
    return (np.sqrt((p[:, 1] / wide) ** 2 + ((p[:, 2] - SHOULDER[2]) / high) ** 2) - 1.0) * 0.5 * (wide + high) + np.maximum(0.15 - x, 0.0) * 4.0


def solid(p):
    robe, sleeve = robe_solid(p), sleeve_solid(p)
    near = np.maximum(ROUND_OFF - np.abs(robe - sleeve), 0.0) / ROUND_OFF
    return np.minimum(robe, sleeve) - near * near * ROUND_OFF * 0.25


def onto(p, rounds=6, off=0.0):
    """Points moved onto the solid's surface, or this far off it."""
    for _ in range(rounds):
        value = solid(p) - off
        slope = np.stack([(solid(p + e) - solid(p - e)) / 2e-4 for e in np.eye(3) * 1e-4], 1)
        p = p - np.clip(value / np.maximum((slope**2).sum(1), 1e-3), -0.05, 0.05)[:, None] * slope
    return p


class Sheet:
    """Points and quads as they are made, and what each point is (its part, for the weights)."""

    def __init__(self):
        self.co, self.part, self.quads = [], [], []

    def add(self, points, part):
        first = len(self.co)
        self.co += [np.asarray(p, dtype=float) for p in points]
        self.part += [part] * len(points)
        return list(range(first, first + len(points)))

    def ring(self, below, above, closed=True):
        for i in range(len(below) if closed else len(below) - 1):
            j = (i + 1) % len(below)
            corners = [below[i], below[j], above[j], above[i]]
            self.quads.append(tuple(c for n, c in enumerate(corners) if c not in corners[:n]))      # (a triangle where two rows meet)


def robe_ring(z):
    """The robe's outline at a height, its points spread evenly by angle."""
    a, b = cut_at(CUT, z)[0]
    angle = np.arange(COLUMNS) * 2.0 * np.pi / COLUMNS
    s, c = np.sin(angle), np.cos(angle)
    reach = (np.abs(s / a) ** SQUARE + np.abs(c / b) ** SQUARE) ** (-1.0 / SQUARE) + fold_at(np.arctan2(s / a, c / b), z)
    return np.stack([s * reach, -c * reach, np.full(COLUMNS, z)], 1)


def collar_ring():
    angle = np.arange(COLUMNS) * 2.0 * np.pi / COLUMNS
    back = 0.5 - 0.5 * np.cos(angle)      # 0 in front, 1 behind
    half_depth, middle = 0.5 * (COLLAR_BACK[0] - COLLAR_FRONT[0]), 0.5 * (COLLAR_BACK[0] + COLLAR_FRONT[0])
    return np.stack([COLLAR_HALF_WIDTH * np.sin(angle), middle - half_depth * np.cos(angle), COLLAR_FRONT[1] + (COLLAR_BACK[1] - COLLAR_FRONT[1]) * step(back * COLLAR_RISES)], 1)


def build():
    sheet = Sheet()
    rows = [sheet.add(robe_ring(z), "robe") for z in ROWS]
    for below, above in zip(rows, rows[1:]):
        sheet.ring(below, above)
    out = {"l": COLUMNS // 4, "r": 3 * COLUMNS // 4}      # the column straight out on each side
    hole = {c % COLUMNS for m in out.values() for c in range(m - ARMHOLE_HALF, m + ARMHOLE_HALF)}
    inside = {c % COLUMNS for m in out.values() for c in range(m - ARMHOLE_HALF + 1, m + ARMHOLE_HALF)}
    collar_at = collar_ring()
    chest = []
    for n, z in enumerate(ARMHOLE_ROWS):
        # In front they come down to the collar's own height as they go up past the armhole: left higher, a rim stood before the neckline.
        ring = robe_ring(z)
        toward = step((n + 1) / len(ARMHOLE_ROWS))
        front = np.sqrt(np.clip(np.cos(np.arange(COLUMNS) * 2 * np.pi / COLUMNS), 0, 1))
        ring[:, 2] += (collar_at[:, 2] - ARMHOLE_ROWS[-1]) * toward * front
        chest.append(ring)
    grid = [rows[-1]]
    for n, ring in enumerate(chest):
        last = n == len(chest) - 1
        ids = [None] * COLUMNS
        keep = [c for c in range(COLUMNS) if last or c not in inside]
        for c, i in zip(keep, sheet.add(ring[keep], "robe")):
            ids[c] = i
        for c in range(COLUMNS):
            if c not in hole:
                j = (c + 1) % COLUMNS
                sheet.quads.append((grid[-1][c], grid[-1][j], ids[j], ids[c]))
        grid.append(ids)
    top = grid[-1]
    yoke = [top]
    for n in range(1, YOKE_ROWS + 1):
        t = n / YOKE_ROWS
        ring = np.array([sheet.co[i] for i in top]) * (1.0 - t) + collar_at * t
        yoke.append(sheet.add(ring, "collar" if n == YOKE_ROWS else "robe"))
        sheet.ring(yoke[-2], yoke[-1])
    collar = yoke[-1]
    pinned = set(collar) | set(rows[0])

    # The sleeves, out of the armholes' edges: round the hole from its lowest row's front corner.
    cuffs = []
    for side, middle in out.items():
        low, high = middle - ARMHOLE_HALF, middle + ARMHOLE_HALF
        loop = [grid[0][c] for c in range(low, high + 1)] + [row[high] for row in grid[1:-1]]
        loop += [grid[-1][c] for c in range(high, low - 1, -1)] + [row[low] for row in grid[-2:0:-1]]
        sign = 1.0 if side == "l" else -1.0
        at = np.array([sheet.co[i] for i in loop])
        # Each point keeps its place round the arm: its angle about the sleeve's middle line, evened out along the sleeve.
        angle = np.unwrap(np.arctan2(at[:, 2] - SHOULDER[2], at[:, 1]))
        turn = 1.0 if angle[-1] > angle[0] else -1.0
        even = angle.mean() + turn * (np.arange(len(loop)) - (len(loop) - 1) / 2.0) * 2.0 * np.pi / len(loop)
        previous = loop
        for n, x in enumerate(SLEEVE_RINGS):
            a = angle + (even - angle) * step((n + 1) / 5.0)
            front, back, up, down = cut_at(SLEEVE, x)[0]
            y = np.cos(a) * np.where(np.cos(a) < 0.0, front, back)
            slant = CUFF_SLANT * step((x - ELBOW_X) / (CUFF_X - ELBOW_X)) * y / back
            ring = np.stack([sign * (x + slant), y, SHOULDER[2] + np.sin(a) * np.where(np.sin(a) < 0.0, down, up)], 1)
            ids = sheet.add(ring, "sleeve_" + side)
            for i in range(len(loop)):
                j = (i + 1) % len(loop)
                sheet.quads.append((previous[i], previous[j], ids[j], ids[i]))
            previous = ids
            if n >= 5:
                pinned |= set(ids)
        cuffs.append((previous, sign))

    settle(sheet, pinned)
    hood_rows = hood(sheet, collar)
    edges(sheet, rows[0], cuffs, collar, hood_rows[0])
    return sheet


def settle(sheet, pinned):
    """Round the shoulders the points are spread evenly over the solid's surface, each toward the middle of its neighbours and back onto it."""
    co = np.array(sheet.co)
    free = np.array([i not in pinned and p[2] > 1.55 for i, p in enumerate(co)])
    pairs = {tuple(sorted((q[i], q[(i + 1) % len(q)]))) for q in sheet.quads for i in range(len(q))}
    pairs = np.array(sorted(pairs))
    count = np.maximum(np.bincount(pairs.ravel(), minlength=len(co)), 1).astype(float)
    for _ in range(60):
        total = np.zeros_like(co)
        np.add.at(total, pairs[:, 0], co[pairs[:, 1]])
        np.add.at(total, pairs[:, 1], co[pairs[:, 0]])
        co[free] += 0.5 * (total / count[:, None] - co)[free]
        co[free] = onto(co[free], 2)
    sheet.co = list(co)


def hood_at(d):
    """How far the hood is from the head's middle, this way."""
    d = d / np.linalg.norm(d, axis=1)[:, None]
    off = np.arccos(np.clip(d @ (HOOD_PEAK_AT / np.linalg.norm(HOOD_PEAK_AT)), -1.0, 1.0))
    return 1.0 / np.sqrt(((d / HOOD_HALF) ** 2).sum(1)) + HOOD_PEAK * np.exp(-((off / HOOD_PEAK_WIDE) ** 2))


def off_the_robe(robe, points, off):
    """Each point put this far out of the nearest of the robe's cloth."""
    found = [robe.find_nearest(tuple(p)) for p in points]
    at, out = np.array([f[0] for f in found]), np.array([f[1] for f in found])
    return at + out * (np.sign((out * (at - ROBE_MIDDLE)).sum(1)) * off)[:, None]


def ways_from_head(points):
    ways = points - HEAD
    far = np.linalg.norm(ways, axis=1)
    return ways / far[:, None], far


def hood(sheet, collar):
    """Rows that begin along the face's opening and swing back over the head down to the collar, from one side of the throat to the other."""
    neck = [collar[c % COLUMNS] for c in range(THROAT_COLUMNS, COLUMNS - THROAT_COLUMNS + 1)]      # the body's left round the back to its right
    neck_at = np.array([sheet.co[i] for i in neck])

    def across(half):
        """A line from one side of the throat over the head to the other, given by its half: as many points as the collar has, evenly along it."""
        half = np.concatenate([neck_at[:1], half])
        whole = np.concatenate([half, (half * [-1, 1, 1])[-2::-1]])
        fine = cut_at(np.column_stack([np.arange(len(whole)), whole]), np.linspace(0, len(whole) - 1, 2000))
        along = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(fine, axis=0), axis=1))])
        places = np.linspace(0.0, along[-1], len(neck))
        return np.stack([np.interp(places, along, fine[:, k]) for k in range(3)], 1)

    opening, middle = across(OPENING), across(MIDDLE)
    free = step((opening[:, 2] - FREE_FROM[0]) / (FREE_FROM[1] - FREE_FROM[0]))
    ways = opening - HEAD
    far = np.linalg.norm(ways, axis=1)
    opening = HEAD + ways * (1.0 + free * (hood_at(ways) / far - 1.0))[:, None]
    out = (neck_at - neck_at.mean(0)) * [1, 1, 0]
    place = np.arange(len(neck))
    begun = step(np.minimum(place, place[::-1]) / HOOD_LIP_FROM)[:, None]
    behind = step((neck_at[:, 1] + 0.05) / 0.30)
    beside = step((np.abs(neck_at[:, 0]) / COLLAR_HALF_WIDTH - 0.70) / 0.28)[:, None]
    reach = HOOD_LIP[0] + (HOOD_LIP_BESIDE - HOOD_LIP[0]) * beside
    lip = neck_at + begun * (out / np.linalg.norm(out, axis=1)[:, None] * reach - np.outer(HOOD_LIP[1] + (HOOD_LIP[2] - HOOD_LIP[1]) * behind, [0.0, 0.0, 1.0]))
    robe = BVHTree.FromPolygons([tuple(p) for p in sheet.co], sheet.quads)
    off = HOOD_LIP_OFF[0] + (HOOD_LIP_OFF[1] - HOOD_LIP_OFF[0]) * step((neck_at[:, 1] - 0.10) / 0.12)
    for _ in range(4):      # (on the shoulders, in one even line)
        lip[1:-1] = off_the_robe(robe, lip, off)[1:-1]
        lip[1:-1] += 0.25 * (lip[2:] + lip[:-2] - 2.0 * lip[1:-1])
    (from_dir, from_far), (mid_dir, _), (to_dir, to_far) = (ways_from_head(p) for p in (opening, middle, lip))

    def apart(a, b):
        return np.arccos(np.clip((a * b).sum(1), -1.0, 1.0))

    angle = apart(from_dir, to_dir)
    # (Low at the sides the opening and the lip are near each other: there the cloth goes straight from one to the other.)
    round_the_ear = step((angle - 0.55) / 0.85)[:, None]
    mid_dir = ways_from_head(HEAD + (from_dir + to_dir) * 0.5 * (1.0 - round_the_ear) + mid_dir * round_the_ear)[0]
    first, then = apart(from_dir, mid_dir), apart(mid_dir, to_dir)
    half_way = np.clip(first / np.maximum(first + then, 1e-6), 0.25, 0.75)

    def way_at(t):
        """From the opening, through the middle line, to the lip."""
        a, b, c = (t - half_way) * (t - 1.0) / half_way, t * (t - 1.0) / (half_way * (half_way - 1.0)), t * (t - half_way) / (1.0 - half_way)
        return ways_from_head(HEAD + a[:, None] * from_dir + b[:, None] * mid_dir + c[:, None] * to_dir)[0]

    # The lip as it is seen from the head's middle, all the way round: how far down, and how far off.
    lip_round = np.arctan2(to_dir[:, 0], to_dir[:, 1])
    order = np.argsort(lip_round)

    def cloth_at(d):
        """How far the cloth is from the head's middle, this way: over the head as it lies on it, below its middle falling to the lip."""
        round_it, down = np.arctan2(d[:, 0], d[:, 1]), np.arcsin(np.clip(d[:, 2], -1.0, 1.0))     # (0 is straight behind)
        lip_down = np.interp(round_it, lip_round[order], np.arcsin(to_dir[order, 2]))
        lip_far = np.interp(round_it, lip_round[order], to_far[order])
        fallen, left = np.maximum(HOOD_FALLS_FROM - down, 0.0), np.maximum(down - lip_down, 0.0)
        share = fallen / np.maximum(fallen + left, 1e-6)
        level = hood_at(np.stack([np.sin(round_it) * np.cos(HOOD_FALLS_FROM), np.cos(round_it) * np.cos(HOOD_FALLS_FROM), np.full(len(d), np.sin(HOOD_FALLS_FROM))], 1))
        straight = level * lip_far * np.sin(fallen + left) / np.maximum(level * np.sin(fallen) + lip_far * np.sin(left), 1e-6)
        round_head = hood_at(d) * (1.0 - step(share)) + lip_far * step(share)
        folds = HOOD_FOLD_DEPTH * np.cos(HOOD_FOLDS * round_it) * step(share * 2.0) * (1.0 - share**4) * step((2.1 - np.abs(round_it)) / 0.7)
        return np.where(fallen > 0.0, round_head + (straight - round_head) * HOOD_FALLS * step(share * 3.0), hood_at(d)) + folds

    def between(points):
        return [neck[0]] + sheet.add(points[1:-1], "hood") + [neck[-1]]

    rows = [between(opening)]
    for n in range(1, HOOD_ROWS + 1):
        t = n / (HOOD_ROWS - 1)
        if n == HOOD_ROWS:
            rows.append(neck)
        else:
            d = way_at(t)
            begins = 1.0 - step(t / HOOD_SETS_IN)
            far = from_far * begins + cloth_at(d) * (1.0 - begins)
            # Near the throat the rows lie close together: there the hood keeps to the line from the opening to the collar.
            short = 1.0 - step((angle - 0.25) / 0.9)
            straight = from_far * (1 - t) + to_far * t
            at = HEAD + d * (far * (1 - short) + straight * short)[:, None]
            least = HOOD_OVER_ROBE - HOOD_MAY_SINK * step((t - 0.75) / 0.25)
            sunk = (solid(at) < least) & (at[:, 2] < CUT[-1, 0])      # (the hood lies on the shoulders, never in them, until it comes to its own edge)
            at[sunk] = onto(at[sunk], off=least)
            rows.append(between(at))
        sheet.ring(rows[-1], rows[-2], closed=False)
    return rows


def edges(sheet, hem, cuffs, collar, opening):
    """Every open edge turned in and sewn, so it shows the cloth's thickness."""
    def turned(line, inward, along, part, flip, closed=True):
        at = np.array([sheet.co[i] for i in line])
        first = sheet.add(at + inward * EDGE_THICK, part)
        second = sheet.add(at + inward * EDGE_THICK * 1.2 + along * EDGE_DEEP, part)
        for a, b in ((line, first), (first, second)):
            sheet.ring(*((a, b) if flip else (b, a)), closed=closed)

    at = np.array([sheet.co[i] for i in hem])
    inward = -at * [1, 1, 0]
    turned(hem, inward / np.linalg.norm(inward, axis=1)[:, None], np.array([0.0, 0.0, 1.0]), "robe", False)
    for (cuff, sign), side in zip(cuffs, ("l", "r")):
        at = np.array([sheet.co[i] for i in cuff])
        inward = (np.array([0.0, at[:, 1].mean(), SHOULDER[2]]) - at) * [0, 1, 1]
        turned(cuff, inward / np.linalg.norm(inward, axis=1)[:, None], np.array([-sign, 0.0, 0.0]), "sleeve_" + side, True)
    # The face's opening and the throat are one line: up one side, over, down the other and across under the chin.
    throat = [collar[c % COLUMNS] for c in range(COLUMNS - THROAT_COLUMNS + 1, COLUMNS + THROAT_COLUMNS)]
    line = opening + throat
    at = np.array([sheet.co[i] for i in line])
    middle = at[: len(opening)].mean(0)
    inward = (middle - at) * [1.0, 0.0, 1.0]
    inward /= np.linalg.norm(inward, axis=1)[:, None]
    turned(line, inward * 0.6 + [0.0, 0.35, 0.0], np.array([0.0, 1.0, 0.0]), "hood", True)


def weigh(co, part):
    """Each point's bones, by where it lies with the arms out."""
    w = np.zeros((len(co), len(TARGET_BONES) + STRANDS * len(STRAND_RINGS)))
    x, y, z = co.T
    part = np.array(part)
    sleeve = np.char.startswith(part, "sleeve")
    hooded = part == "hood"

    # The trunk: hips, spine, and down the skirt between the four points of its strands nearest.
    up = step((z - WAIST_BLEND[0]) / (WAIST_BLEND[1] - WAIST_BLEND[0]))
    heights = np.array([STRANDS_FROM] + STRAND_RINGS)
    down = np.clip(np.interp(-z, -heights, np.arange(len(heights))), 0.0, len(heights) - 1.0001)
    ring, share = down.astype(int), step(down % 1.0)
    round_it = (np.arctan2(x, -y) / (2.0 * np.pi) % 1.0) * STRANDS
    strand, beside = round_it.astype(int) % STRANDS, step(round_it % 1.0)
    w[:, BONE["spine"]] = up
    each = np.arange(len(co))
    for above, part_of in ((ring, 1.0 - share), (ring + 1, share)):      # (ring 0 is the waist, on the hips)
        w[:, BONE["hips"]] += np.where(above == 0, (1.0 - up) * part_of, 0.0)
        for column, of_it in ((strand, 1.0 - beside), ((strand + 1) % STRANDS, beside)):
            w[each, len(TARGET_BONES) + np.maximum(above - 1, 0) * STRANDS + column] += np.where(above > 0, (1.0 - up) * part_of * of_it, 0.0)

    # Out along the arms: the shoulder's half-turning bone between body and arm, then the elbow.
    out = step((np.abs(x) - SHOULDER_BLEND[0]) / (SHOULDER_BLEND[1] - SHOULDER_BLEND[0]))
    out *= np.where(sleeve, 1.0, step((z - TRUNK_OF_ARM_FROM[0]) / (TRUNK_OF_ARM_FROM[1] - TRUNK_OF_ARM_FROM[0])))
    shared = np.minimum(out, 1.0 - out)
    bent = step((np.abs(x) - ELBOW_X + ELBOW_BLEND) / (2.0 * ELBOW_BLEND))
    w *= (1.0 - out - shared)[:, None]
    for side, own in (("l", x > 0.0), ("r", x <= 0.0)):
        w[own, BONE["shoulder_" + side]] = 2.0 * shared[own]
        w[own, BONE["arm_" + side]] = (out - shared)[own] * (1.0 - bent[own])
        w[own, BONE["forearm_" + side]] = (out - shared)[own] * bent[own]

    # The collar half on the neck's bone, the hood from there up on that and then on the head's.
    above = z - np.interp(y, [COLLAR_FRONT[0], COLLAR_BACK[0]], [COLLAR_FRONT[1], COLLAR_BACK[1]])
    collar = 0.5 * step((above + 0.06) / 0.08) * step((0.31 - np.hypot(x, y)) / 0.07) * ~sleeve
    up_to = lambda heights: np.where(hooded, step((above - heights[0]) / (heights[1] - heights[0])), 0.0)
    collar, on_head = np.maximum(collar, up_to(HOOD_ON_COLLAR)), up_to(HOOD_ON_HEAD)
    w *= ((1.0 - collar) * (1.0 - on_head))[:, None]
    w[:, BONE["collar"]] += collar * (1.0 - on_head)
    w[:, BONE["head"]] += on_head
    return w / w.sum(1, keepdims=True)


def strand_points():
    """Where the skirt's points are, a ring after the other from the top: on the robe as it is cut, without its folds."""
    angle = np.arange(STRANDS) * 2.0 * np.pi / STRANDS
    s, c = np.sin(angle), np.cos(angle)
    rings = []
    for z in STRAND_RINGS:
        a, b = cut_at(CUT, z)[0]
        reach = (np.abs(s / a) ** SQUARE + np.abs(c / b) ** SQUARE) ** (-1.0 / SQUARE)
        rings.append(np.stack([s * reach, -c * reach, np.full(STRANDS, z)], 1))
    return np.concatenate(rings)


def arms_down(co, weights):
    """The same cloth with the arms hanging as the game binds it: the point that this skinning takes to the one made with the arms out. Where a
    point is shared between bones turned differently, their mean draws it in toward the shoulder: undone in full, the shoulders bulged with the arms
    down, so half of it is left to either pose."""
    down = co.copy()
    for side, sign in (("l", 1.0), ("r", -1.0)):
        joint = SHOULDER * [sign, 1.0, 1.0]
        turns = []
        for degrees, share in ((HANG, weights[:, BONE["arm_" + side]] + weights[:, BONE["forearm_" + side]]), (HANG * 0.5, weights[:, BONE["shoulder_" + side]])):
            a = np.radians(degrees) * sign      # from hanging up to straight out
            c, s = np.cos(a), np.sin(a)
            turns.append((np.array([[c, 0.0, s], [0.0, 1.0, 0.0], [-s, 0.0, c]]).T, share))
        for i in np.nonzero(turns[0][1] + turns[1][1] > 0.0)[0]:
            blend = np.eye(3)
            for turn, share in turns:
                blend += share[i] * (turn - np.eye(3))
            drawn_in = np.sqrt(np.linalg.det(blend))      # (the turn is about the front-to-back line, which it leaves alone)
            down[i] = joint + np.linalg.solve(blend, (co[i] - joint) * [np.sqrt(drawn_in), 1.0, np.sqrt(drawn_in)])
    return down


def our_body():
    """The player's own skin, arms down, to lay the cloth on."""
    sys.path.insert(0, os.path.join(SOURCE_ART, "SpeciesTools"))
    import unity_mesh
    mesh = unity_mesh.read(os.path.join(SOURCE_ART, "..", "Assets", "CityX", "Character", "FusedBody.asset"))
    return BVHTree.FromPolygons(unity_mesh.to_blender(mesh["co"]).tolist(), mesh["tri"][:, [0, 2, 1]].tolist())


def lay_on(body, co, quads, part):
    """The shoulders and chest of the hanging cloth, made even and laid on the body: nowhere nearer its skin than CLEAR."""
    part = np.array(part)
    on_body = step((co[:, 2] - LAID_FROM[0]) / (LAID_FROM[1] - LAID_FROM[0])) * (part != "hood") * (part != "collar")
    pairs = np.array(sorted({tuple(sorted((q[i], q[(i + 1) % len(q)]))) for q in quads for i in range(len(q))}))
    count = np.maximum(np.bincount(pairs.ravel(), minlength=len(co)), 1).astype(float)
    co = co.copy()
    for _ in range(LAID_ROUNDS):
        total = np.zeros_like(co)
        np.add.at(total, pairs[:, 0], co[pairs[:, 1]])
        np.add.at(total, pairs[:, 1], co[pairs[:, 0]])
        co += (0.5 * on_body)[:, None] * (total / count[:, None] - co)
        for i in np.nonzero(on_body > 0.0)[0]:
            at, out, _, far = body.find_nearest(co[i])
            if out is None:
                continue
            off = (co[i] - np.array(at)) @ np.array(out)
            if off < CLEAR:
                co[i] += np.array(out) * (CLEAR - off) * on_body[i]
    return co


def to_mesh(name, co, quads):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([tuple(p) for p in co], [], [tuple(q) for q in quads])
    mesh.update()
    uv = mesh.uv_layers.new(name="UV")
    for loop in mesh.loops:
        p = mesh.vertices[loop.vertex_index].co
        uv.data[loop.index].uv = (0.5 + p.x * 0.35, p.z * 0.35)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    mesh.shade_smooth()
    return obj


def triangulate(obj):
    modifier = obj.modifiers.new("tris", "TRIANGULATE")
    modifier.quad_method = "SHORTEST_DIAGONAL"
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier="tris")
    obj.data.shade_smooth()


def check(obj):
    """No hole but the four there should be, every edge between two faces, all turned out."""
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    open_edges = [e for e in bm.edges if e.is_boundary]
    loops, seen = 0, set()
    for start in open_edges:
        if start in seen:
            continue
        loops += 1
        stack = [start]
        while stack:
            e = stack.pop()
            if e not in seen:
                seen.add(e)
                stack += [o for v in e.verts for o in v.link_edges if o.is_boundary and o not in seen]
    odd = sum(1 for e in bm.edges if len(e.link_faces) > 2)
    against = sum(1 for e in bm.edges if len(e.link_faces) == 2 and not e.is_contiguous)
    bm.free()
    print("CHECK %s: %d open edges round %d openings, %d edges of more than two faces, %d turned against each other" % (obj.name, len(open_edges), loops, odd, against))


bpy.ops.wm.read_factory_settings(use_empty=True)
run(os.path.join(SOURCE_ART, "garment_rig.py"))
sheet = build()
co = np.array(sheet.co)
weights = weigh(co, sheet.part)
made = to_mesh("CloakArmsOut", co, sheet.quads)
check(made)
hung = lay_on(our_body(), arms_down(co, weights), sheet.quads, sheet.part)
cloak = to_mesh("HoodedCloak", hung, sheet.quads)
triangulate(cloak)
print("HoodedCloak: %d points, %d triangles, from %s to %s" % (len(hung), len(cloak.data.polygons), hung.min(0).round(3), hung.max(0).round(3)))
write_garment(cloak.data, hung, weights, os.path.join(OUT, "HoodedCloak.json"), strand_points())
if BLEND:
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)

if RENDER:
    os.makedirs(RENDER, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    shading = scene.display.shading
    shading.light, shading.color_type, shading.single_color = "STUDIO", "SINGLE", (0.27, 0.19, 0.12)
    shading.show_backface_culling, shading.show_cavity = False, True
    scene.view_settings.view_transform = "Standard"
    scene.world = bpy.data.worlds.new("w")
    scene.world.color = (0.75, 0.78, 0.82)
    scene.render.resolution_x = scene.render.resolution_y = 1100
    camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    scene.collection.objects.link(camera)
    scene.camera = camera
    camera.data.type, camera.data.ortho_scale = "ORTHO", 3.0
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.35, location=tuple(HEAD), segments=48, ring_count=24)
    for shown in (made, cloak):
        made.hide_render, cloak.hide_render = shown is not made, shown is not cloak
        for view, (turn, lift) in {"front": (0, 0), "side": (90, 0), "back": (180, 0), "angle": (35, 12), "under": (30, -35)}.items():
            a, b = np.radians(turn), np.radians(lift)
            camera.location = (np.sin(a) * np.cos(b) * 6, -np.cos(a) * np.cos(b) * 6, 1.45 + np.sin(b) * 6)
            camera.rotation_euler = (np.radians(90 - lift), 0, a)
            for wires in ((False, True) if view in ("front", "angle") else (False,)):
                shading.show_object_outline = False
                wire = shown.modifiers.new("w", "WIREFRAME") if wires else None
                if wire:
                    wire.thickness, wire.use_replace = 0.004, True
                scene.render.filepath = os.path.join(RENDER, "%s-%s%s.png" % (shown.name, view, "-wire" if wires else ""))
                bpy.ops.render.render(write_still=True)
                if wire:
                    shown.modifiers.remove(wire)
