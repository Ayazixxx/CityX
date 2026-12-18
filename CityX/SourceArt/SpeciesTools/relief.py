"""What a species has under its paint, made into the picture the body's shader reads (CityXScales.hlsl): for every texel of the paint, how far the
skin stands in or out there (which turns the light) and how light it is beside the paint. A human's lines and a Cactarian's ribs are drawn with it
(HumanSkin/skin.py, CactarianPerson/skin.py).

The picture: red and green how the skin slopes along the paint's two directions, blue how light it is (0.5: as the paint), alpha how dry (1: no
slime). 2048 across, the skin's part laid out as a cyclops's flesh is (CyclopsPerson/game_data.py)."""
import bpy, numpy as np
SIZE = 2048; BOX = (16, 16, 768, 1792); PAD = 14      # the picture, and where the skin's paint lies in it: x, y, wide, high


def ss(p, q, x): x = np.clip((x - p) / (q - p), 0, 1); return x * x * (3 - 2 * x)


class Relief:
    """The paint's texels that lie on the body (raster.npz): where each is, and the picture made of what is drawn on them."""
    def __init__(self, work, head=False):
        R = np.load(work + "/raster.npz"); self.tri, self.pos = R["tri"], R["pos"]; self.across, self.down = R["dpu"], R["dpv"]; self.corners, self.bc = R["T"], R["bc"]
        self.known = self.tri >= 0; self.body = int(R["nb"]); mine = self.known if head else self.known & (self.tri < self._body_triangles(work))
        self.yy, self.xx = np.nonzero(mine); self.at = self.pos[self.yy, self.xx].astype(np.float64); self.of = self.tri[self.yy, self.xx]
        self._near = {(ax, step): self._beside(ax, step) for ax in (0, 1) for step in (1, -1)}

    @staticmethod
    def _body_triangles(work): return len(np.load(work + "/body.npz")["tri"])

    def _beside(self, ax, step):
        """Whether the texel one step along is its neighbour on the body too, not only in the picture: the paint is cut into pieces that lie side by side."""
        return self.known & np.roll(self.known, step, ax) & (np.linalg.norm(self.pos - np.roll(self.pos, step, ax), axis=2) < .025)

    def evened(self, v, times):
        for _ in range(times):
            for ax in (1, 0): v = v * .5 + .25 * (np.where(self._near[ax, 1], np.roll(v, 1, ax), v) + np.where(self._near[ax, -1], np.roll(v, -1, ax), v))
        return v

    def spread(self, v):
        """One number a texel of mine, as a picture the size of the paint."""
        full = np.zeros(self.tri.shape); full[self.yy, self.xx] = v; return full

    def picture(self, height, dark):
        """height: metres in or out, for each texel of mine. dark: the share of the paint's light taken there (below 0: lighter). Returns the picture."""
        high = self.evened(self.spread(height), 4); yy, xx = self.yy, self.xx
        def slope(ax, per):
            ku, kd = self._near[ax, -1], self._near[ax, 1]; g = np.where(ku, np.roll(high, -1, ax) - high, 0) + np.where(kd, high - np.roll(high, 1, ax), 0)
            return np.nan_to_num((g / np.maximum(ku.astype(int) + kd, 1))[yy, xx] / per)
        across, down = np.linalg.norm(self.across[self.of], axis=1), np.linalg.norm(self.down[self.of], axis=1)
        t = np.stack([-slope(1, across), -slope(0, down)], 1); self.steepest = size = np.linalg.norm(t, axis=1); t *= (.8 * np.tanh(size / .8) / np.maximum(size, 1e-9))[:, None]; t /= np.sqrt(1 + (t ** 2).sum(1))[:, None]
        # On top of the shoulders a texel of the paint is centimetres across: too coarse for a slope, which there comes out as speckles.
        t *= self.evened(self.spread(ss(.009, .006, np.nan_to_num(np.maximum(across, down), nan=1))), 6)[yy, xx, None]
        full = np.zeros(self.tri.shape + (4,)); full[:] = .5, .5, .5, 1; full[yy, xx, :2] = t * .5 + .5; full[yy, xx, 2] = (1 - dark) * .5
        half = (full[::2, ::2] + full[1::2, ::2] + full[::2, 1::2] + full[1::2, 1::2]) / 4; atlas = np.zeros((SIZE, SIZE, 4)); atlas[:] = .5, .5, .5, 1
        big = np.pad(half, ((PAD, PAD), (PAD, PAD), (0, 0)), 'edge'); big[PAD:-PAD, :PAD], big[PAD:-PAD, -PAD:] = half[:, -PAD:], half[:, :PAD]      # the paint goes round a limb and starts again
        atlas[BOX[1] - PAD:BOX[1] + BOX[3] + PAD, BOX[0] - PAD:BOX[0] + BOX[2] + PAD] = big; return atlas


def save(path, atlas):
    i = bpy.data.images.new("relief", atlas.shape[1], atlas.shape[0], alpha=True); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'
    i.pixels.foreach_set(atlas.astype(np.float32).ravel()); i.filepath_raw = path; i.file_format = 'PNG'; i.save()
