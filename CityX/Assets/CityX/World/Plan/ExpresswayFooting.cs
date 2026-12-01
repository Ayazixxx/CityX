using System;

namespace CityX.World.Plan
{
    /// <summary>
    /// The expressways set down on the graded ground. They are laid out over the land as it was, before the roads are final; once the land is
    /// graded to the roads (RoadGrading) a ramp's foot and the piers are brought to the ground as built:
    ///
    /// - A RAMP'S FOOT MEETS ITS STREET. The foot lies along the street's kerb, and a street that climbs has a kerb that climbs: a foot level
    ///   across stood up to a metre over the road at one corner and under it at the other (owner, 2026-11-30: "glitchy with highway
    ///   entrances/exits"). The foot's two corners are put on the road, the deck tilting sideways to them (<see cref="ViaductPath.Tilt"/>), and
    ///   the tilt and the change of height run out over <see cref="FootRunMetres"/> up the ramp.
    /// - A ramp is never under the ground it crosses, and a pier's columns go down to the lowest ground under them.
    /// </summary>
    public static class ExpresswayFooting
    {
        /// <summary>A ramp is level across again, and back on the heights it was laid out with, this far up from its foot, metres.</summary>
        public const double FootRunMetres = 26.0;

        /// <summary>... and for every metre its foot is raised or lowered, back on its own heights this much further up, metres.</summary>
        public const double RiseRunPerMetre = 300.0;

        /// <summary>A deck lying on the ground stands this far over it (ExpresswayPlanner's own figure for a ramp on an embankment).</summary>
        private const double OverGround = PlanGeometry.RoadLift + 0.05;

        public static void Settle(ExpresswayNetwork network, PlanFields fields)
        {
            foreach (ViaductPath path in network.Paths)
            {
                if (path.Kind == ViaductKind.Mainline) continue;
                bool foot = path.StreetEdge >= 0;
                int end = path.StreetAtEnd ? path.Count - 1 : 0;
                if (foot)
                {
                    SettleFoot(path, end, fields);
                }
                for (int i = 0; i < path.Count; i++)
                {
                    if (foot && Math.Abs(path.S[i] - path.S[end]) < FootRunMetres) continue;   // the foot is on its street as set
                    path.Top[i] = Math.Max(path.Top[i], fields.Height(path.P[i].X, path.P[i].Y) + OverGround);
                }
            }
            foreach (ViaductPier pier in network.Piers)
            {
                Vec2 across = pier.Along.Perp;
                foreach (double side in new[] { 0.0, pier.Twin ? pier.ColumnLeft : 0.0, pier.Twin ? -pier.ColumnRight : 0.0 })
                {
                    Vec2 column = pier.P + across * side;
                    pier.Ground = Math.Min(pier.Ground, fields.Height(column.X, column.Y));
                }
            }
        }

        private static void SettleFoot(ViaductPath path, int end, PlanFields fields)
        {
            Vec2 left = path.Left(end), right = path.Right(end);
            double leftTop = fields.Height(left.X, left.Y) + PlanGeometry.RoadLift;
            double rightTop = fields.Height(right.X, right.Y) + PlanGeometry.RoadLift;
            double width = path.HalfLeft[end] + path.HalfRight[end];
            if (width < 1e-6) return;
            double tilt = (leftTop - rightTop) / width;
            double rise = rightTop + tilt * path.HalfRight[end] - path.Top[end];
            // The change of height runs out further than the tilt where it is big, so it adds no more than half a per cent to the ramp's grade.
            // ... but gone by the middle of the ramp: its high end joins its expressway at the height it was laid out to.
            double length = Math.Abs(path.S[path.Count - 1] - path.S[0]);
            double riseRun = Math.Max(FootRunMetres, Math.Min(Math.Abs(rise) * RiseRunPerMetre, length * 0.5));
            path.Tilt = new double[path.Count];
            for (int i = 0; i < path.Count; i++)
            {
                double from = Math.Abs(path.S[i] - path.S[end]);
                path.Tilt[i] = tilt * RoadGrading.Fade(from / FootRunMetres);
                path.Top[i] += rise * RoadGrading.Fade(from / riseRun);
            }
        }
    }
}
