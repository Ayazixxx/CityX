using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The outline of a pair of premade eyes (docs/FACE_PARTS.md): the white, the black edge round it and the line its lids leave when they are shut, in
    /// metres over the head from the middle of the pupil, the way whoever looks at the face sees the eye on their right. The other is its mirror image.
    /// Kept as cuts from lid to lid, one after another along them.
    /// </summary>
    public sealed class EyeOutline
    {
        /// <summary>The round white, the pupil of every eye, both as they are first sized, and the black edge round a white, which is as wide on every size.</summary>
        public const float RoundRadius = 0.078f, PupilRadius = 0.034f, Edge = 0.0055f;

        /// <summary>A cut from lid to lid: how far along them it is, and up it the edge's outside, the white, the edge's outside again; where the shut lids
        /// meet, and half the thickness of the line they leave.</summary>
        public readonly struct Cut
        {
            public readonly float Along, Under, Low, High, Over, Meet, Line;

            public Cut(float along, float under, float low, float high, float over, float meet, float line)
            {
                (Along, Under, Low, High, Over, Meet, Line) = (along, under, low, high, over, meet, line);
            }
        }

        /// <summary>How finely the eye is cut: over half the pupil, and from there to an end of the white.</summary>
        private const int CutsInPupil = 7, CutsInWhite = 9;

        /// <summary>The first cuts and the last are through the edge alone.</summary>
        private const int CutsInEdge = 2;

        /// <summary>How thick the line of shut lids is to the edge's width, in the middle.</summary>
        private const float ShutLine = 0.8f;

        public readonly Cut[] Cuts;

        /// <summary>Whether it is its own mirror image.</summary>
        public readonly bool Even;

        /// <summary>How many times its first size it is.</summary>
        public readonly float Scale;

        /// <summary>How far from the middle a picture on it goes, across and up, metres: as far as the white does.</summary>
        public readonly float Reach;

        /// <summary>The box it fits in, edge and all.</summary>
        public readonly Rect Box;

        private readonly Vector2 _lids;
        private readonly Vector2[] _white;
        private float[] _past;

        private static readonly Dictionary<(string, int), EyeOutline> Known = new Dictionary<(string, int), EyeOutline>();

        /// <summary>The outline of one of Core.Eyes, so big (FaceLook.EyesSize).</summary>
        public static EyeOutline Of(string eyes, int size = 0)
        {
            if (!Known.TryGetValue((eyes, size), out EyeOutline outline))
            {
                float scale = FacePart.ScaleOf(size);
                Known[(eyes, size)] = outline = eyes == Eyes.Slant ? Slant(scale) : Round(scale);
            }
            return outline;
        }

        /// <param name="tilt">How far the lids slant up to the eye's outer end, degrees.</param>
        private EyeOutline(Cut[] cuts, float tilt, bool even, float scale)
        {
            Cuts = cuts;
            Even = even;
            Scale = scale;
            _lids = new Vector2(Mathf.Cos(tilt * Mathf.Deg2Rad), Mathf.Sin(tilt * Mathf.Deg2Rad));
            var white = new List<Vector2>();
            Vector2 least = Vector2.one, most = -Vector2.one;
            foreach (Cut cut in cuts)
            {
                foreach (Vector2 at in new[] { Place(cut.Along, cut.Under), Place(cut.Along, cut.Over) })
                {
                    least = Vector2.Min(least, at);
                    most = Vector2.Max(most, at);
                }
            }
            for (int i = CutsInEdge; i < cuts.Length - CutsInEdge; i++) white.Add(Place(cuts[i].Along, cuts[i].High));
            for (int i = cuts.Length - CutsInEdge - 1; i >= CutsInEdge; i--) white.Add(Place(cuts[i].Along, cuts[i].Low));
            _white = white.ToArray();
            Box = Rect.MinMaxRect(least.x, least.y, most.x, most.y);
            foreach (Vector2 at in _white) Reach = Mathf.Max(Reach, Mathf.Abs(at.x), Mathf.Abs(at.y));
        }

        /// <summary>The place on the eye that is so far along the lids and so far over the pupil's middle from them.</summary>
        public Vector2 Place(float along, float over) => _lids * along + new Vector2(-_lids.y, _lids.x) * over;

        /// <summary>How far outside the white a place is, metres: less than none within it.</summary>
        public float PastTheWhite(Vector2 place)
        {
            // In plain numbers, and squared until the end: a picture asks this of 16,384 places, and the first face drawn waits for it.
            float nearest = float.MaxValue, x = place.x, y = place.y;
            bool inside = false;
            for (int i = 0, j = _white.Length - 1; i < _white.Length; j = i++)
            {
                float ax = _white[i].x, ay = _white[i].y, alongX = _white[j].x - ax, alongY = _white[j].y - ay;
                float length = alongX * alongX + alongY * alongY;
                float share = length > 0.0f ? ((x - ax) * alongX + (y - ay) * alongY) / length : 0.0f;
                share = share < 0.0f ? 0.0f : share > 1.0f ? 1.0f : share;
                float offX = x - ax - alongX * share, offY = y - ay - alongY * share, off = offX * offX + offY * offY;
                if (off < nearest) nearest = off;
                if (ay > y != ay + alongY > y && x < alongX * (y - ay) / alongY + ax) inside = !inside;
            }
            nearest = Mathf.Sqrt(nearest);
            return inside ? -nearest : nearest;
        }

        /// <summary>The same for every pixel of a drawing on it (PupilDrawing), in pixels.</summary>
        public float[] PixelsPastTheWhite => _past ??= PixelsPast(PupilDrawing.Size, Reach);

        /// <summary>How far outside the white each pixel is, of a square picture that goes <paramref name="reach"/> metres out from the pupil's middle; in pixels.</summary>
        public float[] PixelsPast(int size, float reach)
        {
            var past = new float[size * size];
            float metres = 2.0f * reach / size;
            Parallel.For(0, size, row =>
            {
                for (int x = 0; x < size; x++)
                {
                    past[row * size + x] = PastTheWhite(new Vector2((x + 0.5f) * metres - reach, (row + 0.5f) * metres - reach)) / metres;
                }
            });
            return past;
        }

        /// <summary>Where the cuts are, from one end of the white to the other: close together where the pupil and the white turn down, and at the edge's outside.</summary>
        private static List<float> CutsBetween(float from, float to, float scale)
        {
            float pupil = PupilRadius * scale;
            var along = new List<float> { from - Edge, from - Edge * 0.6f };
            for (int i = 0; i < CutsInWhite; i++) along.Add(Mathf.Lerp(from, -pupil, 1.0f - Mathf.Cos(i * Mathf.PI * 0.5f / CutsInWhite)));
            for (int i = -CutsInPupil; i <= CutsInPupil; i++) along.Add(pupil * Mathf.Sin(i * Mathf.PI * 0.5f / CutsInPupil));
            for (int i = CutsInWhite - 1; i >= 0; i--) along.Add(Mathf.Lerp(to, pupil, 1.0f - Mathf.Cos(i * Mathf.PI * 0.5f / CutsInWhite)));
            along.Add(to + Edge * 0.6f);
            along.Add(to + Edge);
            return along;
        }

        /// <summary>The line's half thickness there, thinning at its ends.</summary>
        private static float LineAt(float along, float from, float to)
        {
            float off = Mathf.Abs(along - (from + to) * 0.5f) / ((to - from) * 0.5f + Edge);
            return Edge * ShutLine * Mathf.Sqrt(Mathf.Max(0.0f, 1.0f - Mathf.Pow(off, 4.0f)));
        }

        public static float HalfHeight(float radius, float along) => Mathf.Sqrt(Mathf.Max(0.0f, radius * radius - along * along));

        /// <summary>The round eye (owner: "a perfectly round circle"). Its lids meet a little under its middle, most in the middle.</summary>
        private static EyeOutline Round(float scale)
        {
            float radius = RoundRadius * scale, sag = 0.022f * scale;
            return new EyeOutline(CutsBetween(-radius, radius, scale).ConvertAll(x =>
            {
                float white = HalfHeight(radius, x), outer = HalfHeight(radius + Edge, x), across = Mathf.Clamp01(Mathf.Abs(x) / radius);
                return new Cut(x, -outer, -white, white, outer, -sag * (1.0f - across * across), LineAt(x, -radius, radius));
            }).ToArray(), 0.0f, even: true, scale);
        }

        /// <summary>
        /// The slanting eye, off the owner's drawing: its upper lid is the straight line, and this is how deep the curve hangs under it, both in shares of
        /// the line's length from its inner end.
        /// </summary>
        private static readonly Vector2[] Belly =
        {
            new Vector2(0.0f, 0.0f), new Vector2(0.035f, 0.054f), new Vector2(0.063f, 0.096f), new Vector2(0.093f, 0.138f), new Vector2(0.125f, 0.177f),
            new Vector2(0.172f, 0.223f), new Vector2(0.221f, 0.264f), new Vector2(0.271f, 0.303f), new Vector2(0.323f, 0.340f), new Vector2(0.391f, 0.381f),
            new Vector2(0.449f, 0.408f), new Vector2(0.511f, 0.429f), new Vector2(0.561f, 0.438f), new Vector2(0.614f, 0.4417f), new Vector2(0.654f, 0.437f),
            new Vector2(0.699f, 0.423f), new Vector2(0.751f, 0.399f), new Vector2(0.821f, 0.344f), new Vector2(0.907f, 0.2335f), new Vector2(0.968f, 0.099f),
            new Vector2(0.989f, 0.035f), new Vector2(1.0f, 0.0f),
        };

        private static EyeOutline Slant(float scale)
        {
            const float Tilt = 31.0f, PupilAlong = 0.47f, PupilUnder = 0.2f, Sag = 0.13f;
            const int Fine = 200;
            float length = 0.175f * scale, from = -PupilAlong * length, to = from + length, lid = PupilUnder * length;
            var curve = new Vector2[Fine + 1];
            for (int i = 0; i <= Fine; i++)
            {
                float share = 0.5f - 0.5f * Mathf.Cos(i * Mathf.PI / Fine);
                curve[i] = new Vector2(from + share * length, lid - DepthAt(share) * length);
            }
            return new EyeOutline(CutsBetween(from, to, scale).ConvertAll(x =>
            {
                float along = Mathf.Clamp(x, from, to), share = (along - from) / length, depth = DepthAt(share) * length, over = lid + HalfHeight(Edge, x - along), under = over;
                foreach (Vector2 at in curve)   // the edge goes round the curve at one distance
                {
                    if (Mathf.Abs(x - at.x) <= Edge) under = Mathf.Min(under, at.y - HalfHeight(Edge, x - at.x));
                }
                return new Cut(x, under, lid - depth, lid, over, lid - Sag * length * 4.0f * share * (1.0f - share), LineAt(x, from, to));
            }).ToArray(), Tilt, even: false, scale);
        }

        /// <summary>The curve between the places it was measured at, smoothly.</summary>
        private static float DepthAt(float along)
        {
            int i = Mathf.Clamp(Array.FindIndex(Belly, at => at.x >= along) - 1, 0, Belly.Length - 2);
            float Slope(int k)
            {
                Vector2 across = Belly[Mathf.Min(k + 1, Belly.Length - 1)] - Belly[Mathf.Max(k - 1, 0)];
                return across.y / across.x;
            }
            Vector2 a = Belly[i], b = Belly[i + 1];
            float wide = b.x - a.x, t = Mathf.Clamp01((along - a.x) / wide), back = 1.0f - t;
            return back * back * ((1.0f + 2.0f * t) * a.y + t * wide * Slope(i)) + t * t * ((1.0f + 2.0f * back) * b.y - back * wide * Slope(i + 1));
        }
    }
}
