# THE HOODIE from Meshy's "Hoodie Figure", headless (owner, 2026-11-30: "make a basic hoodie item using this model that we can put images on
# using the heat press and make a bunch of color variations easily. there is a t pose version and a arms down version attached. use whatever
# you think would make the process easiest. do the best just you can separating the playermodel from the hoodie", "and lower the face count
# to a reasonable amount"; docs/HOODIE.md).
#
#   blender --background --factory-startup --python hoodie_build.py -- <Meshy's arms-down .fbx> CityX/Assets/CityX/Wearables/Models/Hoodie.json
#                                                                      CityX/Assets/CityX/Wearables/Hoodies/HoodieDetail.png
#                                                                      --trim CityX/SourceArt/Hoodie/HoodieTrim.glb [--render <folder>]
# then CityX > Rebuild Hoodies (or the scene rebuild). --trim: the owner's cut of the reduced hoodie (take_trim); the pocket is
# hoodie_pocket.py's.
#
# Meshy's model is one grey surface, the hoodie and the ball-headed mannequin wearing it fused together, with no paint to tell them apart. The
# arms-down one is used: the game's body is modelled and bound with its arms down, so its sleeves need only be laid along the body's arms.
#   1. stood on the game's body: scaled to its 2.6 m and moved back to sit round its trunk;
#   2. the mannequin cut away by its shape: the head is a ball sitting on the collar, the hands come out of the cuffs and the legs out from
#      under the waistband. Each is grown from its far end (the head's top, the fingertips, the feet) over the surface until it meets the
#      cloth's edge: the cuff's and the waistband's end faces, which look away from the cloth toward the hand or the feet, stop it, and stay
#      the cloth's (a lip, not a cut edge);
#   3. the sleeves laid along the game's arms (they hung a little forward and further in) and shortened to end at the wrist (Meshy's ran
#      halfway down the game's hand): the forearm's length taken out, the ribbed cuff kept as it is;
#   4. reduced to TRIANGLES; points standing out of the surface put back level; kept off the body and the head;
#   5. laid out on the texture for prints, as the T-Shirt is (ShirtPrintLayout): the front as seen straight from the front on the texture's
#      left, the back as seen from behind (the hood's outside with it) on its right, the same scale; the sleeves and the hood's inside below.
#      Seen straight on, a picture pressed on it lands where the press screen showed it;
#   6. its folds, ribbing, seams and pocket baked off the full-detail surface into a grey detail texture: the game tints it, so a colour is
#      one line (HoodieColourways);
#   7. skinned from the body (../garment_rig.py), written for BlenderGarmentMesh.
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

sys.stdout.reconfigure(line_buffering=True)   # a crash keeps what was printed before it
HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE_ART = os.path.dirname(HERE)
args = sys.argv[sys.argv.index("--") + 1:]
SOURCE, OUT_MODEL, OUT_DETAIL = (os.path.abspath(a) for a in args[:3])
RENDER = os.path.abspath(args[args.index("--render") + 1]) if "--render" in args else None
TRIM = os.path.abspath(args[args.index("--trim") + 1]) if "--trim" in args else None

BODY_HEIGHT = 2.601        # the game's body, head and all (BodyRig)
# 1. Meshy's figure stands about 3.6 cm further forward than the game's body (its legs, its trunk and its head alike, measured).
BACK = 0.036
# 2. The mannequin's ball of a head: fitted to the points above HEAD_FIT_FROM, then every point within HEAD_SHELL of the ball reached from
#    its top is the head's.
HEAD_FIT_FROM, HEAD_SHELL = 2.15, 0.012
SHOULDERS = {"l": np.array([0.35, 0.0, 1.9]), "r": np.array([-0.35, 0.0, 1.9])}   # BodyRig's (Blender +x is the body's left, -y its front)
# A hand is grown from its fingertips: freely beyond HAND_FREE along the arm from the shoulder, and from CUFF_ZONE on only over the
# surface not looking down the arm (the cuff's end face does: it stops there). Measured on the figure: the cuff ends 1.00-1.02 m down the arm.
HAND_FREE, CUFF_ZONE, CUFF_END_LOOKS = 1.045, 0.90, 0.5
# The legs are grown from the feet: freely below LEGS_FREE, and up to HEM_ZONE only over the surface not looking down (the waistband's
# underside does, at 0.85-0.88 m all round).
LEGS_FREE, HEM_ZONE, HEM_LOOKS = 0.80, 0.95, -0.5
RIM_PASSES = 30            # each opening's cut edge evened out along itself this many times (the neck's was ragged where it left the ball)
LIP_REACH, LIP_PASSES = 0.03, 4   # 4. after the fit, the cloth this near an opening's edge smoothed this many times
# 3. The game's arm: from the shoulder joint to the hand's end (BodyRig), hanging straight down at the sides.
HANDS = {"l": np.array([0.58, 0.0, 0.88]), "r": np.array([-0.58, 0.0, 0.88])}
ARM_SURFACE, TRUNK_SURFACE = 0.09, 0.26   # the body's arm and trunk radii (octaslash_rig): a point nearer the arm's surface is a sleeve's
SLEEVE_BLEND = 0.06        # ... wholly so this much nearer, the trunk's this much further (in between, both)
TURN_FROM = (0.25, 0.45)   # down the arm from the shoulder: the sleeve moves onto the game's arm from the first, wholly by the second
RING_STEP, RING_SMOOTHING = 0.02, 7   # the sleeve read in rings this far apart; their middles averaged over this many
# The cuff's end comes to the wrist, 2 cm past the hand's joint (0.889 m down the arm), as the parka's does (owner, 2026-11-20: down to the top
# of the thumb's root). Meshy's ends 5 cm further, over the game's hand: the forearm's cloth between SHORTEN_FROM and SHORTEN_TO is pressed
# into 5 cm less and everything past it moved up, the ribbed cuff whole.
SHORTEN_FROM, SHORTEN_TO, SHORTEN_BY = 0.50, 0.86, 0.05
# 4. Kept off the body: nothing nearer its skin than CLEAR (cloth up to MAX_IN inside it is looked for), in up to PUSH_ROUNDS rounds: each
# point's push spread over PUSH_SPREAD rings of the cloth round it and smoothed PUSH_SMOOTHING times (a lone point pushed out is a spike, and
# the body's skin is coarse), a little more than asked (smoothing takes some off). Off the head's ball by OFF_THE_HEAD.
CLEAR, MAX_IN = 0.012, 0.06
ARM_REACH = 0.25          # 4a. how far out from the arm's line its skin is looked for
PUSH_ROUNDS, PUSH_SPREAD, PUSH_SMOOTHING, PUSH_OVERSHOOT = 16, 12, 24, 1.15
HEAD_CENTRE, HEAD_RADIUS, OFF_THE_HEAD = Vector((0.0, 0.0, 2.251)), 0.35, 0.015
TRIANGLES = 8000           # a top's budget is 3-8k (docs: equippable triangle budgets); Meshy's surface keeps its folds at this
# 5. The texture's layout. The front and the back are each seen straight on (an orthographic view, as the press screen draws the shirt),
# PRINT_SCALE of the texture's width a metre (2048 texels: 900 a metre, the T-Shirt's 960), from PRINT_FLOOR up: the front's middle at
# FRONT_U, the back's at BACK_U, both from PIECE_V up (ShirtPrintLayout.FrontPiece and BackPiece, so a pressed design lands as on a T-Shirt).
PRINT_SCALE, PRINT_FLOOR, FRONT_U, BACK_U, PIECE_V = 0.44, 0.83, 0.25, 0.75, 0.4
FACING = 0.45              # a face turned further from the eye than this (its normal's share toward it) is laid out with the rest: a
                           # print stops at the sides as a pressed one does (at 0.25 the back's ran stretched round under the arms)
SLEEVE_BOXES = {"l": (0.0, 0.0, 0.3, 0.4), "r": (0.3, 0.0, 0.6, 0.4)}   # each sleeve unrolled round its arm, below the front
LIP_FACING = 0.6           # a sleeve's face looking down the arm more than this is its cuff's lip, laid out with the rest
REST_BOX = (0.6, 0.0, 1.0, 0.4)   # the rest (the hood's inside, the lips, the sides under the arms) packed here
BOX_MARGIN = 0.01
# 6. The detail: the full-detail surface's ambient occlusion, its folds, ribbing, seams and pocket, read off it within AO_DISTANCE onto the
# reduced surface's texture, then levelled: the open cloth white (its WHITE_POINT share of the texels at least as light), the darkest
# DARKEST share DETAIL_FLOOR, so the colour the game tints it with stays that colour.
BAKE_SIZE, DETAIL_SIZE, BAKE_SAMPLES, AO_DISTANCE, BAKE_REACH = 2048, 1024, 64, 0.06, 0.03
WHITE_POINT, DARKEST, DETAIL_FLOOR = 0.6, 0.01, 0.55
BLEED = 24                 # texels each piece's edge is carried out into the empty space round it (no dark seam where the map is shrunk)
# 5b. The owner's trim (--trim HoodieTrim.glb) is matched to this script's reduced hoodie face by face, within TRIM_MATCH; the pocket
# (hoodie_pocket.py) is drawn into the reduced cloth with points every POCKET_SPACING.
TRIM_MATCH, POCKET_SPACING = 1e-4, 0.03
# 7. Skinning (../garment_rig.py; the parka's steps, a hoodie's sizes): the trunk's own cloth follows an arm not at all below ARMS_FROM[0],
# as the skin does from ARMS_FROM[1] up; the armpits shared with the half-turning shoulder bones; the hood's rim and the collar on the
# collar bone from COLLAR_FROM up (lower in front, under the chin).
ARMS_FROM = (1.55, 1.70)
ARMPIT_REACH, ARMPIT_ABOVE, ARMPIT_SMOOTHING = 0.30, 0.04, 12
COLLAR_FROM, COLLAR_RISE, COLLAR_REACH, COLLAR_FRONT = 1.95, 0.11, 0.42, 0.12


def run(path):
    globals()["__file__"] = path
    exec(compile(open(path).read(), path, "exec"), globals())


def coords(mesh):
    co = np.empty(len(mesh.vertices) * 3)
    mesh.vertices.foreach_get("co", co)
    return co.reshape(-1, 3)


def vertex_normals(mesh):
    n = np.empty(len(mesh.vertices) * 3)
    mesh.vertices.foreach_get("normal", n)
    return n.reshape(-1, 3)


def neighbours(mesh):
    """Each point's neighbours along the surface's edges, as offsets into one list (CSR)."""
    edges = np.empty(len(mesh.edges) * 2, dtype=np.int64)
    mesh.edges.foreach_get("vertices", edges)
    edges = edges.reshape(-1, 2)
    both = np.concatenate([edges, edges[:, ::-1]])
    order = np.argsort(both[:, 0], kind="stable")
    both = both[order]
    starts = np.searchsorted(both[:, 0], np.arange(len(mesh.vertices) + 1))
    return starts, both[:, 1]


def grow(seed, allowed, starts, ends):
    """The points reached from seed over edges through allowed points."""
    reached = np.zeros(len(allowed), dtype=bool)
    reached[seed] = True
    stack = [seed]
    while stack:
        p = stack.pop()
        for q in ends[starts[p]:starts[p + 1]]:
            if allowed[q] and not reached[q]:
                reached[q] = True
                stack.append(q)
    return reached


def fit_ball(points):
    """The ball through points (least squares): centre and radius."""
    a = np.concatenate([2.0 * points, np.ones((len(points), 1))], 1)
    b = (points ** 2).sum(1)
    x = np.linalg.lstsq(a, b, rcond=None)[0]
    centre = x[:3]
    return centre, float(np.sqrt(x[3] + centre @ centre))


def arm_axis(co, side):
    """The figure's arm on one side: from the game's shoulder joint to the figure's fingertips."""
    s = 1.0 if side == "l" else -1.0
    on_side = np.where(co[:, 0] * s > 0.4)[0]
    tip = on_side[co[on_side, 2].argmin()]
    axis = co[tip] - SHOULDERS[side]
    return tip, axis / np.linalg.norm(axis)


def import_figure():
    """Meshy's figure on the game's body: its feet on the ground, as tall as the body, moved back over the body's trunk."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=SOURCE)
    figure = [o for o in bpy.data.objects if o not in before and o.type == "MESH"][0]
    for other in [o for o in bpy.data.objects if o not in before and o is not figure]:
        bpy.data.objects.remove(other)
    figure.name = "Hoodie"
    mesh = figure.data
    mesh.transform(figure.matrix_world)
    figure.matrix_world.identity()
    co = coords(mesh)
    low, scale = co[:, 2].min(), BODY_HEIGHT / (co[:, 2].max() - co[:, 2].min())
    co = np.stack([co[:, 0] * scale, co[:, 1] * scale + BACK, (co[:, 2] - low) * scale], 1)
    mesh.vertices.foreach_set("co", co.ravel())
    mesh.update()
    print("figure: %d points, %d faces, scaled %.4f" % (len(co), len(mesh.polygons), scale))
    return figure


def cut_mannequin(figure):
    """2. The head, the hands and the legs grown from their far ends and taken away; the hoodie is what is left."""
    mesh = figure.data
    co, normal = coords(mesh), vertex_normals(mesh)
    starts, ends = neighbours(mesh)
    centre, radius = fit_ball(co[co[:, 2] > HEAD_FIT_FROM])
    on_ball = np.abs(np.linalg.norm(co - centre, axis=1) - radius) < HEAD_SHELL
    body = grow(int(co[:, 2].argmax()), on_ball, starts, ends)
    print("head: ball at %s, radius %.3f: %d points" % (np.round(centre, 3), radius, body.sum()))
    for side in ("l", "r"):
        tip, axis = arm_axis(co, side)
        along = (co - SHOULDERS[side]) @ axis
        allowed = (along > HAND_FREE) | ((along > CUFF_ZONE) & (normal @ axis < CUFF_END_LOOKS))
        hand = grow(tip, allowed, starts, ends)
        print("hand %s: %d points (arm %s)" % (side, hand.sum(), np.round(axis, 3)))
        body |= hand
    allowed = (co[:, 2] < LEGS_FREE) | ((co[:, 2] < HEM_ZONE) & (normal[:, 2] > HEM_LOOKS))
    legs = grow(int(co[:, 2].argmin()), allowed, starts, ends)
    print("legs: %d points" % legs.sum())
    body |= legs
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.where(body)[0]], context="VERTS")
    # What is left that is not the hoodie's one piece: crumbs between the cuts.
    pieces, remaining = [], set(bm.faces)
    while remaining:
        seed = remaining.pop()
        piece, stack = [seed], [seed]
        while stack:
            for edge in stack.pop().edges:
                for other in edge.link_faces:
                    if other in remaining:
                        remaining.discard(other)
                        piece.append(other)
                        stack.append(other)
        pieces.append(piece)
    pieces.sort(key=len, reverse=True)
    bmesh.ops.delete(bm, geom=[f for p in pieces[1:] for f in p], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(mesh)
    bm.free()
    print("hoodie: %d faces kept, %d crumbs (%d faces) dropped" % (len(mesh.polygons), len(pieces) - 1, sum(len(p) for p in pieces[1:])))


def even_rims(mesh, passes):
    """Each opening's edge evened out: every point on it moved toward the middle of its two neighbours along it, passes times."""
    bm = bmesh.new()
    bm.from_mesh(mesh)
    rim = [v for v in bm.verts if v.is_boundary]
    pairs = {v: [e.other_vert(v) for e in v.link_edges if e.is_boundary] for v in rim}
    for _ in range(passes):
        moved = {v: (ends[0].co + ends[1].co) * 0.5 for v, ends in pairs.items() if len(ends) == 2}
        for v, middle in moved.items():
            v.co = v.co.lerp(middle, 0.5)
    bm.to_mesh(mesh)
    bm.free()
    print("rims: %d points evened out" % len(rim))


def iron_lips(mesh):
    """The cloth within LIP_REACH of each opening's edge smoothed, LIP_PASSES times: pushed out round the hand (sleeves_off), a cuff's lip
    folded over itself in a flap (model_qa: two faces on top of each other at the back of the right cuff)."""
    co = coords(mesh)
    starts, ends = neighbours(mesh)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    rim = np.array([v.co[:] for v in bm.verts if v.is_boundary])
    bm.free()
    near = KDTree(len(rim))
    for i, p in enumerate(rim):
        near.insert(p, i)
    near.balance()
    lip = np.array([near.find(p)[2] < LIP_REACH for p in co])
    degree = np.maximum(np.diff(starts), 1)[:, None]
    sources = np.repeat(np.arange(len(co)), np.diff(starts))
    for _ in range(LIP_PASSES):
        total = np.zeros_like(co)
        np.add.at(total, sources, co[ends])
        co[lip] = 0.5 * co[lip] + 0.5 * (total / degree)[lip]
    mesh.vertices.foreach_set("co", co.ravel())
    mesh.update()
    print("lips: %d points ironed" % lip.sum())


def smooth(t):
    t = np.clip(t, 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def sleeve_share(co, side):
    """How much each point is the sleeve's on one side (1) or the trunk's (0): nearer the arm's surface than the trunk's (octaslash_rig's
    sizes), along the game's arm, and how far down it."""
    a, b = SHOULDERS[side], HANDS[side]
    axis = (b - a) / np.linalg.norm(b - a)
    along = (co - a) @ axis
    to_arm = np.linalg.norm(co - (a + np.clip(along, 0.0, None)[:, None] * axis), axis=1) - ARM_SURFACE
    to_trunk = np.hypot(co[:, 0], co[:, 1]) - TRUNK_SURFACE
    s = 1.0 if side == "l" else -1.0
    return smooth((to_trunk - to_arm) / SLEEVE_BLEND + 0.5) * (co[:, 0] * s > 0.0), along


def lay_sleeves(obj):
    """3. Each sleeve laid along the game's arm, ring by ring: the middle of its cloth at each distance down the arm moved onto the arm's line
    (fading in below the shoulder, where sleeve and trunk are one); then shortened to end at the wrist."""
    mesh = obj.data
    co = coords(mesh)
    for side in ("l", "r"):
        share, _ = sleeve_share(co, side)
        a = SHOULDERS[side]
        game = (HANDS[side] - a) / np.linalg.norm(HANDS[side] - a)
        along = (co - a) @ game
        off_line = (co - a) - along[:, None] * game
        sleeve = share > 0.9
        rings = np.arange(TURN_FROM[0], along[sleeve].max() + RING_STEP, RING_STEP)
        middles = np.array([off_line[sleeve & (np.abs(along - t) < RING_STEP)].mean(0) if (sleeve & (np.abs(along - t) < RING_STEP)).any()
                            else np.zeros(3) for t in rings])
        kernel = np.ones(RING_SMOOTHING) / RING_SMOOTHING
        middles = np.stack([np.convolve(np.pad(middles[:, k], RING_SMOOTHING // 2, mode="edge"), kernel, mode="valid") for k in range(3)], 1)
        offset = np.stack([np.interp(along, rings, middles[:, k]) for k in range(3)], 1)
        weight = share * smooth((along - TURN_FROM[0]) / (TURN_FROM[1] - TURN_FROM[0]))
        co -= offset * weight[:, None]
        cuff = middles[-RING_SMOOTHING]
        # shortened along the game's arm
        along = (co - a) @ game
        squeeze = 1.0 - SHORTEN_BY / (SHORTEN_TO - SHORTEN_FROM)
        pressed = np.where(along > SHORTEN_TO, along - SHORTEN_BY,
                           np.where(along > SHORTEN_FROM, SHORTEN_FROM + (along - SHORTEN_FROM) * squeeze, along))
        co += (share * (pressed - along))[:, None] * game
        print("sleeve %s: laid on the game's arm (its cuff was %s off the line), shortened by %.0f cm" % (
            side, np.round(cuff, 3), SHORTEN_BY * 100))
    mesh.vertices.foreach_set("co", co.ravel())
    mesh.update()


class Spreader:
    """Pushes smoothed over the cloth: each spread over the rings of points round it, then evened out (a lone point pushed out is a spike, and
    a push read off the body's coarse skin is lumpy)."""

    def __init__(self, mesh):
        starts, self.ends = neighbours(mesh)
        self.degree = np.maximum(np.diff(starts).astype(float), 1.0)[:, None]
        self.sources = np.repeat(np.arange(len(mesh.vertices)), np.diff(starts))

    def averaged(self, values):
        total = np.zeros_like(values)
        np.add.at(total, self.sources, values[self.ends])
        return total / self.degree

    def __call__(self, push):
        for _ in range(PUSH_SPREAD):
            spread = self.averaged(push)
            longer = np.linalg.norm(spread, axis=1) > np.linalg.norm(push, axis=1)
            push[longer] = spread[longer]
        for _ in range(PUSH_SMOOTHING):
            push = 0.5 * push + 0.5 * self.averaged(push)
        return push * PUSH_OVERSHOOT


def body_tree():
    return BVHTree.FromObject(body, bpy.context.evaluated_depsgraph_get())


def sleeves_off(obj):
    """4a. Each sleeve off the arm and hand, straight out from the arm's line: at each point's place down the arm, the body's outermost skin in
    that point's direction, and CLEAR more. A cuff's lip, which turned in to Meshy's thin wrist, comes out to the game's hand's outline. (Pushed
    the way the cloth faces, the lip, facing down the arm, slid down over the hand like a mitten.)"""
    mesh = obj.data
    tree = body_tree()
    spread = Spreader(mesh)
    for round_ in range(PUSH_ROUNDS):
        co = coords(mesh)
        push = np.zeros_like(co)
        for side in ("l", "r"):
            share, along = sleeve_share(co, side)
            a = SHOULDERS[side]
            game = (HANDS[side] - a) / np.linalg.norm(HANDS[side] - a)
            for i in np.where((share > 0.5) & (along > TURN_FROM[0]))[0]:
                centre = a + along[i] * game
                out = co[i] - centre
                radius = np.linalg.norm(out)
                if radius < 1e-6:
                    continue
                out /= radius
                hit, _, _, distance = tree.ray_cast(Vector(centre), Vector(out), ARM_REACH)   # from inside the arm out through its skin
                if hit is not None and distance + CLEAR > radius:
                    push[i] = out * (distance + CLEAR - radius) * share[i]
        deepest = np.linalg.norm(push, axis=1).max()
        if round_ == 0:
            print("sleeves off: %d points too near the arm (deepest %.1f cm in)" % ((np.linalg.norm(push, axis=1) > 0).sum(), deepest * 100))
        if deepest < 1e-3:
            break
        co += spread(push)
        mesh.vertices.foreach_set("co", co.ravel())
        mesh.update()
    print("sleeves off: %d rounds, still %.1f mm in at most" % (round_ + 1, deepest * 1000))


def keep_off(obj):
    """4b. The rest of the cloth off the body's skin by CLEAR, in rounds, out the way the skin under it faces; then off the head's ball."""
    mesh = obj.data
    tree = body_tree()
    spread = Spreader(mesh)
    for round_ in range(PUSH_ROUNDS):
        co = coords(mesh)
        push = np.zeros_like(co)
        trunk = np.ones(len(co), dtype=bool)   # the sleeves are sleeves_off's
        for side in ("l", "r"):
            share, along = sleeve_share(co, side)
            trunk &= ~((share > 0.5) & (along > TURN_FROM[0]))
        for i in np.where(trunk)[0]:
            p = co[i]
            nearest, normal, _, distance = tree.find_nearest(Vector(p), CLEAR + MAX_IN)
            if nearest is not None:
                signed = distance if (Vector(p) - nearest).dot(normal) >= 0.0 else -distance
                if signed < CLEAR:
                    push[i] = np.array(normal) * (CLEAR - signed)
        deepest = np.linalg.norm(push, axis=1).max()
        if round_ == 0:
            print("keep off: %d points nearer the skin than %.1f cm (deepest %.1f cm in)" % (
                (np.linalg.norm(push, axis=1) > 0).sum(), CLEAR * 100, deepest * 100))
        if deepest < 1e-3:
            break
        co += spread(push)
        mesh.vertices.foreach_set("co", co.ravel())
        mesh.update()
    print("keep off: %d rounds, still %.1f mm in at most" % (round_ + 1, deepest * 1000))
    co = coords(mesh)
    head = 0
    for i, p in enumerate(co):
        from_head = Vector(p) - HEAD_CENTRE
        if from_head.length < HEAD_RADIUS + OFF_THE_HEAD:
            co[i] = np.array(HEAD_CENTRE + from_head.normalized() * (HEAD_RADIUS + OFF_THE_HEAD))
            head += 1
    mesh.vertices.foreach_set("co", co.ravel())
    mesh.update()
    print("keep off: %d points moved off the head" % head)


def reduce(obj):
    """5. A copy kept at full detail (the detail is baked off it), the hoodie itself reduced to TRIANGLES, the two halves alike."""
    detail = obj.copy()
    detail.data = obj.data.copy()
    detail.name = "HoodieDetail"
    bpy.context.scene.collection.objects.link(detail)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    triangles = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    modifier = obj.modifiers.new("reduce", "DECIMATE")
    modifier.ratio = min(1.0, TRIANGLES / triangles)
    modifier.use_symmetry = True
    modifier.symmetry_axis = "X"
    bpy.ops.object.modifier_apply(modifier="reduce")
    modifier = obj.modifiers.new("tris", "TRIANGULATE")
    bpy.ops.object.modifier_apply(modifier="tris")
    obj.data.shade_smooth()
    print("reduced: %d triangles to %d" % (triangles, len(obj.data.polygons)))
    return detail


def face_frame(mesh):
    """Each face's middle and normal, and its points."""
    centres = np.empty(len(mesh.polygons) * 3)
    mesh.polygons.foreach_get("center", centres)
    normals = np.empty(len(mesh.polygons) * 3)
    mesh.polygons.foreach_get("normal", normals)
    return centres.reshape(-1, 3), normals.reshape(-1, 3)


def corners(mesh):
    """Each face corner's point and face."""
    point = np.empty(len(mesh.loops), dtype=np.int64)
    mesh.loops.foreach_get("vertex_index", point)
    face = np.repeat(np.arange(len(mesh.polygons)), [len(p.vertices) for p in mesh.polygons])
    return point, face


def into_box(uv, box):
    """uv (an island or several) scaled evenly to fit box, less BOX_MARGIN all round."""
    lo, hi = uv.min(0), uv.max(0)
    u0, v0, u1, v1 = box
    scale = min((u1 - u0 - 2 * BOX_MARGIN) / max(hi[0] - lo[0], 1e-6), (v1 - v0 - 2 * BOX_MARGIN) / max(hi[1] - lo[1], 1e-6))
    return (uv - lo) * scale + np.array([u0 + BOX_MARGIN, v0 + BOX_MARGIN]), scale


def lay_out(obj):
    """5. The texture's layout (see the top): each face is the front's or the back's when it is seen first from that side and faces it, a
    sleeve's (unrolled round the game's arm, its seam under the arm), or one of the rest (laid out by Blender). Also flags the sleeves'
    points in a second set of texture coordinates (u = 1), for the skinning (garment_rig.sleeves_only)."""
    mesh = obj.data
    co = coords(mesh)
    centres, normals = face_frame(mesh)
    point, face = corners(mesh)
    tree = BVHTree.FromPolygons([v.co for v in mesh.vertices], [p.vertices for p in mesh.polygons])
    kind = np.full(len(centres), "rest", dtype=object)
    shares = {}
    for side in ("l", "r"):
        share, along = sleeve_share(co, side)
        shares[side] = share
        a = SHOULDERS[side]
        game = (HANDS[side] - a) / np.linalg.norm(HANDS[side] - a)
        face_share = np.zeros(len(centres))
        np.add.at(face_share, face, share[point])
        face_share /= np.bincount(face, minlength=len(centres))
        kind[(face_share > 0.5) & (normals @ game <= LIP_FACING)] = side
        kind[(face_share > 0.5) & (normals @ game > LIP_FACING)] = "lip"
    for i in np.where(kind == "rest")[0]:
        c, n = centres[i], normals[i]
        for name, eye, facing in (("front", -1.0, -n[1]), ("back", 1.0, n[1])):
            if facing <= FACING:
                continue
            _, _, hit, _ = tree.ray_cast(Vector((c[0], eye * 3.0, c[2])), Vector((0.0, -eye, 0.0)))
            if hit == i:
                kind[i] = name
    uv = np.zeros((len(point), 2))
    p = co[point]
    front, back = kind[face] == "front", kind[face] == "back"
    uv[front] = np.stack([FRONT_U + p[front, 0] * PRINT_SCALE, PIECE_V + (p[front, 2] - PRINT_FLOOR) * PRINT_SCALE], 1)
    uv[back] = np.stack([BACK_U - p[back, 0] * PRINT_SCALE, PIECE_V + (p[back, 2] - PRINT_FLOOR) * PRINT_SCALE], 1)
    for name in ("front", "back"):
        on = kind[face] == name
        lo, hi = uv[on].min(0), uv[on].max(0)
        print("%s: %d faces, on the texture from %s to %s" % (name, (kind == name).sum(), np.round(lo, 3), np.round(hi, 3)))
        if lo[1] < PIECE_V or hi[1] > 1.0 or lo[0] < (0.0 if name == "front" else 0.5) or hi[0] > (0.5 if name == "front" else 1.0):
            print("  WARNING: the %s spills out of its piece" % name)
    unrolled, sleeve_scale = {}, np.inf
    for side in ("l", "r"):
        on = kind[face] == side
        a = SHOULDERS[side]
        game = (HANDS[side] - a) / np.linalg.norm(HANDS[side] - a)
        outward = np.array([1.0 if side == "l" else -1.0, 0.0, 0.0])
        outward -= (outward @ game) * game
        outward /= np.linalg.norm(outward)
        ahead = np.cross(game, outward)
        rel = p[on] - a
        along = rel @ game
        across = rel - along[:, None] * game
        angle = np.arctan2(across @ ahead, across @ outward)   # 0 straight out, the seam under the arm (+-pi)
        faces_on = face[on]
        for f in np.unique(faces_on):
            mine = faces_on == f
            if np.ptp(angle[mine]) > np.pi:
                angle[mine & (angle < 0.0)] += 2.0 * np.pi
        radius = np.linalg.norm(across, axis=1)
        unrolled[side] = np.stack([angle * radius, -along], 1)
        _, scale = into_box(unrolled[side], SLEEVE_BOXES[side])
        sleeve_scale = min(sleeve_scale, scale)
    for side in ("l", "r"):
        on = kind[face] == side
        flat = unrolled[side]
        u0, v0, _, _ = SLEEVE_BOXES[side]
        uv[on] = (flat - flat.min(0)) * sleeve_scale + np.array([u0 + BOX_MARGIN, v0 + BOX_MARGIN])
        print("sleeve %s: %d faces, %.3f of the texture a metre" % (side, (kind == side).sum(), sleeve_scale))
    layer = mesh.uv_layers.new(name="UVMap")
    layer.data.foreach_set("uv", uv.ravel())
    # The rest: Blender's own unwrap, packed into REST_BOX.
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    kind[kind == "lip"] = "rest"
    rest = kind == "rest"
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.context.tool_settings.mesh_select_mode = (False, False, True)
    edit = bmesh.from_edit_mesh(mesh)
    for element in list(edit.verts) + list(edit.edges) + list(edit.faces):
        element.select = False
    edit.faces.ensure_lookup_table()
    for i in np.where(rest)[0]:
        edit.faces[i].select_set(True)
    bmesh.update_edit_mesh(mesh)
    bpy.ops.uv.smart_project(angle_limit=np.radians(60.0), island_margin=0.02)
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=False, margin=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")
    layer = mesh.uv_layers["UVMap"]   # the edit made the layers anew
    uv = np.empty(len(point) * 2)
    layer.data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)
    on = rest[face]
    uv[on], _ = into_box(uv[on], REST_BOX)
    layer.data.foreach_set("uv", uv.ravel())
    print("rest: %d faces" % rest.sum())
    # The sleeves' points, for the skinning.
    flags = mesh.uv_layers.new(name="Sleeve")
    sleeve = np.maximum(shares["l"], shares["r"]) > 0.5
    flag = np.zeros((len(point), 2))
    flag[:, 0] = sleeve[point]
    flags.data.foreach_set("uv", flag.ravel())
    mesh.uv_layers.active = mesh.uv_layers["UVMap"]
    return kind


def uv_coverage(mesh, size):
    """The texels (rows bottom up) that some face's texture triangle covers."""
    uv = np.empty(len(mesh.loops) * 2)
    mesh.uv_layers["UVMap"].data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 3, 2) * size   # the faces are triangles
    covered = np.zeros((size, size), dtype=bool)
    for a, b, c in uv:
        x0, y0 = np.floor(np.minimum(np.minimum(a, b), c)).astype(int)
        x1, y1 = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int)
        x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, size - 1), min(y1, size - 1)
        if x1 < x0 or y1 < y0:
            continue
        xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        area = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(area) < 1e-9:
            continue
        w0 = ((b[0] - xs) * (c[1] - ys) - (c[0] - xs) * (b[1] - ys)) / area
        w1 = ((c[0] - xs) * (a[1] - ys) - (a[0] - xs) * (c[1] - ys)) / area
        inside = (w0 >= 0) & (w1 >= 0) & (w0 + w1 <= 1)
        covered[y0:y1 + 1, x0:x1 + 1] |= inside
    return covered


def bleed(values, reach):
    """Empty texels (nan) given their filled neighbours' mean, ring by ring out to reach; the rest white."""
    values = values.copy()
    for _ in range(reach):
        empty = np.isnan(values)
        if not empty.any():
            break
        padded = np.pad(values, 1, constant_values=np.nan)
        near = np.stack([padded[:-2, 1:-1], padded[2:, 1:-1], padded[1:-1, :-2], padded[1:-1, 2:]])
        count = (~np.isnan(near)).sum(0)
        mean = np.nansum(near, 0) / np.maximum(count, 1)
        values[empty & (count > 0)] = mean[empty & (count > 0)]
    return np.where(np.isnan(values), 1.0, values)


def bake_detail(obj, detail):
    """6. The full-detail surface's shading in the creases (ambient occlusion) onto the reduced one's texture, levelled, written grey."""
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = BAKE_SAMPLES
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")
    scene.world.light_settings.distance = AO_DISTANCE
    image = bpy.data.images.new("HoodieDetail", BAKE_SIZE, BAKE_SIZE, alpha=False, float_buffer=False)
    image.generated_color = (1.0, 0.0, 1.0, 1.0)   # magenta: no face there
    material = bpy.data.materials.new("HoodieBake")
    material.use_nodes = True
    node = material.node_tree.nodes.new("ShaderNodeTexImage")
    node.image = image
    material.node_tree.nodes.active = node
    obj.data.materials.clear()
    obj.data.materials.append(material)
    for o in scene.objects:
        o.hide_render = o not in (obj, detail)
        o.select_set(False)
    # The reduced surface lies within a centimetre of the full one: the occlusion read off the full one must not meet it.
    for ray in ("visible_camera", "visible_diffuse", "visible_glossy", "visible_transmission", "visible_volume_scatter", "visible_shadow"):
        setattr(obj, ray, False)
    detail.select_set(True)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bake = scene.render.bake
    bake.use_selected_to_active = True
    bake.cage_extrusion = BAKE_REACH
    bake.max_ray_distance = 2.0 * BAKE_REACH
    bake.margin = 16
    bpy.ops.object.bake(type="AO")
    grey = np.array(image.pixels[:]).reshape(BAKE_SIZE, BAKE_SIZE, 4)[:, :, 1]
    covered = uv_coverage(obj.data, BAKE_SIZE)
    white, black = np.quantile(grey[covered], [1.0 - WHITE_POINT, DARKEST])
    level = DETAIL_FLOOR + (1.0 - DETAIL_FLOOR) * np.clip((grey - black) / max(white - black, 1e-3), 0.0, 1.0)
    level = bleed(np.where(covered, level, np.nan), BLEED)
    out = bpy.data.images.new("HoodieDetailOut", BAKE_SIZE, BAKE_SIZE, alpha=False)
    out.pixels.foreach_set(np.dstack([level, level, level, np.ones_like(level)]).ravel().astype(np.float32))
    out.scale(DETAIL_SIZE, DETAIL_SIZE)
    out.filepath_raw = OUT_DETAIL
    out.file_format = "PNG"
    out.save()
    node.image = out   # the pictures show the hoodie with it
    print("WROTE %s: %.0f%% of the texture covered, the cloth's white at %.3f of the bake" % (OUT_DETAIL, 100 * covered.mean(), white))
    return out


def skin_hoodie(obj):
    """7. The hoodie's weights (../garment_rig.py, the parka's steps)."""
    mesh = obj.data
    co = coords(mesh)
    weights = body_weights(obj, body, rig)
    weights = sleeves_only(weights, co, mesh, ARMS_FROM)
    weights = share_armpits(weights, co, mesh, ARMPIT_REACH, ARMPIT_ABOVE, ARMPIT_SMOOTHING)
    weights = lift_collar(weights, co, COLLAR_FROM, COLLAR_RISE, COLLAR_REACH, COLLAR_FRONT)
    return co, weights


def take_trim(obj, detail):
    """THE OWNER'S TRIM (2026-11-30: "i trimmed the fat around the vneck how i wanted"): the reduced hoodie as they cut it in Blender
    (HoodieTrim.glb, made from this script's own reduced hoodie, faces taken away and nothing moved) takes the place of the reduced one, and
    the full-detail one loses what lay under the faces they took away (it is what the detail is baked off)."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=TRIM)
    trim = [o for o in bpy.data.objects if o not in before and o.type == "MESH"][0]
    trim.data.transform(trim.matrix_world)
    trim.matrix_world.identity()
    kept = KDTree(len(trim.data.polygons))
    for i, p in enumerate(trim.data.polygons):
        kept.insert(p.center, i)
    kept.balance()
    mine = obj.data.polygons
    gone = np.array([kept.find(p.center)[2] > TRIM_MATCH for p in mine])
    centres = KDTree(len(mine))
    for i, p in enumerate(mine):
        centres.insert(p.center, i)
    centres.balance()
    bm = bmesh.new()
    bm.from_mesh(detail.data)
    under = [f for f in bm.faces if gone[centres.find(f.calc_center_median())[1]]]
    bmesh.ops.delete(bm, geom=under, context="FACES")
    bm.to_mesh(detail.data)
    bm.free()
    count = len(mine)
    old = obj.data
    obj.data = trim.data
    obj.data.name = old.name
    while obj.data.uv_layers:
        obj.data.uv_layers.remove(obj.data.uv_layers[0])
    obj.data.shade_smooth()
    bpy.data.objects.remove(trim)
    bpy.data.meshes.remove(old)
    print("trim: the owner's %d faces in place of %d (%d taken away); %d faces of the full detail under them taken away too" % (
        len(obj.data.polygons), count, gone.sum(), len(under)))


def openings(mesh):
    """The hoodie's open edges as loops: the lowest point and the length of each."""
    bm = bmesh.new()
    bm.from_mesh(mesh)
    rims = []
    left = {e for e in bm.edges if e.is_boundary}
    while left:
        start = left.pop()
        loop, stack = [start], [start]
        while stack:
            e = stack.pop()
            for v in e.verts:
                for other in v.link_edges:
                    if other in left:
                        left.discard(other)
                        loop.append(other)
                        stack.append(other)
        points = np.array([v.co[:] for e in loop for v in e.verts])
        rims.append((len(loop), points.mean(0), sum(e.calc_length() for e in loop)))
    bm.free()
    return sorted(rims, key=lambda r: -r[0])


def render(objects, folder, name, views=("front", "back", "side", "three", "threeback", "below"), size=900):
    """Workbench pictures of objects for looking at."""
    scene = bpy.context.scene
    shown = {o: o.hide_render for o in scene.objects}
    for o in scene.objects:
        o.hide_render = o not in objects
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "TEXTURE"
    scene.display.shading.show_cavity = True
    scene.display.shading.show_backface_culling = True
    scene.render.resolution_x = scene.render.resolution_y = size
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")
    scene.world.color = (0.55, 0.1, 0.5)   # magenta: a hole shows
    cam = scene.camera
    if cam is None:
        cam = bpy.data.objects.new("Look", bpy.data.cameras.new("Look"))
        scene.collection.objects.link(cam)
        scene.camera = cam
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 1.6
    directions = {"front": (0, -1, 0), "back": (0, 1, 0), "side": (1, 0, 0), "three": (0.7, -0.7, 0.2), "threeback": (-0.7, 0.7, 0.2),
                  "below": (0.0, -0.35, -1.0), "above": (0.0, -0.35, 1.0)}
    for view in views:
        d = Vector(directions[view]).normalized()
        cam.location = Vector((0.0, 0.0, 1.45)) + d * 6.0
        cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(folder, "%s_%s.png" % (name, view))
        bpy.ops.render.render(write_still=True)
    for o, hidden in shown.items():
        o.hide_render = hidden


bpy.ops.wm.read_factory_settings(use_empty=True)
run(os.path.join(SOURCE_ART, "Octaslash", "octaslash_rig.py"))
body, head, rig = bpy.data.objects["Body"], bpy.data.objects["Head"], bpy.data.objects["CityXRig"]
hoodie = import_figure()
cut_mannequin(hoodie)
lay_sleeves(hoodie)
even_rims(hoodie.data, RIM_PASSES)
sleeves_off(hoodie)
keep_off(hoodie)
detail = reduce(hoodie)
sleeves_off(hoodie)   # the reduced surface cuts a little inside the full one between its points
keep_off(hoodie)
iron_lips(hoodie.data)
even_rims(hoodie.data, RIM_PASSES)
sleeves_off(hoodie)
if TRIM:
    take_trim(hoodie, detail)
run(os.path.join(HERE, "hoodie_pocket.py"))
front, hole = smooth_front(hoodie)
pocket = Pocket(front)
remake_front(hoodie, POCKET_SPACING, pocket, front)
for count, middle, length in openings(hoodie.data):
    print("opening: %d edges, %.2f m round, about %s" % (count, length, np.round(middle, 3)))
lay_out(hoodie)
bake_detail(hoodie, bake_source(hoodie, detail, hole))
run(os.path.join(SOURCE_ART, "garment_rig.py"))
co, weights = skin_hoodie(hoodie)
write_garment(hoodie.data, co, weights, OUT_MODEL)
if RENDER:
    os.makedirs(RENDER, exist_ok=True)
    render([hoodie], RENDER, "hoodie")
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RENDER, "hoodie.blend"))
