"""Writes what is different about a species' body as the game reads it (Character/Body/SpeciesBodyData.cs), and its starting paint. Unity's axes."""
import gzip, struct, numpy as np

POSITION, NORMAL, PAINT, PLACE = 15000.0, 32767.0, 32768.0, 65535.0      # steps a metre, a unit, a whole picture: 0.07 mm, and paint may run past 1

# Our body's bones, in the order its points number them (a species' parts hang on them by name).
BONES = ("hips spine neck arm_l forearm_l hand_l index1_l index2_l middle1_l middle2_l ring1_l ring2_l little1_l little2_l thumb1_l thumb2_l arm_r forearm_r hand_r index1_r index2_r "
         "middle1_r middle2_r ring1_r ring2_r little1_r little2_r thumb1_r thumb2_r thigh_l shin_l foot_l thigh_r shin_r foot_r").split()


def _shorts(values, steps): return np.round(np.asarray(values, float) * steps).astype("<i2")


def write_body(path, vertices, triangles, moved, doubled, placed, corners, bones, chain, points, part_triangles, lies_by):
    """vertices, triangles: how many our body has. moved: (which points, where, normals). doubled: points copied. placed: {point: (a, b)} on the
    scales picture. corners: [(corner, point)] changed. bones: our bones the parts hang on. chain: the parts' own bones' joints and tip (none: one
    row). points: dict of pos, nor, paint, place, bones, weights (bytes adding to 255). part_triangles: (n, 3). lies_by: for each, the triangle of
    our body it lies by, hidden with it under clothes; -1 for never."""
    out = [struct.pack("<ii", vertices, triangles)]; which, where, normal = moved; n = len(points["pos"]); assert n < 65536
    row = np.zeros(len(which), [("v", "<u2"), ("p", "<i2", 3), ("n", "<i2", 3)]); row["v"], row["p"], row["n"] = which, _shorts(where, POSITION), _shorts(normal, NORMAL)
    out += [struct.pack("<i", len(which)), row.tobytes(), struct.pack("<i", len(doubled)), np.array(doubled, "<u2").tobytes()]
    out += [struct.pack("<i", len(placed))] + [struct.pack("<iHH", v, *placed[v]) for v in sorted(placed)]
    out += [struct.pack("<i", len(corners))] + [struct.pack("<ii", *c) for c in corners]
    out += [struct.pack("<i", len(bones))] + [struct.pack("<B", len(b)) + b.encode() for b in bones]
    out += [struct.pack("<i", len(chain) - 1), np.asarray(chain, "<f4").tobytes()]
    row = np.zeros(n, [("p", "<i2", 3), ("n", "<i2", 3), ("u", "<u2", 2), ("s", "<u2", 2), ("b", "u1", 4), ("w", "u1", 4)])
    row["p"], row["n"], row["u"] = _shorts(points["pos"], POSITION), _shorts(points["nor"], NORMAL), np.round(np.asarray(points["paint"], float) * PAINT)
    row["s"], row["b"], row["w"] = np.round(np.asarray(points["place"], float) * PLACE), points["bones"], points["weights"]; assert (row["w"].sum(1) == 255).all()
    out += [struct.pack("<i", n), row.tobytes(), struct.pack("<i", np.size(part_triangles)), np.asarray(part_triangles, "<u2").tobytes(), struct.pack("<i", len(lies_by)), np.asarray(lies_by, "<i4").tobytes()]
    data = b"SPB2" + gzip.compress(b"".join(out), 9, mtime=0); open(path, "wb").write(data); print(path.split("/")[-1], len(data) // 1024, "KB")


def own_places(tri, count, pick, uv):
    """Places of their own on the scales picture for the triangles `pick` (hands.py's unwrap; uv: for each of their corners, in Blender's order).
    Returns the points doubled, since a point can have only one place, {point: place}, and the corners changed, for write_body."""
    elsewhere = np.ones(len(tri), bool); elsewhere[pick] = False; taken = np.zeros(count, bool); taken[tri[elsewhere].ravel()] = True; place = np.round(uv * PLACE).astype(int)
    corner = (pick[:, None] * 3 + np.array([0, 2, 1])).ravel(); whose = tri.ravel()[corner]; made, extras, places, changed = {}, [], {}, []      # Blender's triangles run the other way round
    for c, v, (a, b) in zip(corner.tolist(), whose.tolist(), place.tolist()):
        k = (v, a, b); n = made.get(k)
        if n is None:
            if taken[v]: n = count + len(extras); extras.append(v)
            else: n = v; taken[v] = True
            made[k] = n; places[n] = (a, b)
        if n != v: changed.append((c, n))
    return extras, places, changed


def weight_bytes(weights):
    """Weights as bytes that add up to 255, the biggest (first) taking what rounding leaves."""
    b = np.round(np.asarray(weights, float) * 255).astype(int); b[:, 0] += 255 - b.sum(1); return b


def write_paint(path, colour, finish=None):
    """colour: (1792, 768, 3) sRGB, 0 to 1, from the bottom row up; finish: (1792, 768, 4) metal, rubber, cloth, plastic, 0 to 1."""
    raw = np.full((1792, 768, 4), 255, np.uint8); raw[..., :3] = np.round(np.clip(colour, 0, 1) * 255); data = raw.tobytes()
    if finish is not None: data += np.round(np.clip(finish, 0, 1) * 255).astype(np.uint8).tobytes()
    open(path, "wb").write(b"CXP\x02" + gzip.compress(data, 9, mtime=0))
