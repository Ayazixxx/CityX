"""Where a Beast's coat is, and where it is bare (owner, 2026-12-17: fur all over "except for on the face, tummy, hands, and feet", the bare
belly "the same size as the reptile's"). Blender's axes: the body faces -Y, its left is +X, metres."""
import os, sys, numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "SpeciesTools"))
from belly import belly, ss

HEAD_MIDDLE, HEAD_RADIUS = np.array([0, 0, 2.251]), .35
HANDS_AND_FEET = list(range(5, 16)) + list(range(18, 29)) + [31, 34]      # the bones' numbers: a hand and its fingers, a foot

# The face (the owner, of one bare in a rounded box: "make the monkeys face skin shaped like curious george's face instead of a box"): bare
# round each eye, the two running together under a point of hair that comes down between them, and a wider, rounder muzzle below; the hair
# comes in at the cheeks, between the eyes' part and the muzzle. Each is an oval on the ball of the head: where its middle is (degrees round
# from straight ahead, degrees up from level) and how far it reaches (round, up). The eye's is one of two, the other its mirror.
EYE = ((17, 19), (23, 20))
MUZZLE = ((0, -20), (50, 23))
MELT = 7.0                     # how sharply one oval's edge turns into the next's where they meet (higher: sharper)
FACE_EDGE = .06                # how soft the face's edge is, of an oval's reach: a clean line, as a drawn monkey's face has
ROUND_THE_FACE = (1.1, 1.5)    # the hair is short from the face's edge out to here, of an oval's reach, so it does not hide the face's shape

# The coat's edge is ragged, not a line: tufts this far across (metres) carry it in and out by this much of how far it takes to thin.
TUFT, RAGGED = .022, .9


def noise(x):
    """Smooth random in 0 to 1 over space, one number a point."""
    i = np.floor(x).astype(np.int64); f = x - i; f = f * f * (3 - 2 * f); total = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                h = ((i[..., 0] + dx) * 73856093) ^ ((i[..., 1] + dy) * 19349663) ^ ((i[..., 2] + dz) * 83492791); h = (h * 2654435761 + 1013904223) & 0xFFFFFFFF; h = ((h ^ (h >> 15)) * 2246822519) & 0xFFFFFFFF
                total = total + (h / 4294967296.0) * np.where(dx, f[..., 0], 1 - f[..., 0]) * np.where(dy, f[..., 1], 1 - f[..., 1]) * np.where(dz, f[..., 2], 1 - f[..., 2])
    return total


def ragged(p, coat):
    """A coat that thins evenly to its edge (1 to 0), given the edge of real fur: tufts of it reach out over the bare skin, bare skin shows between them."""
    tufts = .6 * noise(p / TUFT) + .4 * noise(p / (TUFT * .5) + 3.1)
    return np.clip(coat + RAGGED * (tufts - .5) * 4 * coat * (1 - coat), 0, 1)


def bare_of(body):
    """How far each point of our body is a hand's or a foot's, by the bones that hold it: body.npz."""
    share = np.zeros((len(body["co"]), 35))
    for k in range(4): np.add.at(share, (np.arange(len(share)), body["bones"][:, k]), body["weights"][:, k])
    return share[:, HANDS_AND_FEET].sum(1)


def off_the_belly(p):
    """How far each point of the trunk is off the bare belly, 0 to 1, thinning evenly to its edge."""
    return 1 - belly(p)


def on_body(p, bare):
    """How furred the body is at each point, 1 to 0: `bare` how far it is a hand's or a foot's."""
    return ragged(p, off_the_belly(p) * (1 - ss(.35, .65, bare)))


def off_the_face(p):
    """How far each point of the head (in the body's frame) is from the middle of the bare face: under 1 on it (in one of its ovals, or where
    two run together), 1 at its edge, more beyond."""
    d = np.asarray(p, float) - HEAD_MIDDLE; d = d / np.linalg.norm(d, axis=-1, keepdims=True)
    round_ = np.degrees(np.arctan2(d[..., 0], -d[..., 1])); up = np.degrees(np.arcsin(np.clip(d[..., 2], -1, 1)))
    def oval(of, round_): (at, high), (wide, tall) = of; return np.hypot((round_ - at) / wide, (up - high) / tall)
    return -np.log(np.exp(-MELT * oval(EYE, np.abs(round_))) + np.exp(-MELT * oval(MUZZLE, round_))) / MELT


def on_head(p):
    """How furred the head is at each point of it (in the body's frame), 1 to 0: all of it but the face. (No tufts at its edge: the face's shape is its line.)"""
    return ss(1 - FACE_EDGE, 1 + FACE_EDGE, off_the_face(p))


def round_the_face(p):
    """How near the face's edge each point of the head's coat is, 1 at it to 0 well away."""
    return 1 - ss(*ROUND_THE_FACE, off_the_face(p))


def toward_bare(coat_at, p, out, reach=.012):
    """Which way along the skin from `p` the coat thins fastest: a unit vector, or nothing where it does not thin. `coat_at` says how furred a
    point is, or anything that grows away from the bare skin (off_the_belly, off_the_face); `out` is which way the skin faces at p."""
    a = np.cross(out, [0, 0, 1.0]); a = a / np.linalg.norm(a) if np.linalg.norm(a) > .05 else np.array([1.0, 0, 0]); b = np.cross(out, a)
    thins = (coat_at(p - reach * a) - coat_at(p + reach * a)) * a + (coat_at(p - reach * b) - coat_at(p + reach * b)) * b; far = np.linalg.norm(thins)
    return thins / far if far > 1e-6 else np.zeros(3)
