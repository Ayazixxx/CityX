"""What shows through a Plastivore's skin: our own body thinned, and how far the skin stands in or out over the bones. Few and big, as a cartoon draws them.

Blender's axes: the body faces -Y, its left is +X. Only the left half is written; the right is its mirror. Metres."""
import numpy as np
ARM, ELBOW, WRIST = np.array([.35, 0, 1.90]), np.array([.465, 0, 1.39]), np.array([.545, 0, 1.033])
HIP, KNEE, ANKLE = np.array([.17, 0, .90]), np.array([.17, 0, .518]), np.array([.17, 0, .135])
# How much of the body's thickness is left (owner, 2026-12-08, of these against thinner ones): the trunk's across and deep, the neck, the arms, the legs.
ACROSS, DEEP, NECK, ARMS, LEGS = .82, .60, .68, .58, .60
UPPER, FORE, HAND = (3, 16), (4, 17), (5, 18)            # the body's bones by number, the left one first
LEG = (29, 30, 32, 33)


def thinned(points, normals, bones, weights):
    """Each point nearer its bones' lines, never along them: no limb gets shorter, and every animation fits."""
    up, lines = np.array([0, 0, 1.]), {}
    for bone, start, kept in ((0, (0, 0, .9), (ACROSS, DEEP)), (1, (0, 0, 1.2), (ACROSS, DEEP)), (2, (0, 0, 1.9), (NECK, NECK))): lines[bone] = (np.array(start), up, *kept)
    for k, m in enumerate((np.ones(3), np.array([-1., 1, 1]))):
        lines[UPPER[k]], lines[FORE[k]] = (ARM * m, (ELBOW - ARM) * m, ARMS, ARMS), (ELBOW * m, (WRIST - ELBOW) * m, ARMS, ARMS)
        lines[LEG[2 * k]], lines[LEG[2 * k + 1]] = (HIP * m, (KNEE - HIP) * m, LEGS, LEGS), (KNEE * m, -up, LEGS, LEGS)
    p, n = np.zeros_like(points), np.zeros_like(normals)
    for k in range(4):
        for bone in np.unique(bones[:, k]):
            on = (bones[:, k] == bone) & (weights[:, k] > 0); w = weights[on, k][:, None]; P, N = points[on], normals[on]
            if bone in lines:
                start, way, across, deep = lines[bone]; way = way / np.linalg.norm(way); side = np.array([1., 0, 0]) - way * way[0]; side /= np.linalg.norm(side); front = np.cross(way, side); off = P - start
                P = P - side * ((off @ side) * (1 - across))[:, None] - front * ((off @ front) * (1 - deep))[:, None]
                N = N + side * ((N @ side) * (1 / across - 1))[:, None] + front * ((N @ front) * (1 / deep - 1))[:, None]
            p[on] += P * w; n[on] += N * w
    return p / weights.sum(1)[:, None], n / np.linalg.norm(n, axis=1)[:, None]


def ss(p, q, x): x = np.clip((x - p) / (q - p), 0, 1); return x * x * (3 - 2 * x)
def bump(off, wide): x = np.clip(np.abs(off) / wide, 0, 1); return (1 - x * x) ** 2
def ball(p, at, wide): return bump(np.linalg.norm(p - np.array(at), axis=1), wide)
def along(p, *points):
    """How far off a line through the points, and how far along it, 0 to 1."""
    points = np.array(points, float); best, at = np.full(len(p), 9.), np.zeros(len(p)); length = np.r_[0, np.cumsum(np.linalg.norm(np.diff(points, axis=0), axis=1))]
    for i in range(len(points) - 1):
        d = points[i + 1] - points[i]; t = np.clip(((p - points[i]) @ d) / (d @ d), 0, 1); r = np.linalg.norm(p - points[i] - t[:, None] * d, axis=1); m = r < best
        best[m] = r[m]; at[m] = ((length[i] + t * np.linalg.norm(d)) / length[-1])[m]
    return best, at


RIBS, LOWEST, PITCH = 4, 1.335, .088


def shown(p, main):
    """Over each place: how far the skin stands out (in: less than none), and how dark the line drawn there is, 0 to 1. main: the bone it is mostly on."""
    p = p.copy(); p[:, 0] = np.abs(p[:, 0]); x, y, z = p.T; front, back = ss(.02, -.02, y), ss(-.02, .02, y); h, ink = np.zeros(len(p)), np.zeros(len(p))
    round_ = np.degrees(np.arctan2(x, -y * 1.4))          # 0 in front, 90 at the side, 180 behind
    trunk = np.isin(main, (0, 1, 2)) * ss(.33, .27, x) * ss(.84, .92, z); arm, leg = np.isin(main, UPPER + FORE + HAND), np.isin(main, LEG)

    # the belly, drawn in under an arch of ribs
    arch = 1.280 + .085 * ss(62, 8, round_) - .030 * ss(60, 120, round_)
    h -= trunk * ss(arch + .014, arch - .034, z) * ss(.945, 1.12, z) * (.044 * ss(125, 30, round_) + .020 * ss(40, 90, round_) * ss(170, 120, round_))
    ink = np.maximum(ink, trunk * bump(z - arch + .006, .0110 * ss(95, 40, round_) + 1e-4) * ss(100, 60, round_))
    # the ribs, round the side and down to the front, the gaps between them drawn in
    for k in range(RIBS):
        at = z - (LOWEST + PITCH * k + .00055 * np.clip(round_ - 20, 0, 110) + .020 * np.sin(np.radians(np.clip(round_, 0, 120) * 1.5))); seen = ss(14, 36, round_) * ss(160, 118, round_)
        h += trunk * (.013, .013, .012, .009)[k] * bump(at, .042) * seen
        if k < RIBS - 1: h -= trunk * .009 * bump(at - PITCH / 2, .028) * seen; ink = np.maximum(ink, trunk * bump(at - PITCH / 2, .0115 * np.sqrt(np.clip(ss(22, 60, round_) * ss(140, 104, round_), 0, 1)) + 1e-4) * (seen > .05))
    # collarbones, broad and fading at both ends (only the points carry the shade up there: anything sharper came out as dark specks), and the hollow under them
    r, t = along(p, (.045, -.085, 1.865), (.16, -.10, 1.882), (.29, -.055, 1.905)); h += .015 * bump(r, .058) * ss(0, .40, t) * ss(1, .55, t)
    h -= .010 * bump(along(p, (.12, -.135, 1.815), (.22, -.125, 1.835))[0], .045)
    # shoulder blades and the spine, knob by knob
    h += back * trunk * (.017 * bump(along(p, (.095, .155, 1.76), (.205, .14, 1.59))[0], .052) + .010 * bump(along(p, (.10, .155, 1.77), (.235, .12, 1.80))[0], .036))
    for k in range(7): h += back * trunk * .013 * ball(p * [1, 0, 1], (0, 0, 1.06 + .108 * k), .042)
    h -= back * trunk * .009 * bump(x - .058, .036) * ss(.98, 1.08, z) * ss(1.80, 1.70, z)
    # the hip bones
    r, t = along(p, (.120, -.145, .985), (.185, -.110, 1.065), (.225, .02, 1.095)); h += trunk * .024 * bump(r, .066) * ss(0, .30, t)
    # elbows, wrists and knees, knobs on limbs that are thinnest between them
    h += arm * (.017 * ball(p, ELBOW, .080) + .012 * ball(p, ELBOW + [.01, .05, 0], .045) + .010 * ball(p, WRIST + [.03, 0, .025], .034))
    h += leg * (.021 * ball(p, KNEE, .105) + .012 * ball(p, KNEE + [0, -.075, 0], .050))
    for limb, a, b, at, deep in ((arm, ARM, ELBOW, .62, .006), (arm, ELBOW, WRIST, .5, .004), (leg, HIP, KNEE, .62, .010), (leg, KNEE, ANKLE, .5, .006)):
        d = b - a; h -= limb * deep * bump((p - a) @ d / (d @ d) - at, .31)
    return h, ink
