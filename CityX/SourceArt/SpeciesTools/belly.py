"""The patch down the front of our trunk that a lizard person's pale belly is (LizardPerson/game_data.py), and a Beast's bare one
(BeastPerson: owner, 2026-12-17, "the hairless bit on the tummy should be the same size as the reptile's different colored scaled on its tummy")."""
import numpy as np


def ss(a, b, x): x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)


def belly(p):
    """How far each point is belly, 0 to 1. Blender's axes: the body faces -Y, metres."""
    return ss(.10, .17, -p[..., 1]) * (1 - ss(.15, .225, np.abs(p[..., 0]))) * ss(.80, .95, p[..., 2]) * (1 - ss(1.78, 1.86, p[..., 2]))
