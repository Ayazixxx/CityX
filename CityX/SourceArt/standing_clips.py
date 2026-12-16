# CLIPS OF A BODY STANDING WHERE IT IS while its arms and head do something (a drink, a bite to eat), one after another on one action. Loaded with exec after the rig, the
# solver (Octaslash/octaslash_pose.py), planted_feet.py, FistCombo/fist_pose.py, wrist_turn.py and head_carry.py.

# The feet stay planted where they stand: the clip is taken standing, and walking the legs are the walk's (the game's driver).
STANCE_LEAD, STANCE_REAR = (-STANCE_X, 0.0), (STANCE_X, 0.0)


def standing_pose(keys, t01, seconds, stats):
    s = sample(keys, t01)
    P, hips_at, body = body_pose(s, 1.0)
    for leg, start in (("l", STANCE_LEAD), ("r", STANCE_REAR)):
        hip_b = U(*hips_at) + body @ (HEAD["thigh_" + leg] - HEAD["hips"])
        P[leg + "_leg"] = planted_leg(leg, to_unity(hip_b), [], start, t01 * seconds, 0.0, hips_at.z, 28.0, stats)
    return P


def bake_standing(action_name, clips, finish=None):
    """Bakes `clips` ([(name, seconds, what builds its keys)]) one after another; `finish(D, keys, t01)` turns what the solver has no say in. Returns
    {name: (first frame, frames)}."""
    if rig.animation_data and rig.animation_data.action:
        old = rig.animation_data.action
        rig.animation_data.action = None
        bpy.data.actions.remove(old)
    rig.animation_data_create()
    action = bpy.data.actions.new(action_name)
    rig.animation_data.action = action
    scene = bpy.context.scene
    scene.timeline_markers.clear()
    previous = {}
    stats = {"reach": 0.0}
    spans = {}
    start = 0
    for name, seconds, build in clips:
        keys = build()
        frames = int(round(seconds * FPS))
        scene.timeline_markers.new(name, frame=start)
        for i in range(frames):
            t01 = i / float(frames - 1)
            D, pos = solve(standing_pose(keys, t01, seconds, stats))
            turn_wrist(D, pos, sample_wrist(keys, t01))
            if finish is not None:
                finish(D, keys, t01)
            carry_head(D, pos, keys, t01)
            apply_pose(locals_of(D), pos["hips"])
            for n in ORDER:
                pb = rig.pose.bones[n]
                q = pb.rotation_quaternion.copy()
                if n in previous and previous[n].dot(q) < 0.0:
                    q = -q
                pb.rotation_quaternion = q
                previous[n] = q
                pb.keyframe_insert("rotation_quaternion", frame=start + i, group=n)
                if PARENT[n] is None:
                    pb.keyframe_insert("location", frame=start + i, group=n)
        spans[name] = (start, frames)
        start += frames
    scene.timeline_markers.new("end", frame=start)
    for fc in action.fcurves:
        for kp in fc.keyframe_points:
            kp.interpolation = 'LINEAR'
    scene.render.fps = FPS
    scene.frame_start = 0
    scene.frame_end = start - 1
    scene.frame_set(0)
    return spans
