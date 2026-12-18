"""A Cactarian's ribs (owner, 2026-12-17: "some slight indent lines for the vertical naturally occuring lines on a cactus"): how many run round each
part of the body, and where a point of the body is among them. A rib's crest is where its spines stand (spines.py); between two is a groove (skin.py).

Blender's axes: the body faces -Y, its left is +X. Only the left half is worked out; the right is its mirror."""
import numpy as np
from places import ARM, ELBOW, WRIST, HIP, KNEE, ANKLE
TRUNK, HEAD, ARMS, LEGS = 16, 20, 6, 8      # how many ribs run round each: about 10 cm apart on the trunk, 8 on a limb
HEAD_MIDDLE, HEAD_RADIUS = np.array([0, 0, 2.251]), .35


def upright(p):
    """Round the body's own upright axis (the trunk, the head): degrees from the front, and how far out."""
    return np.degrees(np.arctan2(np.abs(p[:, 0]), -p[:, 1])), np.hypot(p[:, 0], p[:, 1])


def limb(p, joints):
    """Round a limb, whose joints run from its top down: degrees from the front (90 outward), and how far from the nearest of its bones."""
    p = p.copy(); p[:, 0] = np.abs(p[:, 0]); best = None
    for j0, j1 in zip(joints, joints[1:]):
        j0, j1 = np.array(j0, float), np.array(j1, float); ax = (j1 - j0) / np.linalg.norm(j1 - j0); out = np.array([1., 0, 0]); out -= ax * (out @ ax); out /= np.linalg.norm(out)
        t = np.clip((p - j0) @ ax, 0, np.linalg.norm(j1 - j0)); v = p - (j0 + t[:, None] * ax); far = np.linalg.norm(v, axis=1); angle = np.degrees(np.arctan2(v @ out, -v[:, 1]))
        best = (angle, far) if best is None else (np.where(far < best[1], angle, best[0]), np.minimum(far, best[1]))
    return best


def arm(p): return limb(p, (ARM, ELBOW, WRIST))
def leg(p): return limb(p, (HIP, KNEE, ANKLE))


def groove(angle, radius, count):
    """How far a place is from the nearest groove, metres, and from the nearest crest as a share of the way between two (0 on the crest, 1 in the groove).
    A crest runs down the front, at 0 degrees."""
    along = angle / 360.0 * count; off = np.abs(along - np.round(along)); return (.5 - off) * 2 * np.pi * radius / count, off * 2
