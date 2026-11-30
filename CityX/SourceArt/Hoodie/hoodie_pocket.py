# THE HOODIE'S POCKET (exec'd by hoodie_build.py). Owner, 2026-11-30: "the front pocket design is too bulky and ugly can you copy the front
# pocket design from this other hoodie model i generated. its a much better design and is less bulky", "make it look clean".
#
# Meshy's own pocket stood 6 cm off the front, its sides bulging round the hips. The front there is taken away and made again, smooth. The
# cloth is read round the trunk as a cylinder reads it (how far out from the trunk's middle, at each turn round it and height), so the front
# and the hips' sides are one sheet: the cloth round the hole is read so, and the hole filled with the smoothest sheet that meets it, slope
# and all (a thin plate: the torso's roundness carries on through). On it lies the pocket of Meshy's "Hooded Void"
# (Downloads/Meshy_AI_Hooded_Void_20260930_generate.fbx), as measured on that model scaled to the body's 2.6 m against a 5 cm grid, seen
# from in front: a panel POCKET_RAISE proud of the front, its top edge straight, its sides curving out to the waistband, sewn round with a soft
# edge; along the upper part of each side the opening, the panel's edge a rolled lip with a slit behind it. The pocket's edges are drawn into
# the new cloth as lines of points, so they stay crisp however coarse the rest of the cloth is.
import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import delaunay_2d_cdt
from mathutils.kdtree import KDTree

# The Hooded Void's pocket seen from in front: (share of its height up from the bottom, half its width there), metres; the opening along each
# side from POCKET_OPEN_FROM of the height up to the top corner.
POCKET_SIDE = [(0.0, 0.256), (0.238, 0.248), (0.476, 0.236), (0.714, 0.216), (1.0, 0.170)]
POCKET_HEIGHT, POCKET_OPEN_FROM = 0.336, 0.29
POCKET_BOTTOM = 0.93       # on this hoodie's waistband: its top edge is at 0.92 m in the middle (measured)
POCKET_RAISE = 0.012       # the panel stands this far proud of the front (Meshy's own: 6 cm)
POCKET_PUFF = 0.004        # ... a little more over its middle, as a pocket's cloth rounds out
POCKET_BEVEL = 0.006       # a sewn edge comes down to the front over this width
LIP_DROP = 0.25            # the opening's rolled lip falls this share of the raise at its very edge
SLIT_WIDTH, SLIT_DEPTH = 0.004, 0.008   # the slit behind the opening's lip, and its fade back to the front over SLIT_FADE
SLIT_FADE = 0.008
# The trunk read as a cylinder round TRUNK_MIDDLE (x, y; the figure's front is -y); a turn round it is counted as the arc at TRUNK_RADIUS.
TRUNK_MIDDLE, TRUNK_RADIUS = (0.0, -0.03), 0.28
# The front remade: the cloth between these heights, no further round from straight ahead than REMAKE_TURN (the old pocket bulged round the
# hips to about 75 degrees) and no further out than REMAKE_OUT (the sleeves hang beyond it).
REMAKE_FROM, REMAKE_TO, REMAKE_TURN, REMAKE_OUT = 0.905, 1.33, np.radians(84.0), 0.37
BASE_STEP = 0.01           # the smooth front is solved on a grid this fine
FEATURE_STEP = 0.01        # the pocket's edge lines sampled this finely (read off the measured outline)
LINE_STEP = 0.015          # ... and drawn into the cloth no coarser than this (half the cloth's own spacing where that is finer)
# The detail is baked off the reduced hoodie made finer (each face cut in SOURCE_CUTS^2) and, away from the new front, laid back onto the
# full-detail cloth's folds (moved along its normal up to SOURCE_REACH); over FOLDS_BLEND round the new front it goes from one to the other.
SOURCE_CUTS, SOURCE_REACH, FOLDS_BLEND = 2, 0.02, 0.03
GAP_SIDES = 16             # a gap left in the new cloth with no more edges than this is closed (in up to GAP_ROUNDS rounds)
GAP_ROUNDS = 4
WELD = 0.004               # points of the new cloth nearer than this are one


def around(p):
    """A point as the cylinder reads it: (arc round from straight ahead, height, how far out)."""
    dx, ahead = p[0] - TRUNK_MIDDLE[0], TRUNK_MIDDLE[1] - p[1]
    return np.arctan2(dx, ahead) * TRUNK_RADIUS, p[2], np.hypot(dx, ahead)


def back_to_space(s, z, r):
    turn = s / TRUNK_RADIUS
    return Vector((TRUNK_MIDDLE[0] + r * np.sin(turn), TRUNK_MIDDLE[1] - r * np.cos(turn), z))


def resample(points, closed, step):
    """Points every step along the polyline."""
    path = np.vstack([points, points[:1]]) if closed else points
    seg = np.linalg.norm(np.diff(path, axis=0), axis=1)
    along = np.concatenate([[0.0], np.cumsum(seg)])
    count = max(int(np.ceil(along[-1] / step)), 2)
    t = np.linspace(0.0, along[-1], count, endpoint=not closed)
    return np.stack([np.interp(t, along, path[:, 0]), np.interp(t, along, path[:, 1])], 1)


def inside_polygon(poly):
    def test(p):
        x, z = p
        inside = False
        for i in range(len(poly)):
            a, b = poly[i], poly[i - 1]
            if (a[1] > z) != (b[1] > z) and x < (b[0] - a[0]) * (z - a[1]) / (b[1] - a[1]) + a[0]:
                inside = not inside
        return inside
    return test


def to_polyline(poly, p):
    """Distance from p to the closed polyline, and the index of the nearest segment."""
    a, b = poly, np.roll(poly, -1, 0)
    ab = b - a
    t = np.clip(((p - a) * ab).sum(1) / np.maximum((ab * ab).sum(1), 1e-12), 0.0, 1.0)
    d = np.linalg.norm(a + t[:, None] * ab - p, axis=1)
    i = int(d.argmin())
    return d[i], i


class Pocket:
    """The pocket's edge on the cloth (arc, height) and how far each point of the cloth stands out because of it."""

    def __init__(self, front):
        """front(s, z): how far out the smooth front lies; the measured outline, seen from in front, is laid round it."""
        shares = np.linspace(0.0, 1.0, 25)
        half = np.interp(shares, [s for s, _ in POCKET_SIDE], [w for _, w in POCKET_SIDE])
        heights = POCKET_BOTTOM + shares * POCKET_HEIGHT
        outline, opening = [], []
        for side in (-1.0, 1.0):
            order = range(len(shares)) if side < 0 else reversed(range(len(shares)))
            for k in order:
                outline.append((self.arc_of(side * half[k], heights[k], front), heights[k]))
                opening.append(shares[k] >= POCKET_OPEN_FROM)
        outline, opening = np.array(outline), np.array(opening)
        self.edge = resample(outline, True, FEATURE_STEP)
        flags = KDTree(len(outline))
        for i, (s, z) in enumerate(outline):
            flags.insert((s, z, 0.0), i)
        flags.balance()
        self.opening = np.array([opening[flags.find((s, z, 0.0))[1]] for s, z in self.edge])
        self.inside = inside_polygon(self.edge)
        ahead = np.roll(self.edge, -1, 0) - np.roll(self.edge, 1, 0)
        ahead /= np.linalg.norm(ahead, axis=1)[:, None]
        self.inward = np.stack([ahead[:, 1], -ahead[:, 0]], 1)
        if not self.inside(self.edge[0] + self.inward[0] * 0.01):
            self.inward = -self.inward
        self.middle = self.edge.mean(0)
        self.half_width = np.abs(self.edge[:, 0] - self.middle[0]).max()

    @staticmethod
    def arc_of(x, z, front):
        """The arc round the trunk at which the cloth seen from in front lies at x."""
        s = x
        for _ in range(4):
            r = front(s, z)
            s = np.arcsin(np.clip((x - TRUNK_MIDDLE[0]) / r, -1.0, 1.0)) * TRUNK_RADIUS
        return s

    def raise_at(self, p):
        """How far the cloth at p (arc, height) stands out of the smooth front because of the pocket."""
        d, i = to_polyline(self.edge, p)
        d = d if self.inside(p) else -d
        opening = bool(self.opening[i])
        if d >= POCKET_BEVEL:
            u = (p[0] - self.middle[0]) / self.half_width
            v = (p[1] - POCKET_BOTTOM) / POCKET_HEIGHT * 2.0 - 1.0
            return POCKET_RAISE + POCKET_PUFF * max(0.0, 1.0 - u * u) * max(0.0, 1.0 - v * v)
        if opening:
            if d >= 0.0:
                return POCKET_RAISE * (1.0 - LIP_DROP * (1.0 - d / POCKET_BEVEL))
            if d >= -SLIT_WIDTH:
                return -SLIT_DEPTH
            if d >= -SLIT_WIDTH - SLIT_FADE:
                t = (-d - SLIT_WIDTH) / SLIT_FADE
                return -SLIT_DEPTH * (1.0 - t * t * (3.0 - 2.0 * t))
            return 0.0
        if d <= 0.0:
            return 0.0
        t = d / POCKET_BEVEL
        return POCKET_RAISE * t * t * (3.0 - 2.0 * t)

    def lines(self, step):
        """The pocket's edge lines to draw into the cloth, each (points, closed, crease): the edge every step, the bevel's top inside it, and outside
        each opening the slit and the end of its fade. Every line is the edge's own points moved in or out (mitred at the corners), so the
        cloth between two lines is an even strip, not triangles twisted across it (sampled apart, they came out saw-toothed)."""
        edge = resample(self.edge, True, step)
        ahead = np.roll(edge, -1, 0) - edge
        ahead /= np.linalg.norm(ahead, axis=1)[:, None]
        normal = np.stack([ahead[:, 1], -ahead[:, 0]], 1)
        if not self.inside(edge[0] + (normal[0] + np.roll(normal, 1, 0)[0]) * 0.005):
            normal = -normal
        both = normal + np.roll(normal, 1, 0)
        both /= np.linalg.norm(both, axis=1)[:, None]
        inward = both / np.maximum((both * normal).sum(1), 0.5)[:, None]   # mitred: the offset lines stay parallel to the edge
        opening = np.array([self.opening[to_polyline(self.edge, p)[1]] for p in edge])
        lines = [(edge, True, True), (edge + inward * POCKET_BEVEL, True, False)]
        for side in (edge[:, 0] < self.middle[0], edge[:, 0] > self.middle[0]):
            run = np.where(opening & side)[0]
            run = run[np.argsort(edge[run, 1])]
            for offset, crease in ((SLIT_WIDTH, True), (SLIT_WIDTH + SLIT_FADE, False)):
                lines.append((edge[run] - inward[run] * offset, False, crease))
        return lines


def region_faces(bm):
    """The faces of the front remade: in the height band, round the front no further than REMAKE_TURN, not out on a sleeve."""
    chosen = []
    for f in bm.faces:
        s, z, r = around(f.calc_center_median())
        if REMAKE_FROM <= z <= REMAKE_TO and abs(s) <= REMAKE_TURN * TRUNK_RADIUS and r < REMAKE_OUT:
            chosen.append(f)
    return chosen


def area_of(points):
    p = np.array(points)
    return 0.5 * np.sum(p[:, 0] * np.roll(p[:, 1], -1) - np.roll(p[:, 0], -1) * p[:, 1])


def hole_loops(bm, faces):
    """The faces' edges where they meet the rest, as ordered loops of points, the outer one first."""
    chosen = set(faces)
    edges = [e for f in faces for e in f.edges if sum(1 for g in e.link_faces if g in chosen) == 1]
    nexts = {}
    for e in edges:
        a, b = e.verts
        nexts.setdefault(a, []).append(b)
        nexts.setdefault(b, []).append(a)
    loops, seen = [], set()
    for start in nexts:
        if start in seen:
            continue
        loop, prev, v = [start], None, start
        seen.add(start)
        while True:
            options = [w for w in nexts[v] if w is not prev and w not in seen]
            if not options:
                break
            prev, v = v, options[0]
            loop.append(v)
            seen.add(v)
        loops.append(loop)
    loops.sort(key=lambda loop: -abs(area_of([around(v.co)[:2] for v in loop])))
    return loops


def smooth_front(obj):
    """How far out the front would lie with no pocket, at any (arc, height): read round the trunk on a grid over the region and round it
    (from outside in, so no sleeve), the cells in the hole solved so the sheet bends as little as it can (least squares on the grid's second
    differences: a thin plate). Also returns the hole's outline (arc, height)."""
    mesh = obj.data
    bm = bmesh.new()
    bm.from_mesh(mesh)
    loops = hole_loops(bm, region_faces(bm))
    hole = np.array([around(v.co)[:2] for v in loops[0]])
    keep = set(bm.faces) - set(region_faces(bm))
    tree = BVHTree.FromPolygons([v.co for v in bm.verts], [[v.index for v in f.verts] for f in keep])
    bm.free()
    inside = inside_polygon(hole)
    margin = 0.05
    s0, z0 = hole.min(0) - margin
    s1, z1 = hole.max(0) + margin
    ss = np.arange(s0, s1 + BASE_STEP, BASE_STEP)
    zs = np.arange(z0, z1 + BASE_STEP, BASE_STEP)
    known = np.full((len(zs), len(ss)), np.nan)
    for j, z in enumerate(zs):
        for i, s in enumerate(ss):
            if inside((s, z)):
                continue
            outside = back_to_space(s, z, REMAKE_OUT)
            inward = back_to_space(s, z, 0.0) - outside
            hit, _, _, _ = tree.ray_cast(outside, inward.normalized(), REMAKE_OUT)
            if hit is not None:
                known[j, i] = around(hit)[2]
    free = np.isnan(known)
    index = -np.ones(known.shape, dtype=int)
    index[free] = np.arange(free.sum())
    rows, rhs = [], []
    for j in range(1, len(zs) - 1):
        for i in range(1, len(ss) - 1):
            row = np.zeros(free.sum())
            value = 0.0
            for (dj, di), w in (((0, 0), -4.0), ((1, 0), 1.0), ((-1, 0), 1.0), ((0, 1), 1.0), ((0, -1), 1.0)):
                if free[j + dj, i + di]:
                    row[index[j + dj, i + di]] += w
                else:
                    value += w * known[j + dj, i + di]
            if row.any():
                rows.append(row)
                rhs.append(-value)
    grid = known.copy()
    grid[free] = np.linalg.lstsq(np.array(rows), np.array(rhs), rcond=None)[0]
    print("pocket: the front smoothed on a %d x %d grid, %d cells solved" % (len(ss), len(zs), free.sum()))

    def out_at(s, z):
        fs = np.clip((s - s0) / BASE_STEP, 0, len(ss) - 1.001)
        fz = np.clip((z - z0) / BASE_STEP, 0, len(zs) - 1.001)
        i, j = int(fs), int(fz)
        u, v = fs - i, fz - j
        return ((1 - u) * (1 - v) * grid[j, i] + u * (1 - v) * grid[j, i + 1] + (1 - u) * v * grid[j + 1, i] + u * v * grid[j + 1, i + 1])
    return out_at, hole


def remake_front(obj, spacing, pocket, front):
    """The front's pocket region taken away and made again: the hole's own edge, the pocket's edge lines and a grid of points every spacing,
    triangulated on the unrolled cylinder with the lines kept as edges; each new point as far out as the smooth front, and the pocket's raise."""
    mesh = obj.data
    bm = bmesh.new()
    bm.from_mesh(mesh)
    faces = region_faces(bm)
    loops = hole_loops(bm, faces)
    if len(loops) > 1:
        print("pocket: WARNING the region's edge is %d loops, the outer one used" % len(loops))
    loop = loops[0]
    hole = np.array([around(v.co)[:2] for v in loop])
    bmesh.ops.delete(bm, geom=faces, context="FACES_ONLY")
    inside = inside_polygon(hole)
    points = [Vector(p) for p in hole]
    edges = [(i, (i + 1) % len(hole)) for i in range(len(hole))]
    creased = set()   # the constraint edges that are creases: the pocket's edge and its slits (a crease on every line drew a line on each)
    for line, closed, crease in pocket.lines(min(spacing * 0.5, LINE_STEP)):
        kept = [p for p in line if inside(p)]
        if len(kept) < len(line):
            print("pocket: WARNING %d points of a line of the pocket's fall outside the region" % (len(line) - len(kept)))
        start, n = len(points), len(kept)
        points += [Vector(p) for p in kept]
        if crease:
            creased.update(range(len(edges), len(edges) + (n if closed else n - 1)))
        edges += [(start + k, start + (k + 1) % n) for k in range(n if closed else n - 1)]
    near = KDTree(len(points))
    for i, p in enumerate(points):
        near.insert((p.x, p.y, 0.0), i)
    near.balance()
    (s0, z0), (s1, z1) = hole.min(0), hole.max(0)
    for z in np.arange(z0 + spacing * 0.5, z1, spacing):
        for s in np.arange(s0 + spacing * 0.5, s1, spacing):
            if inside((s, z)) and near.find((s, z, 0.0))[2] > 0.6 * min(spacing, 0.02):
                points.append(Vector((s, z)))
    out_points, out_edges, out_faces, origins, edge_origins, _ = delaunay_2d_cdt(points, edges, [list(range(len(hole)))], 1, 1e-7, True)
    made = []
    for k, p in enumerate(out_points):
        if origins[k] and origins[k][0] < len(loop):
            made.append(loop[origins[k][0]])
        else:
            made.append(bm.verts.new(back_to_space(p.x, p.y, front(p.x, p.y) + pocket.raise_at(np.array([p.x, p.y])))))
    new_faces = 0
    for f in out_faces:
        vs = [made[i] for i in f]
        if len(set(vs)) < 3:
            continue
        a, b, c = (v.co for v in vs)
        middle = (a + b + c) / 3.0
        outward = Vector((middle.x - TRUNK_MIDDLE[0], middle.y - TRUNK_MIDDLE[1], 0.0))
        if (b - a).cross(c - a).dot(outward) < 0.0:   # the cloth's faces look out from the trunk
            vs = vs[::-1]
        try:
            bm.faces.new(vs).smooth = True
            new_faces += 1
        except ValueError:
            pass
    # The pocket's lines are creases: smooth shading carried across its step smeared it (the openings looked rumpled).
    creases = 0
    for (a, b), sources in zip(out_edges, edge_origins):
        if any(e in creased for e in sources):
            edge = bm.edges.get((made[a], made[b]))
            if edge is not None:
                edge.smooth = False
                creases += 1
    # Where the hole's edge folds over itself seen round the trunk (the waistband's lip at the hips' sides), the triangulation leaves a sliver
    # unfilled: any such gap is closed (the hoodie's own openings have 40 edges and more).
    # Two points of the new cloth this near one another are one (the hole's edge, folded at the waistband's lip, left a pair 2 mm apart
    # with a broken edge between them).
    bmesh.ops.remove_doubles(bm, verts=list({v for v in made if v.is_valid}), dist=WELD)
    for _ in range(GAP_ROUNDS):   # a gap shaped like a bow tie is closed one side at a time
        gaps = bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=GAP_SIDES)["faces"]
        if not gaps:
            break
        for face in gaps:
            face.smooth = True
        bmesh.ops.triangulate(bm, faces=gaps)
        print("pocket: %d small gaps closed" % len(gaps))
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    print("pocket: %s: %d faces taken away, %d made (points every %.3f), %d crease edges" % (obj.name, len(faces), new_faces, spacing, creases))


def bake_source(obj, detail, hole):
    """What the detail is baked off: the hoodie as remade, made finer, and away from the new front laid back onto the full-detail cloth's
    folds (moved along its normal onto it), blending over FOLDS_BLEND round the new front. One sheet, so no seam between old and new cloth
    shows in the baked shading."""
    source = obj.copy()
    source.data = obj.data.copy()
    source.name = "HoodieBakeSource"
    bpy.context.scene.collection.objects.link(source)
    bpy.ops.object.select_all(action="DESELECT")
    source.select_set(True)
    bpy.context.view_layer.objects.active = source
    cuts = source.modifiers.new("finer", "SUBSURF")
    cuts.subdivision_type = "SIMPLE"
    cuts.levels = cuts.render_levels = SOURCE_CUTS
    bpy.ops.object.modifier_apply(modifier="finer")
    inside = inside_polygon(hole)
    group = source.vertex_groups.new(name="folds")
    for v in source.data.vertices:
        s, z, r = around(v.co)
        if r > REMAKE_OUT:
            group.add([v.index], 1.0, "REPLACE")
            continue
        d, _ = to_polyline(hole, np.array([s, z]))
        weight = 0.0 if inside((s, z)) else min(1.0, d / FOLDS_BLEND)
        group.add([v.index], weight, "REPLACE")
    wrap = source.modifiers.new("folds", "SHRINKWRAP")
    wrap.target = detail
    wrap.wrap_method = "PROJECT"
    wrap.use_negative_direction = True
    wrap.use_positive_direction = True
    wrap.project_limit = SOURCE_REACH
    wrap.vertex_group = "folds"
    bpy.ops.object.modifier_apply(modifier="folds")
    print("pocket: bake source %d faces" % len(source.data.polygons))
    return source
