using System;
using System.Collections.Generic;

namespace CityX.World.Plan
{
    /// <summary>
    /// A stair down a terrace's wall, lying along the wall on the lower ground: a landing at the top, level with what the wall holds
    /// (the terrace above, or the street's pavement), then flights going down along the wall with a landing between them, to the
    /// terrace below. In its own frame: <see cref="Top"/> is the corner of the top landing at the wall, <see cref="Along"/> the way
    /// down along the wall and <see cref="Out"/> the way from the wall out onto the lower terrace, both level units.
    /// </summary>
    public sealed class TerraceStair
    {
        public int Block;
        public Vec2 Top, Along, Out;
        public double Width;
        public double TopHeight, BottomHeight;

        /// <summary>True for a stair down from the street's pavement, false for one between two terraces.</summary>
        public bool FromStreet;

        /// <summary>A number of its own, for what is drawn by chance on it (its risers' colours).</summary>
        public int Seed;

        /// <summary>Its steps and landings from the top down: each from S0 to S1 along the wall, its top at Top (the first is the top landing, the last the lowest step).</summary>
        public readonly List<StairTread> Treads = new List<StairTread>();

        public double Length => Treads.Count > 0 ? Treads[Treads.Count - 1].S1 : 0.0;

        public Vec2 At(double along, double out_) => Top + Along * along + Out * out_;

        /// <summary>Whether a point is on its floor plan, or within <paramref name="margin"/> of it (the foot's apron: <paramref name="beyondFoot"/> past its lowest step).</summary>
        public bool Covers(Vec2 p, double margin, double beyondFoot)
        {
            double s = Vec2.Dot(p - Top, Along), w = Vec2.Dot(p - Top, Out);
            return s >= -margin && s <= Length + beyondFoot && w >= -margin && w <= Width + margin;
        }
    }

    /// <summary>
    /// THE STAIRS OF THE TERRACED BLOCKS (docs/OPEN_SPACE.md section 14; owner, 2026-12-10, with pictures of hillside stairways: "perhaps
    /// cool staircases like the images attached"; "just make it functional and walkable like a real city"): a stair down every wall
    /// between two terraces that has the length for one, and one down from the street on every side of a block whose pavement stands
    /// over the terrace all along it. A function of the terraces alone, so the plan that keeps things off them and the chunks that
    /// draw them agree.
    /// </summary>
    public static class TerraceStairs
    {
        /// <summary>A step's rise at the most and its going, metres (a public stair at the body's size), and how wide a stair is.</summary>
        public const double MostRise = 0.18, Going = 0.36, Width = 2.6;

        /// <summary>A flight has this many steps at the most before a landing, and a landing is this long, metres.</summary>
        public const int StepsAFlight = 12;

        public const double Landing = 2.2;

        /// <summary>A wall lower than this needs no stair (a body steps it); one taller than this gets none (a cliff), metres.</summary>
        public const double LeastWall = 0.5, MostWall = 9.0;

        /// <summary>A stair keeps this far from the ends of the stretch of wall it lies along, metres.</summary>
        public const double OffTheEnds = 1.5;

        /// <summary>The stairs of one block's terraces.</summary>
        public static List<TerraceStair> Of(BlockTerraces block, Func<double, double, double> street)
        {
            var stairs = new List<TerraceStair>();
            // Between two terraces: along the line where the upper one ends, on the lower one's ground, in the middle of the longest
            // stretch of that line inside the block.
            for (int k = 1; k < block.Count; k++)
            {
                double wall = block.Heights[k] - block.Heights[k - 1];
                if (wall < LeastWall || wall > MostWall) continue;
                Vec2 along = block.Uphill.Perp, on = block.Uphill * block.Edges[k];
                double best0 = 0.0, best1 = 0.0;
                foreach ((double from, double to) in Inside(block, on, along))
                {
                    if (to - from > best1 - best0)
                    {
                        best0 = from;
                        best1 = to;
                    }
                }
                double upper = block.Heights[k];
                TerraceStair stair = Lay(block, k, on + along * best0, along, -block.Uphill, best1 - best0, p => upper, block.Heights[k - 1], false);
                if (stair != null) stairs.Add(stair);
            }
            // From the street: on each side of the block where the pavement is over the terrace everywhere along it.
            for (int i = 0; i < block.Ring.Length; i++)
            {
                Vec2 a = block.Ring[i], b = block.Ring[(i + 1) % block.Ring.Length];
                double length = (b - a).Length;
                if (length < 2.0 * OffTheEnds + Landing) continue;
                Vec2 along = (b - a) / length, inward = along.Perp;
                // One terrace along the whole side, or the stair would cross a wall.
                int terrace = block.TerraceAt(a + along * 0.5 + inward * 0.05);
                if (block.TerraceAt(b - along * 0.5 + inward * 0.05) != terrace) continue;
                double level = block.Heights[terrace], least = double.MaxValue, most = double.MinValue;
                for (double s = 0.0; s <= length; s += 1.0)
                {
                    Vec2 p = a + along * s;
                    double over = street(p.X, p.Y) - level;
                    least = Math.Min(least, over);
                    most = Math.Max(most, over);
                }
                if (least < LeastWall) continue;   // the terrace meets the pavement somewhere along this side: walk in there
                // Down the way the street itself falls, from the end where it stands higher.
                bool fromA = street(a.X, a.Y) >= street(b.X, b.Y);
                Vec2 top = fromA ? a : b, down = fromA ? along : -along;
                TerraceStair stair = Lay(block, 100 + i, top, down, inward, length, p => street(p.X, p.Y), level, true);
                if (stair != null) stairs.Add(stair);
            }
            return stairs;
        }

        /// <summary>
        /// A stair along a stretch of wall <paramref name="room"/> long from <paramref name="start"/>, down to <paramref name="low"/>
        /// from what <paramref name="top"/> gives at its head: the first place along the stretch where the whole of it, and the ground at
        /// its foot, lies inside the block on the terrace it goes down to (from the stretch's middle outward between two terraces,
        /// from its start for one down from the street); null when it fits nowhere.
        /// </summary>
        private static TerraceStair Lay(BlockTerraces block, int number, Vec2 start, Vec2 along, Vec2 out_, double room, Func<Vec2, double> top, double low, bool fromStreet)
        {
            const double slide = 1.5;
            for (int attempt = 0; attempt < 40; attempt++)
            {
                // Between terraces: the middle, then a step to one side, to the other, two to the first...; from the street: on from the start.
                double offset = fromStreet ? attempt * slide : (attempt + 1) / 2 * slide * (attempt % 2 == 0 ? 1.0 : -1.0);
                double from = fromStreet ? OffTheEnds + offset : room * 0.5 + offset;
                if (from < OffTheEnds || from > room - OffTheEnds) continue;
                double high = top(start + along * (fromStreet ? from : from));
                if (high - low < LeastWall || high - low > MostWall) continue;
                TerraceStair stair = Build(block, number, start, along, out_, from, fromStreet, room, high, low);
                if (stair != null && Fits(block, stair)) return stair;
            }
            return null;
        }

        /// <summary>Whether the whole of a stair, and the ground a body steps onto at its foot, lies inside its block on the terrace it goes down to.</summary>
        private static bool Fits(BlockTerraces block, TerraceStair stair)
        {
            double length = stair.Length, width = stair.Width;
            foreach ((double s, double w) in new[]
            {
                (0.1, 0.1), (length * 0.5, 0.1), (length - 0.1, 0.1), (length - 0.1, width - 0.1), (length * 0.5, width - 0.1), (0.1, width - 0.1),
                (length + 1.5, 0.3), (length + 1.5, width - 0.3), (length * 0.5, width + 1.0),
            })
            {
                Vec2 p = stair.At(s, w);
                if (!block.Holds(p) || block.HeightAt(p) != stair.BottomHeight) return false;
            }
            return true;
        }

        /// <summary>
        /// The stair itself: its head <paramref name="from"/> along the stretch when it comes down from the street, its middle there
        /// when it lies between two terraces; null when it would run past either end of the stretch.
        /// </summary>
        private static TerraceStair Build(BlockTerraces block, int number, Vec2 start, Vec2 along, Vec2 out_, double from, bool fromStreet, double room, double high, double low)
        {
            int steps = Math.Max(1, (int)Math.Ceiling((high - low) / MostRise));
            double rise = (high - low) / steps;
            int landings = (steps - 1) / StepsAFlight;
            double length = Landing + (steps - 1) * Going + landings * Landing;
            double lead = fromStreet ? from : from - length * 0.5;
            if (lead < OffTheEnds || lead + length + OffTheEnds > room) return null;
            var stair = new TerraceStair
            {
                Block = block.Block, Top = start + along * lead, Along = along, Out = out_, Width = Width, TopHeight = high, BottomHeight = low,
                FromStreet = fromStreet, Seed = unchecked(block.Block * 7919 + number * 104729),
            };
            double s = 0.0, top = high;
            stair.Treads.Add(new StairTread(s, s + Landing, top));
            s += Landing;
            for (int i = 1; i <= steps; i++)
            {
                top = high - rise * i;
                if (i == steps) break;   // the last step down is onto the terrace itself
                stair.Treads.Add(new StairTread(s, s + Going, top));
                s += Going;
                if (i % StepsAFlight == 0)
                {
                    stair.Treads.Add(new StairTread(s, s + Landing, top));
                    s += Landing;
                }
            }
            return stair;
        }

        /// <summary>The stretches of a line (through <paramref name="on"/> along <paramref name="along"/>) inside a block, as distances along it.</summary>
        public static List<(double From, double To)> Inside(BlockTerraces block, Vec2 on, Vec2 along)
        {
            var crossings = new List<double>();
            Vec2 across = along.Perp;
            for (int i = 0; i < block.Ring.Length; i++)
            {
                Vec2 a = block.Ring[i], b = block.Ring[(i + 1) % block.Ring.Length];
                double da = Vec2.Dot(a - on, across), db = Vec2.Dot(b - on, across);
                if (da >= 0.0 == db >= 0.0) continue;
                crossings.Add(Vec2.Dot(a + (b - a) * (da / (da - db)) - on, along));
            }
            crossings.Sort();
            var inside = new List<(double, double)>();
            for (int i = 0; i + 1 < crossings.Count; i += 2)
            {
                if (crossings[i + 1] - crossings[i] > 0.05) inside.Add((crossings[i], crossings[i + 1]));
            }
            return inside;
        }
    }
}
