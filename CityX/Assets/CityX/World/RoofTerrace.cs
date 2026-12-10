using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    /// <summary>What a flat roof is given over to, where it is more than a deck of plant.</summary>
    public enum RoofTerraceKind
    {
        None = 0,

        /// <summary>A garden terrace: paving, beds of planting along its edges, sofas behind timber screens, cafe tables, a round bench, a pavilion.</summary>
        Garden = 1,

        /// <summary>A lounge round a long fire table: a timber deck, sofas along it, cafe tables beside the pavilion.</summary>
        FireLounge = 2,

        /// <summary>A lounge beside a long pool: dark stone, lanterns down both sides of the water, sofas at the edges, a tall pavilion.</summary>
        PoolLounge = 3,

        /// <summary>A green roof: a mat of growth over the deck (dry now, as every lawn of the city is), and nothing to sit on.</summary>
        GreenRoof = 4,
    }

    /// <summary>One thing standing on a roof terrace.</summary>
    public enum TerraceThing
    {
        Sofa,
        LowTable,
        CafeTable,
        Chair,
        PlantBed,
        Shrub,
        Screen,
        RoundBench,
        FireTable,
        Pool,
        Lantern,
        Pavilion,
    }

    /// <summary>
    /// A piece of a roof terrace: what it is, where its middle is on the roof (in the roof's own frame, the building's), the box of roof it
    /// stands on, and which way it faces: 0 the building's +Z (its front), 1 its +X, 2 its -Z, 3 its -X.
    /// </summary>
    public readonly struct TerracePiece
    {
        public readonly TerraceThing Thing;
        public readonly float X, Z;
        public readonly float HalfX, HalfZ;
        public readonly int Facing;
        public readonly int Seed;

        public TerracePiece(TerraceThing thing, float x, float z, float halfX, float halfZ, int facing, int seed)
        {
            Thing = thing;
            X = x;
            Z = z;
            HalfX = halfX;
            HalfZ = halfZ;
            Facing = facing;
            Seed = seed;
        }

        public Rect Ground => Rect.MinMaxRect(X - HalfX, Z - HalfZ, X + HalfX, Z + HalfZ);

        /// <summary>The way it faces on the roof, as (x, z): what CityProps draws by (a piece's own +x is where it looks).</summary>
        public float Cos => Facing == 1 ? 1.0f : (Facing == 3 ? -1.0f : 0.0f);

        public float Sin => Facing == 0 ? 1.0f : (Facing == 2 ? -1.0f : 0.0f);
    }

    /// <summary>A roof's terrace: what kind, the rectangle of roof it is laid on, and what stands on it.</summary>
    public sealed class RoofTerrace
    {
        public readonly RoofTerraceKind Kind;
        public readonly Rect Area;
        public readonly List<TerracePiece> Pieces;

        public RoofTerrace(RoofTerraceKind kind, Rect area, List<TerracePiece> pieces)
        {
            Kind = kind;
            Area = area;
            Pieces = pieces;
        }
    }

    /// <summary>
    /// ROOFS PEOPLE USED (docs/BUILDING_SHAPES.md, "Roof terraces"; owner, 2026-12-10, with pictures of a planted terrace on a setback, a
    /// rooftop lounge round a fire table and a rooftop bar beside a lit pool: "lets work on different rooftop/building types. make all of these
    /// roof types and building shapes possible to occur"). Every flat roof was a deck of air handlers behind a parapet. Some are terraces now:
    /// the roof of a block downtown or among the flats, and above all the roof a tower's upper part stands back from (a setback's terrace is
    /// what the first picture is).
    ///
    /// WHICH (<see cref="KindFor"/>): a flat roof behind a parapet, of an ordinary building that is not a shed, with no mast or crown on it and
    /// nothing sealed standing on it; by the building's seed on a salt of its own, so nothing else of the building moves. A share of them by
    /// district (<see cref="ShareOf"/>), more than doubled on a roof something stands back on.
    ///
    /// WHERE ON THE ROOF (<see cref="Layout"/>): the biggest rectangle of deck clear of what the roof already has (the stair's hatch, a
    /// billboard's legs, the block standing on it, the landing of the stair up its outside), and nothing unless that is big enough to be
    /// worth furnishing. The roof's plant keeps to the rest.
    ///
    /// THE WORLD AS IT IS: nothing grows (the beds hold dead shrubs, the green roof is dry), and the fire and the pool glow only where the
    /// block has power. Pure: a list of pieces from the seed and the rectangles, for CityMeshBuilder to draw and a test to check.
    /// </summary>
    public static class RoofTerraces
    {
        /// <summary>A terrace is not laid on less clear deck than this, metres (long side, short side).</summary>
        public const float LeastLong = 8.0f;

        public const float LeastShort = 6.0f;

        /// <summary>A green roof wants less: it is only a mat.</summary>
        public const float LeastGreen = 5.0f;

        /// <summary>The terrace keeps this far inside the parapet, metres.</summary>
        public const float Margin = 0.5f;

        /// <summary>A sofa: half its length and half its depth, metres (a 2.6 m body's: three seats).</summary>
        public const float SofaHalfLength = 1.3f;

        public const float SofaHalfDepth = 0.5f;

        public const float LowTableHalfLength = 0.6f;

        public const float LowTableHalfDepth = 0.4f;

        public const float CafeTableHalf = 0.45f;

        public const float ChairHalf = 0.35f;

        /// <summary>A bed of planting: half its depth; its length is its place's.</summary>
        public const float BedHalfDepth = 0.45f;

        public const float ShrubHalf = 0.6f;

        public const float ScreenHalfThickness = 0.08f;

        public const float RoundBenchHalf = 1.7f;

        /// <summary>The fire table: half its width, and the most and least it is long.</summary>
        public const float FireTableHalfWidth = 0.8f;

        public const float FireTableMost = 9.0f;

        public const float FireTableLeast = 3.5f;

        public const float PoolMost = 12.0f;

        public const float PoolLeast = 4.0f;

        public const float LanternHalf = 0.2f;

        /// <summary>The pavilion: how deep it is (a taller, deeper one beside a pool), the most it is wide, and how far its canopy stands out in front.</summary>
        public const float PavilionDepth = 4.8f;

        public const float PoolPavilionDepth = 5.5f;

        public const float PavilionWidthMost = 9.0f;

        public const float PoolPavilionWidthMost = 11.0f;

        public const float CanopyReach = 2.4f;

        /// <summary>A roof gets a pavilion only with this much clear deck, metres.</summary>
        public const float PavilionLeastLong = 13.0f;

        public const float PavilionLeastShort = 7.5f;

        private const uint KindSalt = 0x74657272U;     // "terr"
        private const ulong LayoutStream = 0x54455252UL;   // "TERR"

        /// <summary>The share of a district's eligible roofs that are terraces.</summary>
        public static double ShareOf(ZoneKind zone)
        {
            switch (zone)
            {
                case ZoneKind.Core: return 0.20;
                case ZoneKind.Urban: return 0.16;
                case ZoneKind.Residential: return 0.10;
                case ZoneKind.OldTown: return 0.05;
                default: return 0.0;
            }
        }

        /// <summary>How many times likelier a roof with a block standing back on it is a terrace, and the most any roof's chance is.</summary>
        public const double SetbackTimes = 2.2;

        public const double MostShare = 0.45;

        /// <summary>What kind of terrace a building's roof is, if any. From the site alone.</summary>
        public static RoofTerraceKind KindFor(BuildingSite site)
        {
            if (!site.Exists || !site.Params.HasBuilding || site.Params.IsSpecial || site.Shell || site.Sides >= 3 || site.RoofSealed
                || site.Params.Mass == BuildingMass.Warehouse || !RoofShape.For(site).HasParapet || TowerTop.For(site).Exists)
            {
                return RoofTerraceKind.None;
            }
            double share = ShareOf(site.Zone);
            if (site.HasRoofObstacle)
            {
                share = System.Math.Min(MostShare, share * SetbackTimes);
            }
            ulong seed = unchecked((ulong)(long)site.Seed);
            if (share <= 0.0 || WorldHash.Unit01(0, 0, KindSalt, seed) >= share)
            {
                return RoofTerraceKind.None;
            }
            double kind = WorldHash.Unit01(1, 0, KindSalt, seed);
            if (kind < 0.40)
            {
                return RoofTerraceKind.Garden;
            }
            if (kind < 0.62)
            {
                return RoofTerraceKind.FireLounge;
            }
            if (kind < 0.80)
            {
                // A pool is a hotel's or an office tower's roof downtown; among the flats it is a garden.
                return site.Zone == ZoneKind.Core || site.Zone == ZoneKind.Urban ? RoofTerraceKind.PoolLounge : RoofTerraceKind.Garden;
            }
            return RoofTerraceKind.GreenRoof;
        }

        /// <summary>
        /// The terrace on a roof whose deck (inside its parapet) is <paramref name="deck"/> and on which <paramref name="taken"/> is already
        /// spoken for; null when the roof is no terrace, or no clear rectangle of it is big enough.
        /// </summary>
        public static RoofTerrace Layout(BuildingSite site, Rect deck, IReadOnlyList<Rect> taken)
        {
            return Layout(KindFor(site), site.Seed, deck, taken);
        }

        /// <summary>The same for a kind and a seed given: what a test lays out without a city.</summary>
        public static RoofTerrace Layout(RoofTerraceKind kind, int seed, Rect deck, IReadOnlyList<Rect> taken)
        {
            if (kind == RoofTerraceKind.None)
            {
                return null;
            }
            Rect area = LargestClear(Rect.MinMaxRect(deck.xMin + Margin, deck.yMin + Margin, deck.xMax - Margin, deck.yMax - Margin), taken);
            float longSide = Mathf.Max(area.width, area.height), shortSide = Mathf.Min(area.width, area.height);
            var pieces = new List<TerracePiece>();
            if (kind == RoofTerraceKind.GreenRoof)
            {
                return shortSide >= LeastGreen ? new RoofTerrace(kind, area, pieces) : null;
            }
            if (longSide < LeastLong || shortSide < LeastShort)
            {
                return null;
            }
            var plan = new Plan(area, pieces, new DeterministicRandom(unchecked((ulong)(uint)seed), LayoutStream), seed);
            plan.Furnish(kind);
            return new RoofTerrace(kind, area, pieces);
        }

        /// <summary>
        /// The biggest rectangle of <paramref name="whole"/> that touches nothing of <paramref name="taken"/>, exactly: every rectangle whose
        /// sides lie on the whole's edges or on an edge of something taken is tried (a handful of things, so a few thousand at most). One
        /// too narrow to furnish (under <see cref="LeastShort"/> across) counts for a tenth of its size, so a broad piece wins over a long sliver.
        /// </summary>
        public static Rect LargestClear(Rect whole, IReadOnlyList<Rect> taken)
        {
            var xs = new List<float> { whole.xMin, whole.xMax };
            var zs = new List<float> { whole.yMin, whole.yMax };
            int count = taken != null ? taken.Count : 0;
            for (int i = 0; i < count; i++)
            {
                Rect t = taken[i];
                if (t.width <= 0.0f || t.height <= 0.0f || !whole.Overlaps(t))
                {
                    continue;
                }
                foreach (float x in new[] { t.xMin, t.xMax })
                {
                    if (x > whole.xMin && x < whole.xMax) xs.Add(x);
                }
                foreach (float z in new[] { t.yMin, t.yMax })
                {
                    if (z > whole.yMin && z < whole.yMax) zs.Add(z);
                }
            }
            if (xs.Count == 2 && zs.Count == 2)
            {
                return whole;
            }
            Rect best = new Rect(whole.xMin, whole.yMin, 0.0f, 0.0f);
            float bestScore = 0.0f;
            for (int a = 0; a < xs.Count; a++)
            {
                for (int b = 0; b < xs.Count; b++)
                {
                    if (xs[b] <= xs[a]) continue;
                    for (int c = 0; c < zs.Count; c++)
                    {
                        for (int d = 0; d < zs.Count; d++)
                        {
                            if (zs[d] <= zs[c]) continue;
                            float width = xs[b] - xs[a], depth = zs[d] - zs[c];
                            float score = width * depth * (Mathf.Min(width, depth) >= LeastShort ? 1.0f : 0.1f);
                            if (score <= bestScore) continue;
                            bool clear = true;
                            for (int i = 0; i < count && clear; i++)
                            {
                                Rect t = taken[i];
                                clear = t.width <= 0.0f || t.height <= 0.0f
                                    || xs[b] <= t.xMin + 1e-4f || xs[a] >= t.xMax - 1e-4f || zs[d] <= t.yMin + 1e-4f || zs[c] >= t.yMax - 1e-4f;
                            }
                            if (clear)
                            {
                                bestScore = score;
                                best = Rect.MinMaxRect(xs[a], zs[c], xs[b], zs[d]);
                            }
                        }
                    }
                }
            }
            return best;
        }

        /// <summary>
        /// One terrace being laid out, in its own frame: u along the rectangle's long side from 0, v across it from 0. A piece is put down
        /// only whole inside the rectangle and clear of every piece before it, so whatever the numbers, nothing overlaps or hangs off.
        /// </summary>
        private sealed class Plan
        {
            private const int PlusV = 0, PlusU = 1, MinusV = 2, MinusU = 3;
            private readonly Rect _area;
            private readonly List<TerracePiece> _pieces;
            private readonly DeterministicRandom _rng;
            private readonly int _seed;
            private readonly bool _uAlongX;
            private readonly float _long, _short;

            public Plan(Rect area, List<TerracePiece> pieces, DeterministicRandom rng, int seed)
            {
                _area = area;
                _pieces = pieces;
                _rng = rng;
                _seed = seed;
                _uAlongX = area.width >= area.height;
                _long = _uAlongX ? area.width : area.height;
                _short = _uAlongX ? area.height : area.width;
            }

            public void Furnish(RoofTerraceKind kind)
            {
                // The pavilion at one end, open toward the rest; its canopy's ground stays clear.
                float from = 0.0f, to = _long;
                if (_long >= PavilionLeastLong && _short >= PavilionLeastShort)
                {
                    bool pool = kind == RoofTerraceKind.PoolLounge;
                    float depth = pool ? PoolPavilionDepth : PavilionDepth;
                    float width = Mathf.Min(_short - 0.6f, pool ? PoolPavilionWidthMost : PavilionWidthMost);
                    bool atStart = _rng.NextDouble() < 0.5;
                    float centre = atStart ? depth * 0.5f : _long - depth * 0.5f;
                    if (Add(TerraceThing.Pavilion, centre, _short * 0.5f, depth * 0.5f, width * 0.5f, atStart ? PlusU : MinusU))
                    {
                        if (atStart)
                        {
                            from = depth + CanopyReach;
                        }
                        else
                        {
                            to = _long - depth - CanopyReach;
                        }
                    }
                }
                switch (kind)
                {
                    case RoofTerraceKind.FireLounge:
                        FireLounge(from, to);
                        break;
                    case RoofTerraceKind.PoolLounge:
                        PoolLounge(from, to);
                        break;
                    default:
                        Garden(from, to);
                        break;
                }
            }

            /// <summary>Beds of planting down both long edges, and between them sofa nooks behind screens, cafe tables and a round bench.</summary>
            private void Garden(float from, float to)
            {
                const float bedCell = 4.0f, bedHalf = 1.5f;
                int cell = 0;
                for (float u = from + bedCell * 0.5f; u + bedHalf <= to; u += bedCell, cell++)
                {
                    if (cell % 3 == 1)
                    {
                        Add(TerraceThing.Shrub, u, ShrubHalf, ShrubHalf, ShrubHalf, PlusV);
                    }
                    else
                    {
                        Add(TerraceThing.PlantBed, u, BedHalfDepth, bedHalf, BedHalfDepth, PlusV);
                    }
                    // The far edge is left open in places, for the view.
                    if (cell % 2 == 0)
                    {
                        Add(TerraceThing.PlantBed, u, _short - BedHalfDepth, bedHalf, BedHalfDepth, MinusV);
                    }
                }
                Groups(from, to, 1.5f, _short - 1.5f, true);
            }

            /// <summary>The fire table down the middle, sofas along one side of it, cafe tables along the other, a bed across the far end.</summary>
            private void FireLounge(float from, float to)
            {
                float room = to - from;
                float length = Mathf.Min(room - 3.0f, FireTableMost);
                float middle = _short * 0.5f;
                if (length < FireTableLeast)
                {
                    Groups(from, to, 0.6f, _short - 0.6f, false);
                    return;
                }
                float centre = from + room * 0.5f;
                Add(TerraceThing.FireTable, centre, middle, length * 0.5f, FireTableHalfWidth, PlusU);
                float near = middle - FireTableHalfWidth - 1.25f, far = middle + FireTableHalfWidth + 1.25f;
                for (float u = centre - length * 0.5f + SofaHalfLength; u <= centre + length * 0.5f - SofaHalfLength + 0.01f; u += 3.0f)
                {
                    Add(TerraceThing.Sofa, u, near, SofaHalfLength, SofaHalfDepth, PlusV);
                }
                for (float u = centre - length * 0.5f + 1.2f; u <= centre + length * 0.5f - 1.2f + 0.01f; u += 3.4f)
                {
                    CafeSet(u, far + 0.3f, false);
                }
                Add(TerraceThing.PlantBed, _rng.NextDouble() < 0.5 ? from + BedHalfDepth : to - BedHalfDepth, middle, BedHalfDepth,
                    Mathf.Min(middle - 0.4f, 2.5f), PlusU);
            }

            /// <summary>The pool down the middle, lanterns along both its sides, sofas at the terrace's edges facing the water.</summary>
            private void PoolLounge(float from, float to)
            {
                float room = to - from;
                float length = Mathf.Min(room - 2.4f, PoolMost);
                float middle = _short * 0.5f;
                if (length < PoolLeast)
                {
                    Groups(from, to, 0.6f, _short - 0.6f, false);
                    return;
                }
                float half = Mathf.Clamp(_short * 0.16f, 0.9f, 1.5f);
                float centre = from + room * 0.5f;
                Add(TerraceThing.Pool, centre, middle, length * 0.5f, half, PlusU);
                for (float u = centre - length * 0.5f + 0.6f; u <= centre + length * 0.5f - 0.6f + 0.01f; u += 2.4f)
                {
                    Add(TerraceThing.Lantern, u, middle - half - 0.45f, LanternHalf, LanternHalf, PlusV);
                    Add(TerraceThing.Lantern, u, middle + half + 0.45f, LanternHalf, LanternHalf, MinusV);
                }
                // A sofa's front keeps a walking width off the lanterns.
                if (SofaHalfDepth * 2.0f + 0.1f + 0.9f <= middle - half - 0.45f - LanternHalf)
                {
                    for (float u = centre - length * 0.5f + SofaHalfLength; u <= centre + length * 0.5f - SofaHalfLength + 0.01f; u += 3.6f)
                    {
                        Add(TerraceThing.Sofa, u, 0.1f + SofaHalfDepth, SofaHalfLength, SofaHalfDepth, PlusV);
                        Add(TerraceThing.Sofa, u + 1.8f, _short - 0.1f - SofaHalfDepth, SofaHalfLength, SofaHalfDepth, MinusV);
                    }
                }
            }

            /// <summary>Groups of furniture along a lane from <paramref name="v0"/> to <paramref name="v1"/>: nooks, cafe sets, and once a round bench.</summary>
            private void Groups(float from, float to, float v0, float v1, bool nooks)
            {
                const float cell = 4.6f;
                float width = v1 - v0, middle = (v0 + v1) * 0.5f;
                if (width < 2.2f)
                {
                    return;
                }
                bool bench = false;
                for (float u = from + cell * 0.5f; u + cell * 0.5f <= to + 0.01f; u += cell)
                {
                    int pick = _rng.Below(3);
                    if (pick == 2 && !bench && width >= RoundBenchHalf * 2.0f)
                    {
                        bench = Add(TerraceThing.RoundBench, u, middle, RoundBenchHalf, RoundBenchHalf, PlusV);
                    }
                    else if (pick == 0 && nooks)
                    {
                        // A screen at the nook's back, a sofa against it, a low table, and a second sofa facing where there is room.
                        float back = v0 + ScreenHalfThickness;
                        Add(TerraceThing.Screen, u, back, SofaHalfLength + 0.1f, ScreenHalfThickness, PlusV);
                        float first = back + ScreenHalfThickness + 0.05f + SofaHalfDepth;
                        Add(TerraceThing.Sofa, u, first, SofaHalfLength, SofaHalfDepth, PlusV);
                        float table = first + SofaHalfDepth + 0.35f + LowTableHalfDepth;
                        Add(TerraceThing.LowTable, u, table, LowTableHalfLength, LowTableHalfDepth, PlusV);
                        float second = table + LowTableHalfDepth + 0.35f + SofaHalfDepth;
                        if (second + SofaHalfDepth <= v1)
                        {
                            Add(TerraceThing.Sofa, u, second, SofaHalfLength, SofaHalfDepth, MinusV);
                        }
                    }
                    else
                    {
                        CafeSet(u, middle, width >= 3.2f);
                    }
                }
            }

            /// <summary>A cafe table with a chair either side of it along the terrace, and <paramref name="four"/>, one before and behind it too.</summary>
            private void CafeSet(float u, float v, bool four)
            {
                if (!Add(TerraceThing.CafeTable, u, v, CafeTableHalf, CafeTableHalf, PlusV))
                {
                    return;
                }
                float off = CafeTableHalf + ChairHalf + 0.15f;
                Add(TerraceThing.Chair, u - off, v, ChairHalf, ChairHalf, PlusU);
                Add(TerraceThing.Chair, u + off, v, ChairHalf, ChairHalf, MinusU);
                if (four)
                {
                    Add(TerraceThing.Chair, u, v - off, ChairHalf, ChairHalf, PlusV);
                    Add(TerraceThing.Chair, u, v + off, ChairHalf, ChairHalf, MinusV);
                }
            }

            /// <summary>Puts a piece down at (u, v), half (hu, hv) of its box, if it is whole inside the terrace and clear of the others.</summary>
            private bool Add(TerraceThing thing, float u, float v, float hu, float hv, int facing)
            {
                if (u - hu < -0.001f || u + hu > _long + 0.001f || v - hv < -0.001f || v + hv > _short + 0.001f)
                {
                    return false;
                }
                float x = _uAlongX ? _area.xMin + u : _area.xMin + v;
                float z = _uAlongX ? _area.yMin + v : _area.yMin + u;
                float hx = _uAlongX ? hu : hv, hz = _uAlongX ? hv : hu;
                // Which way it faces on the roof: u is the roof's X or its Z, v the other.
                int[] faces = _uAlongX ? new[] { 0, 1, 2, 3 } : new[] { 1, 0, 3, 2 };
                var piece = new TerracePiece(thing, x, z, hx, hz, faces[facing], unchecked(_seed * 31 + _pieces.Count * 7919));
                Rect ground = piece.Ground;
                foreach (TerracePiece other in _pieces)
                {
                    Rect o = other.Ground;
                    if (ground.xMin < o.xMax - 0.01f && ground.xMax > o.xMin + 0.01f && ground.yMin < o.yMax - 0.01f && ground.yMax > o.yMin + 0.01f)
                    {
                        return false;
                    }
                }
                _pieces.Add(piece);
                return true;
            }
        }
    }
}
