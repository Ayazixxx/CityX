"""An iris, drawn flat as the meat is: a dark rim, a light ring round the pupil, a few strokes. The cyclops's (eye.py) and the premade eyes'
(../Eyes/iris.py) are this one."""
import math, numpy as np
def ss(p, q, v): v = np.clip((v - p) / (q - p), 0, 1); return v * v * (3 - 2 * v)
def draw(r, q):
    """How light it is, and where the pupil is, at places given as how far out (1 the rim's outside) and which way round (radians)."""
    tone = np.full(r.shape, .62); R = np.random.default_rng(8)
    for k in range(30):      # spokes out of the pupil, pointed at both ends
        c = 2 * math.pi * (k + R.uniform(-.25, .25)) / 30; a, b = R.uniform(.42, .50), R.uniform(.66, .86); z = np.clip((r - a) / (b - a), 0, 1); d = np.abs((q - c + math.pi) % (2 * math.pi) - math.pi) * r; tone = np.where((r > a) & (r < b), np.maximum(tone, .62 + .34 * ss(.006, -.004, d - .030 * np.sin(math.pi * z) ** .7)), tone)
    tone = np.maximum(tone, .62 + .34 * ss(.475, .455, r)); tone *= 1 - .68 * ss(.865, .885, r); return tone, ss(.405, .385, r)
def save(channels, size, path):
    """The picture, drawn at twice its size and halved; channels: up to four, the rest filled."""
    import bpy
    o = np.ones((size, size, 4), np.float32)
    for k, c in enumerate(channels): o[..., k] = (c[::2, ::2] + c[1::2, ::2] + c[::2, 1::2] + c[1::2, 1::2]) / 4
    i = bpy.data.images.new("iris", size, size, alpha=len(channels) > 3); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_set(o.ravel()); i.filepath_raw = path; i.file_format = 'PNG'; i.save()
