# THE VAULTS, as full-body clips for this body. Owner, 2026-11-19: the vaults "could use a lot of improvement"; 2026-12-06: "work on improving
# the vaulting", then of the first clip: "ok do the other vaults too". The game's vault moved the body over the obstacle on a path with its
# hands on the top and nothing else: "the legs hang while the body leans" (docs/CLIMBING.md). These are the body's own motion over it.
#
#   speed_l    a run carried over a fence: off the left foot, the left hand down on the top, the body tipped over that hand, the right leg
#              thrown up and over to the right with the left following tucked under it, down onto the right foot and running on
#   hurdle_r   a run carried over something low with no hand on it: off the left foot, the right leg out ahead over the top and the left
#              folded and brought through after it
#   kong       straight over on both hands, where there is no room to throw the legs out to the side (between two posts, through a
#              window): a dive onto the hands, the knees tucked up to the chest and through, the hands pushed off behind
#   high_l     over a wall as high as the chest: a jump with both hands on the top, the right one let go as the legs swing up and over to
#              the right past it, the body laid over the left, and a longer way down
#   step_r     over something too deep to clear in one: up onto it with the right foot, across on that one footfall, off the far side
#   ..._r/_l   each of the one-sided ones mirrored
#
# Each is written over its own REFERENCE obstacle (Move: `top` high, its middle `at` ahead of where the vault starts, `thick` through), in
# the world: the body really travels `travel` metres in `seconds`. The game moves the body itself (VaultClip: at a steady pace from where
# the vault starts to where it lands, and higher by however much the real obstacle is higher than the reference), so what is baked is the
# pose with that steady travel taken out: pose_at below. A hand or a foot on the top is put on the real top by the game
# (PlayerLocomotion.SetVaultHand, SetVaultFoot) between the events ev_plant and ev_release (the second hand of two, where it lets go
# first: ev_let_go); from ev_land on the body is the run's again and the clip only fades out of it. VaultClip.cs holds each move's
# numbers: change them in both.
#
# Needs the rig, octaslash_pose.py's solver and ../GetUp/getup_pose.py's keys and curves loaded first; vault_build.py does all three.
# Keys are in Unity axes (x right, y up, z forward, metres, the ground at y 0), the body running toward +z.


class Move:
    """A vault's reference obstacle, how far and how long the body travels over it, and the moments the game is told of."""

    def __init__(self, top, at, thick, seconds, travel, events, look=1.0, thinnest=0.1, deepest=0.5):
        self.top, self.at, self.thick, self.seconds, self.travel, self.events, self.look = top, at, thick, seconds, travel, events, look
        # The thinnest and the deepest tops the game gives the clip (VaultClip.For): what vault_checks tries it over.
        self.thinnest, self.deepest = thinnest, deepest

    @property
    def pace(self):
        return self.travel / self.seconds

    def travelled(self, t):
        """How far the game has carried the body by `t`: a steady pace."""
        return self.travel * max(0.0, min(1.0, t / self.seconds))


class Keys(list):
    """A clip's keys, and the move they are of."""

    def __init__(self, keys, move):
        super().__init__(keys)
        self.move = move


# --- over a fence on one hand ---

SPEED = Move(top=1.0, at=1.0, thick=0.2, seconds=0.66, travel=2.45, events=(("push", 0.10), ("plant", 0.14), ("release", 0.31), ("land", 0.53)))


def speed_vault():
    top, at, travel = SPEED.top, SPEED.at, SPEED.travel
    on_top = top + 0.09   # the wrist, the palm flat on the top
    hand_x = -0.42        # where the hand comes down, left of the run's line
    # The last stride: the left foot down ahead of the hips, the right leg behind, the left hand already going out for the top.
    stride = key(0.0, (0.0, 0.84, 0.0), (14, 0, 0), spine=(4, 0, 0), neck=(-6, 0, 0),
                 lh=hand((-0.36, 1.25, 0.50), (-0.6, -0.5, -0.6)),
                 rh=hand((0.50, 1.00, -0.15), (0.5, -0.2, -1.0)),
                 lf=foot((-0.14, ANKLE, 0.26), (-0.1, 0.2, 1.0), (0.0, 0.0, 1.0)),
                 rf=foot((0.16, 0.42, -0.34), (0.15, 0.1, 1.0), (0.0, -0.7, 0.7)))
    # The push: the left foot still down with its heel coming up, the right knee driving up and out, the hand over the top.
    push = then(stride, 0.10, hips=(0.07, 0.93, 0.37), body=(24, -12, -2), spine=(3, 0, 0), neck=(-9, 5, 0),
                lh=hand((hand_x + 0.02, on_top + 0.15, at - 0.14), (-0.7, 0.0, -0.7), (0.1, -0.2, 1.0)),
                rh=hand((0.68, 1.38, 0.15), (0.6, -0.3, -0.8)),
                lf=foot((-0.14, 0.16, 0.26), (-0.1, 0.2, 1.0), (0.0, -0.45, 0.9)),
                rf=foot((0.45, 0.78, 0.22), (0.3, 0.4, 1.0), (0.3, -0.5, 0.8)))
    # Off the ground as the hand comes down on the top: the body starts to tip over that arm, the right foot already as high as the top.
    takeoff = then(push, 0.14, hips=(0.12, 1.02, 0.52), body=(30, -22, -4), spine=(2, 0, 0), neck=(-12, 10, 0), head=(-4, 6, 0),
                   lh=hand((hand_x, on_top, at), (-0.7, 0.2, -0.7), (0.1, 0.0, 1.0)),
                   rh=hand((0.75, 1.75, 0.55), (0.6, -0.4, -0.7)),
                   lf=foot((-0.08, 0.27, 0.24), (-0.1, 0.1, 1.0), (0.0, -0.8, 0.6)),
                   rf=foot((0.62, 1.08, 0.58), (0.35, 0.5, 1.0), (0.5, 0.0, 0.85)))
    # Over the top: the weight on the left arm and the body laid over it on its side, the right leg out over the top ahead, the left
    # folded and following.
    over = then(takeoff, 0.26, hips=(0.40, top + 0.34, at - 0.04), body=(28, -50, -6), spine=(0, 4, 0), neck=(-10, 22, 0),
                head=(-6, 14, 4),
                lh=hand((hand_x, on_top, at), (-0.8, 0.3, -0.5), (0.1, 0.0, 1.0)),
                rh=hand((0.82, 2.08, 1.08), (0.5, -0.6, -0.6)),
                lf=foot((0.52, top + 0.06, 0.52), (0.6, 0.6, 0.6), (0.2, -0.7, 0.7)),
                rf=foot((1.13, top + 0.30, 1.30), (0.2, 0.3, 1.0), (0.6, 0.0, 0.8)))
    # The hand pushes off behind as the hips go past it; the left foot crosses the top, tucked up under the body.
    off = then(over, 0.31, hips=(0.37, top + 0.30, 1.15), body=(24, -42, -5), spine=(0, 4, 0), neck=(-8, 18, 0), head=(-4, 10, 2),
               lh=hand((hand_x, on_top + 0.02, at + 0.06), (-0.8, 0.3, -0.5), (0.1, 0.0, 1.0)),
               rh=hand((0.88, 2.00, 1.30), (0.5, -0.6, -0.6)),
               lf=foot((0.72, top + 0.27, 0.98), (0.2, 0.4, 1.0), (0.3, -0.5, 0.8)),
               rf=foot((0.95, top + 0.12, 1.62), (0.2, 0.4, 1.0), (0.4, -0.2, 0.9)))
    # Coming down: the body righting itself, the right foot reaching for the ground, the left leg past the top and still folded.
    down = then(off, 0.42, hips=(0.16, 1.08, 1.56), body=(16, -16, -2), spine=(3, 0, 0), neck=(-6, 6, 0), head=(0, 0, 0),
                lh=hand((-0.55, 1.30, 1.25), (-0.6, -0.2, -0.8)),
                rh=hand((0.62, 1.55, 1.75), (0.6, -0.4, -0.6)),
                lf=foot((0.30, 0.95, 1.42), (0.2, 0.2, 1.0), (0.1, -0.7, 0.7)),
                rf=foot((0.30, 0.52, 1.92), (0.1, 0.3, 1.0), (0.05, -0.3, 0.95)))
    # Down on the right foot, the left leg coming through behind it.
    contact = then(down, 0.53, hips=(0.03, 0.86, 1.97), body=(16, -3, 0), spine=(4, 0, 0), neck=(-8, 0, 0),
                   lh=hand((-0.50, 1.05, 2.15), (-0.5, -0.5, -0.7)),
                   rh=hand((0.50, 1.12, 1.85), (0.5, -0.2, -1.0)),
                   lf=foot((-0.12, 0.50, 1.70), (-0.1, 0.2, 1.0), (0.0, -0.7, 0.7)),
                   rf=foot((0.15, ANKLE, 2.12), (0.1, 0.2, 1.0), (0.0, 0.0, 1.0)))
    # The knee gives under the weight.
    sink = then(contact, 0.59, hips=(0.0, 0.79, 2.19), body=(18, 0, 0),
                lh=hand((-0.46, 1.10, 2.50), (-0.5, -0.5, -0.7)),
                rh=hand((0.48, 1.08, 2.10), (0.5, -0.2, -1.0)),
                lf=foot((-0.14, 0.38, 2.20), (-0.1, 0.3, 1.0), (0.0, -0.5, 0.85)),
                rf=foot((0.15, ANKLE, 2.12), (0.1, 0.2, 1.0), (0.0, 0.0, 1.0)))
    # Running on: off the right foot, the left reaching for the next stride.
    away = then(sink, SPEED.seconds, hips=(0.0, 0.84, travel), body=(14, 0, 0), spine=(4, 0, 0), neck=(-6, 0, 0),
                lh=hand((-0.45, 1.12, travel + 0.27), (-0.5, -0.5, -0.7)),
                rh=hand((0.46, 1.08, travel - 0.10), (0.5, -0.2, -1.0)),
                lf=foot((-0.15, 0.30, travel + 0.35), (-0.1, 0.4, 1.0), (0.0, -0.1, 1.0)),
                rf=foot((0.15, 0.20, 2.14), (0.1, 0.2, 1.0), (0.0, -0.6, 0.8)))
    return Keys([stride, push, takeoff, over, off, down, contact, sink, away], SPEED)


# --- over something low, no hand on it ---

HURDLE = Move(top=0.55, at=1.1, thick=0.2, seconds=0.56, travel=2.3, events=(("push", 0.09), ("land", 0.43)), look=0.9)


def hurdle():
    travel = HURDLE.travel
    # The last stride, as the speed vault's, but the arms are the run's: the left goes forward with the right leg.
    stride = key(0.0, (0.0, 0.84, 0.0), (14, 0, 0), spine=(4, 0, 0), neck=(-6, 0, 0),
                 lh=hand((-0.46, 1.05, -0.12), (-0.5, -0.2, -1.0)),
                 rh=hand((0.44, 1.15, 0.28), (0.5, -0.5, -0.7)),
                 lf=foot((-0.14, ANKLE, 0.26), (-0.1, 0.2, 1.0), (0.0, 0.0, 1.0)),
                 rf=foot((0.16, 0.42, -0.34), (0.15, 0.1, 1.0), (0.0, -0.7, 0.7)))
    # The push off the left foot, the right knee driving up and ahead.
    push = then(stride, 0.09, hips=(0.0, 0.93, 0.37), body=(16, 0, 3), spine=(4, 0, -4),
                lh=hand((-0.44, 1.38, 0.72), (-0.6, -0.5, -0.6)),
                rh=hand((0.50, 1.16, 0.24), (0.5, -0.2, -1.0)),
                lf=foot((-0.14, 0.16, 0.26), (-0.1, 0.2, 1.0), (0.0, -0.45, 0.9)),
                rf=foot((0.16, 0.60, 0.44), (0.1, 0.5, 1.0), (0.0, -0.4, 0.9)))
    # Off the ground: the right leg reaching out over the top, the left arm thrown out with it.
    takeoff = then(push, 0.15, hips=(0.0, 1.03, 0.62), body=(18, 0, 5), spine=(4, 0, -8), neck=(-8, 0, 3),
                   lh=hand((-0.40, 1.72, 1.20), (-0.6, -0.5, -0.5)),
                   rh=hand((0.56, 1.32, 0.46), (0.5, -0.1, -1.0)),
                   lf=foot((-0.14, 0.26, 0.30), (-0.1, 0.1, 1.0), (0.0, -0.85, 0.5)),
                   rf=foot((0.16, 0.92, 1.20), (0.1, 0.6, 1.0), (0.0, 0.2, 1.0)))
    # Over it: the right leg out ahead nearly straight, the left folded behind, its knee down and its heel up.
    over = then(takeoff, 0.27, hips=(0.0, 1.15, 1.10), body=(30, 0, 6), spine=(6, 0, -10), neck=(-18, 0, 4),
                lh=hand((-0.36, 1.84, 1.84), (-0.6, -0.5, -0.4)),
                rh=hand((0.58, 1.50, 0.98), (0.6, 0.0, -1.0)),
                lf=foot((-0.16, 0.96, 0.50), (-0.15, -1.0, 0.3), (0.0, -0.9, 0.2)),
                rf=foot((0.16, 0.92, 1.76), (0.1, 0.7, 0.7), (0.0, 0.3, 1.0)))
    # The left leg brought through over the top, folded, as the right reaches for the ground.
    through = then(over, 0.35, hips=(0.0, 1.10, 1.44), body=(24, 0, 2), spine=(4, 0, -4), neck=(-12, 0, 2),
                   lh=hand((-0.44, 1.60, 1.95), (-0.6, -0.4, -0.6)),
                   rh=hand((0.56, 1.36, 1.30), (0.5, -0.2, -0.9)),
                   lf=foot((-0.16, 0.90, 1.06), (-0.1, 0.0, 1.0), (0.0, -0.9, 0.3)),
                   rf=foot((0.15, 0.50, 2.02), (0.1, 0.5, 1.0), (0.0, -0.2, 1.0)))
    # Down on the right foot.
    contact = then(through, 0.43, hips=(0.0, 0.88, 1.77), body=(16, 0, 0), spine=(4, 0, 0), neck=(-6, 0, 0),
                   lh=hand((-0.48, 1.12, 1.80), (-0.5, -0.3, -0.9)),
                   rh=hand((0.46, 1.18, 2.02), (0.5, -0.5, -0.7)),
                   lf=foot((-0.14, 0.52, 1.50), (-0.1, 0.2, 1.0), (0.0, -0.7, 0.7)),
                   rf=foot((0.15, ANKLE, 1.95), (0.1, 0.2, 1.0), (0.0, 0.0, 1.0)))
    sink = then(contact, 0.49, hips=(0.0, 0.80, 2.01), body=(17, 0, 0),
                lh=hand((-0.48, 1.04, 1.90), (-0.5, -0.2, -1.0)),
                rh=hand((0.44, 1.14, 2.30), (0.5, -0.5, -0.7)),
                lf=foot((-0.14, 0.38, 2.04), (-0.1, 0.3, 1.0), (0.0, -0.5, 0.85)),
                rf=foot((0.15, ANKLE, 1.95), (0.1, 0.2, 1.0), (0.0, 0.0, 1.0)))
    away = then(sink, HURDLE.seconds, hips=(0.0, 0.84, travel), body=(14, 0, 0),
                lh=hand((-0.46, 1.08, travel - 0.10), (-0.5, -0.2, -1.0)),
                rh=hand((0.45, 1.12, travel + 0.27), (0.5, -0.5, -0.7)),
                lf=foot((-0.15, 0.30, travel + 0.35), (-0.1, 0.4, 1.0), (0.0, -0.1, 1.0)),
                rf=foot((0.15, 0.20, 1.97), (0.1, 0.2, 1.0), (0.0, -0.6, 0.8)))
    return Keys([stride, push, takeoff, over, through, contact, sink, away], HURDLE)


# --- straight over on both hands ---

KONG = Move(top=1.0, at=1.6, thick=0.2, seconds=0.90, travel=3.33, events=(("push", 0.08), ("plant", 0.13), ("release", 0.30), ("land", 0.72)))


def kong():
    top, at, travel = KONG.top, KONG.at, KONG.travel
    on_top = top + 0.09
    aside = 0.30
    stride = key(0.0, (0.0, 0.84, 0.0), (16, 0, 0), spine=(4, 0, 0), neck=(-8, 0, 0),
                 lh=hand((-0.42, 1.05, 0.25), (-0.6, -0.5, -0.6)),
                 rh=hand((0.42, 1.05, 0.25), (0.6, -0.5, -0.6)),
                 lf=foot((-0.14, ANKLE, 0.26), (-0.1, 0.2, 1.0), (0.0, 0.0, 1.0)),
                 rf=foot((0.16, 0.42, -0.34), (0.15, 0.1, 1.0), (0.0, -0.7, 0.7)))
    # The push off the left foot: the body thrown forward and down at the top, both arms out for it.
    push = then(stride, 0.08, hips=(0.0, 0.90, 0.30), body=(32, 0, 0), spine=(6, 0, 0), neck=(-18, 0, 0),
                lh=hand((-aside - 0.04, on_top + 0.16, at - 0.42), (-0.4, -0.3, -1.0), (0.0, -0.2, 1.0)),
                rh=hand((aside + 0.04, on_top + 0.16, at - 0.42), (0.4, -0.3, -1.0), (0.0, -0.2, 1.0)),
                lf=foot((-0.14, 0.17, 0.26), (-0.1, 0.2, 1.0), (0.0, -0.5, 0.85)),
                rf=foot((0.16, 0.40, 0.20), (0.1, 0.4, 1.0), (0.0, -0.7, 0.7)))
    # The hands come down on the top, the hips still well behind them and rising.
    plant = then(push, 0.13, hips=(0.0, 1.02, 0.48), body=(48, 0, 0), spine=(6, 0, 0), neck=(-26, 0, 0), head=(-8, 0, 0),
                 lh=hand((-aside, on_top, at), (-0.3, 0.3, -1.0), (0.0, 0.0, 1.0)),
                 rh=hand((aside, on_top, at), (0.3, 0.3, -1.0), (0.0, 0.0, 1.0)),
                 lf=foot((-0.14, 0.34, 0.20), (-0.1, 0.1, 1.0), (0.0, -0.9, 0.4)),
                 rf=foot((0.15, 0.52, 0.36), (0.1, 0.3, 1.0), (0.0, -0.8, 0.6)))
    # On the hands: the hips up over the height of the top, the knees coming up under the chest.
    support = then(plant, 0.22, hips=(0.0, 1.27, 0.81), body=(62, 0, 0), spine=(8, 0, 0), neck=(-32, 0, 0), head=(-10, 0, 0),
                   lf=foot((-0.15, 0.90, 0.70), (-0.12, 0.2, 1.0), (0.0, -0.8, 0.5)),
                   rf=foot((0.15, 0.96, 0.82), (0.12, 0.2, 1.0), (0.0, -0.8, 0.5)))
    # The push off the top: the shoulders past the hands, the knees up at the chest and the feet following them through.
    off = then(support, 0.30, hips=(0.0, 1.42, 1.11), body=(74, 0, 0), spine=(8, 0, 0), neck=(-36, 0, 0), head=(-12, 0, 0),
               lh=hand((-aside, on_top + 0.02, at + 0.03), (-0.3, 0.5, -1.0), (0.0, 0.0, 1.0)),
               rh=hand((aside, on_top + 0.02, at + 0.03), (0.3, 0.5, -1.0), (0.0, 0.0, 1.0)),
               lf=foot((-0.15, 1.12, 1.20), (-0.12, 0.2, 1.0), (0.0, -0.1, 1.0)),
               rf=foot((0.15, 1.14, 1.26), (0.12, 0.2, 1.0), (0.0, -0.1, 1.0)))
    # The feet come over the edge under the hips.
    clear = then(off, 0.36, hips=(0.0, 1.52, 1.33), body=(66, 0, 0), spine=(8, 0, 0), neck=(-32, 0, 0), head=(-10, 0, 0),
                 lh=hand((-0.44, 1.32, 1.50), (-0.4, 0.5, -1.0)),
                 rh=hand((0.44, 1.32, 1.50), (0.4, 0.5, -1.0)),
                 lf=foot((-0.15, 1.21, 1.46), (-0.12, 0.2, 1.0), (0.0, -0.1, 1.0)),
                 rf=foot((0.15, 1.22, 1.52), (0.12, 0.2, 1.0), (0.0, -0.1, 1.0)))
    # Over the top, tucked: the feet under the hips, the arms left behind.
    over = then(clear, 0.43, hips=(0.0, 1.56, 1.60), body=(50, 0, 0), spine=(6, 0, 0), neck=(-24, 0, 0), head=(-6, 0, 0),
                lh=hand((-0.50, 1.58, 1.70), (-0.5, 0.4, -1.0)),
                rh=hand((0.50, 1.58, 1.70), (0.5, 0.4, -1.0)),
                lf=foot((-0.15, 1.22, 1.74), (-0.12, 0.2, 1.0), (0.0, -0.2, 1.0)),
                rf=foot((0.15, 1.22, 1.82), (0.12, 0.2, 1.0), (0.0, -0.2, 1.0)))
    # Opening out for the ground: the right leg reaching down ahead, the chest coming up, the arms out.
    reach = then(over, 0.57, hips=(0.0, 1.30, 2.11), body=(28, 0, 0), spine=(4, 0, 0), neck=(-12, 0, 0), head=(0, 0, 0),
                 lh=hand((-0.66, 1.50, 2.20), (-0.8, -0.2, -0.6)),
                 rh=hand((0.66, 1.50, 2.20), (0.8, -0.2, -0.6)),
                 lf=foot((-0.15, 0.96, 2.14), (-0.1, 0.3, 1.0), (0.0, -0.6, 0.8)),
                 rf=foot((0.15, 0.62, 2.42), (0.1, 0.4, 1.0), (0.0, -0.3, 1.0)))
    contact = then(reach, 0.72, hips=(0.0, 0.86, 2.66), body=(18, 0, 0), spine=(4, 0, 0), neck=(-8, 0, 0),
                   lh=hand((-0.48, 1.12, 2.90), (-0.5, -0.5, -0.7)),
                   rh=hand((0.50, 1.10, 2.52), (0.5, -0.2, -1.0)),
                   lf=foot((-0.14, 0.50, 2.40), (-0.1, 0.2, 1.0), (0.0, -0.7, 0.7)),
                   rf=foot((0.15, ANKLE, 2.84), (0.1, 0.2, 1.0), (0.0, 0.0, 1.0)))
    sink = then(contact, 0.79, hips=(0.0, 0.78, 2.92), body=(19, 0, 0),
                lh=hand((-0.46, 1.10, 3.22), (-0.5, -0.5, -0.7)),
                rh=hand((0.48, 1.06, 2.80), (0.5, -0.2, -1.0)),
                lf=foot((-0.14, 0.38, 2.94), (-0.1, 0.3, 1.0), (0.0, -0.5, 0.85)),
                rf=foot((0.15, ANKLE, 2.84), (0.1, 0.2, 1.0), (0.0, 0.0, 1.0)))
    away = then(sink, KONG.seconds, hips=(0.0, 0.84, travel), body=(14, 0, 0), spine=(4, 0, 0), neck=(-6, 0, 0),
                lh=hand((-0.45, 1.12, travel + 0.27), (-0.5, -0.5, -0.7)),
                rh=hand((0.46, 1.08, travel - 0.10), (0.5, -0.2, -1.0)),
                lf=foot((-0.15, 0.30, travel + 0.35), (-0.1, 0.4, 1.0), (0.0, -0.1, 1.0)),
                rf=foot((0.15, 0.20, 2.86), (0.1, 0.2, 1.0), (0.0, -0.6, 0.8)))
    return Keys([stride, push, plant, support, off, clear, over, reach, contact, sink, away], KONG)


# --- over a wall as high as the chest, on both hands ---

HIGH = Move(top=1.7, at=1.3, thick=0.2, seconds=1.05, travel=3.15,
            events=(("push", 0.12), ("plant", 0.20), ("let_go", 0.29), ("release", 0.52), ("land", 0.85)), look=1.5)


def high_vault():
    top, at, travel = HIGH.top, HIGH.at, HIGH.travel
    on_top = top + 0.09
    left_x, right_x = -0.42, 0.22
    stride = key(0.0, (0.0, 0.84, 0.0), (12, 0, 0), spine=(4, 0, 0), neck=(-10, 0, 0),
                 lh=hand((-0.42, 1.30, 0.42), (-0.6, -0.6, -0.5)),
                 rh=hand((0.42, 1.24, 0.36), (0.6, -0.6, -0.5)),
                 lf=foot((-0.14, ANKLE, 0.24), (-0.1, 0.2, 1.0), (0.0, 0.0, 1.0)),
                 rf=foot((0.16, 0.42, -0.30), (0.15, 0.1, 1.0), (0.0, -0.7, 0.7)))
    # The gather: down onto the left leg, both arms going up for the top, the right knee coming through.
    gather = then(stride, 0.12, hips=(0.03, 0.80, 0.36), body=(18, -4, 0), spine=(4, 0, 0), neck=(-16, 0, 0),
                  lh=hand((left_x, on_top + 0.12, at - 0.38), (-0.8, 0.2, -0.5), (0.0, 0.3, 1.0)),
                  rh=hand((right_x + 0.04, on_top + 0.08, at - 0.40), (0.8, 0.2, -0.5), (0.0, 0.3, 1.0)),
                  lf=foot((-0.14, 0.15, 0.24), (-0.1, 0.3, 1.0), (0.0, -0.3, 0.95)),
                  rf=foot((0.26, 0.40, 0.30), (0.3, 0.3, 1.0), (0.1, -0.6, 0.8)))
    # Off the ground with both hands on the top, the right knee already out to the side.
    plant = then(gather, 0.20, hips=(0.10, 1.10, 0.60), body=(14, -12, -4), spine=(2, 0, 0), neck=(-14, 6, 0),
                 lh=hand((left_x, on_top, at), (-0.8, 0.5, -0.3), (0.1, 0.0, 1.0)),
                 rh=hand((right_x, on_top, at), (0.8, 0.5, -0.3), (0.0, 0.0, 1.0)),
                 lf=foot((-0.08, 0.34, 0.32), (-0.1, 0.1, 1.0), (0.0, -0.85, 0.5)),
                 rf=foot((0.56, 0.92, 0.50), (0.7, 0.5, 0.5), (0.5, -0.3, 0.8)))
    # Pulled up on the arms in front of the wall: the forward way taken up into the rise, the hips swinging up to the right, the right
    # hand off the top to let the legs by.
    rise = then(plant, 0.31, hips=(0.30, 1.75, 0.80), body=(20, -36, -6), spine=(0, 4, 0), neck=(-12, 16, 0), head=(-4, 8, 0),
                lh=hand((left_x, on_top, at), (-0.8, 0.4, -0.4), (0.1, 0.0, 1.0)),
                rh=hand((0.36, top + 0.55, at - 0.10), (0.8, 0.2, -0.5)),
                lf=foot((0.30, 1.22, 0.42), (0.4, 0.2, 0.9), (0.2, -0.8, 0.5)),
                rf=foot((0.98, 1.84, 0.72), (0.6, 0.5, 0.6), (0.7, 0.0, 0.7)))
    # As high as the top: the body tipping over the left hand, the right leg already over the top.
    crest = then(rise, 0.38, hips=(0.42, top + 0.32, 0.95), body=(24, -52, -8), spine=(0, 6, 0), neck=(-10, 22, 0), head=(-6, 12, 2),
                 lh=hand((left_x, on_top, at), (-0.8, 0.2, -0.5), (0.1, 0.0, 1.0)),
                 rh=hand((0.48, top + 0.80, at + 0.10), (0.8, -0.2, -0.5)),
                 lf=foot((0.50, top - 0.12, 0.52), (0.6, 0.4, 0.7), (0.2, -0.8, 0.5)),
                 rf=foot((1.14, top + 0.34, 1.12), (0.4, 0.4, 0.8), (0.7, 0.0, 0.7)))
    # Over the top: the weight on the left arm, the body laid over it, the right leg out over the top and the left folded behind it.
    over = then(crest, 0.433, hips=(0.48, top + 0.36, at - 0.03), body=(26, -60, -8), spine=(0, 6, 0), neck=(-10, 24, 0), head=(-6, 14, 4),
                lh=hand((left_x, on_top, at), (-0.8, 0.3, -0.5), (0.1, 0.0, 1.0)),
                rh=hand((0.50, top + 0.95, at + 0.60), (0.8, -0.3, -0.5)),
                lf=foot((0.62, top + 0.12, 0.88), (0.6, 0.6, 0.6), (0.2, -0.7, 0.7)),
                rf=foot((1.18, top + 0.34, 1.56), (0.2, 0.3, 1.0), (0.6, 0.0, 0.8)))
    # The left hand pushes off behind; the left foot crosses the top tucked up under the body.
    off = then(over, 0.52, hips=(0.45, top + 0.30, 1.56), body=(22, -48, -6), spine=(0, 4, 0), neck=(-8, 18, 0), head=(-4, 10, 2),
               lh=hand((left_x, on_top + 0.02, at + 0.05), (-0.8, 0.3, -0.5), (0.1, 0.0, 1.0)),
               rh=hand((0.66, top + 0.85, 2.12), (0.8, -0.3, -0.5)),
               lf=foot((0.80, top + 0.28, 1.24), (0.2, 0.4, 1.0), (0.3, -0.5, 0.8)),
               rf=foot((1.02, top + 0.12, 1.98), (0.2, 0.4, 1.0), (0.4, -0.2, 0.9)))
    # Past the top: the left foot still tucked up beside the hips until it is clear of the far edge, wherever the ground past it is.
    past = then(off, 0.60, hips=(0.36, top + 0.18, 1.80), body=(20, -34, -4), spine=(1, 2, 0), neck=(-8, 12, 0), head=(-2, 6, 0),
                lh=hand((-0.56, top + 0.50, 1.62), (-0.8, 0.0, -0.6)),
                rh=hand((0.70, top + 0.62, 2.22), (0.8, -0.3, -0.5)),
                lf=foot((0.66, top + 0.22, 1.70), (0.4, 0.3, 1.0), (0.2, -0.6, 0.75)),
                rf=foot((0.78, 1.48, 2.22), (0.2, 0.4, 1.0), (0.2, -0.3, 0.9)))
    # The way down: the body righting itself, the arms up, the right foot reaching for the ground.
    down = then(past, 0.70, hips=(0.18, 1.42, 2.10), body=(14, -14, -2), spine=(3, 0, 0), neck=(-6, 6, 0), head=(0, 0, 0),
                lh=hand((-0.64, 1.92, 1.98), (-0.7, -0.4, -0.6)),
                rh=hand((0.68, 1.98, 2.30), (0.7, -0.4, -0.6)),
                lf=foot((0.30, 1.30, 1.95), (0.2, 0.3, 1.0), (0.1, -0.7, 0.7)),
                rf=foot((0.28, 0.78, 2.40), (0.1, 0.3, 1.0), (0.05, -0.4, 0.9)))
    contact = then(down, 0.85, hips=(0.03, 0.84, 2.55), body=(20, -2, 0), spine=(4, 0, 0), neck=(-10, 0, 0),
                   lh=hand((-0.54, 1.22, 2.73), (-0.6, -0.4, -0.7)),
                   rh=hand((0.54, 1.22, 2.57), (0.6, -0.4, -0.7)),
                   lf=foot((-0.12, 0.44, 2.35), (-0.1, 0.2, 1.0), (0.0, -0.7, 0.7)),
                   rf=foot((0.15, ANKLE, 2.73), (0.1, 0.2, 1.0), (0.0, 0.0, 1.0)))
    # A longer way down than a fence: the knee gives further.
    sink = then(contact, 0.93, hips=(0.0, 0.70, 2.79), body=(26, 0, 0), neck=(-14, 0, 0),
                lh=hand((-0.48, 1.00, 3.07), (-0.5, -0.5, -0.7)),
                rh=hand((0.50, 0.98, 2.85), (0.5, -0.3, -0.9)),
                lf=foot((-0.14, 0.30, 2.75), (-0.1, 0.3, 1.0), (0.0, -0.5, 0.85)),
                rf=foot((0.15, ANKLE, 2.73), (0.15, 0.2, 1.0), (0.0, 0.0, 1.0)))
    away = then(sink, HIGH.seconds, hips=(0.0, 0.84, travel), body=(14, 0, 0), spine=(4, 0, 0), neck=(-6, 0, 0),
                lh=hand((-0.45, 1.12, travel + 0.27), (-0.5, -0.5, -0.7)),
                rh=hand((0.46, 1.08, travel - 0.10), (0.5, -0.2, -1.0)),
                lf=foot((-0.15, 0.30, travel + 0.35), (-0.1, 0.4, 1.0), (0.0, -0.1, 1.0)),
                rf=foot((0.15, 0.20, 2.75), (0.1, 0.2, 1.0), (0.0, -0.6, 0.8)))
    return Keys([stride, gather, plant, rise, crest, over, off, past, down, contact, sink, away], HIGH)



# --- onto and off something too deep to clear ---

STEP = Move(top=0.9, at=1.5, thick=1.2, seconds=0.90, travel=3.6, events=(("push", 0.09), ("plant", 0.31), ("release", 0.46), ("land", 0.74)), look=1.2,
            thinnest=0.5, deepest=1.6)


def step_vault():
    top, at, travel = STEP.top, STEP.at, STEP.travel
    on_top = top + ANKLE
    stride = key(0.0, (0.0, 0.84, 0.0), (14, 0, 0), spine=(4, 0, 0), neck=(-6, 0, 0),
                 lh=hand((-0.46, 1.05, -0.12), (-0.5, -0.2, -1.0)),
                 rh=hand((0.44, 1.15, 0.28), (0.5, -0.5, -0.7)),
                 lf=foot((-0.14, ANKLE, 0.26), (-0.1, 0.2, 1.0), (0.0, 0.0, 1.0)),
                 rf=foot((0.16, 0.42, -0.34), (0.15, 0.1, 1.0), (0.0, -0.7, 0.7)))
    push = then(stride, 0.09, hips=(0.0, 0.95, 0.36), body=(18, 0, 3), spine=(4, 0, -4),
                lh=hand((-0.44, 1.42, 0.72), (-0.6, -0.5, -0.6)),
                rh=hand((0.50, 1.20, 0.24), (0.5, -0.2, -1.0)),
                lf=foot((-0.14, 0.16, 0.26), (-0.1, 0.2, 1.0), (0.0, -0.45, 0.9)),
                rf=foot((0.16, 0.78, 0.40), (0.1, 0.6, 1.0), (0.0, -0.3, 0.95)))
    # Off the ground: the right knee up over the edge, the foot going for the top.
    takeoff = then(push, 0.15, hips=(0.0, 1.14, 0.60), body=(20, 0, 5), spine=(4, 0, -8), neck=(-8, 0, 3),
                   lh=hand((-0.42, 1.86, 1.12), (-0.6, -0.5, -0.5)),
                   rh=hand((0.56, 1.46, 0.46), (0.5, -0.1, -1.0)),
                   lf=foot((-0.14, 0.44, 0.36), (-0.1, 0.1, 1.0), (0.0, -0.85, 0.5)),
                   rf=foot((0.16, 1.22, 0.95), (0.1, 0.7, 0.8), (0.0, 0.2, 1.0)))
    # Rising over the edge: the left leg trailing out behind, its knee not yet brought up to it.
    rising = then(takeoff, 0.23, hips=(0.0, 1.38, 0.92), body=(21, 0, 5), spine=(4, 0, -7), neck=(-8, 0, 3),
                  lh=hand((-0.42, 1.96, 1.44), (-0.6, -0.5, -0.5)),
                  rh=hand((0.57, 1.62, 0.74), (0.6, 0.0, -1.0)),
                  lf=foot((-0.15, 0.88, 0.38), (-0.1, -0.6, 0.6), (0.0, -0.9, 0.2)),
                  rf=foot((0.16, 1.20, 1.34), (0.1, 0.7, 0.8), (0.0, 0.1, 1.0)))
    # The right foot down on the top, the left leg folded up behind and clear of the edge.
    on = then(rising, 0.31, hips=(0.0, 1.50, 1.24), body=(22, 0, 4), spine=(4, 0, -6), neck=(-8, 0, 2),
              lh=hand((-0.42, 2.02, 1.72), (-0.6, -0.5, -0.5)),
              rh=hand((0.58, 1.86, 1.12), (0.6, 0.0, -1.0)),
              lf=foot((-0.15, 1.30, 0.78), (-0.1, -1.0, 0.2), (0.0, -0.9, 0.3)),
              rf=foot((0.15, on_top, at), (0.1, 0.5, 1.0), (0.0, 0.0, 1.0)))
    # Over the foot: the left leg coming through.
    over = then(on, 0.375, hips=(0.0, 1.52, 1.50), body=(20, 0, 0), spine=(4, 0, 0), neck=(-8, 0, 0),
                lh=hand((-0.48, 1.86, 1.66), (-0.6, -0.3, -0.8)),
                rh=hand((0.52, 1.82, 1.62), (0.6, -0.3, -0.8)),
                lf=foot((-0.15, 1.22, 1.22), (-0.1, 0.1, 1.0), (0.0, -0.8, 0.5)),
                rf=foot((0.15, on_top, at), (0.1, 0.5, 1.0), (0.0, 0.0, 1.0)))
    # Off the right foot, out over the far edge, the left leg reaching ahead.
    off = then(over, 0.46, hips=(0.0, 1.63, 1.84), body=(16, 0, -4), spine=(4, 0, 6), neck=(-8, 0, -2),
               lh=hand((-0.54, 1.96, 1.76), (-0.5, -0.1, -1.0)),
               rh=hand((0.44, 2.12, 2.36), (0.6, -0.5, -0.5)),
               lf=foot((-0.15, 1.22, 2.30), (-0.1, 0.6, 0.9), (0.0, 0.1, 1.0)),
               rf=foot((0.15, on_top + 0.07, at + 0.02), (0.1, 0.2, 1.0), (0.0, -0.8, 0.6)))
    # In the air past it: the left leg down ahead for the ground, the right trailing.
    fly = then(off, 0.59, hips=(0.0, 1.50, 2.36), body=(16, 0, -5), spine=(4, 0, 8), neck=(-8, 0, -3),
               lh=hand((-0.58, 1.82, 2.24), (-0.5, 0.0, -1.0)),
               rh=hand((0.40, 2.06, 2.98), (0.6, -0.5, -0.4)),
               lf=foot((-0.15, 0.92, 2.76), (-0.1, 0.4, 1.0), (0.0, -0.3, 1.0)),
               rf=foot((0.15, 1.26, 2.02), (0.1, -0.4, 1.0), (0.0, -0.5, 0.85)))
    contact = then(fly, 0.74, hips=(0.0, 0.86, 2.96), body=(18, 0, 0), spine=(4, 0, 0), neck=(-8, 0, 0),
                   lh=hand((-0.46, 1.16, 3.20), (-0.5, -0.5, -0.7)),
                   rh=hand((0.48, 1.14, 3.00), (0.5, -0.3, -0.9)),
                   lf=foot((-0.15, ANKLE, 3.12), (-0.1, 0.2, 1.0), (0.0, 0.0, 1.0)),
                   rf=foot((0.14, 0.78, 2.66), (0.1, 0.2, 1.0), (0.0, -0.8, 0.6)))
    sink = then(contact, 0.81, hips=(0.0, 0.76, 3.24), body=(20, 0, 0),
                lh=hand((-0.44, 1.12, 3.52), (-0.5, -0.5, -0.7)),
                rh=hand((0.48, 1.02, 3.12), (0.5, -0.2, -1.0)),
                lf=foot((-0.15, ANKLE, 3.12), (-0.1, 0.2, 1.0), (0.0, 0.0, 1.0)),
                rf=foot((0.14, 0.38, 3.26), (0.1, 0.3, 1.0), (0.0, -0.5, 0.85)))
    away = then(sink, STEP.seconds, hips=(0.0, 0.84, travel), body=(14, 0, 0), spine=(4, 0, 0), neck=(-6, 0, 0),
                lh=hand((-0.46, 1.08, travel - 0.10), (-0.5, -0.2, -1.0)),
                rh=hand((0.45, 1.12, travel + 0.27), (0.5, -0.5, -0.7)),
                lf=foot((-0.15, 0.20, 3.14), (-0.1, 0.2, 1.0), (0.0, -0.6, 0.8)),
                rf=foot((0.15, 0.30, travel + 0.35), (0.1, 0.4, 1.0), (0.0, -0.1, 1.0)))
    return Keys([stride, push, takeoff, rising, on, over, off, fly, contact, sink, away], STEP)


def mirrored(keys):
    """The same move to the other side: left for right, x for -x, the rolls and the yaws the other way."""
    def side(v):
        return None if v is None else (-v[0], v[1], v[2])

    def limb(l):
        return None if l is None else (side(l[0]), side(l[1]), side(l[2]))

    def turn(a):
        return (a[0], -a[1], -a[2])

    out = []
    for k in keys:
        out.append({"t": k["t"], "hips": side(k["hips"]), "body": turn(k["body"]), "spine": turn(k["spine"]), "neck": turn(k["neck"]),
                    "head": turn(k["head"]), "lh": limb(k["rh"]), "rh": limb(k["lh"]), "lf": limb(k["rf"]), "rf": limb(k["lf"])})
    return Keys(out, keys.move)


CLIPS = (("speed_l", speed_vault()), ("speed_r", mirrored(speed_vault())),
         ("hurdle_r", hurdle()), ("hurdle_l", mirrored(hurdle())),
         ("kong", kong()),
         ("high_l", high_vault()), ("high_r", mirrored(high_vault())),
         ("step_r", step_vault()), ("step_l", mirrored(step_vault())))


# A foot or a hand going from one low place to another is lifted on the way by getup_pose's _limb; a vault's feet are in the air on purpose.
LIFT = 0.0


RUN_ON = 0.12


def _moved(k, t, ahead):
    def along(v):
        return (v[0], v[1], v[2] + ahead)

    def limb(l):
        return (along(l[0]), l[1], l[2])

    return dict(k, t=t, hips=along(k["hips"]), lh=limb(k["lh"]), rh=limb(k["rh"]), lf=limb(k["lf"]), rf=limb(k["rf"]))


def in_the_run(keys):
    """The keys with the run they are cut out of either side of them: the first as it was RUN_ON seconds before and the last as it will be
    that long after, at the vault's pace. Without them the curves through the keys start and end still, and a body the game carries at a
    steady pace would hang back for a moment at each end."""
    pace = keys.move.pace
    return [_moved(keys[0], -RUN_ON, -pace * RUN_ON)] + list(keys) + [_moved(keys[-1], keys[-1]["t"] + RUN_ON, pace * RUN_ON)]


def world_pose_at(keys, t):
    """The pose at `t` over the reference obstacle, the body really travelling."""
    return _pose_at(in_the_run(keys), t)


def pose_at(keys, t):
    """The pose at `t` with the body's steady travel taken out: what is baked, and what the game plays on a body it moves itself."""
    P = world_pose_at(keys, t)
    back = keys.move.travelled(t)
    x, y, z = P["hips"]
    P["hips"] = (x, y, z - back)
    for name in ("free", "right"):
        hx, hy, hz = P[name]["hand"]
        P[name] = dict(P[name], hand=(hx, hy, hz - back))
    return P


# --- checks: a vault's own ---

LAND_PAST_THE_EDGE = 0.65   # the game's nearest landing: this far past the obstacle's far edge (VaultProbe: the body's radius and 0.35)


def _in_the_obstacle(point, radius, near, far, top):
    """How far a ball round `point` (Blender axes) is inside an obstacle from `near` to `far` ahead and `top` high; negative clear of it."""
    ahead, up = -point.y, point.z
    if up <= top and near <= ahead <= far:
        return radius + min(top - up, ahead - near, far - ahead)
    beside = max(near - ahead, ahead - far, 0.0)
    above = max(up - top, 0.0)
    return radius - math.hypot(beside, above)


def _time_of(move, name):
    return int(round(dict(move.events)[name] * FPS)) / float(FPS)


def carried(move, t, to_the_top, past_the_top):
    """How far the GAME has carried the body with the clip at `t`, over an obstacle whose middle is `to_the_top` ahead of the start and
    whose landing is `past_the_top` beyond that: at one pace to the middle of the top, at another from there to the landing, and at the
    clip's own from there on (VaultClip.Timing)."""
    over, land = move.seconds * move.at / move.travel, _time_of(move, "land")
    if t <= over:
        return to_the_top * t / over
    if t <= land:
        return to_the_top + past_the_top * (t - over) / (land - over)
    return to_the_top + past_the_top + move.pace * (t - land)


def scenarios(move):
    """The obstacles a clip is checked over, each (name, how far ahead of the start its middle is, its thickness, how far past its middle
    the landing is): its own reference with the landing where the clip comes down by itself, the same with the game's nearest landing,
    and the thinnest and the deepest tops the game gives it, their near face where the reference's is, landed as near as the game
    lands; and its own begun from further off and from close up."""
    own = move.pace * (_time_of(move, "land") - move.seconds * move.at / move.travel)
    face = move.at - move.thick * 0.5
    out = [("its own", move.at, move.thick, own), ("landed near", move.at, move.thick, move.thick * 0.5 + LAND_PAST_THE_EDGE)]
    for name, thick in (("thin", move.thinnest), ("deep", move.deepest)):
        if abs(thick - move.thick) > 0.01:
            out.append((name, face + thick * 0.5, thick, thick * 0.5 + LAND_PAST_THE_EDGE))
    out.append(("from far", move.at + 0.4, move.thick, move.thick * 0.5 + LAND_PAST_THE_EDGE))
    out.append(("from near", move.at - 0.4, move.thick, move.thick * 0.5 + LAND_PAST_THE_EDGE))
    return out


def vault_checks(keys):
    """The worst over a clip, each with when: a part of the body inside the obstacle (metres; over every obstacle of `scenarios`, as the
    game would carry the body over it), a hand or a foot its limb is too short to put where the keys ask (metres), a knee turned to bend
    backward (under 0), and how far the hips get from the body that carries them."""
    move = keys.move
    worst = {"short": (0.0, 0.0, ""), "hinge": (9.0, 0.0, ""), "adrift": (0.0, 0.0, "hips")}
    cases = scenarios(move)
    for name, _, _, _ in cases:
        worst["inside, " + name] = (-9.0, 0.0, "")
    for i in range(int(round(keys[-1]["t"] * FPS)) + 1):
        t = i / float(FPS)
        P = world_pose_at(keys, t)
        D, pos = solve(dict(P))
        hips_right = D["hips"] @ RIGHT
        adrift = abs(P["hips"][2] - move.travelled(t))
        if adrift > worst["adrift"][0]:
            worst["adrift"] = (adrift, t, "hips")
        parts = [("hips", pos["hips"], TORSO_R), ("belly", pos["hips"].lerp(pos["neck"], 0.4), TORSO_R),
                 ("chest", pos["hips"].lerp(pos["neck"], 0.8), TORSO_R), ("head", pos["head"] + D["head"] @ (UP * 0.35), HEAD_R)]
        for side in ("l", "r"):
            hip, knee, ankle = pos["thigh_" + side], pos["shin_" + side], pos["foot_" + side]
            toe = ankle + D["foot_" + side] @ (FWD * 0.2)
            parts += [("hip " + side, hip, LEG_R), ("thigh " + side, hip.lerp(knee, 0.5), LEG_R), ("knee " + side, knee, LEG_R),
                      ("shin " + side, knee.lerp(ankle, 0.5), LEG_R), ("ankle " + side, ankle, 0.10), ("toe " + side, toe, 0.07),
                      ("elbow " + side, pos["forearm_" + side], ARM_R),
                      ("forearm " + side, pos["forearm_" + side].lerp(pos["hand_" + side], 0.5), ARM_R)]
            hinge = (D["thigh_" + side] @ RIGHT).dot(hips_right)
            if hinge < worst["hinge"][0]:
                worst["hinge"] = (hinge, t, side)
            asked = pos["thigh_" + side] + U(*P[side + "_leg"]["foot"])
            short = [("foot " + side, (asked - ankle).length)]
            limb = "free" if side == "l" else "right"
            short.append(("hand " + side, (U(*P[limb]["hand"]) - pos["hand_" + side]).length))
            for what, gap in short:
                if gap > worst["short"][0]:
                    worst["short"] = (gap, t, what)
        for name, middle, thick, past in cases:
            # The body as the game has it: the clip's pose, with the travel the clip was made with taken out and the game's put in.
            on = carried(move, t, middle, past) - move.travelled(t)
            for what, point, radius in parts:
                there = Vector((point.x, point.y - on, point.z))
                inside = _in_the_obstacle(there, radius, middle - thick * 0.5, middle + thick * 0.5, move.top)
                if inside > worst["inside, " + name][0]:
                    worst["inside, " + name] = (inside, t, what)
    return worst

