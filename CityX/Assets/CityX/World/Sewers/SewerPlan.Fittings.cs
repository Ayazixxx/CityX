using System;
using System.Collections.Generic;
using CityX.World.Plan;

namespace CityX.World
{
    /// <summary>A lamp on a tunnel's wall: how far along the tunnel it hangs, and whether it still burns.</summary>
    public readonly struct SewerLamp
    {
        public readonly double Along;
        public readonly bool Lit;

        public SewerLamp(double along, bool lit)
        {
            Along = along;
            Lit = lit;
        }
    }

    /// <summary>A pipe run along a tunnel: where its middle is in the tunnel's section (x across, y over the walkways), and how thick.</summary>
    public readonly struct SewerPipe
    {
        public readonly double X;
        public readonly double Y;
        public readonly double Radius;

        /// <summary>Which of the pipes' paints it has (the mesh maps it onto what it has).</summary>
        public readonly int Paint;

        public SewerPipe(double x, double y, double radius, int paint)
        {
            X = x;
            Y = y;
            Radius = radius;
            Paint = paint;
        }
    }

    /// <summary>A length of railing along a walkway's edge over the channel, from one distance along the tunnel to another.</summary>
    public readonly struct SewerRail
    {
        public readonly double From;
        public readonly double To;

        public SewerRail(double from, double to)
        {
            From = from;
            To = to;
        }
    }

    /// <summary>
    /// What hangs in a tunnel besides its own walls (docs/SEWERS.md "What is in a tunnel"; owner, 2026-12-09, with the reference pictures
    /// again: "make it look more like these images"): lamps on a cable down one wall, pipes along the other, lengths of railing over the
    /// channel, and the arch ribs its vault is built on.
    /// </summary>
    public sealed class SewerFittings
    {
        public static readonly SewerFittings None = new SewerFittings();

        public SewerLamp[] Lamps = new SewerLamp[0];
        public SewerPipe[] Pipes = new SewerPipe[0];
        public SewerRail[] Rails = new SewerRail[0];

        /// <summary>The side the lamps and their cable hang on and the railing runs along (+1 the right of the way the distances run, -1 the left); the pipes are on the other.</summary>
        public int Side = 1;

        /// <summary>A rib stands at every so many of the tunnel's rings (0: none).</summary>
        public int RibEvery;
    }

    public sealed partial class SewerPlan
    {
        /// <summary>How big a quarter of the sewers is, metres (at the classic scale): what has power together, and later who holds it.</summary>
        public const double QuarterSize = 240.0;

        /// <summary>The share of quarters whose lamps still have power, and of the lamps in one that still burn.</summary>
        public const double PoweredShare = 0.45;
        public const double LampBurns = 0.78;

        /// <summary>The share of tunnels in a quarter without power that still have their dead lamps on the wall.</summary>
        public const double DeadLampsLeft = 0.5;

        /// <summary>About how far apart a tunnel's lamps hang, how high over the walkway, and the shortest tunnel that has any.</summary>
        public const double LampSpacing = 17.0;
        public const double LampHeight = 3.05;
        public const double ShortestLit = 10.0;

        /// <summary>A railing's height, how far in from the channel's edge it stands, the gap left in it every so often, and how far short of a tunnel's ends it stops.</summary>
        public const double RailHeight = 1.05;
        public const double RailInset = 0.14;
        public const double RailRun = 13.0;
        public const double RailGap = 2.6;
        public const double RailEndClear = 3.5;

        /// <summary>The share of tunnels with a railing.</summary>
        public const double RailShare = 0.45;

        /// <summary>Which quarter of the sewers a place is in.</summary>
        public (int X, int Y) QuarterAt(Vec2 place)
        {
            double cell = QuarterSize * _plan.Data.Config.Scale;
            return ((int)Math.Floor(place.X / cell), (int)Math.Floor(place.Y / cell));
        }

        /// <summary>Whether the lamps of the quarter a place is in still have power. Light is the landmark down there: a lit quarter is one somebody keeps.</summary>
        public bool PoweredAt(Vec2 place)
        {
            (int x, int y) = QuarterAt(place);
            return WorldHash.Unit01(x, y, Salt + 29UL, unchecked((ulong)(long)_plan.Seed)) < PoweredShare;
        }

        /// <summary>Hangs every tunnel's fittings and every room's lamp. After the tunnels and rooms are laid.</summary>
        private void HangFittings()
        {
            for (int edgeId = 0; edgeId < _tubes.Length; edgeId++)
            {
                if (_tubes[edgeId] != null)
                {
                    _tubes[edgeId].Fittings = FittingsOf(_tubes[edgeId], edgeId);
                }
            }
            foreach (SewerRoom room in _rooms)
            {
                if (room == null) continue;
                room.Lamp = Unit(room.Node.Id, 40) < 0.75;
                room.LampLit = room.Lamp && PoweredAt(room.Node.P) && Unit(room.Node.Id, 41) < LampBurns;
            }
        }

        private SewerFittings FittingsOf(SewerTube tube, int edgeId)
        {
            SewerSection section = tube.Section;
            double length = tube.End - tube.Start;
            bool powered = PoweredAt(tube.At((tube.Start + tube.End) * 0.5));
            var fittings = new SewerFittings
            {
                Side = Unit(edgeId, 30) < 0.5 ? 1 : -1,
                // A brick vault and a stone arch stand on ribs; a concrete box has a frame now and then; a pipe a collar at every joint.
                RibEvery = section.Style == SewerStyle.RoundPipe ? 1 : section.Style == SewerStyle.ConcreteBox ? 3 : 2,
            };

            if (length >= ShortestLit && (powered || Unit(edgeId, 31) < DeadLampsLeft))
            {
                int count = Math.Max(1, (int)Math.Round(length / LampSpacing));
                fittings.Lamps = new SewerLamp[count];
                for (int i = 0; i < count; i++)
                {
                    fittings.Lamps[i] = new SewerLamp(tube.Start + length * (i + 0.5) / count, powered && Unit(edgeId, 100 + i) < LampBurns);
                }
            }

            // Up to three pipes on the wall across from the lamps: a main, a smaller one over it (under it, it was at a head's height in
            // the smallest tunnels), and a thin one hung under the crown.
            double pick = Unit(edgeId, 32);
            int pipes = pick < 0.22 ? 0 : pick < 0.55 ? 1 : pick < 0.82 ? 2 : 3;
            if (pipes > 0)
            {
                var run = new List<SewerPipe>(pipes);
                int side = -fittings.Side;
                double radius = 0.16 + 0.12 * Unit(edgeId, 33);
                double height = section.Crown * 0.64;
                run.Add(OnWall(section, side, height, radius, (int)(Unit(edgeId, 34) * 4.0)));
                if (pipes > 1)
                {
                    double smaller = 0.09 + 0.05 * Unit(edgeId, 35);
                    run.Add(OnWall(section, side, height + radius + smaller + 0.14, smaller, (int)(Unit(edgeId, 36) * 4.0)));
                }
                if (pipes > 2)
                {
                    double thin = 0.08;
                    run.Add(new SewerPipe(side * section.HalfWidth * 0.3, section.HeightAt(section.HalfWidth * 0.3) - thin - 0.3, thin, (int)(Unit(edgeId, 37) * 4.0)));
                }
                fittings.Pipes = run.ToArray();
            }

            if (Unit(edgeId, 38) < RailShare && length > RailEndClear * 2.0 + 4.0)
            {
                var rails = new List<SewerRail>();
                for (double from = tube.Start + RailEndClear; from < tube.End - RailEndClear - 2.0; from += RailRun + RailGap)
                {
                    rails.Add(new SewerRail(from, Math.Min(from + RailRun, tube.End - RailEndClear)));
                }
                fittings.Rails = rails.ToArray();
            }
            return fittings;
        }

        /// <summary>A pipe against a tunnel's wall at a height, a hand's breadth off it.</summary>
        private static SewerPipe OnWall(SewerSection section, int side, double height, double radius, int paint)
        {
            return new SewerPipe(side * (section.HalfWidthAt(height) - radius - 0.12), height, radius, paint);
        }
    }
}
