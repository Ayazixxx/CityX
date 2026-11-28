# LOOKING AT BOTH SIDES OF ITS HANDS, a full-body clip from the owner's own recording (IMG_9525.mov; owner, 2026-11-27: "make an animation based on the guy's movements in
# this video. this is meant to play after you finish drawing your character ... its just a man looking at both sides of his hands. try to match the full bodys movements
# exactly ... just assume he is in the default idle position in the beginning and returns to it at the end"). What the recording shows, frame by frame at 30 a second:
#   * he stands with his arms hanging (frames 1 to 24), then bows his head as the hands come a little out from the thighs and turn their backs up (25 to 45);
#   * the forearms come up level in front of the belly, the elbows out past the shoulders, the hands inside them with the backs up and the fingers spread (49 to 61):
#     he looks at the backs;
#   * the hands turn over, the left a frame or two ahead of the right, through thumbs up (69) to palms up, a little higher and wider and tipped toward the face (77 to 101):
#     he looks at the palms, the head bowed its furthest;
#   * the hands turn thumbs up again and sink as the head comes up (105 to 117), the arms go back down by the sides with the elbows a little out (121 to 133);
#   * the chin lifts and the chest rises (137 to 161), where the recording ends: the clip then settles into the idle.
# And through the looking he turns his head from one hand to the other (owner, the same day: "follow his nose for a guide for how far his head should turn, its very subtle
# but when he looks down he turns his head and looks at each hand and i want that to be visible"). By his nose: to his right hand as the hands come up (41 to 45, about 12
# degrees), across to his left over the backs (51 to 63, about 8 to 10), back through the middle as the hands turn over (65 to 71), to his right palm and further than before (79
# to 103, about 19 at 89), and straight again as the head comes up (105 to 113).
# The standing still at the start is cut to a beat: the clip answers a click.
# The head bows half as far as his (owner, 2026-11-27: "he looks too far down it looks like his head is coming off his body make it a more
# casual looking down position"): this body's big round head on its short neck read as tipping off it at his angle.
#
# Needs the rig (../Octaslash/octaslash_rig.py), octaslash_pose.py's solver (with OCTASLASH_NO_BAKE set), ../planted_feet.py and ../FistCombo/fist_pose.py (its body_pose)
# loaded first; look_build.py does all of it.
#
# Poses are written for the RIGHT hand in the character's own frame (Unity axes: x right, y up, z forward, metres, the feet's ground at y 0); the left is its mirror.

import bpy
import math
from mathutils import Quaternion, Vector

LOOK_FPS = 30                       # slow moves, and BakedMotion blends between frames
LOOK_NAME = "look_at_hands"
LOOK_STANCE_X = 0.19
CUT_FROM_THE_START = 0.5            # of the recording's standing still, seconds
LEFT_LEADS = 0.05                   # the left hand is this far ahead of the right through the middle of the move, seconds
FOREARM_SHARE = 0.5                 # of a hand's turn about its arm's length, the share the forearm takes: the rest is left at the wrist
NECK_SHARE = 0.4                    # of the head's turn to a side, the share the neck takes

# Each hand at rest (the rig's arms hanging): which way its fingers point and its palm faces.
FINGERS_REST = {s: unit(TAIL["hand_" + s] - HEAD["hand_" + s]) for s in ("l", "r")}
PALM_REST = {}
for _s in ("l", "r"):
    _back = unit(FWD.cross(FINGERS_REST[_s]))
    if (HEAD["hand_" + _s] + _back * 0.1 - HEAD["spine"]).length < (HEAD["hand_" + _s] - _back * 0.1 - HEAD["spine"]).length:
        _back = -_back              # at rest the palms face the body
    PALM_REST[_s] = -_back


def look_key(wrist, fingers=None, palm=None, pole=(0.4, -0.2, -1.0), lean=1.0, chin=0.0, nod=0.0, turn=0.0, drop=0.0, shift=0.0):
    """One moment. wrist: where the right wrist is; fingers, palm: which way that hand's fingers point and its palm faces (neither: the hand carries on the forearm's
    line, as it hangs); pole: which way the elbow points; lean: the chest forward, degrees; chin: the head bowed, the neck going half the way with it; nod: the head alone bowed further (below 0: the
    face lifted); turn: the head turned to its right, about the upright, the neck going part of the way (below 0: to its left); drop: the hips sunk; shift: the hips forward."""
    return {"wrist": V(*wrist), "fingers": V(*fingers) if fingers is not None else None, "palm": V(*palm) if palm is not None else None, "pole": V(*pole),
            "lean": lean, "chin": chin, "nod": nod, "turn": turn, "drop": drop, "shift": shift}


# The game's idle, measured on the creator's body (LookAtHandsPlayTests.TheClipBeginsAndEndsCloseToTheIdle): the hands hang a little ahead of the thighs, and the face is
# lifted some 16 degrees and turned 6 to its right.
IDLE_NOD = -18.0
IDLE_TURN = 6.0
IDLE = look_key((0.50, 1.06, 0.17), nod=IDLE_NOD, turn=IDLE_TURN, drop=0.017)
ELBOWS_OUT = (0.5, -0.3, -1.0)
BACKS_UP = dict(fingers=(-0.35, -0.12, 0.93), palm=(0.0, -1.0, -0.08), pole=ELBOWS_OUT)
THUMBS_UP = dict(fingers=(-0.14, -0.02, 0.99), palm=(-1.0, 0.12, -0.14), pole=ELBOWS_OUT)
PALMS_UP = dict(fingers=(0.10, 0.22, 0.97), palm=(-0.16, 0.94, -0.30), pole=(0.42, -0.4, -1.0))


def _at(frame):
    """A frame of the recording as the clip's seconds."""
    return (frame - 1) / 30.0 - CUT_FROM_THE_START


# (seconds, the key): each is eased into from the one before
LOOK_KEYS = [
    (0.0, IDLE),
    (_at(25), IDLE),
    (_at(33), look_key((0.55, 1.07, 0.18), fingers=(0.10, -0.97, 0.20), palm=(-0.55, 0.0, -0.83), lean=2.0, chin=7.0, nod=-9.0, turn=8.0)),
    (_at(41), look_key((0.60, 1.12, 0.20), fingers=(0.02, -0.80, 0.60), palm=(-0.15, -0.58, -0.80), pole=ELBOWS_OUT, lean=3.5, chin=13.5, turn=12.0)),
    (_at(45), look_key((0.55, 1.22, 0.27), fingers=(-0.18, -0.50, 0.85), palm=(0.0, -0.86, -0.50), pole=ELBOWS_OUT, lean=4.5, chin=16.5, turn=12.0)),
    (_at(49), look_key((0.38, 1.33, 0.33), lean=5.0, chin=18.5, turn=2.0, **BACKS_UP)),
    (_at(53), look_key((0.27, 1.36, 0.36), lean=5.5, chin=19.5, turn=-9.0, **BACKS_UP)),
    (_at(63), look_key((0.27, 1.365, 0.365), lean=5.5, chin=20.0, turn=-10.0, **BACKS_UP)),
    (_at(69), look_key((0.29, 1.385, 0.35), lean=5.5, chin=20.5, turn=-2.0, **THUMBS_UP)),
    (_at(77), look_key((0.31, 1.41, 0.34), lean=6.0, chin=21.5, turn=10.0, **PALMS_UP)),
    (_at(89), look_key((0.31, 1.413, 0.343), lean=6.0, chin=22.0, turn=19.0, **PALMS_UP)),
    (_at(101), look_key((0.31, 1.415, 0.345), lean=6.0, chin=22.0, turn=17.0, **PALMS_UP)),
    (_at(109), look_key((0.33, 1.36, 0.31), fingers=(-0.10, -0.22, 0.97), palm=(-1.0, 0.05, -0.10), pole=ELBOWS_OUT, lean=5.0, chin=17.0, turn=5.0)),
    (_at(113), look_key((0.41, 1.26, 0.21), fingers=(-0.05, -0.62, 0.78), palm=(-0.95, -0.05, -0.30), pole=ELBOWS_OUT, lean=3.5, chin=10.5, turn=1.0)),
    (_at(117), look_key((0.48, 1.15, 0.18), fingers=(0.05, -0.88, 0.47), palm=(-0.90, -0.10, -0.42), pole=(0.6, -0.2, -1.0), lean=2.0, chin=4.0, nod=-4.0, turn=1.0)),
    (_at(122), look_key((0.53, 1.07, 0.15), pole=(0.6, -0.2, -1.0), lean=1.0, chin=0.5, nod=-9.0, turn=3.0)),
    (_at(131), look_key((0.53, 1.05, 0.14), pole=(0.5, -0.2, -1.0), lean=0.5, chin=-1.0, nod=-13.0, turn=IDLE_TURN)),
    (_at(149), look_key((0.53, 1.06, 0.11), pole=(0.5, -0.2, -1.0), lean=-2.5, chin=-8.0, nod=IDLE_NOD, turn=IDLE_TURN, drop=0.010)),
    (_at(161), look_key((0.53, 1.06, 0.11), pole=(0.5, -0.2, -1.0), lean=-2.5, chin=-8.0, nod=IDLE_NOD, turn=IDLE_TURN, drop=0.010)),
    (_at(161) + 0.45, IDLE),
]
LOOK_SECONDS = LOOK_KEYS[-1][0]


def _trunk(k):
    """A key as fist_pose.body_pose reads one: the trunk and both arms, square on."""
    wrist, pole = k["wrist"], k["pole"]
    return {"fist": wrist, "off": V(-wrist.x, wrist.y, wrist.z), "fist_pole": pole, "off_pole": V(-pole.x, pole.y, pole.z), "twist": 0.0, "hips": 0.0, "lean": k["lean"],
            "tilt": 0.0, "drop": k["drop"], "shift": V(0.0, 0.0, k["shift"]), "chin": k["chin"]}


def _solved(k, stats):
    P, hips_at, body = body_pose(_trunk(k), 1.0)
    for leg, x in (("l", -LOOK_STANCE_X), ("r", LOOK_STANCE_X)):
        hip_b = U(*hips_at) + body @ (HEAD["thigh_" + leg] - HEAD["hips"])
        P[leg + "_leg"] = planted_leg(leg, to_unity(hip_b), [], (x, 0.0), 0.0, 0.0, hips_at.z, 0.0, stats)
    return solve(P)


def _on_the_forearm(k, side, D):
    """A key's hand as a turn on its forearm (the identity: carrying on the forearm's line)."""
    if k["fingers"] is None:
        return Quaternion()
    mirror = -1.0 if side == "l" else 1.0
    fingers = U(k["fingers"].x * mirror, k["fingers"].y, k["fingers"].z)
    palm = U(k["palm"].x * mirror, k["palm"].y, k["palm"].z)
    return D["forearm_" + side].inverted() @ delta(FINGERS_REST[side], PALM_REST[side], fingers, palm)


def _about_the_arm(turn, side):
    """How far a hand's turn on its forearm goes round the arm's own length, degrees."""
    axis = FINGERS_REST[side]
    angle = 2.0 * math.degrees(math.atan2(Vector((turn.x, turn.y, turn.z)).dot(axis), turn.w))
    return (angle + 180.0) % 360.0 - 180.0


def _mixed(keys, seconds, read):
    """A value of the keys at a moment, eased from key to key."""
    i = 0
    while i < len(keys) - 2 and seconds >= keys[i + 1][0]:
        i += 1
    (ta, a), (tb, b) = keys[i], keys[i + 1]
    u = smooth((seconds - ta) / max(tb - ta, 1e-4))
    was, to = read(a), read(b)
    if isinstance(was, Quaternion):
        return was.slerp(to if was.dot(to) >= 0.0 else -to, u)
    return was.lerp(to, u) if hasattr(was, "lerp") else was + (to - was) * u


def _settled(track, passes=2):
    """A track with each key's corner rounded off: every frame the middle of itself and its neighbours, the ends kept."""
    for _ in range(passes):
        was = list(track)
        for i in range(1, len(track) - 1):
            if isinstance(was[i], Quaternion):
                a, b, c = was[i - 1], was[i], was[i + 1]
                q = (a if a.dot(b) >= 0.0 else -a) + b * 2.0 + (c if c.dot(b) >= 0.0 else -c)
                q.normalize()
                track[i] = q
            else:
                track[i] = (was[i - 1] + was[i] * 2.0 + was[i + 1]) * 0.25
    return track


def look_with_the_head(P, nod, turn):
    """The head bowed further by `nod` and turned to its right by `turn` about the upright, whatever the trunk does under it; the neck goes NECK_SHARE of the turn."""
    chest = P["body"] @ P["spine"]
    neck = chest @ P["neck"]
    head = neck @ P["head"]
    neck = yaw(-turn * NECK_SHARE) @ neck
    head = yaw(-turn) @ pitch(nod) @ head
    P["neck"] = chest.inverted() @ neck
    P["head"] = neck.inverted() @ head


def look_poses(stats):
    """Every frame of the move, solved: [(D, pos)]."""
    turns = {}
    for seconds, k in LOOK_KEYS:
        D, _ = _solved(k, stats)
        for side in ("l", "r"):
            turns.setdefault(side, []).append((seconds, _on_the_forearm(k, side, D)))
    frames = int(round(LOOK_SECONDS * LOOK_FPS)) + 1
    times = [i / float(LOOK_FPS) for i in range(frames)]
    # The left hand a little ahead through the middle of the move, in step at both ends.
    ahead = [LEFT_LEADS * smooth(t / 0.6) * smooth((LOOK_SECONDS - t) / 0.9) for t in times]
    tracks = {field: _settled([_mixed(LOOK_KEYS, t, lambda k: k[field]) for t in times]) for field in ("lean", "chin", "nod", "turn", "drop", "shift")}
    for side in ("l", "r"):
        when = [t + (a if side == "l" else 0.0) for t, a in zip(times, ahead)]
        tracks["wrist_" + side] = _settled([_mixed(LOOK_KEYS, t, lambda k: k["wrist"]) for t in when])
        tracks["pole_" + side] = _settled([_mixed(LOOK_KEYS, t, lambda k: k["pole"]) for t in when])
        tracks["turn_" + side] = _settled([_mixed(turns[side], t, lambda q: q) for t in when])
    poses = []
    for i in range(frames):
        right, left = tracks["wrist_r"][i], tracks["wrist_l"][i]
        right_pole, left_pole = tracks["pole_r"][i], tracks["pole_l"][i]
        s = {"fist": right, "off": V(-left.x, left.y, left.z), "fist_pole": right_pole, "off_pole": V(-left_pole.x, left_pole.y, left_pole.z), "twist": 0.0, "hips": 0.0,
             "lean": tracks["lean"][i], "tilt": 0.0, "drop": tracks["drop"][i], "shift": V(0.0, 0.0, tracks["shift"][i]), "chin": tracks["chin"][i]}
        P, hips_at, body = body_pose(s, 1.0)
        look_with_the_head(P, tracks["nod"][i], tracks["turn"][i])
        for leg, x in (("l", -LOOK_STANCE_X), ("r", LOOK_STANCE_X)):
            hip_b = U(*hips_at) + body @ (HEAD["thigh_" + leg] - HEAD["hips"])
            P[leg + "_leg"] = planted_leg(leg, to_unity(hip_b), [], (x, 0.0), 0.0, 0.0, hips_at.z, 0.0, stats)
        D, pos = solve(P)
        for side in ("l", "r"):
            f, h, t = "forearm_" + side, "hand_" + side, "fingertip_" + side
            turn = tracks["turn_" + side][i]
            hand = D[f] @ turn
            # A hand turned over is turned by the whole forearm, not at the wrist alone: the forearm takes its share of the turn about the arm's length.
            round_the_arm = _about_the_arm(turn, side)
            D[f] = D[f] @ Quaternion(FINGERS_REST[side], math.radians(round_the_arm * FOREARM_SHARE))
            D[h], D[t] = hand, hand
            pos[t] = pos[h] + hand @ (HEAD[t] - HEAD[h])
            stats["turn"] = max(stats.get("turn", 0.0), abs(round_the_arm))
            bent = math.degrees(unit(pos[h] - pos[f]).angle(unit(hand @ FINGERS_REST[side])))
            stats["wrist"] = max(stats.get("wrist", 0.0), bent)
        poses.append((D, pos))
    return poses


def bake_look():
    if rig.animation_data and rig.animation_data.action:
        old = rig.animation_data.action
        rig.animation_data.action = None
        bpy.data.actions.remove(old)
    rig.animation_data_create()
    action = bpy.data.actions.new("LookAtHands")
    rig.animation_data.action = action
    scene = bpy.context.scene
    scene.timeline_markers.clear()
    scene.timeline_markers.new(LOOK_NAME, frame=0)
    stats = {"reach": 0.0}
    poses = look_poses(stats)
    previous = {}
    tightest_elbow = 180.0
    for f, (D, pos) in enumerate(poses):
        for side in ("l", "r"):
            upper = pos["arm_" + side] - pos["forearm_" + side]
            fore = pos["hand_" + side] - pos["forearm_" + side]
            tightest_elbow = min(tightest_elbow, math.degrees(upper.angle(fore)))
        apply_pose(locals_of(D), pos["hips"])
        for n in ORDER:
            pb = rig.pose.bones[n]
            q = pb.rotation_quaternion.copy()
            if n in previous and previous[n].dot(q) < 0.0:
                q = -q
            pb.rotation_quaternion = q
            previous[n] = q
            pb.keyframe_insert("rotation_quaternion", frame=f, group=n)
            if PARENT[n] is None:
                pb.keyframe_insert("location", frame=f, group=n)
    scene.timeline_markers.new("end", frame=len(poses))    # one past the last frame: the exporter's segments end before their end marker
    for fc in action.fcurves:
        for kp in fc.keyframe_points:
            kp.interpolation = 'LINEAR'
    scene.render.fps = LOOK_FPS
    scene.frame_start = 0
    scene.frame_end = len(poses) - 1
    scene.frame_set(0)
    first, last = poses[0][1], poses[-1][1]
    print("%s %d frames (%.2f s) | tightest elbow %.0f deg | a hand turned at most %.0f deg about its arm, bent at most %.0f deg at the wrist | "
          "the right wrist ends %.3f m from where it starts"
          % (LOOK_NAME, len(poses), LOOK_SECONDS, tightest_elbow, stats["turn"], stats["wrist"], (first["hand_r"] - last["hand_r"]).length))
    return len(poses)
