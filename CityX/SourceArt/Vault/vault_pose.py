# THE VAULT, as full-body clips for this body. Owner, 2026-11-19: the vaults "could use a lot of improvement"; 2026-12-06: "work on improving
# the vaulting". The game's vault moved the body over the obstacle on a path with its hands on the top and nothing else: "the legs hang while
# the body leans" (docs/CLIMBING.md). These are the body's own motion over it.
#
#   speed_l   a run carried over a fence: off the left foot, the left hand down on the top, the body tipped over that hand, the right leg
#             thrown up and over to the right with the left following tucked under it, down onto the right foot and running on
#   speed_r   the same, mirrored
#
# Written over a REFERENCE obstacle (REF_TOP high, its middle REF_AT ahead of where the vault starts), in the world: the body really travels
# TRAVEL metres in SECONDS. The game moves the body itself (VaultClip: at a steady pace from where the vault starts to where it lands, and
# higher by however much the real obstacle is higher than the reference), so what is baked is the pose with that steady travel taken out:
# pose_at below. The hand on the top is put on the real top by the game (PlayerLocomotion.SetVaultHand) between the events ev_plant and
# ev_release; from ev_land on the body is the run's again and the clip only fades out of it. VaultClip.cs holds this file's REF_TOP,
# REF_AT, TRAVEL, SECONDS, HAND_X and ON_TOP: change them in both.
#
# Needs the rig, octaslash_pose.py's solver and ../GetUp/getup_pose.py's keys and curves loaded first; vault_build.py does all three.
# Keys are in Unity axes (x right, y up, z forward, metres, the ground at y 0), the body running toward +z.

REF_TOP = 1.0        # the reference obstacle's top
REF_AT = 1.0         # its middle, ahead of the start
REF_THICK = 0.2
SECONDS = 0.66
TRAVEL = 2.45        # from where the vault starts to where it is over: the pace of a run slowed a little

PLANT, RELEASE = 0.14, 0.31   # the hand is on the top between these, seconds
LAND = 0.53                   # the foot comes down: the game has the body where it lands by now, and the run takes it from here

ON_TOP = REF_TOP + 0.09   # the wrist, the palm flat on the top
HAND_X = -0.42            # where the hand comes down, left of the run's line


def speed_vault():
    # The last stride: the left foot down ahead of the hips, the right leg behind, the left hand already going out for the top.
    stride = key(0.0, (0.0, 0.84, 0.0), (14, 0, 0), spine=(4, 0, 0), neck=(-6, 0, 0),
                 lh=hand((-0.36, 1.25, 0.50), (-0.6, -0.5, -0.6)),
                 rh=hand((0.50, 1.00, -0.15), (0.5, -0.2, -1.0)),
                 lf=foot((-0.14, ANKLE, 0.26), (-0.1, 0.2, 1.0), (0.0, 0.0, 1.0)),
                 rf=foot((0.16, 0.42, -0.34), (0.15, 0.1, 1.0), (0.0, -0.7, 0.7)))
    # The push: the left foot still down with its heel coming up, the right knee driving up and out, the hand over the top.
    push = then(stride, 0.10, hips=(0.07, 0.93, 0.37), body=(24, -12, -2), spine=(3, 0, 0), neck=(-9, 5, 0),
                lh=hand((HAND_X + 0.02, ON_TOP + 0.15, REF_AT - 0.14), (-0.7, 0.0, -0.7), (0.1, -0.2, 1.0)),
                rh=hand((0.68, 1.38, 0.15), (0.6, -0.3, -0.8)),
                lf=foot((-0.14, 0.16, 0.26), (-0.1, 0.2, 1.0), (0.0, -0.45, 0.9)),
                rf=foot((0.45, 0.78, 0.22), (0.3, 0.4, 1.0), (0.3, -0.5, 0.8)))
    # Off the ground as the hand comes down on the top: the body starts to tip over that arm, the right foot already as high as the top.
    takeoff = then(push, PLANT, hips=(0.12, 1.02, 0.52), body=(30, -22, -4), spine=(2, 0, 0), neck=(-12, 10, 0), head=(-4, 6, 0),
                   lh=hand((HAND_X, ON_TOP, REF_AT), (-0.7, 0.2, -0.7), (0.1, 0.0, 1.0)),
                   rh=hand((0.75, 1.75, 0.55), (0.6, -0.4, -0.7)),
                   lf=foot((-0.08, 0.27, 0.24), (-0.1, 0.1, 1.0), (0.0, -0.8, 0.6)),
                   rf=foot((0.62, 1.08, 0.58), (0.35, 0.5, 1.0), (0.5, 0.0, 0.85)))
    # Over the top: the weight on the left arm and the body laid over it on its side, the right leg out over the top ahead, the left
    # folded and following.
    over = then(takeoff, 0.26, hips=(0.40, REF_TOP + 0.34, REF_AT - 0.04), body=(28, -50, -6), spine=(0, 4, 0), neck=(-10, 22, 0),
                head=(-6, 14, 4),
                lh=hand((HAND_X, ON_TOP, REF_AT), (-0.8, 0.3, -0.5), (0.1, 0.0, 1.0)),
                rh=hand((0.82, 2.08, 1.08), (0.5, -0.6, -0.6)),
                lf=foot((0.52, REF_TOP + 0.06, 0.52), (0.6, 0.6, 0.6), (0.2, -0.7, 0.7)),
                rf=foot((1.13, REF_TOP + 0.30, 1.30), (0.2, 0.3, 1.0), (0.6, 0.0, 0.8)))
    # The hand pushes off behind as the hips go past it; the left foot crosses the top, tucked up under the body.
    off = then(over, RELEASE, hips=(0.37, REF_TOP + 0.30, 1.15), body=(24, -42, -5), spine=(0, 4, 0), neck=(-8, 18, 0), head=(-4, 10, 2),
               lh=hand((HAND_X, ON_TOP + 0.02, REF_AT + 0.06), (-0.8, 0.3, -0.5), (0.1, 0.0, 1.0)),
               rh=hand((0.88, 2.00, 1.30), (0.5, -0.6, -0.6)),
               lf=foot((0.72, REF_TOP + 0.27, 0.98), (0.2, 0.4, 1.0), (0.3, -0.5, 0.8)),
               rf=foot((0.95, REF_TOP + 0.12, 1.62), (0.2, 0.4, 1.0), (0.4, -0.2, 0.9)))
    # Coming down: the body righting itself, the right foot reaching for the ground, the left leg past the top and still folded.
    down = then(off, 0.42, hips=(0.16, 1.08, 1.56), body=(16, -16, -2), spine=(3, 0, 0), neck=(-6, 6, 0), head=(0, 0, 0),
                lh=hand((-0.55, 1.30, 1.25), (-0.6, -0.2, -0.8)),
                rh=hand((0.62, 1.55, 1.75), (0.6, -0.4, -0.6)),
                lf=foot((0.30, 0.95, 1.42), (0.2, 0.2, 1.0), (0.1, -0.7, 0.7)),
                rf=foot((0.30, 0.52, 1.92), (0.1, 0.3, 1.0), (0.05, -0.3, 0.95)))
    # Down on the right foot, the left leg coming through behind it.
    contact = then(down, LAND, hips=(0.03, 0.86, 1.97), body=(16, -3, 0), spine=(4, 0, 0), neck=(-8, 0, 0),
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
    away = then(sink, SECONDS, hips=(0.0, 0.84, TRAVEL), body=(14, 0, 0), spine=(4, 0, 0), neck=(-6, 0, 0),
                lh=hand((-0.45, 1.12, TRAVEL + 0.27), (-0.5, -0.5, -0.7)),
                rh=hand((0.46, 1.08, TRAVEL - 0.10), (0.5, -0.2, -1.0)),
                lf=foot((-0.15, 0.30, TRAVEL + 0.35), (-0.1, 0.4, 1.0), (0.0, -0.1, 1.0)),
                rf=foot((0.15, 0.20, 2.14), (0.1, 0.2, 1.0), (0.0, -0.6, 0.8)))
    return [stride, push, takeoff, over, off, down, contact, sink, away]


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
    return out


CLIPS = (("speed_l", speed_vault()), ("speed_r", mirrored(speed_vault())))
EVENTS = (("plant", PLANT), ("release", RELEASE), ("land", LAND))


def travelled(t):
    """How far the game has carried the body by `t`: a steady pace."""
    return TRAVEL * max(0.0, min(1.0, t / SECONDS))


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
    pace = TRAVEL / SECONDS
    return [_moved(keys[0], -RUN_ON, -pace * RUN_ON)] + list(keys) + [_moved(keys[-1], keys[-1]["t"] + RUN_ON, pace * RUN_ON)]


def world_pose_at(keys, t):
    """The pose at `t` over the reference obstacle, the body really travelling."""
    return _pose_at(in_the_run(keys), t)


def pose_at(keys, t):
    """The pose at `t` with the body's steady travel taken out: what is baked, and what the game plays on a body it moves itself."""
    P = world_pose_at(keys, t)
    back = travelled(t)
    x, y, z = P["hips"]
    P["hips"] = (x, y, z - back)
    for name in ("free", "right"):
        hx, hy, hz = P[name]["hand"]
        P[name] = dict(P[name], hand=(hx, hy, hz - back))
    return P


# --- checks: a vault's own ---

def _over_the_obstacle(point, radius):
    """How far a ball round `point` (Blender axes) is inside the reference obstacle; negative clear of it."""
    ahead, up = -point.y, point.z
    near, far = REF_AT - REF_THICK * 0.5, REF_AT + REF_THICK * 0.5
    if up <= REF_TOP and near <= ahead <= far:
        return radius + min(REF_TOP - up, ahead - near, far - ahead)
    beside = max(near - ahead, ahead - far, 0.0)
    above = max(up - REF_TOP, 0.0)
    return radius - math.hypot(beside, above)


def vault_checks(keys):
    """The worst over a clip, each with when: a part of the legs or the hips inside the obstacle (metres), a hand or a foot its limb is too
    short to put where the keys ask (metres), and a knee turned to bend backward (under 0)."""
    worst = {"inside": (-9.0, 0.0, ""), "short": (0.0, 0.0, ""), "hinge": (9.0, 0.0, "")}
    for i in range(int(round(keys[-1]["t"] * FPS)) + 1):
        t = i / float(FPS)
        P = world_pose_at(keys, t)
        D, pos = solve(dict(P))
        hips_right = D["hips"] @ RIGHT
        parts = [("hips", pos["hips"], TORSO_R)]
        for side in ("l", "r"):
            hip, knee, ankle = pos["thigh_" + side], pos["shin_" + side], pos["foot_" + side]
            toe = ankle + D["foot_" + side] @ (FWD * 0.2)
            parts += [("hip " + side, hip, LEG_R), ("thigh " + side, hip.lerp(knee, 0.5), LEG_R), ("knee " + side, knee, LEG_R),
                      ("shin " + side, knee.lerp(ankle, 0.5), LEG_R), ("ankle " + side, ankle, 0.10), ("toe " + side, toe, 0.07)]
            hinge = (D["thigh_" + side] @ RIGHT).dot(hips_right)
            if hinge < worst["hinge"][0]:
                worst["hinge"] = (hinge, t, side)
            asked = pos["thigh_" + side] + U(*P[side + "_leg"]["foot"])
            short = [("foot " + side, (asked - ankle).length)]
            name = "free" if side == "l" else "right"
            short.append(("hand " + side, (U(*P[name]["hand"]) - pos["hand_" + side]).length))
            for what, gap in short:
                if gap > worst["short"][0]:
                    worst["short"] = (gap, t, what)
        for what, point, radius in parts:
            inside = _over_the_obstacle(point, radius)
            if inside > worst["inside"][0]:
                worst["inside"] = (inside, t, what)
    return worst
