using System;

namespace CityX.World.Plan
{
    /// <summary>
    /// The expressways set down on the graded ground. They are laid out over the land as it was, before the roads are final; once the land is
    /// graded to the roads (RoadGrading) a ramp's foot and the piers are brought to the ground as built:
    ///
    /// - A RAMP'S FOOT LIES ON ITS STREET. A street that climbs has a kerb that climbs: a foot level across stood up to a metre over the road
    ///   at one corner and under it at the other (owner, 2026-11-30: "glitchy with highway entrances/exits"). Every sample of the ramp that
    ///   reaches the street (<see cref="BesideTheStreet"/>) is laid in the road's own surface carried out level across from the kerb, the deck
    ///   tilting sideways to it (<see cref="ViaductPath.Tilt"/>): a ramp that meets its street square has only its end there, one that comes
    ///   in at a slant runs beside the street for 25 m, and kept level it stood four metres over a street falling away beside it (ramp 44 of
    ///   seed 33294469). From there the tilt and the change of height run out over <see cref="FootRunMetres"/> up the ramp.
    /// - A ramp is never under the ground it crosses, and a pier carries its deck where the deck is now, on columns down to the lowest ground
    ///   under them.
    /// </summary>
    public static class ExpresswayFooting
    {
        /// <summary>A ramp is level across again, and back on the heights it was laid out with, this far up from where it leaves its street, metres.</summary>
        public const double FootRunMetres = 26.0;

        /// <summary>... and for every metre its foot is raised or lowered, back on its own heights this much further up, metres.</summary>
        public const double RiseRunPerMetre = 300.0;

        /// <summary>
        /// A sample of a ramp with an edge within this of its street's kerb line lies beside the street, in the road's surface carried out to
        /// it (the mouth the ramp is drawn with eases onto the road's edge over the same distance), metres.
        /// </summary>
        public const double BesideTheStreet = 4.0;

        /// <summary>No further up a ramp than this from its end is a sample beside its street, metres.</summary>
        public const double FootReachMetres = 80.0;

        /// <summary>A deck lying on the ground stands this far over it (ExpresswayPlanner's own figure for a ramp on an embankment).</summary>
        private const double OverGround = PlanGeometry.RoadLift + OverRoad;

        /// <summary>... which is this much more than a road does; at its street a ramp lies as the road does.</summary>
        private const double OverRoad = 0.05;

        public static void Settle(ExpresswayNetwork network, PlanFields fields, PlanGeometry geometry)
        {
            foreach (ViaductPath path in network.Paths)
            {
                if (path.Kind == ViaductKind.Mainline) continue;
                EdgeGeometry street = path.StreetEdge >= 0 && path.Count >= 2 ? geometry.Edges[path.StreetEdge] : null;
                int end = path.StreetAtEnd ? path.Count - 1 : 0, up = path.StreetAtEnd ? -1 : 1;
                int last = street != null ? SettleFoot(path, end, up, street, fields) : -1;   // the last sample beside its street
                for (int i = 0; i < path.Count; i++)
                {
                    double over = OverGround;
                    if (street != null)
                    {
                        if ((i - end) * up <= (last - end) * up) continue;   // beside its street it lies as set
                        double from = Math.Abs(path.S[i] - path.S[last]);
                        if (from < FootRunMetres) over = PlanGeometry.RoadLift + OverRoad * (1.0 - RoadGrading.Fade(from / FootRunMetres));
                    }
                    path.Top[i] = Math.Max(path.Top[i], fields.Height(path.P[i].X, path.P[i].Y) + over);
                }
            }
            for (int k = network.Piers.Count - 1; k >= 0; k--)
            {
                ViaductPier pier = network.Piers[k];
                ViaductPath path = network.Paths[pier.Path];
                bool ramp = path.Kind != ViaductKind.Mainline;
                if (ramp) pier.Underside = TopAlong(path, pier.P) - path.Slab;
                Vec2 across = pier.Along.Perp;
                double clear = double.MaxValue;
                foreach (double side in new[] { 0.0, pier.Twin ? pier.ColumnLeft : 0.0, pier.Twin ? -pier.ColumnRight : 0.0 })
                {
                    Vec2 column = pier.P + across * side;
                    double ground = fields.Height(column.X, column.Y);
                    pier.Ground = Math.Min(pier.Ground, ground);
                    clear = Math.Min(clear, pier.Underside - ground);
                }
                // A ramp brought down to the ground where a pier stood has nothing left for it to hold up.
                if (ramp && clear < ExpresswayPlanner.PierMinimumHeight) network.Piers.RemoveAt(k);
            }
        }

        /// <summary>A ramp's street's kerb line on the ramp's side: a point on it, and the way out of the street across it.</summary>
        public static void KerbLine(ViaductPath path, EdgeGeometry street, out Vec2 kerb, out Vec2 outOf)
        {
            int end = path.StreetAtEnd ? path.Count - 1 : 0, up = path.StreetAtEnd ? -1 : 1;
            outOf = street.Dir.Perp * (Vec2.Dot(path.P[end + up] - street.A, street.Dir.Perp) < 0.0 ? -1.0 : 1.0);
            kerb = street.A + outOf * street.HalfWidth;
        }

        /// <summary>The last sample of a ramp, walking up from its end on the street, that lies beside the street (<see cref="BesideTheStreet"/>).</summary>
        public static int LastBesideStreet(ViaductPath path, EdgeGeometry street)
        {
            KerbLine(path, street, out Vec2 kerb, out Vec2 outOf);
            int end = path.StreetAtEnd ? path.Count - 1 : 0, up = path.StreetAtEnd ? -1 : 1;
            int last = end;
            for (int i = end + up; i >= 0 && i < path.Count && Math.Abs(path.S[i] - path.S[end]) <= FootReachMetres; i += up)
            {
                if (Math.Min(Vec2.Dot(path.Left(i) - kerb, outOf), Vec2.Dot(path.Right(i) - kerb, outOf)) > BesideTheStreet) break;
                last = i;
            }
            return last;
        }

        /// <summary>The road's surface opposite a point by a ramp's street: at the point itself in the street, at the kerb line straight across from it beyond.</summary>
        public static double RoadOpposite(Vec2 p, Vec2 kerb, Vec2 outOf, PlanFields fields)
        {
            double off = Vec2.Dot(p - kerb, outOf);
            Vec2 on = off > 0.0 ? p - outOf * off : p;
            return fields.Height(on.X, on.Y) + PlanGeometry.RoadLift;
        }

        /// <summary>
        /// Sets the samples of a ramp beside its street in the road's surface, and runs the change out up the ramp. Returns the last of them,
        /// walking up from the foot's end.
        /// </summary>
        private static int SettleFoot(ViaductPath path, int end, int up, EdgeGeometry street, PlanFields fields)
        {
            KerbLine(path, street, out Vec2 kerb, out Vec2 outOf);
            int last = LastBesideStreet(path, street);

            path.Tilt = new double[path.Count];
            double tilt = 0.0, rise = 0.0;
            for (int i = end; ; i += up)
            {
                double width = path.HalfLeft[i] + path.HalfRight[i];
                if (width > 1e-6)
                {
                    double left = RoadOpposite(path.Left(i), kerb, outOf, fields), right = RoadOpposite(path.Right(i), kerb, outOf, fields);
                    tilt = (left - right) / width;
                    double top = right + tilt * path.HalfRight[i];
                    rise = top - path.Top[i];
                    path.Tilt[i] = tilt;
                    path.Top[i] = top;
                }
                if (i == last) break;
            }

            // The change of height runs out further than the tilt where it is big, so it adds no more than half a per cent to the ramp's grade.
            // ... but gone by the middle of the ramp: its high end joins its expressway at the height it was laid out to.
            double length = Math.Abs(path.S[path.Count - 1] - path.S[0]);
            double riseRun = Math.Max(FootRunMetres, Math.Min(Math.Abs(rise) * RiseRunPerMetre, length * 0.5));
            for (int i = last + up; i >= 0 && i < path.Count; i += up)
            {
                double from = Math.Abs(path.S[i] - path.S[last]);
                path.Tilt[i] = tilt * RoadGrading.Fade(from / FootRunMetres);
                path.Top[i] += rise * RoadGrading.Fade(from / riseRun);
            }
            return last;
        }

        /// <summary>A deck's running surface along its middle line at the point of it nearest <paramref name="p"/>.</summary>
        private static double TopAlong(ViaductPath path, Vec2 p)
        {
            double nearest = double.MaxValue, top = path.Top[0];
            for (int i = 0; i + 1 < path.Count; i++)
            {
                Vec2 a = path.P[i], d = path.P[i + 1] - a;
                double t = d.SqrLength < 1e-12 ? 0.0 : Math.Max(0.0, Math.Min(1.0, Vec2.Dot(p - a, d) / d.SqrLength));
                double distance = (a + d * t - p).SqrLength;
                if (distance >= nearest) continue;
                nearest = distance;
                top = path.Top[i] + (path.Top[i + 1] - path.Top[i]) * t;
            }
            return top;
        }
    }
}
