"""Where a Beast's coat is, and where it is bare (owner, 2026-12-17: fur all over "except for on the face, tummy, hands, and feet", the bare
belly "the same size as the reptile's"). Blender's axes: the body faces -Y, its left is +X, metres."""
import os, sys, numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "SpeciesTools"))
from belly import belly, ss

HEAD_MIDDLE, HEAD_RADIUS = np.array([0, 0, 2.251]), .35
HANDS_AND_FEET = list(range(5, 16)) + list(range(18, 29)) + [31, 34]      # the bones' numbers: a hand and its fingers, a foot
# The face: bare this far round from straight ahead, and from this far under level to this far over it, degrees (each a soft edge).
FACE_ROUND, FACE_UNDER, FACE_OVER = (50, 62), (-50, -40), (26, 36)


def bare_of(body):
    """How far each point of our body is a hand's or a foot's, by the bones that hold it: body.npz."""
    share = np.zeros((len(body["co"]), 35))
    for k in range(4): np.add.at(share, (np.arange(len(share)), body["bones"][:, k]), body["weights"][:, k])
    return share[:, HANDS_AND_FEET].sum(1)


def on_body(p, bare):
    """How furred the body is at each point, 1 to 0: `bare` how far it is a hand's or a foot's."""
    return (1 - belly(p)) * (1 - ss(.35, .65, bare))


def on_head(p):
    """How furred the head is at each point of it (in the body's frame), 1 to 0: all of it but the face."""
    d = p - HEAD_MIDDLE; d = d / np.linalg.norm(d, axis=-1, keepdims=True)
    round_ = np.degrees(np.arctan2(np.abs(d[..., 0]), -d[..., 1])); up = np.degrees(np.arcsin(np.clip(d[..., 2], -1, 1)))
    return 1 - ss(FACE_ROUND[1], FACE_ROUND[0], round_) * ss(FACE_UNDER[0], FACE_UNDER[1], up) * ss(FACE_OVER[1], FACE_OVER[0], up)
