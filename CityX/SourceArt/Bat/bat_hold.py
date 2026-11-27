# THE BAT IN THE HANDS, as the game holds it (SwordWeapon's two-handed hold, BaseballBatBuilder, BatSize): the rig's stand-in sword reshaped into the bat at the
# size the owner set (Character/Resources/WeaponGrips.asset, BaseballBatSize) and put in the right hand where the game puts it, so a move posed here points the bat
# where the game will. The handle lies across the palm, the barrel out past the thumb; the right fist is the upper one, the left fist 20 cm below it toward the knob.
#
# Needs octaslash_rig.py and ../game_frames.py run first. Run before octaslash_pose.py, which reads the stand-in's rest placement (BLADE_REST, EDGE_REST) as it loads.
import math

import bmesh
import bpy
from mathutils import Matrix, Quaternion, Vector

BAT_SIZE = 1.4                                    # WeaponGripSettings.BaseballBatSize
BAT_BUILT_REACH = 1.19                            # BaseballBat.prefab: the barrel's end above the root at the built size
BAT_BUILT_KNOB = 0.11                             # BaseballBatBuilder.BottomHandAboveKnob
PRIMARY_GRIP_DOWN = 0.10                          # SwordWeapon.DefaultPrimaryGripDown: the right fist's middle below the root
SUPPORT_GRIP_DOWN = 0.30                          # SwordWeapon.DefaultSupportGripDown: the left fist's, which is where the bat grows from (BatSize.Pivot)
HANDS_APART = SUPPORT_GRIP_DOWN - PRIMARY_GRIP_DOWN
BAT_TIP = -SUPPORT_GRIP_DOWN + (BAT_BUILT_REACH + SUPPORT_GRIP_DOWN) * BAT_SIZE      # the barrel's end above the root (BatSize.ReachAt)
BAT_KNOB = -SUPPORT_GRIP_DOWN - BAT_BUILT_KNOB * BAT_SIZE                            # the knob's end, below it
BARREL_RADIUS = 0.0605 * BAT_SIZE                 # BaseballBatMesh's widest
HANDLE_RADIUS = 0.022 * BAT_SIZE

# In a hand bone's own frame (Unity; the right hand: +X down the hand to the fingertips, -Y the palm's side, +Z the thumb's; the left hand: the mirror, +X back up
# the arm). SwordWeapon.OneHandBladeAxisInHand and FistPoint, which the two-handed hold shares.
BLADE_AXIS_IN_HAND = {"r": Vector((-0.056, 0.0, 0.998)).normalized(), "l": Vector((0.056, 0.0, 0.998)).normalized()}
FIST_POINT = {"r": Vector((0.08, -(0.042 + 0.03), 0.0)), "l": Vector((-0.08, -(0.042 + 0.03), 0.0))}
ALONG_THE_HAND = {"r": Vector((1.0, 0.0, 0.0)), "l": Vector((-1.0, 0.0, 0.0))}     # from the wrist to the knuckles

_ARM_DOWN = math.atan2(SHOULDER_Y - HAND_Y, HAND_X - SHOULDER_X)
HANG = {"r": Quaternion((0, 0, 1), -_ARM_DOWN), "l": Quaternion((0, 0, 1), _ARM_DOWN)}      # each arm chain's arms-down rest (Unity)


def at_rest(side, in_hand):
    """A direction written in a hand bone's frame, as it lies in Blender with the arm at rest: what a pose's turn of that hand is applied to."""
    return M.transposed() @ (HANG[side] @ Vector(in_hand))


def _look_rotation(forward, up):
    """Unity's Quaternion.LookRotation: +Z along `forward`, +Y as near `up` as it can be."""
    z = Vector(forward).normalized()
    x = Vector(up).cross(z).normalized()
    return Matrix((x, z.cross(x), z)).transposed().to_quaternion()


def _bat_mesh():
    """A turned bat along the stand-in's own blade axis (Blender's local +Z; the root at the origin)."""
    profile = [(BAT_KNOB, 0.0), (BAT_KNOB, HANDLE_RADIUS * 1.9), (BAT_KNOB + 0.05, HANDLE_RADIUS * 1.9), (BAT_KNOB + 0.09, HANDLE_RADIUS), (0.25, HANDLE_RADIUS * 1.1),
               (BAT_TIP * 0.55, BARREL_RADIUS * 0.8), (BAT_TIP * 0.75, BARREL_RADIUS), (BAT_TIP - 0.08, BARREL_RADIUS), (BAT_TIP, BARREL_RADIUS * 0.7), (BAT_TIP, 0.0)]
    mesh = bpy.data.meshes.new("Bat")
    bm = bmesh.new()
    rings = []
    for z, r in profile:
        rings.append([bm.verts.new((r * math.cos(2.0 * math.pi * i / 12.0), r * math.sin(2.0 * math.pi * i / 12.0), z)) for i in range(12)])
    for a, b in zip(rings, rings[1:]):
        for i in range(12):
            bm.faces.new((a[i], a[(i + 1) % 12], b[(i + 1) % 12], b[i]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bm.to_mesh(mesh)
    bm.free()
    return mesh


def hold_the_bat(stand_in):
    """The rig's stand-in sword made the bat, in the game's two-handed hold in the right hand."""
    stand_in.data = _bat_mesh()
    wood = bpy.data.materials.new("BatWood")
    wood.diffuse_color = (0.72, 0.52, 0.30, 1.0)
    stand_in.data.materials.append(wood)
    grip_rot = _look_rotation((0.0, 1.0, 0.0), BLADE_AXIS_IN_HAND["r"])                # SwordWeapon.DefaultGripRotation
    grip_pos = FIST_POINT["r"] + BLADE_AXIS_IN_HAND["r"] * PRIMARY_GRIP_DOWN           # SwordWeapon.DefaultGripPosition
    wrist = Vector((SHOULDER_X, SHOULDER_Y, 0)).lerp(Vector((HAND_X, HAND_Y, 0)), 0.85)
    position = M.transposed() @ (wrist + HANG["r"] @ grip_pos)
    rotation = M.transposed() @ (HANG["r"] @ grip_rot).to_matrix() @ M
    bpy.context.view_layer.update()
    stand_in.matrix_world = Matrix.Translation(position) @ rotation.to_4x4()
    bpy.context.view_layer.update()


hold_the_bat(bpy.data.objects["Masamune"])
