# THE BAT'S HEAVY, READ FROM THE OWNER'S RECORDING (2026-11-27: "use this strike animation for the heavy attach for the baseball bat. there is a few
# frames as the end where he is just stumbling around after swinging cut that out"). Run once on the recording (Mixamo's "Baseball Strike"):
#
#   blender --background --factory-startup --python CityX/SourceArt/Bat/bat_heavy_read.py -- "<Baseball Strike.fbx>"
#
# It writes bat_heavy_recording.json beside this file: for each frame kept (FIRST to LAST, the stagger after cut), what bat_pose.py's keys need,
# in the game's axes (x right, y up, z ahead) turned so the bat meets what is straight ahead at contact (a batter's ball comes from his side):
# the right palm on the handle, the bat's way (left palm to right palm), the hips' and the chest's turn, the lean and the tilt, how far the hips
# sink and where they stand, and each foot's place and height. bat_pose.py builds the clip from it with our arms solved onto our bat.
import json
import math
import os
import sys

import bpy
from mathutils import Vector

FIRST, LAST = 1, 52              # frames 67 on: he lets go with a hand and staggers off (the stumble the owner cut)
SCALE = 0.91                     # his hips stand 0.99 m, ours 0.9
HERE = os.path.dirname(os.path.abspath(__file__))

path = sys.argv[sys.argv.index("--") + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=path)
scene = bpy.context.scene
arm = next(o for o in scene.objects if o.type == "ARMATURE")
m = arm.matrix_world


def bone(name):
    return arm.pose.bones["mixamorig:" + name]


def game(v):
    """Blender's axes as Mixamo stands in them (facing -Y, his left at +X) to the game's (x right, y up, z ahead)."""
    return Vector((-v.x, v.z, -v.y))


def place(name):
    return game(m @ bone(name).head)


def palm(side):
    """The middle of a palm: between the wrist and the middle finger's root."""
    return (place(side + "Hand") + place(side + "HandMiddle1")) * 0.5


def axes(name):
    """A bone's forward (where the chest or pelvis faces) and up, in the game's axes."""
    q = (m @ bone(name).matrix).to_quaternion()
    rest = (m @ arm.data.bones["mixamorig:" + name].matrix_local).to_quaternion()
    turn = q @ rest.inverted()
    return game(turn @ Vector((0.0, -1.0, 0.0))), game(turn @ Vector((0.0, 0.0, 1.0)))


raw = []
for f in range(FIRST, LAST + 1):
    scene.frame_set(f)
    hips_f, hips_u = axes("Hips")
    chest_f, chest_u = axes("Spine2")
    # The bat runs across both fists, out of the thumbs' side: each hand's knuckles, little finger to index (he holds no bat; between the two palms, a
    # fifth of a metre apart, its line wandered into the ground and through the head).
    knuckles = (place("RightHandIndex1") - place("RightHandPinky1")).normalized() + (place("LeftHandIndex1") - place("LeftHandPinky1")).normalized()
    raw.append({"frame": f, "knuckles": knuckles, "r": palm("Right"), "l": palm("Left"), "hips": place("Hips"), "hips_f": hips_f, "chest_f": chest_f, "chest_u": chest_u,
                "foot_l": place("LeftFoot"), "foot_r": place("RightFoot"), "toe_l": place("LeftToeBase"), "toe_r": place("RightToeBase")})

# Contact: where the barrel's end goes fastest (reported). Ahead is the way he strides, from his back foot to his front one: where a batter hits.
BARREL = 0.75
fastest, ahead, contact = 0.0, Vector((0.0, 0.0, 1.0)), FIRST
for a, b in zip(raw, raw[1:]):
    tip_a = a["r"] + (a["r"] - a["l"]).normalized() * BARREL
    tip_b = b["r"] + (b["r"] - b["l"]).normalized() * BARREL
    way = tip_b - tip_a
    way.y = 0.0
    if way.length > fastest:
        fastest, ahead, contact = way.length, way.normalized(), b["frame"]
ahead = raw[0]["foot_l"] - raw[0]["foot_r"]
ahead.y = 0.0
ahead.normalize()
turn = -math.atan2(ahead.x, ahead.z)    # about the vertical, so that "ahead" is +z


def turned(v):
    c, s = math.cos(turn), math.sin(turn)
    return Vector((v.x * c + v.z * s, v.y, -v.x * s + v.z * c))


# The stage: the middle between his feet as he stands at the start, on the ground.
start = (raw[0]["foot_l"] + raw[0]["foot_r"]) * 0.5
start.y = 0.0
ground = min(min(r["foot_l"].y for r in raw), min(r["foot_r"].y for r in raw))
standing = max(r["hips"].y for r in raw)


def stage(v):
    return turned(v - start) * SCALE


def yaw(v):
    v = turned(v)
    return math.degrees(math.atan2(v.x, v.z))


frames = []
for r in raw:
    bat = turned(r["knuckles"]).normalized()
    hips = stage(r["hips"])
    chest_u = turned(r["chest_u"])
    chest_f = turned(r["chest_f"])
    frames.append({
        "frame": r["frame"],
        "grip": list(stage(r["r"]) + Vector((0.0, ground * SCALE, 0.0)) * 0.0),
        "heading": math.degrees(math.atan2(bat.x, bat.z)),
        "pitch": math.degrees(math.asin(max(-1.0, min(1.0, bat.y)))),
        "hips": yaw(r["hips_f"]),
        "twist": yaw(r["chest_f"]),
        "lean": math.degrees(math.asin(max(-1.0, min(1.0, chest_u.dot(Vector((chest_f.x, 0.0, chest_f.z)).normalized()))))),
        "tilt": math.degrees(math.asin(max(-1.0, min(1.0, chest_u.dot(Vector((chest_f.z, 0.0, -chest_f.x)).normalized()))))),
        "drop": (standing - r["hips"].y) * SCALE,
        "shift": [hips.x, hips.z],
        "foot_l": list(stage(r["foot_l"])), "foot_r": list(stage(r["foot_r"])),
        "held": 1.0 if (r["r"] - r["l"]).length < 0.3 else 0.0,
    })

out = {"source": os.path.basename(path), "fps": 30, "first": FIRST, "last": LAST, "contact_frame": contact, "ground": ground * SCALE,
       "turned_degrees": math.degrees(turn), "frames": frames}
with open(os.path.join(HERE, "bat_heavy_recording.json"), "w") as f:
    json.dump(out, f, indent=1)
print("HEAVY: frames %d-%d, contact at frame %d, turned %.0f degrees, ground %.3f" % (FIRST, LAST, contact, math.degrees(turn), ground))
for fr in frames[::4]:
    print("  f%2d grip(%.2f %.2f %.2f) heading %4.0f pitch %4.0f hips %4.0f twist %4.0f lean %3.0f tilt %3.0f drop %.2f shift(%.2f %.2f) L(%.2f %.2f %.2f) R(%.2f %.2f %.2f)" % (
        fr["frame"], fr["grip"][0], fr["grip"][1], fr["grip"][2], fr["heading"], fr["pitch"], fr["hips"], fr["twist"], fr["lean"], fr["tilt"], fr["drop"],
        fr["shift"][0], fr["shift"][1], fr["foot_l"][0], fr["foot_l"][1], fr["foot_l"][2], fr["foot_r"][0], fr["foot_r"][1], fr["foot_r"][2]))
