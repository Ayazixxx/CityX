"""The plain slit (owner, 2026-12-15: "just do a horizontal line with no teeth just a slit opening", then "a tad wider"; 2026-12-16: "make the flat mouth thinner when closed"): shut it is one thin line (thinner than 1 cm it is under a pixel in the creator, and broken), open a dark
mouth whose lower lip goes down further than the upper goes up. args: <Slit.bytes>"""
import sys, math, os, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import *
OUT = sys.argv[sys.argv.index("--") + 1]; N = 64
HALF, LAT, THICK = .120 / R, math.asin(-.125 / R), .0048 / R          # half the line's length, how far down the face, half the line's thickness at rest (radians)
UP, DOWN, NARROW, REACH = .033 / R, .083 / R, .14, .62               # how far the lips go at full, how much the corners come in, how far round the skin gives
def pinch(s): return np.sign(s) * np.abs(s) ** .45        # at rest: a line of one thickness with rounded ends
def parted(s, c): return np.where(s > 0, UP * s, DOWN * s) - .25 * (DOWN - UP) * (1 - np.abs(s))
def place(u, v): la = LAT + v; return np.cos(la) * np.sin(u), np.arctan2(np.sin(la), np.cos(la) * np.cos(u))      # round the face and up it from the line's middle
def strip(rest, full, r): (x, f), (x1, f1) = place(*rest), place(*full); return np.stack([x, f, np.broadcast_to(r, x.shape), x1 - x, f1 - f], 1)
def shape(S, o): return at(S[:, 0] + o * S[:, 3], S[:, 1] + o * S[:, 4], S[:, 2])
def hole(x, f):
    p = at(x, f); u, v = np.arctan2(p[:, 0], p[:, 2]), np.arcsin(np.clip(p[:, 1], -1, 1)) - LAT; return (np.abs(u) < HALF) & (np.abs(v) < THICK * pinch(np.sqrt(np.clip(1 - (u / HALF) ** 2, 0, 1))))

t = np.arange(N) / N * 2 * math.pi; s, c = np.sin(t), np.cos(t); s[np.abs(s) < 1e-9] = 0; U0, V0_ = HALF * c, THICK * pinch(s); U1, V1_ = U0 * (1 - NARROW), V0_ + parted(s, c)
P, tri = skin_round(np.stack(place(U0, V0_), 1), hole); u, v = np.arctan2(P[:, 0], P[:, 2]), np.arcsin(np.clip(P[:, 1], -1, 1)) - LAT
e = np.arccosh((u + 1j * v) / HALF); ec, es = np.cos(e.imag), np.sin(e.imag); give = 1 - smooth((np.hypot(u, v) - HALF * np.abs(ec)) / REACH); ec[:N], es[:N], give[:N] = c, s, 1      # the skin follows the bit of lip nearest it
skin = strip((u, v), (u * (1 - NARROW * give), v + parted(es, ec) * give), 1.0)
mid = (UP - DOWN) / 2; rings = [skin[:N]]
for k, grow in ((.002, 1.008), (.007, 1.03), (.018, 1.08), (.04, 1.14), (.07, 1.12), (.095, .95), (.105, .55)):      # the lip rounded over and the inside, back: all of it dark, or a white hair of lip shows inside the black line round it
    a = 1 + (grow - 1) * .5; rings.append(strip((U0 * a, V0_ * grow), (U1 * a, mid + (V1_ - mid) * grow), 1 - k / R))
S = np.concatenate(rings); T = np.array([q for r in range(len(rings) - 1) for i in range(N) for q in ((r * N + i, r * N + (i + 1) % N, (r + 1) * N + (i + 1) % N), (r * N + i, (r + 1) * N + (i + 1) % N, (r + 1) * N + i))])
S = np.vstack([S, S[-N:].mean(0)]); T = np.vstack([T, [((len(rings) - 1) * N + i, (len(rings) - 1) * N + (i + 1) % N, len(S) - 1) for i in range(N)]])
T = outward(shape(S, 1), T, at(*place(np.zeros(1), np.array([mid])))[0] * 2.5); n = turned(normals(shape(S, 1), T), -S[:, 4])      # shaded as it is open: shut, none of it shows
write(OUT, 0, skin, P, tri, [(S, n, T, 0)])
