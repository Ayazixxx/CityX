# THE BASEBALL BAT'S TWO SWINGS AS FULL-BODY CLIPS, both arms and the grip on the bat included. Owner, 2026-11-27, with a recording of Saints Row The Third's bat
# (Downloads/2handedmeleeweightguide.mp4): "i want to improve that animations/feeling of weight with the melee weapons ... it alternates directions and has a much
# better feeling of weight that ours, it also moves you forward with the legs animated properly ... try to replicate this whole swinging animation the best you can
# with our baseball bat", and "work on the grip too make sure he is gripping it properly and know that there are parts of it where he holds it in 1 hand for a bit".
# docs/BAT_SWINGS.md has what the recording shows, frame by frame. What is made here, to the game's own timing and step (SwordStrikes.TimingOf, StepMetres: keep
# them in step):
#   * the swing (right to left): a batter's coil, the knees bent deep, the chest turned right round to the right and the bat laid back behind the body; the left
#     foot strides, the hips unwind first, the shoulders after them and the barrel last and fastest, right round the right side and level through the front as the
#     body rises; it carries on round to the left hip; then the left hand lets go and the right hand alone lets the bat swing back down across the front to hang low
#     on the right, before both hands take it up again;
#   * the backswing (left to right): the bat taken round behind on the left and sunk over it; the right foot lunges through and the bat comes up and across the
#     front, on round to the right side, where it ends laid back behind the body: the swing's own coil, so the next swing goes straight from it.
#
# Needs the rig (../Octaslash/octaslash_rig.py), bat_hold.py, octaslash_pose.py's solver (with OCTASLASH_NO_BAKE set), ../planted_feet.py, ../FistCombo/fist_pose.py
# and ../Chain/chain_pose.py (the phases, the step and the legs' reach, shared) loaded first; bat_build.py does all of it.
#
# Poses are in the character's own frame (Unity axes: x right, y up, z forward, metres, the feet's ground at y 0). The FEET are written on the stage
# (planted_feet.py), which the game's step carries the body over. The BAT is written as the place on its handle under the right fist and the way it points: a
# heading (0 straight ahead, 90 out to the right, 180 behind; written unwrapped, so a swing going right round keeps counting) and a pitch (up from level). Both
# arms are solved onto it (two_hands), the right fist the upper one and the left 20 cm below it, as the game holds it.

import bpy
import json
import math
import os
from mathutils import Quaternion, Vector

BAT_STANCE_X = 0.20

# Where each elbow sits easily, in the chest's frame: down, a little out and back.
R_ELBOW, L_ELBOW = (0.45, -1.0, -0.25), (-0.45, -1.0, -0.25)

# The left hand while the right has the bat alone: up before the chest, the elbow bent (the recording's). From the left shoulder, in the chest's own frame, so it
# turns with the chest (written as a place in the character's frame, the arm went through the trunk as the body turned on through the swing).
OFF_UP, OFF_UP_POLE = (0.12, -0.36, 0.36), (-0.8, -1.0, -0.2)


def bat_key(grip, heading, pitch_up, twist=0.0, hips=0.0, lean=2.0, hunch=0.0, tilt=0.0, drop=0.03, shift=(0.0, 0.0), look=0.4, chin=0.0, held=1.0,
            off=OFF_UP, off_pole=OFF_UP_POLE, r_elbow=R_ELBOW, l_elbow=L_ELBOW, control=None, staged=False, fingers=None, r_firm=1.0):
    """One moment of a swing. grip: the place on the handle under the right fist; heading, pitch_up: the way the bat points, degrees; twist, hips: the shoulders' and
    the hips' turn to the right; lean: forward, at what is ahead; hunch: forward over the turned chest's own front; tilt: the right side down; drop: how far the hips
    sink; shift: the hips' place over the feet (x, z); look: how much of the shoulders' turn the head takes; chin: the head tucked down; held: 1 with the left hand on
    the bat, 0 with it at `off` (its wrist from its shoulder, `off_pole` its elbow, both in the chest's frame); the elbows: where each sits easily, in the chest's frame; control: a place the grip passes near on
    its way here; staged: into this key the hips lead, the shoulders follow, the hands come after them and the barrel last; fingers: which way the right hand's
    knuckles face, where the game says (its carry)."""
    return {"grip": V(*grip), "heading": heading, "pitch": pitch_up, "twist": twist, "hips": hips, "lean": lean, "hunch": hunch, "tilt": tilt, "drop": drop,
            "shift": V(shift[0], 0.0, shift[1]), "look": look, "chin": chin, "held": held, "off": V(*off), "off_pole": V(*off_pole), "r_elbow": V(*r_elbow),
            "l_elbow": V(*l_elbow), "control": V(*control) if control is not None else None, "staged": staged, "fingers": V(*fingers) if fingers is not None else None,
            "r_firm": r_firm}


# THE CARRY (SwordStrikes.CarryKey2H), which the game holds the bat in before and after: the wrist, the bat's line and the side the knuckles face, and from them
# the place on the handle under the fist.
_CARRY_WRIST, _CARRY_BLADE, _CARRY_EDGE = V(0.12, 1.32, 0.48), V(0.314, 0.669, 0.674).normalized(), V(-0.62, -0.40, 0.68)
_CARRY_FINGERS = (_CARRY_EDGE - _CARRY_BLADE * _CARRY_EDGE.dot(_CARRY_BLADE)).normalized()
_CARRY_GRIP = _CARRY_WRIST + _CARRY_FINGERS * FIST_POINT["r"].x + _CARRY_BLADE.cross(_CARRY_FINGERS) * FIST_POINT["r"].y
CARRIED = bat_key(tuple(_CARRY_GRIP), math.degrees(math.atan2(_CARRY_BLADE.x, _CARRY_BLADE.z)), math.degrees(math.asin(_CARRY_BLADE.y)), look=0.0,
                  fingers=tuple(_CARRY_FINGERS))

# The swing's coil, which the backswing ends in: the chest turned right round to the right, the bat laid back behind the body past the right side.
COIL = dict(grip=(0.78, 1.60, -0.06), twist=78.0, hips=34.0, lean=6.0, hunch=10.0, tilt=4.0, look=0.45)


def bat_swing(timing, step, keys, left, right):
    """A swing from its phases (SwordStrikes.StrikeTiming), how far the game steps the body, its keys [(seconds, key, how it is eased into)] and the feet on the stage."""
    return dict(phases(*timing), step=step, keys=keys, left=left, right=right)


_swing = phases(0.20, 0.04, 0.11, 0.11, 0.16, 0.40)
_back = phases(0.20, 0.04, 0.11, 0.12, 0.15, 0.36)
BAT_MOVES = {
    "bat_swing": bat_swing(
        _swing["timing"], 0.50,
        [(0.0, CARRIED, None),
         (_swing["wound"], bat_key(heading=225.0, pitch_up=26.0, drop=0.22, shift=(0.06, -0.10), control=(0.60, 1.45, 0.36), **COIL), "smooth"),
         (_swing["held"], bat_key(heading=230.0, pitch_up=26.0, drop=0.23, shift=(0.06, -0.11), **dict(COIL, twist=82.0)), "linear"),
         (_swing["contact"], bat_key((-0.10, 1.42, 0.90), 0.0, 18.0, twist=-12.0, hips=-22.0, lean=10.0, drop=0.06, shift=(-0.03, 0.09), look=0.3,
                                     control=(0.72, 1.60, 0.42), staged=True), "linear"),
         # The left hand lets go as the bat comes through, and the right arm alone carries it on round to the left hip, the barrel up behind.
         (_swing["followed"], bat_key((-0.62, 1.32, 0.42), -190.0, 30.0, twist=-70.0, hips=-38.0, lean=12.0, hunch=4.0, tilt=-4.0, drop=0.12, shift=(-0.07, 0.08),
                                      look=0.5, held=0.0, control=(-0.46, 1.44, 0.82)), "slow_in"),
         (_swing["settled"], bat_key((-0.63, 1.31, 0.40), -196.0, 28.0, twist=-74.0, hips=-39.0, lean=12.0, hunch=5.0, tilt=-4.0, drop=0.13, shift=(-0.07, 0.08),
                                     look=0.5, held=0.0), "linear"),
         # ...and lets it swing back down across the front to hang low on the right.
         (_swing["settled"] + 0.20, bat_key((0.62, 1.12, 0.40), 40.0, -20.0, twist=-28.0, hips=-16.0, lean=8.0, drop=0.10, shift=(-0.02, 0.04), look=0.4, held=0.0,
                                            control=(0.0, 1.20, 0.80)), "smooth"),
         # (Up into the carry by way of the front: straight there, the knob went through the belly.)
         (_swing["seconds"], dict(CARRIED, control=V(0.42, 1.22, 0.64)), "smooth")],
        left=[(0.05, 0.21, (-0.22, 0.56), 0.10)],
        right=[(0.42, 0.62, (0.22, 0.46), 0.07)]),
    "bat_backswing": bat_swing(
        _back["timing"], 0.65,
        [(0.0, CARRIED, None),
         (_back["wound"], bat_key((-0.78, 1.58, -0.06), -225.0, 26.0, twist=-78.0, hips=-36.0, lean=8.0, hunch=10.0, tilt=-4.0, drop=0.24, shift=(-0.06, -0.09),
                                  look=0.45, control=(-0.42, 1.36, 0.66)), "smooth"),
         (_back["held"], bat_key((-0.78, 1.58, -0.06), -230.0, 26.0, twist=-82.0, hips=-36.0, lean=8.0, hunch=10.0, tilt=-4.0, drop=0.25, shift=(-0.06, -0.10),
                                 look=0.45), "linear"),
         (_back["contact"], bat_key((0.08, 1.42, 0.90), 0.0, 18.0, twist=14.0, hips=24.0, lean=10.0, drop=0.06, shift=(0.03, 0.10), look=0.3,
                                    control=(-0.70, 1.52, 0.40), staged=True), "linear"),
         (_back["followed"], bat_key(heading=226.0, pitch_up=26.0, drop=0.18, shift=(0.06, 0.03), control=(0.66, 1.60, 0.62), **COIL), "slow_in"),
         (_back["settled"], bat_key(heading=232.0, pitch_up=26.0, drop=0.20, shift=(0.06, 0.02), **COIL), "linear"),
         (_back["settled"] + 0.20, bat_key((0.40, 1.40, 0.32), 120.0, 38.0, twist=34.0, hips=16.0, lean=4.0, hunch=4.0, drop=0.10, shift=(0.03, 0.02), look=0.3), "smooth"),
         (_back["seconds"], CARRIED, "smooth")],
        right=[(0.06, 0.24, (0.22, 0.72), 0.12)],
        left=[(0.44, 0.66, (-0.20, 0.60), 0.06)]),
}


# ---- SWUNG ON THE MOVE ---------------------------------------------------------------------------------------------------------------------------------------------
# Owner, 2026-11-27, of the standing swings' legs slid over the ground by a body still going at its walk or its sprint: "the feet kind of glide across the floor in
# some of those bat swing animations especially moving to swing hits. try to match the foot/leg movements of those saints row vids", "look at the walking to step
# specifically", "it registers as if their legs are making them move instead of gliding across the floor".
#
# The recording's swings on the run (frames 343-370, 482-504): the stride he is in goes straight into the swing. The left foot comes down ahead as the body turns
# and sinks deep over it, the right leg trailing long behind; the right foot kicks up behind and comes through as the body rises into the blow; and he lands low
# and wide on the next step with the bat round at his left hip. The ground goes by at his run's pace through the coil, half as fast again as the blow lands, then
# slower.
#
# So a swing thrown on the move has its own legs: the same body and arms, over three steps that cover the ground the game carries the body over
# (SoulsSwordCombat.CarryOn: the pace it came in at, CARRIED_BOOST faster by the blow, easing away after). One made for the walk's pace and one for the sprint's;
# the game draws the stride out or in for the pace between (SwordPoseDriver). A little after the keys have the body again the legs come to a stand
# (coming_to_a_stand).
CARRIED_BOOST, CARRIED_FADE = 0.25, 1.0          # SwordStrikes.CarriedBoost, CarriedFadeSeconds: keep them in step
WALK_PACE, SPRINT_PACE = 4.0, 7.5                # PlayerLocomotion.WalkSpeed, SprintSpeed; SwordStrikes.MadeForPace
KEYS_BACK = 0.62                                 # SwordStrikes.KeysBackAt: the swing's and the backswing's both
# COMING TO A STAND. The legs stride on a little past the keys having the body again (STRIDES_ON): held, the walk's or the run's own legs take over from legs
# still striding, and the stand is never seen. Then the foot in the air comes down a little ahead, to stop on; the one that was down trails as the body goes on
# over it, and is brought up beside the other.
STRIDES_ON = 0.12                                # seconds past KEYS_BACK
STOPS_ON_AT, STOPS_ON_AHEAD = 0.08, 0.12         # seconds after that; metres ahead of the body
TRAILS, TRAILING_LIFTS, TRAILING_LANDS = 0.15, 0.10, 0.22
EASES_OVER = 0.05                                # from the stride's own pose into the stand's


def seconds_worth(contact, seconds):
    """How far a swing thrown on the move has carried the body by then, in seconds of the pace it came in at (SwordStrikes.CarriedSecondsWorth: keep the two in step)."""
    def into(u):                                 # smooth's integral
        u = max(0.0, min(1.0, u))
        return u ** 3 - u ** 4 / 2.0

    def away(u):                                 # 1 - smooth's
        u = max(0.0, min(1.0, u))
        return u - u ** 3 + u ** 4 / 2.0

    if seconds <= contact:
        return seconds + CARRIED_BOOST * contact * into(seconds / contact)
    return contact * (1.0 + CARRIED_BOOST * 0.5) + (1.0 + CARRIED_BOOST) * CARRIED_FADE * away((seconds - contact) / CARRIED_FADE)


def travelled(move, seconds):
    """How far the game has moved the body by then: carried at its pace, or stepped standing."""
    return move["pace"] * seconds_worth(move["contact"], seconds) if "pace" in move else stepped(move, seconds)


def strides(pace, contact, landings):
    """A foot's steps on the stage from where it comes down by the body: [(lifts at, lands at, x, how far ahead of the body's middle it lands, how high it lifts)]."""
    return [(t0, t1, (x, ahead + pace * seconds_worth(contact, t1)), lift) for t0, t1, x, ahead, lift in landings]


def on_the_move(base, pace, left_from, left, right_from, right):
    """A swing thrown at `pace`: the standing swing's body and arms over legs that stride. Each foot: where it is on the stage at the start, then its landings."""
    contact = BAT_MOVES[base]["contact"]
    return dict(BAT_MOVES[base], pace=pace, stands=KEYS_BACK + STRIDES_ON, toe_out=6.0, starts={"l": left_from, "r": right_from},
                left=strides(pace, contact, left), right=strides(pace, contact, right))


# A foot that starts in the air left the ground behind the body before the swing began: it is stepped from there.
#
# Owner on the first version (three quick steps a swing, feet 18 cm out): "the moving swings came out bad", "the legs moved a bit rapidly". The feet came down
# five times a second and stood close under hips turned 35 degrees, so the knees knocked and crossed in the coil. Now two long strides a swing, about a walk's
# rhythm: one deep stride into the coil, a bound through the blow onto the other foot landing wide, and the feet a hand wider apart than standing.
#
# Swung out of a walk, and the backswing chained on it, have the same feet: the swing hands the backswing (and the backswing the next swing) the right foot down
# and the left in the air coming through, so mashed swings stride on foot after foot.
WALK_LEFT = ((-0.27, -1.82), [(-0.29, 0.12, -0.27, 0.38, 0.30), (0.30, 0.68, -0.27, 0.35, 0.30)])
WALK_RIGHT = ((0.18, -0.27), [(0.06, 0.47, 0.28, 0.40, 0.38), (0.66, 0.95, 0.27, 0.35, 0.25)])
BAT_MOVES.update({
    # Out of a walk: the left foot down as the body coils and sinks over it; the right kicked through as the body rises into the blow, down wide as the bat goes round.
    "bat_swing_walk": on_the_move("bat_swing", WALK_PACE, *WALK_LEFT, *WALK_RIGHT),
    # Out of a sprint: the same two strides, each a sprint's: longer, with the body in the air between them.
    "bat_swing_run": on_the_move(
        "bat_swing", SPRINT_PACE,
        (-0.16, -1.45), [(-0.10, 0.12, -0.26, 0.42, 0.30), (0.23, 0.62, -0.27, 0.35, 0.36)],
        (0.16, -0.05), [(0.06, 0.40, 0.28, 0.40, 0.42), (0.50, 0.85, 0.27, 0.30, 0.30)]),
    "bat_backswing_walk": on_the_move("bat_backswing", WALK_PACE, *WALK_LEFT, *WALK_RIGHT),
})
# ---- THE HEAVY, FROM THE OWNER'S RECORDING -------------------------------------------------------------------------------------------------------------------------
# Owner, 2026-11-27, with Mixamo's "Baseball Strike": "use this strike animation for the heavy attach for the baseball bat. there is a few frames as the end where he
# is just stumbling around after swinging cut that out". bat_heavy_read.py read it once into bat_heavy_recording.json (frames 1 to 52: the stance, the front leg
# lifted and the stride, the swing low through the front, the finish high over the left shoulder and the bat let down; from frame 67 he lets go with a hand and
# staggers off, which is gone). Every second frame of it becomes a key: his body's turns, lean and tilt, where his hips stand and sink, the bat's way and the right
# fist's place on it; his feet are steps on the stage where he put them. Our arms are solved onto our bat as for the other swings. It starts from the carry and
# goes back to it after. Turned so the bat meets what is straight ahead: he strides at it, side-on, as a batter does.
HEAVY_LEAD = 0.06          # seconds from the carry into his stance
HEAVY_BACK = 0.35          # seconds from his last frame back to the carry
HEAVY_SWING_FRAME = 25     # the stride is down and the hands start through
HEAVY_CONTACT_FRAME = 29   # the bat level and low in front (the barrel is fastest a few frames later, whipping round)
HEAVY_FOLLOWED_FRAME = 46  # the finish high over the left shoulder
_heavy = phases(0.45, 0.35, 0.13, 0.56, 0.20, HEAVY_BACK)   # SwordStrikes.TimingOf(BatHeavy): keep them in step (the hold: his leg lifted, coiled)
HEAVY_COIL_HEADING, HEAVY_COIL_PITCH = 228.0, 26.0           # our swing's coil (BAT_MOVES["bat_swing"]'s wound key)
HEAVY_HANDS_OUT = 1.3                                        # how much further out from the hips his hands are held, through the swing
# Wound up, the hands are held just in front of the right shoulder, a little below it and in toward the middle (owner, 2026-11-28: "the right arm doesnt
# bend how i want it to in the heavy swing ... its bending the wrong way", with a batter's load to go by for the elbows only): held out at arm's length,
# where our swing's coil has them, both arms were locked straight; drawn in toward the neck, the left arm wrapped round the head. From the right shoulder,
# in the chest's frame (turned with the shoulders). The bat keeps its way back over the right shoulder, angled up a little ("angled slightly upward not
# facing straight up"): flat, it went through the shoulders. It comes up out of the carry by way of the front.
HEAVY_LOAD_FROM_SHOULDER = (-0.10, -0.05, 0.37)
# ... and the right elbow hangs straight down under them, beside the ribs, the forearm rising from it to the bat (owner: "just make the right elbow bend
# the other way"): said firmly, in the chest's frame (down, a little out, a little ahead), and held to (an elbow away from it costs this many times more).
HEAVY_LOAD_R_ELBOW, HEAVY_LOAD_R_FIRM = (0.2, -1.0, 0.2), 8.0
HEAVY_LOAD_PITCH = 40.0
HEAVY_LOAD_CONTROL = (0.55, 1.55, 0.40)
# Out of the load into the swing the hands drop by way of the right side, out from the body (straight down to where the swing starts, the left arm went
# through the chest).
HEAVY_DROP_CONTROL = (0.55, 1.30, -0.55)
HEAVY_PAST_FRAMES, HEAVY_PAST_OUT = (26, 33), 0.22          # just past contact (frames): the hands this much further out before the chest, metres
HEAVY_WRAP_FRAMES = (35, 47)                                 # round into the finish, the bat pointing back past the chest (frames)
HEAVY_END_FROM, HEAVY_END_OUT = 47, 0.12                   # let down at the end (from this frame): the hands this much further out before the chest, metres
HEAVY_WRAP_OUT, HEAVY_WRAP_LIFT = 0.20, 0.10                 # ... the hands this far off to the chest's left side and up, metres
HEAVY_FINISH_TURN = 25.0                                    # degrees further round his chest turns into the finish
# The left hand lets go as the bat comes through and the right finishes alone, as our swing does (and many hitters): his left arm, folded
# across the chest with both hands on, went into ours. Both hands are on it again for the way back to the carry.
HEAVY_LETS_GO_FRAME, HEAVY_TAKES_HOLD_FRAME = 31, 50


def _unwrapped(values):
    out, last = [], None
    for v in values:
        if last is not None:
            while v - last > 180.0:
                v -= 360.0
            while v - last < -180.0:
                v += 360.0
        out.append(v)
        last = v
    return out


def _recorded_steps(frames, key, ground, at):
    """A foot's steps from where it was, frame by frame: lifted while it moves or is off the ground, set down where it stops."""
    start = (frames[0][key][0], frames[0][key][2])
    steps, moving, t0, peak = [], False, 0.0, 0.0
    for i in range(1, len(frames)):
        a, b = frames[i - 1][key], frames[i][key]
        speed = math.hypot(b[0] - a[0], b[2] - a[2]) * 30.0
        up = b[1] - ground
        now = speed > 0.25 or up > 0.05
        if now and not moving:
            t0, peak = at(frames[i - 1]), 0.0
        if now:
            peak = max(peak, up)
        if moving and not now:
            steps.append((t0, at(frames[i]), (b[0], b[2]), max(0.02, peak)))
        moving = now
    if moving:
        last = frames[-1][key]
        steps.append((t0, at(frames[-1]), (last[0], last[2]), max(0.02, peak)))
    return start, steps


def recorded_heavy():
    with open(os.path.join(HERE, "bat_heavy_recording.json")) as f:
        data = json.load(f)
    frames = data["frames"]
    first = frames[0]["frame"]

    def at(fr):
        return HEAVY_LEAD + (fr["frame"] - first) / float(data["fps"])

    # Through the swing and the finish the bat goes round one way, right to left (the heading falls): read as the nearest way round, it flipped back.
    headings, last = [], None
    for fr in frames:
        h = fr["heading"]
        if last is not None:
            h = h - 360.0 * round((h - last) / 360.0)
            if HEAVY_SWING_FRAME <= fr["frame"] <= HEAVY_FOLLOWED_FRAME:
                while h > last + 30.0:
                    h -= 360.0
        headings.append(h)
        last = h
    hips = _unwrapped([fr["hips"] for fr in frames])
    twists = _unwrapped([fr["twist"] for fr in frames])
    keys = [(0.0, CARRIED, None)]
    for i, fr in enumerate(frames):
        if i % 2 and i != len(frames) - 1:
            continue
        grip, heading, pitch = tuple(fr["grip"]), headings[i], fr["pitch"]
        if fr["frame"] < HEAVY_SWING_FRAME:
            # Wound up, his hands are by his chest and the bat stands up behind his head: through ours, which is bigger. Here the bat lies back
            # over the right shoulder as our own swing's coil has it (COIL), turned with his chest; his body and legs are his.
            a = math.radians(twists[i])
            shoulder = HEAD["arm_r"]   # (the rig's own axes: Blender's, z up and the right side at -x)
            sx = -shoulder.x + HEAVY_LOAD_FROM_SHOULDER[0]
            sy = shoulder.z + HEAVY_LOAD_FROM_SHOULDER[1] - fr["drop"]
            sz = -shoulder.y + HEAVY_LOAD_FROM_SHOULDER[2]
            hx, hz = fr["shift"]
            grip = (hx + sx * math.cos(a) + sz * math.sin(a), sy, hz - sx * math.sin(a) + sz * math.cos(a))
            heading, pitch = HEAVY_COIL_HEADING + (twists[i] - COIL["twist"]), HEAVY_LOAD_PITCH
        else:
            # His hands work close in front of a slim body: ours is a third wider, and his left arm, folded across the chest, sank into it.
            # Held as much further out from the middle of the hips.
            hx, hz = fr["shift"]
            grip = (hx + (grip[0] - hx) * HEAVY_HANDS_OUT, grip[1], hz + (grip[2] - hz) * HEAVY_HANDS_OUT)
        # Into the finish his right arm folds across his chest: across ours, which is wider, it went in. The chest turns a little further
        # round, bringing the right shoulder through, as a batter's does who finishes hard.
        finish = smooth((fr["frame"] - HEAVY_CONTACT_FRAME) / 4.0) * (1.0 - smooth((fr["frame"] - HEAVY_FOLLOWED_FRAME) / 6.0))
        # The bat went through our wider body after the blow (owner, 2026-11-28: "the bat clips through the body at the end after the swing"): just
        # past contact, level out in front, its handle behind the hands went into the belly; round into the finish, pointing back past the chest, it went
        # straight through it from hands held at its middle. So the hands are held further out before the chest just past contact, and off to its left
        # side (and a little up) round into the finish, the bat passing beside the body. In the chest's frame, turned with the shoulders.
        a = math.radians(twists[i] - HEAVY_FINISH_TURN * finish)
        past = smooth((fr["frame"] - HEAVY_PAST_FRAMES[0]) / 2.0) * (1.0 - smooth((fr["frame"] - HEAVY_PAST_FRAMES[1]) / 3.0))
        wrap = smooth((fr["frame"] - HEAVY_WRAP_FRAMES[0]) / 4.0) * (1.0 - smooth((fr["frame"] - HEAVY_WRAP_FRAMES[1]) / 4.0))
        side, ahead = -HEAVY_WRAP_OUT * wrap, HEAVY_PAST_OUT * past
        grip = (grip[0] + side * math.cos(a) + ahead * math.sin(a), grip[1] + HEAVY_WRAP_LIFT * wrap, grip[2] - side * math.sin(a) + ahead * math.cos(a))
        keys.append((at(fr), bat_key(grip, heading, pitch, twist=twists[i] - HEAVY_FINISH_TURN * finish, hips=hips[i], lean=fr["lean"], tilt=fr["tilt"],
                                     drop=fr["drop"], shift=tuple(fr["shift"]), look=0.5,
                                     control=HEAVY_LOAD_CONTROL if i == 0 else HEAVY_DROP_CONTROL if fr["frame"] == HEAVY_SWING_FRAME else None,
                                     r_elbow=HEAVY_LOAD_R_ELBOW if fr["frame"] < HEAVY_SWING_FRAME else R_ELBOW,
                                     r_firm=HEAVY_LOAD_R_FIRM if fr["frame"] < HEAVY_SWING_FRAME else 1.0,
                                     held=0.0 if HEAVY_LETS_GO_FRAME <= fr["frame"] < HEAVY_TAKES_HOLD_FRAME else fr["held"]), "smooth" if i == 0 else "linear"))
    # (Up into the carry by way of the front, as the swing goes back: straight there, the arms went through the belly.)
    back = keys[-1][1]["heading"]
    keys.append((at(frames[-1]) + HEAVY_BACK, dict(CARRIED, control=V(0.42, 1.22, 0.64),
                                                    heading=CARRIED["heading"] - 360.0 * round((CARRIED["heading"] - back) / 360.0)), "smooth"))   # (the short way round)
    left_from, left = _recorded_steps(frames, "foot_l", data["ground"], at)
    right_from, right = _recorded_steps(frames, "foot_r", data["ground"], at)
    return dict(_heavy, step=0.0, keys=keys, starts={"l": left_from, "r": right_from}, left=left, right=right)


BAT_MOVES["bat_heavy"] = recorded_heavy()
ORDER_OF_BAT_MOVES = ("bat_swing", "bat_backswing", "bat_swing_walk", "bat_swing_run", "bat_backswing_walk", "bat_heavy")


# A foot coming through under hips sunk in the coil is kept this far from its hip, metres (the knee open about 70 degrees): lower, never under the ground.
LEG_LEAST = 0.44


def no_tighter(leg, hip):
    x, y, z = leg["foot"]
    length = math.sqrt(x * x + y * y + z * z)
    if length >= LEG_LEAST:
        return leg
    down = -math.sqrt(max(LEG_LEAST ** 2 - x * x - z * z, 0.0))
    return dict(leg, foot=(x, max(min(y, down), ANKLE - hip.y), z))


def footfalls(move, side):
    """When a foot leaves the ground and when it is down on it again, [("lift" or "plant", seconds)], for the game to keep a foot that is down where it came down
    (PlayerLocomotion's clip feet). Once a swing on the move stops striding its feet are coming_to_a_stand's."""
    end = move.get("stands", move["seconds"])
    falls = []
    for t0, t1, _, _ in move["left" if side == "l" else "right"]:
        if t0 < end:
            falls.append(("lift", max(0.0, t0)))
        if 0.0 < t1 < end:
            falls.append(("plant", t1))
    if "stands" in move:
        falls += [("plant", end + STOPS_ON_AT)] if in_the_air(move, side, end) else [("lift", end + TRAILING_LIFTS), ("plant", end + TRAILING_LANDS)]
    return falls


def in_the_air(move, side, seconds):
    return foot_on_stage(move["left" if side == "l" else "right"], move["starts"][side], seconds)[2] > 0.0


def coming_to_a_stand(move, side, hip, x, seconds, hips_z, striding):
    """A leg of a swing on the move once it stops striding: `striding` is its leg as the stride left it (from this moment's hip)."""
    since = seconds - move["stands"]
    was = V(*striding["foot"]) + hip                                  # the ankle, from the body's middle on the ground
    if in_the_air(move, side, move["stands"]):
        down = smooth(since / STOPS_ON_AT)
        ahead = STOPS_ON_AHEAD * (1.0 - smooth((since - STOPS_ON_AT) / (TRAILING_LANDS - STOPS_ON_AT)))
        at, lift = (was.x + (x - was.x) * down, was.z + (ahead - was.z) * down), (was.y - ANKLE) * (1.0 - down)
    elif since < TRAILING_LIFTS:
        at, lift = (was.x, was.z - TRAILS * smooth(since / TRAILING_LIFTS)), 0.0
    else:
        up = min(1.0, (since - TRAILING_LIFTS) / (TRAILING_LANDS - TRAILING_LIFTS))
        at, lift = (was.x + (x - was.x) * smooth(up), (was.z - TRAILS) * (1.0 - smooth(up))), 0.10 * math.sin(math.pi * up)
    leg = planted_leg(side, hip, [], at, seconds, 0.0, hips_z, 6.0, {"reach": 0.0})
    leg["foot"] = (leg["foot"][0], leg["foot"][1] + lift, leg["foot"][2])
    eased = smooth(since / EASES_OVER)
    return dict(leg, **{part: tuple(V(*striding[part]).lerp(V(*leg[part]), eased)) for part in ("foot", "knee", "toe")})


# Into a staged key: the lower the power, the sooner that part is under way. The barrel comes last (a bat lags the hands and whips through).
STAGED_HIPS, STAGED_SHOULDERS, STAGED_HANDS, STAGED_BARREL = 1.3, 1.6, 2.0, 2.6

# The left hand lets go across the first part of the way into a key that has it off the bat, and takes hold across the later part of the way into one that has it on
# (it has the bat a little before the key: a clip ends holding it).
LETS_GO_BY, TAKES_HOLD_FROM, TAKES_HOLD_BY = 0.70, 0.45, 0.90


def bat_sample(keys, seconds):
    i = 0
    while i < len(keys) - 2 and seconds >= keys[i + 1][0]:
        i += 1
    ta, a, _ = keys[i]
    tb, b, ease_kind = keys[i + 1]
    through = max(0.0, min(1.0, (seconds - ta) / max(tb - ta, 1e-4)))
    u = eased(ease_kind, through)
    hips_u, shoulders_u, hands_u, barrel_u = ((through ** STAGED_HIPS, through ** STAGED_SHOULDERS, through ** STAGED_HANDS, through ** STAGED_BARREL)
                                              if b["staged"] else (u, u, u, u))
    if b["control"] is not None:
        v = 1.0 - hands_u
        grip = a["grip"] * (v * v) + b["control"] * (2.0 * v * hands_u) + b["grip"] * (hands_u * hands_u)
    else:
        grip = a["grip"].lerp(b["grip"], hands_u)
    held = a["held"] + (b["held"] - a["held"]) * (smooth(through / LETS_GO_BY) if b["held"] < a["held"] else smooth((through - TAKES_HOLD_FROM) / (TAKES_HOLD_BY - TAKES_HOLD_FROM)))

    def mix(field, share):
        return a[field] + (b[field] - a[field]) * share

    def fingers():
        if a["fingers"] is None and b["fingers"] is None:
            return None, 0.0
        if a["fingers"] is None:
            return b["fingers"], u
        if b["fingers"] is None:
            return a["fingers"], 1.0 - u
        return a["fingers"].lerp(b["fingers"], u), 1.0

    said, said_weight = fingers()
    return {"grip": grip, "heading": mix("heading", barrel_u), "pitch": mix("pitch", barrel_u), "twist": mix("twist", shoulders_u), "hips": mix("hips", hips_u),
            "lean": mix("lean", shoulders_u), "hunch": mix("hunch", shoulders_u), "tilt": mix("tilt", shoulders_u), "drop": mix("drop", hips_u),
            "shift": a["shift"].lerp(b["shift"], hips_u), "look": mix("look", shoulders_u), "chin": mix("chin", shoulders_u), "held": held,
            "off": a["off"].lerp(b["off"], u), "off_pole": a["off_pole"].lerp(b["off_pole"], u), "r_elbow": a["r_elbow"].lerp(b["r_elbow"], hands_u),
            "l_elbow": a["l_elbow"].lerp(b["l_elbow"], hands_u), "fingers": said, "fingers_weight": said_weight,
            "r_firm": a.get("r_firm", 1.0) + (b.get("r_firm", 1.0) - a.get("r_firm", 1.0)) * hands_u}


def bat_line(heading, pitch_up):
    """The way the bat points, the character's frame."""
    h, p = math.radians(heading), math.radians(pitch_up)
    return V(math.sin(h) * math.cos(p), math.sin(p), math.cos(h) * math.cos(p))



# ---- BOTH HANDS ON THE BAT -----------------------------------------------------------------------------------------------------------------------------------------
# A fist closed round a handle can sit anywhere round it, and an elbow anywhere round the line from its shoulder to its wrist. Each hand is turned round the bat, and
# its elbow placed, where the wrist is bent least and the forearm turned least on itself, the elbow near where it sits easily, the arm clear of the body: every
# frame's places are tried, and the way through the whole swing is taken that changes least from frame to frame (taking each frame's best by itself, the elbows
# flipped between two holds a frame apart). The wrist's place follows from the hand's turn: the handle lies under the palm, not at the wrist.

ARM_BONES = {s: ("arm_" + s, "forearm_" + s, "hand_" + s, "fingertip_" + s) for s in ("l", "r")}
BACK_IN_REST = {s: at_rest(s, (0.0, 1.0, 0.0)) for s in ("l", "r")}          # the back of the hand
BLADE_IN_REST = {s: at_rest(s, BLADE_AXIS_IN_HAND[s]) for s in ("l", "r")}
ALONG_IN_REST = {s: at_rest(s, ALONG_THE_HAND[s]) for s in ("l", "r")}
FIST_IN_REST = {s: at_rest(s, FIST_POINT[s]) for s in ("l", "r")}

ROUND_THE_BAT = 36                  # tries at a hand's turn round the handle
ROUND_THE_ARM = 24                  # tries at the elbow's place round the shoulder-wrist line
KEPT = 90                           # the places kept for a frame, cheapest first
# A WRIST gives three ways. Toward the little finger (the bat leaning on ahead of the forearm, as a fist holds anything pointed at something) it goes far; toward the
# thumb, hardly; and it folds forward and back. Each is free so far, costs so much a degree after that, and is all but refused past its limit, degrees.
ULNAR = (30.0, 1.0, 50.0)
RADIAL = (8.0, 1.5, 22.0)
FOLD = (15.0, 0.7, 50.0)
PAST_A_WRIST = 4.0
ELBOW_AWAY = 30.0                   # an elbow turned right round from where it sits easily costs twice this many degrees of wrist
TURN_FREE, TURN_COST = 60.0, 2.0    # the hand's turn about the forearm's length: free so far (a forearm turns about that far either way), then this a degree
FOLDED_ELBOW, FOLDED_COST = 75.0, 1.5  # an elbow shut tighter than this, degrees (owner, 2026-11-20: no elbow folded back on itself), and what a degree past it costs
ROOM_WANTED, ROOM_COST = 0.09, 1200.0  # an arm kept this far off the trunk and the head, metres, and what a metre short of it costs
BEHIND_FREE, BEHIND_COST = 0.25, 150.0   # an upper arm may point this far (a share of its length) behind the chest's own front; past it, this for all of it
# An elbow bends downward (owner, 2026-11-28: "the elbow shouldnt be facing upward like that the bend isnt meant to face upward that looks bad"; "angled
# slightly upward not facing straight up"): its bend may point up from level this far (a share: about 20 degrees), and past that costs this for all of it.
ELBOW_UP_FREE, ELBOW_UP_COST = 0.34, 450.0
SAID_TURN = 1.0                    # a degree off the turn a key says (the game's carry)
OUT_OF_REACH = 4000.0               # a metre out of the arm's reach
REACH_SHARE = 0.985                 # the arm is never locked straight
CHANGE_TURN, CHANGE_ELBOW = 0.35, 70.0   # from one frame to the next: a degree of the hand's turn round the bat, and an elbow gone right round (twice this)


def _wrist_cost(given, limits):
    free, a_degree, most = limits
    return max(0.0, given - free) * a_degree + max(0.0, given - most) * PAST_A_WRIST


def _room(point, pos):
    """How far a point of an arm is off the head's ball and the trunk's bar."""
    return min((point - pos["head_centre"]).length - HEAD_RADIUS, off_the_trunk(point, pos)) - 0.09


def _arm_turns(side, shoulder, elbow, wrist, out):
    """The upper arm's and the forearm's turns from rest, as the solver makes them."""
    upper = unit(elbow - shoulder)
    forearm = unit(wrist - elbow)
    bend = -(out - upper * out.dot(upper))
    Du = delta(unit(HEAD["forearm_" + side] - HEAD["arm_" + side]), FWD, upper, bend)
    return Du, upper.rotation_difference(forearm) @ Du


def arm_on_the_bat(side, shoulder, on_handle, line, knuckles, out_toward, natural, front, pos):
    """One arm with its fist round the bat at `on_handle` (a point on the bat's own line), the knuckles facing `knuckles` and the elbow out toward `out_toward`:
    what it costs and the arm itself."""
    l1 = (HEAD["forearm_" + side] - HEAD["arm_" + side]).length
    l2 = (HEAD["hand_" + side] - HEAD["forearm_" + side]).length
    knuckles = unit(knuckles - line * knuckles.dot(line))
    Dh = delta(BLADE_IN_REST[side], ALONG_IN_REST[side], line, knuckles)
    reach = on_handle - Dh @ FIST_IN_REST[side] - shoulder
    over = max(0.0, reach.length - (l1 + l2) * REACH_SHARE)
    d = max(abs(l1 - l2) + 1e-4, min((l1 + l2) * REACH_SHARE, reach.length))
    along = unit(reach)
    a = (l1 * l1 - l2 * l2 + d * d) / (2.0 * d)
    radius = math.sqrt(max(0.0, l1 * l1 - a * a))
    wrist = shoulder + along * d
    out = out_toward - along * out_toward.dot(along)
    out = unit(out) if out.length > 1e-6 else unit(DOWN - along * DOWN.dot(along))
    elbow = shoulder + along * a + out * radius
    forearm = unit(wrist - elbow)
    # The forearm runs from the elbow to the wrist and on along the hand (ALONG_THE_HAND: to the knuckles, on either hand).
    hand_line = unit(Dh @ ALONG_IN_REST[side])
    back = unit(Dh @ BACK_IN_REST[side])
    leans = math.degrees(math.asin(max(-1.0, min(1.0, forearm.dot(line)))))
    folds = abs(math.degrees(math.atan2(forearm.dot(back), forearm.dot(hand_line))))
    easy = natural - along * natural.dot(along)
    easy = unit(easy) if easy.length > 1e-6 else out
    Du, Df = _arm_turns(side, shoulder, elbow, wrist, out)
    r = Df.inverted() @ Dh
    turned = 2.0 * math.degrees(math.atan2(Vector((r.x, r.y, r.z)).dot(unit(TAIL["hand_" + side] - HEAD["hand_" + side])), r.w))
    turned = (turned + 180.0) % 360.0 - 180.0
    room = min(_room(elbow, pos), _room((elbow + wrist) * 0.5, pos), _room(wrist, pos) + 0.03)
    open_elbow = math.degrees((shoulder - elbow).angle(wrist - elbow))
    cost = (OUT_OF_REACH * over + (_wrist_cost(leans, ULNAR) if leans >= 0.0 else _wrist_cost(-leans, RADIAL)) + _wrist_cost(folds, FOLD)
            + ELBOW_AWAY * (1.0 - out.dot(easy)) + TURN_COST * max(0.0, abs(turned) - TURN_FREE) + ROOM_COST * max(0.0, ROOM_WANTED - room)
            + BEHIND_COST * max(0.0, -unit(elbow - shoulder).dot(front) - BEHIND_FREE) + FOLDED_COST * max(0.0, FOLDED_ELBOW - open_elbow)
            + ELBOW_UP_COST * max(0.0, out.dot(UP) - ELBOW_UP_FREE))
    return {"cost": cost, "Du": Du, "Df": Df, "Dh": Dh, "wrist": wrist, "elbow": elbow, "out": out, "knuckles": knuckles,
            "bent": math.degrees(forearm.angle(hand_line)), "turned": turned, "over": over, "room": room}


def places_on_the_bat(side, shoulder, on_handle, line, natural, front, pos, said, said_weight, firm=1.0):
    """The places one arm could hold the bat this frame, cheapest first. `firm`: how many times as much an elbow away from `natural` costs (a key
    that says where an elbow is to be)."""
    e1 = unit(line.orthogonal())
    e2 = line.cross(e1)
    found = []
    for i in range(ROUND_THE_BAT):
        angle = 2.0 * math.pi * i / ROUND_THE_BAT
        knuckles = e1 * math.cos(angle) + e2 * math.sin(angle)
        probe = arm_on_the_bat(side, shoulder, on_handle, line, knuckles, natural, natural, front, pos)
        along = unit(probe["wrist"] - shoulder)
        ring_a = unit(along.orthogonal())
        ring_b = along.cross(ring_a)
        said_cost = SAID_TURN * said_weight * math.degrees(knuckles.angle(said)) if said is not None and said_weight > 0.0 else 0.0
        for j in range(ROUND_THE_ARM):
            ring = 2.0 * math.pi * j / ROUND_THE_ARM
            place = arm_on_the_bat(side, shoulder, on_handle, line, knuckles, ring_a * math.cos(ring) + ring_b * math.sin(ring), natural, front, pos)
            place["cost"] += said_cost
            if firm > 1.0:
                easy = natural - along * natural.dot(along)
                place["cost"] += ELBOW_AWAY * (firm - 1.0) * (1.0 - place["out"].dot(unit(easy)))
            found.append(place)
    found.sort(key=lambda place: place["cost"])
    return found[:KEPT]


def smoothest_way(frames):
    """Of each frame's places, the ones that cost least taken together with how much the hand's turn and the elbow change from frame to frame."""
    totals = [place["cost"] for place in frames[0]]
    came_from = []
    for now, was in zip(frames[1:], frames):
        step_totals, step_from = [], []
        for place in now:
            best, best_k = None, 0
            for k, before in enumerate(was):
                change = (CHANGE_TURN * math.degrees(place["knuckles"].angle(before["knuckles"])) + CHANGE_ELBOW * (1.0 - place["out"].dot(before["out"])))
                if best is None or totals[k] + change < best:
                    best, best_k = totals[k] + change, k
            step_totals.append(best + place["cost"])
            step_from.append(best_k)
        totals = step_totals
        came_from.append(step_from)
    at = min(range(len(totals)), key=lambda k: totals[k])
    way = [at]
    for step_from in reversed(came_from):
        at = step_from[at]
        way.append(at)
    way.reverse()
    return [frames[i][k] for i, k in enumerate(way)]


def eased_through(vectors, passes=2):
    """Directions eased over time (each with its neighbours): the tries are 10 and 15 degrees apart, and taken as found they tick."""
    for _ in range(passes):
        vectors = [unit(vectors[max(0, i - 1)] + vectors[i] * 2.0 + vectors[min(len(vectors) - 1, i + 1)]) for i in range(len(vectors))]
    return vectors


def trunk_at(move, seconds, stats):
    """The body at a moment of a swing, all but its arms: the keys' sample, the solver's turns and places."""
    s = bat_sample(move["keys"], seconds)
    hips_at = V(s["shift"].x, HIP_HEIGHT - s["drop"], s["shift"].z)
    # The hips turn with their own share and carry a part of the lean; the chest has the rest, hunched over its own front on top. The head takes its share of the turn.
    body = pitch(s["lean"] * 0.35) @ yaw(-s["hips"]) @ roll(s["tilt"] * 0.3)
    chest = pitch(s["lean"]) @ yaw(-s["twist"]) @ pitch(s["hunch"]) @ roll(s["tilt"])
    head = pitch(s["lean"] * 0.15 + s["hunch"] * 0.3 + s["chin"]) @ yaw(-s["twist"] * s["look"]) @ roll(s["tilt"] * 0.2)
    neck = chest.slerp(head, 0.5)
    P = {"hips": tuple(hips_at), "body": body, "spine": body.inverted() @ chest, "neck": chest.inverted() @ neck, "head": neck.inverted() @ head,
         "right": {"hand": (0.5, 1.0, 0.2), "space": "world"}, "free": {"hand": (-0.5, 1.0, 0.2), "space": "world"}}
    striding = min(seconds, move["stands"]) if "stands" in move else seconds
    for side, steps, x in (("l", move["left"], -BAT_STANCE_X), ("r", move["right"], BAT_STANCE_X)):
        hip_b = U(*hips_at) + body @ (HEAD["thigh_" + side] - HEAD["hips"])
        start = move["starts"][side] if "starts" in move else (x, 0.0)
        leg = planted_leg(side, to_unity(hip_b), steps, start, striding, travelled(move, striding), hips_at.z, move.get("toe_out", 28.0), stats)
        if striding < seconds:
            leg = coming_to_a_stand(move, side, to_unity(hip_b), x, seconds, hips_at.z, leg)
        P[side + "_leg"] = within_reach(no_tighter(leg, to_unity(hip_b)), stats)
    D, pos = solve(P)
    pos["head_centre"] = pos["head"]
    line = unit(U(*bat_line(s["heading"], s["pitch"])))
    grip = U(*s["grip"])
    # The bat's root is the primary grip's drop up its line from the right fist's place on the handle.
    pos["bat_root"], pos["bat_line"], pos["grip"] = grip + line * PRIMARY_GRIP_DOWN, line, grip
    return s, D, pos


def swing_poses(move, stats):
    """Every frame of a swing: (the keys' sample, the solver's turns, the places), both arms on the bat (the left one taken off it where the keys say)."""
    count = int(round(move["seconds"] * FPS))
    frames = [trunk_at(move, i / float(FPS), stats) for i in range(count)]
    for side in ("r", "l"):
        places = []
        for s, D, pos in frames:
            on_handle = pos["grip"] if side == "r" else pos["grip"] - pos["bat_line"] * HANDS_APART
            said = unit(U(*s["fingers"])) if side == "r" and s["fingers"] is not None else None
            places.append(places_on_the_bat(side, pos["arm_" + side], on_handle, pos["bat_line"], D["spine"] @ U(*s[side + "_elbow"]), D["spine"] @ FWD, pos,
                                            said, s["fingers_weight"], s.get("r_firm", 1.0) if side == "r" else 1.0))
        way = smoothest_way(places)
        knuckles = eased_through([place["knuckles"] for place in way])
        outs = eased_through([place["out"] for place in way])
        let_go, held_before, was_letting_go = None, 1.0, False
        for i, (s, D, pos) in enumerate(frames):
            seconds = i / float(FPS)
            shoulder = pos["arm_" + side]
            on_handle = pos["grip"] if side == "r" else pos["grip"] - pos["bat_line"] * HANDS_APART
            arm = arm_on_the_bat(side, shoulder, on_handle, pos["bat_line"], knuckles[i], outs[i], D["spine"] @ U(*s[side + "_elbow"]), D["spine"] @ FWD, pos)
            on_bat = side == "r" or s["held"] >= 1.0
            if on_bat:
                let_go = (D["spine"].inverted() @ (arm["wrist"] - shoulder), D["spine"].inverted() @ arm["out"])
            else:
                # Off the bat: the wrist on its way to (or from) where the free hand is held, the hand going straight on along its forearm. Letting go, it
                # leaves from where it held the bat last, carried with the chest (the bat is gone on round the body, where the arm cannot follow); taking
                # hold, it goes to its place on the handle.
                h = s["held"]
                l1 = (HEAD["forearm_l"] - HEAD["arm_l"]).length
                l2 = (HEAD["hand_l"] - HEAD["forearm_l"]).length
                letting_go = s["held"] <= held_before and let_go is not None and (s["held"] < held_before or was_letting_go)
                was_letting_go = letting_go
                held_wrist, held_out = (shoulder + D["spine"] @ let_go[0], D["spine"] @ let_go[1]) if letting_go else (arm["wrist"], arm["out"])
                elbow, wrist = two_bone(shoulder, (shoulder + D["spine"] @ U(*s["off"])).lerp(held_wrist, h), l1, l2,
                                         unit(D["spine"] @ U(*s["off_pole"])).lerp(held_out, h))
                # The bat going by rests against the arm, which gives way to it, rather than going through it (owner, 2026-11-28): always to the side
                # of the bat away from the body (the bat lies too close to the body for the arm to go between them), so the arm does not flick between
                # the two sides from frame to frame.
                middle = (pos["arm_l"] + pos["arm_r"]) * 0.5
                for _ in range(FREE_ARM_PUSHES):
                    upper, lower = _bat_against_arm(shoulder, elbow, pos), _bat_against_arm(elbow, wrist, pos)
                    room, away, at, bat_thick = min(upper, lower, key=lambda found: found[0])
                    if room >= 0.0 or away is None:
                        break
                    from_body = at - middle
                    outward = away.x * from_body.x + away.y * from_body.y >= 0.0   # (level: the rig's up is z)
                    thick = FREE_ARM_RADIUS + bat_thick
                    way = away * (0.005 - room) if outward else -away * (2.0 * thick + room + 0.005)   # (room is the gap less both thicknesses)
                    # (The upper arm in the way: the elbow is carried out with it, the hand following; the forearm: the hand.)
                    elbow, wrist = two_bone(shoulder, wrist + way * (2.0 if upper[0] <= lower[0] else 1.0), l1, l2, unit(elbow + way * 2.0 - shoulder))
                reach = unit(wrist - shoulder)
                out = unit((elbow - shoulder) - reach * (elbow - shoulder).dot(reach))
                Du, Df = _arm_turns(side, shoulder, elbow, wrist, out)
                arm = dict(arm, Du=Du, Df=Df, Dh=Df.slerp(arm["Dh"], h), wrist=wrist, elbow=elbow)
                free = min(_room(elbow, pos), _room((elbow + wrist) * 0.5, pos), _room(wrist, pos))
                if "free_room" not in stats or free < stats["free_room"][0]:
                    stats["free_room"] = (free, seconds)
            held_before = s["held"]
            a, f, hd, tip = ARM_BONES[side]
            D[a], D[f], D[hd], D[tip] = arm["Du"], arm["Df"], arm["Dh"], arm["Dh"]
            pos[a], pos[f], pos[hd] = shoulder, arm["elbow"], arm["wrist"]
            pos[tip] = arm["wrist"] + arm["Dh"] @ (HEAD[tip] - HEAD[hd])
            if on_bat:
                for name, value, worst in (("bent", arm["bent"], max), ("turned", abs(arm["turned"]), max), ("over", arm["over"], max), ("room", arm["room"], min)):
                    if name + "_" + side not in stats or worst(value, stats[name + "_" + side][0]) == value:
                        stats[name + "_" + side] = (value, seconds)
    return frames


# The arm off the bat, as thick as this either side of its bones, metres (owner, 2026-11-28: the bat "clips through the left arm/bicep. make it rest against
# it not go through").
FREE_ARM_RADIUS = 0.07
FREE_ARM_PUSHES = 10       # times the arm is moved out of the bat's way in a frame, each time as far as it is in


def _bat_thickness(along):
    """The bat's half-thickness `along` its line from the root, metres: the handle's, swelling to the barrel's."""
    return HANDLE_RADIUS if along < 0.25 else HANDLE_RADIUS + (BARREL_RADIUS - HANDLE_RADIUS) * min(1.0, (along - 0.25) / (BAT_TIP * 0.75 - 0.25))


def _bat_against_arm(a, b, pos):
    """How far the bat is off the arm's bone from `a` to `b`, both thicknesses taken off, metres; the way from the bat to the arm where they are nearest
    (None if they meet in a point); that place on the bat; and the bat's thickness there."""
    knob, tip = pos["bat_root"] + pos["bat_line"] * BAT_KNOB, pos["bat_root"] + pos["bat_line"] * BAT_TIP
    ab = b - a
    nearest, away, at, thick = 9.0, None, knob, BARREL_RADIUS
    for i in range(25):
        point = knob.lerp(tip, i / 24.0)
        here = _bat_thickness(BAT_KNOB + (BAT_TIP - BAT_KNOB) * i / 24.0)
        t = max(0.0, min(1.0, (point - a).dot(ab) / max(ab.length_squared, 1e-9)))
        gap = a + ab * t - point
        room = gap.length - FREE_ARM_RADIUS - here
        if room < nearest:
            nearest, away, at, thick = room, (unit(gap) if gap.length > 1e-6 else None), point, here
    return nearest, away, at, thick


def bat_room(pos, free=None):
    """How far the bat is off the head, the trunk, the legs and the ground, metres (its own thickness taken off), nearest first along it; and off the arm
    that has let go of it (`free`: its side), when one has."""
    root, line = pos["bat_root"], pos["bat_line"]
    rooms = {"head": 9.0, "trunk": 9.0, "legs": 9.0, "ground": 9.0}
    if free is not None:
        rooms["free arm"] = 9.0
    steps = 24
    for i in range(steps + 1):
        along = BAT_KNOB + (BAT_TIP - BAT_KNOB) * i / steps
        point = root + line * along
        thick = _bat_thickness(along)
        rooms["head"] = min(rooms["head"], (point - pos["head_centre"]).length - HEAD_RADIUS - thick)
        rooms["trunk"] = min(rooms["trunk"], off_the_trunk(point, pos) - thick)
        rooms["ground"] = min(rooms["ground"], point.z - thick)
        for side in ("l", "r"):
            for a, b in (("thigh_" + side, "shin_" + side), ("shin_" + side, "foot_" + side)):
                ab = pos[b] - pos[a]
                t = max(0.0, min(1.0, (point - pos[a]).dot(ab) / ab.length_squared))
                rooms["legs"] = min(rooms["legs"], (point - (pos[a] + ab * t)).length - 0.135 - thick)
        if free is not None:
            for a, b in (("arm_" + free, "forearm_" + free), ("forearm_" + free, "hand_" + free)):
                ab = pos[b] - pos[a]
                t = max(0.0, min(1.0, (point - pos[a]).dot(ab) / ab.length_squared))
                rooms["free arm"] = min(rooms["free arm"], (point - (pos[a] + ab * t)).length - FREE_ARM_RADIUS - thick)
    return rooms




def bake_bat():
    if rig.animation_data and rig.animation_data.action:
        old = rig.animation_data.action
        rig.animation_data.action = None
        bpy.data.actions.remove(old)
    rig.animation_data_create()
    action = bpy.data.actions.new("BatSwings")
    rig.animation_data.action = action
    scene = bpy.context.scene
    scene.timeline_markers.clear()
    previous = {}
    start = 0
    spans = {}
    leg = (HEAD["shin_l"] - HEAD["thigh_l"]).length + (HEAD["foot_l"] - HEAD["shin_l"]).length
    for name in ORDER_OF_BAT_MOVES:
        move = BAT_MOVES[name]
        scene.timeline_markers.new(name, frame=start)
        for side in ("l", "r"):
            for what, at in footfalls(move, side):
                scene.timeline_markers.new("ev_%s_%s" % (what, side), frame=start + int(round(at * FPS)))
        stats = {"reach": 0.0}
        poses = swing_poses(move, stats)
        tightest_knee, tightest_elbow = 180.0, (180.0, 0.0, "")
        rooms = {}
        fastest_barrel, last_line, widest_jump, last_elbows = 0.0, None, (0.0, 0.0, ""), None
        for i, (s, D, pos) in enumerate(poses):
            seconds = i / float(FPS)
            for side in ("l", "r"):
                thigh = pos["thigh_" + side] - pos["shin_" + side]
                shin = pos["foot_" + side] - pos["shin_" + side]
                tightest_knee = min(tightest_knee, math.degrees(thigh.angle(shin)))
                upper = pos["arm_" + side] - pos["forearm_" + side]
                fore = pos["hand_" + side] - pos["forearm_" + side]
                tightest_elbow = min(tightest_elbow, (math.degrees(upper.angle(fore)), seconds, side))
            phase = "winding up" if seconds < move["held"] else "the blow" if seconds <= move["settled"] else "after"
            for what, room in bat_room(pos, "l" if s["held"] < 0.5 else None).items():
                if (phase, what) not in rooms or room < rooms[(phase, what)][0]:
                    rooms[(phase, what)] = (room, seconds)
            if last_line is not None:
                fastest_barrel = max(fastest_barrel, math.degrees(pos["bat_line"].angle(last_line)) * FPS)
            last_line = pos["bat_line"].copy()
            # An elbow that jumps between two frames is a flip of the solve, not a move.
            elbows = {side: pos["forearm_" + side] - pos["arm_" + side] for side in ("l", "r")}
            if last_elbows is not None:
                for side in ("l", "r"):
                    widest_jump = max(widest_jump, (math.degrees(elbows[side].angle(last_elbows[side])), seconds, side))
            last_elbows = elbows
            apply_pose(locals_of(D), pos["hips"])
            f = start + i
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
            # The preview's step forward: the game moves the body; the export ignores this.
            rig.location = U(0.0, 0.0, travelled(move, seconds))
            rig.keyframe_insert("location", frame=f)
        frames = len(poses)
        print("%-14s %3d frames | barrel at most %4.0f deg/s | tightest elbow %3.0f deg (%s at %.2f s), knee %3.0f deg | furthest ankle %.2f m of a %.2f m leg | "
              "widest elbow move %2.0f deg in a frame (%s at %.2f s)"
              % (name, frames, fastest_barrel, tightest_elbow[0], tightest_elbow[2], tightest_elbow[1], tightest_knee, stats.get("used", 0.0), leg,
                 widest_jump[0], widest_jump[2], widest_jump[1]))
        for side in ("r", "l"):
            print("%-14s %s hand on the bat: wrist bent at most %2.0f deg (%.2f s), turned on the forearm %3.0f (%.2f s), out of reach %.3f m (%.2f s), least room %+.2f m (%.2f s)"
                  % ("", side, stats["bent_" + side][0], stats["bent_" + side][1], stats["turned_" + side][0], stats["turned_" + side][1],
                     stats["over_" + side][0], stats["over_" + side][1], stats["room_" + side][0], stats["room_" + side][1]))
        if "free_room" in stats:
            print("%-14s the left arm off the bat: least room %+.2f m (%.2f s)" % ("", stats["free_room"][0], stats["free_room"][1]))
        for phase in ("winding up", "the blow", "after"):
            print("%-14s the bat's room %s: %s" % ("", phase, ", ".join("%s %+.2f m at %.2f s" % (what, rooms[(phase, what)][0], rooms[(phase, what)][1])
                                                                    for what in ("head", "trunk", "legs", "ground", "free arm") if (phase, what) in rooms)))
        spans[name] = (start, start + frames - 1, move)
        start += frames
    scene.timeline_markers.new("end", frame=start)    # one past the last frame: the exporter's segments end before their end marker
    for fc in action.fcurves:
        for kp in fc.keyframe_points:
            kp.interpolation = 'LINEAR'
    scene.render.fps = FPS
    scene.frame_start = 0
    scene.frame_end = start - 1
    scene.frame_set(0)
    return spans
