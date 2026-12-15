"""The cyclops as the game reads it: not a second body, only what is different about our own one.

args: <work folder> <Assets/CityX/Character/Resources/Species>

  CyclopsBody.bytes   every point of the skin where the muscles put it, the hands' own places on the flesh picture, and the veins, on the
                      neck: the game gives them one of their own, which goes where the eyeball goes and never turns with it (EyeBall).
  CyclopsPaint.bytes  the colours it starts with, as the creator saves paint: red all over, the white of the eye, the veins in a strip no skin uses.
  CyclopsFlesh.png    what the shader lays over the paint (CityXScales.hlsl): red and green how the slime slopes, blue how light it is (0.5: as the
                      paint), alpha how dry (0: all slime).
  CyclopsIris.png     the iris: red how light, green where the pupil is. The game gives both their colours.
"""
import bpy, os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, "..", "SpeciesTools"))
import species_file
W, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
def to_unity(p): return np.stack([-p[:, 0], p[:, 2], -p[:, 1]], 1)
def srgb(c): return np.where(c <= .0031308, c * 12.92, 1.055 * np.clip(c, 0, 1) ** (1 / 2.4) - .055)
def picture(name):
    i = bpy.data.images.load(W + "/" + name); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'; w, h = i.size; a = np.empty(w * h * 4, np.float32); i.pixels.foreach_get(a); return a.reshape(h, w, 4)
def save(name, a):
    i = bpy.data.images.new(name, a.shape[1], a.shape[0], alpha=True); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_set(a.astype(np.float32).ravel()); i.filepath_raw = OUT + "/" + name + ".png"; i.file_format = 'PNG'; i.save()
SIZE = 2048; BODY, HANDS, WET = (16, 16, 768, 1792), (840, 16, 1024, 1024), (840, 1072, 64, 64)      # x, y, wide, high; the last a bare spot of slime, for the veins and the iris
HEAD = 256                                                                                            # the paint's rows the head has
STRIP = (512, 580)                                                                                    # the paint's rows no skin uses: the veins'
WHITE, ROOT, TIP = np.array([.90, .88, .85]), np.array([.50, .016, .016]), np.array([.36, .010, .030])

# ---- the flesh picture
atlas = np.zeros((SIZE, SIZE, 4)); atlas[:] = .5, .5, .5, 1
def lay(box, tile, wrap=False, pad=14):
    x, y, w, h = box; assert tile.shape[:2] == (h, w), (tile.shape, box); big = np.pad(tile, ((pad, pad), (pad, pad), (0, 0)), 'edge')
    if wrap: big[pad:-pad, :pad], big[pad:-pad, -pad:] = tile[:, -pad:], tile[:, :pad]
    atlas[y - pad:y + h + pad, x - pad:x + w + pad] = big
flesh = picture("meat_relief.png").copy(); flesh[:HEAD] = .5, .5, .5, 0; lay(BODY, flesh, wrap=True); lay(HANDS, picture("meat_hand_relief.png")); lay(WET, np.tile([.5, .5, .5, 0.], (64, 64, 1)), pad=8); save("CyclopsFlesh", atlas)
iris = picture("iris.png").copy(); iris[..., 2:] = 0, 1; save("CyclopsIris", iris)
def on(box, u, v): return np.stack([(box[0] + u * box[2]) / SIZE, (box[1] + v * box[3]) / SIZE], -1)

# ---- the paint it starts with
paint = np.load(W + "/meat_colour.npy").copy(); paint[:HEAD] = WHITE; rows = np.arange(STRIP[0] - 3, STRIP[1] + 3); far = np.clip((rows + .5 - STRIP[0]) / (STRIP[1] - STRIP[0]), 0, 1)[:, None, None]; paint[rows] = ROOT * (1 - far) + TIP * far
species_file.write_paint(OUT + "/CyclopsPaint.bytes", srgb(paint))

# ---- our body: where the muscles put it, and the hands' places on the flesh picture
B, F, M = np.load(W + "/body.npz"), np.load(W + "/meat.npz"), np.load(W + "/handmesh.npz"); nb = len(B["co"]); tri = B["tri"]
co, no = to_unity(F["P"]), to_unity(F["N"]); moved = np.nonzero((np.linalg.norm(co - B["co"], axis=1) > 1e-5) | (np.linalg.norm(no - B["no"], axis=1) > .01))[0]
extras, places, changed = species_file.own_places(tri, nb, M["pick"], on(HANDS, M["UV"][:, 0].astype(float), M["UV"][:, 1].astype(float))); print("moved", len(moved), "points doubled", len(extras), "placed", len(places), "corners changed", len(changed))

# ---- the veins
E = np.load(W + "/eye.npz"); p, n, t = E["pos"], E["nor"], E["tri"]; f = np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]]); out = (f * n[t].mean(1)).sum(1) > 0; t = np.where(out[:, None], t, t[:, [0, 2, 1]]); k = len(p)
paint_at = np.stack([np.full(k, .5), (STRIP[0] + 1 + E["far"] * (STRIP[1] - STRIP[0] - 2)) / 1792], 1); bones = np.zeros((k, 4), int); bones[:, 0] = 1; weights = np.zeros((k, 4), int); weights[:, 0] = 255
species_file.write_body(OUT + "/CyclopsBody.bytes", nb, len(tri), (moved, co[moved], no[moved]), extras, places, changed, ["hips", "neck"], np.zeros((1, 3)),
                        dict(pos=to_unity(p), nor=to_unity(n), paint=paint_at, place=np.tile(on(WET, np.array(.5), np.array(.5)), (k, 1)), bones=bones, weights=weights), t[:, [0, 2, 1]], [])
