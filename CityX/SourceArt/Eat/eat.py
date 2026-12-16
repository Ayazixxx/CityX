# EATING A THING OUT OF THE HAND AS ONE FULL-BODY CLIP (docs/SPECIES.md, "Eating"): the plastic a Plastivore heals with, and whatever another species eats after it.
#
# One clip, eat, 2.3 s: the right hand goes to the pocket behind the hip and comes out with the thing, brings it up end first, and the head comes forward and takes hold of
# it; it is bitten through, the hand pulling down and away as the head tears back; a second bite; the last of it pushed in with the fist at the lips; and the arm hangs
# again while the jaw works on.
#
# The thing here is a stand-in LENGTH long, shorter by each bite. The game moves the arm by how much longer or shorter the real one is and by where this face's mouth is
# (PlayerLocomotion.BringToMouth), and opens the mouth (Eater). Keep its moments and the stand-in's lengths in step with Weapons/Food/Eater.cs.
#
# Needs what Drink/can_drink.py needs, loaded before it, and ../standing_clips.py; eat_build.py does all of it.
#
# Positions in the character's own frame (Unity axes: x right, y up, z forward, metres, the ground at y 0).

import math

from mathutils import Matrix, Quaternion

SECONDS = 2.3

# The stand-in: how long it is whole, after the first bite and after the second.
LENGTHS = (0.42, 0.30, 0.19)

# The mouth on the head, as a drink's is (can_drink.py's MOUTH; the game's ClipMouth: keep the three in step).
MOUTH = V(0.0, -0.35 * math.sin(math.radians(22.0)), 0.33 * math.cos(math.radians(22.0)))
HEAD_REST = u_trs(tuple(to_unity(HEAD["head"])), Quaternion())

STAND = nodding(dict(READY, wrist=V(0.0, 0.0, 0.0)))

# How far the thing is turned about itself, degrees: which side of it the hand comes from. At this the hand runs nearly straight on from its forearm at every bite
# (looked for over every turn and tilt); at none the wrist was bent 60 degrees and the arm folded up on itself.
SPIN = -30.0

# The hand in the pocket behind the right hip.
POCKET = nodding(ikey((0.47, 1.14, -0.20), (-0.50, 1.04, 0.06), twist=10.0, hips=2.0, lean=2.0, chin=4.0, fist_pole=(0.7, 0.3, -1.0)))


def at_mouth(head, length, tilt, aside, inside, down=0.0):
    """The thing in the character's frame, its end `inside` the mouth (less than nothing: short of it) and `down` under it, going up into the face at `tilt` degrees from
    upright, its held end swung `aside` degrees round to the right."""
    s, c = math.sin(math.radians(tilt)), math.cos(math.radians(tilt))
    turn = Matrix.Rotation(math.radians(aside), 3, "Y") @ Matrix(((0.0, 0.0, -1.0), (s, c, 0.0), (c, -s, 0.0))) @ Matrix.Rotation(math.radians(SPIN), 3, "Y")
    along = turn @ V(0.0, 1.0, 0.0)
    m = turn.to_4x4()
    m.translation = head @ MOUTH + along * inside - V(0.0, down, 0.0) - along * length
    return m


def held_to(k, name, *place, **more):
    """Key `k` with the right hand where it holds the thing so at the mouth."""
    hold = EAT_HOLD.inverted()
    fit_hand(k, lambda head: at_mouth(head, *place, **more) @ hold, name, "head", HEAD_REST)
    return k


def build_keys():
    whole, once, twice = LENGTHS
    off = (-0.48, 1.06, 0.10)
    arm = dict(fist_pole=(0.55, -1.0, 0.25))

    def k(fist, **pose):
        return nodding(ikey(fist, off, **dict(arm, **pose)))

    # Out to the side and ahead on the way up: straight up from the pocket the thing went through the chest.
    round_the_side = nodding(ikey((0.52, 1.42, 0.40), off, wrist=(10.0, 20.0, 0.0), lean=1.0, chin=4.0, fist_pole=(0.7, -0.8, -0.5)))
    # At each bite what comes off is inside, so it is bitten through at the lips.
    raised = held_to(k((0.22, 1.80, 0.70), lean=0.0, chin=2.0), "before the mouth", whole, 60.0, 0.0, -0.16, down=0.05)
    bites = held_to(k((0.18, 1.86, 0.64), lean=7.0, chin=6.0, twist=-4.0), "the first bite", whole, 68.0, 0.0, whole - once)
    tears = held_to(k((0.22, 1.74, 0.72), lean=-3.0, chin=-13.0, twist=5.0), "torn off", once, 56.0, 4.0, -0.15, down=0.11)
    chews = held_to(k((0.22, 1.74, 0.72), lean=-1.0, chin=-4.0, twist=3.0), "chewing", once, 58.0, 2.0, -0.14, down=0.09)
    again = held_to(k((0.18, 1.90, 0.60), lean=7.0, chin=6.0, twist=-4.0), "the second bite", once, 70.0, 0.0, once - twice)
    tears_again = held_to(k((0.22, 1.78, 0.66), lean=-2.0, chin=-10.0, twist=4.0), "torn off again", twice, 60.0, 2.0, -0.13, down=0.10)
    pushed = held_to(k((0.14, 1.98, 0.52), lean=3.0, chin=-5.0), "the last of it", twice, 85.0, -14.0, 0.07)
    down = nodding(ikey((0.36, 1.45, 0.46), off, wrist=(0.0, -8.0, -6.0), lean=1.0, chin=2.0, fist_pole=(0.5, -1.0, -0.3)))

    def at(seconds):
        return seconds / SECONDS

    return [
        (0.0, STAND, None),
        (at(0.16), POCKET, "smooth"),
        (at(0.30), round_the_side, "linear"),
        (at(0.44), raised, "smooth"),
        (at(0.58), bites, "smooth"),
        (at(0.64), dict(bites), "linear"),
        (at(0.76), tears, "slow_in"),
        (at(0.92), chews, "smooth"),
        (at(1.06), again, "smooth"),
        (at(1.12), dict(again), "linear"),
        (at(1.24), tears_again, "slow_in"),
        (at(1.44), pushed, "smooth"),
        (at(1.54), dict(pushed), "linear"),
        (at(1.80), down, "smooth"),
        (at(2.10), STAND, "smooth"),
        (1.0, STAND, "linear"),
    ]


def bake_eating():
    return bake_standing("Eating", [("eat", SECONDS, build_keys)])
