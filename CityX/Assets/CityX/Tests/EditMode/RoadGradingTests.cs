using System;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// The roads graded into the hills (World/Plan/RoadGrading; owner, 2026-11-30: "the hills are cool but they are glitchy with highway
    /// entrances/exits and streets that dont line up with other connected streets, these wouldnt be driveable"): a road is level across from lot
    /// line to lot line, a junction is one plane and its roads' ends lie in it, the ground far from any road is the land as it was, an
    /// expressway ramp's foot meets its street at both corners and a pier's columns reach the ground.
    /// </summary>
    public sealed class RoadGradingTests
    {
        private const int Seed = CitySeed.Default;

        private static PlanWorld _plan;
        private static PlanWorld Plan => _plan ?? (_plan = new CityWorld(Seed).Plan);

        [Test]
        public void ARoadIsLevelAcrossFromLotLineToLotLine()
        {
            double pavement = Plan.Data.Config.SidewalkWidth;
            int pieces = 0, level = 0, pavements = 0;
            double worst = 0.0;
            foreach (EdgeGeometry g in Plan.Geometry.Edges)
            {
                if (g == null || g.Edge.Bridge) continue;
                double t0 = g.TrimA + RoadGrading.TiltRunMetres, t1 = g.Length - g.TrimB - RoadGrading.TiltRunMetres;
                for (double t = t0 + 1.0; t < t1; t += 6.0)
                {
                    Vec2 c = g.A + g.Dir * t;
                    double middle = Plan.GroundHeight(c.X, c.Y), off = 0.0, walk = 0.0;
                    foreach (double side in new[] { -g.HalfWidth + 0.01, g.HalfWidth - 0.01 })
                    {
                        Vec2 p = c + g.Dir.Perp * side;
                        off = Math.Max(off, Math.Abs(Plan.GroundHeight(p.X, p.Y) - middle));
                    }
                    foreach (double side in new[] { -(g.HalfWidth + pavement) + 0.05, g.HalfWidth + pavement - 0.05 })
                    {
                        Vec2 p = c + g.Dir.Perp * side;
                        walk = Math.Max(walk, Math.Abs(Plan.GroundHeight(p.X, p.Y) - middle));
                    }
                    pieces++;
                    if (off < 0.02) level++;
                    if (walk < 0.15) pavements++;
                    worst = Math.Max(worst, off);
                }
            }
            TestContext.WriteLine($"{pieces} places along the roads clear of their junctions: {level} with a level carriageway (the worst {worst:F2} m off), {pavements} with level pavements");
            Assert.Greater(pieces, 2000);
            // (Not every one: a road whose two junctions are so close their plates run together is all plate. And the pavements less often:
            // where another road runs close by, or passes this one's end, each takes a share of the ground between them.)
            Assert.Greater(level, pieces * 0.995, "carriageways tilt sideways");
            Assert.Greater(pavements, pieces * 0.9, "pavements are not level with their roads");
        }

        [Test]
        public void AJunctionIsOnePlaneAndItsRoadsEndsLieInIt()
        {
            int plates = 0;
            foreach (JunctionGeometry j in Plan.Geometry.Junctions)
            {
                if (j?.Plate == null || j.Plate.Length < 3) continue;
                // The plane through the middle and the first two corners that are not in line with it; every other corner lies in it.
                Vec2 o = j.Node.P;
                double ho = Plan.GroundHeight(o.X, o.Y);
                int second = -1;
                for (int i = 1; i < j.Plate.Length && second < 0; i++)
                {
                    if (Math.Abs(Vec2.Cross(j.Plate[0] - o, j.Plate[i] - o)) > 4.0) second = i;
                }
                if (second < 0) continue;   // a plate with no area: a road running straight through
                Vec2 a = j.Plate[0] - o, b = j.Plate[second] - o;
                double ha = Plan.GroundHeight(j.Plate[0].X, j.Plate[0].Y) - ho, hb = Plan.GroundHeight(j.Plate[second].X, j.Plate[second].Y) - ho;
                double det = Vec2.Cross(a, b);
                double gx = (ha * b.Y - hb * a.Y) / det, gz = (hb * a.X - ha * b.X) / det;
                foreach (Vec2 corner in j.Plate)
                {
                    double plane = ho + gx * (corner.X - o.X) + gz * (corner.Y - o.Y);
                    Assert.AreEqual(plane, Plan.GroundHeight(corner.X, corner.Y), 0.02, $"junction {j.Node.Id}'s plate is not one plane at ({corner.X:F1}, {corner.Y:F1})");
                }
                plates++;
            }
            Assert.Greater(plates, 500);
        }

        [Test]
        public void TheGroundFarFromAnyRoadIsTheLandAsItWas()
        {
            double reach = Plan.Data.Config.SidewalkWidth + RoadGrading.BlendMetres * RoadGrading.MostBlend * Plan.Data.Config.Scale + Plan.Data.Config.BoulevardHalfWidth + 1.0;
            int far = 0, graded = 0;
            for (double x = -1500.0; x <= 1500.0; x += 13.0)
            {
                for (double z = -1500.0; z <= 1500.0; z += 17.0)
                {
                    bool near = false;
                    int cx = PlanWorld.ChunkOf(x), cz = PlanWorld.ChunkOf(z), ring = (int)Math.Ceiling(reach / PlanWorld.ChunkSize) + 1;
                    for (int dx = -ring; dx <= ring && !near; dx++)
                    {
                        for (int dz = -ring; dz <= ring && !near; dz++)
                        {
                            foreach (int id in Plan.EdgesIn(cx + dx, cz + dz))
                            {
                                EdgeGeometry g = Plan.Geometry.Edges[id];
                                if (g != null && PlanMath.DistanceToSegment(new Vec2(x, z), g.A, g.B, out _) < reach + 45.0)
                                {
                                    near = true;
                                    break;
                                }
                            }
                        }
                    }
                    if (near)
                    {
                        if (Math.Abs(Plan.GroundHeight(x, z) - Plan.Fields.RawHeight(x, z)) > 0.01) graded++;
                        continue;
                    }
                    far++;
                    Assert.AreEqual(Plan.Fields.RawHeight(x, z), Plan.GroundHeight(x, z), 1e-9, $"the ground at ({x:F0}, {z:F0}), far from every road, is not the land");
                }
            }
            Assert.Greater(graded, 500, "nothing was graded");
            TestContext.WriteLine($"{far} places far from any road are the land as it was; {graded} near one are cut or filled");
        }

        [Test]
        public void EveryMachineGradesAlike()
        {
            PlanWorld again = PlanWorld.Create(Seed, Plan.Data.Config);
            for (int k = 0; k < 4000; k++)
            {
                double x = -1400.0 + (k * 37 % 2800), z = -1400.0 + (k * 101 % 2800);
                Assert.AreEqual(Plan.GroundHeight(x, z), again.GroundHeight(x, z), 0.0, $"two plans of one seed grade ({x}, {z}) differently");
            }
        }

        [Test]
        public void ARampsFootLiesOnItsStreetAndPiersReachTheGround()
        {
            ExpresswayNetwork roads = Plan.Data.Expressways;
            int feet = 0, tilted = 0;
            foreach (ViaductPath ramp in roads.Paths)
            {
                if (ramp.StreetEdge < 0) continue;
                int end = ramp.StreetAtEnd ? ramp.Count - 1 : 0;
                Vec2 left = ramp.Left(end), right = ramp.Right(end);
                Assert.AreEqual(Plan.GroundHeight(left.X, left.Y) + PlanGeometry.RoadLift, ramp.TopLeft(end), 0.02, $"ramp {ramp.Id}'s left corner is off its street");
                Assert.AreEqual(Plan.GroundHeight(right.X, right.Y) + PlanGeometry.RoadLift, ramp.TopRight(end), 0.02, $"ramp {ramp.Id}'s right corner is off its street");
                feet++;
                if (ramp.Tilt != null && Math.Abs(ramp.Tilt[end]) > 0.01) tilted++;
                // Level across again well up the ramp, and never steeper along itself than a ramp is laid out to be, by much.
                for (int i = 0; i < ramp.Count; i++)
                {
                    if (Math.Abs(ramp.S[i] - ramp.S[end]) > ExpresswayFooting.FootRunMetres + 0.5)
                    {
                        Assert.AreEqual(ramp.Top[i], ramp.TopLeft(i), 1e-9, $"ramp {ramp.Id} still tilts {Math.Abs(ramp.S[i] - ramp.S[end]):F0} m up from its foot");
                    }
                }
            }
            Assert.Greater(feet, 5, "no ramps to a street");
            TestContext.WriteLine($"{feet} ramp feet on their streets, {tilted} of them tilted to a street that climbs");
            foreach (ViaductPier pier in roads.Piers)
            {
                Assert.LessOrEqual(pier.Ground, Plan.GroundHeight(pier.P.X, pier.P.Y) + 1e-6, $"a pier at ({pier.P.X:F0}, {pier.P.Y:F0}) stops short of the ground");
            }
        }
    }
}
