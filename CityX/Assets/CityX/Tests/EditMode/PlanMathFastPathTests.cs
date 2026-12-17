using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using CityX.World.Plan;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// The plan's hottest geometry is written out in plain numbers, because the game's Mono runs Vec2's operators several times slower than the
    /// same sums (2026-11-26: the game's city took 11.6 s to plan in a built game's Mono and 6.8 s after). Written out, it must still give exactly
    /// what the Vec2 forms give, to the last bit: every player plans the city for themselves, and one road a hair off moves every road after it.
    /// </summary>
    public sealed class PlanMathFastPathTests
    {
        /// <summary>DistanceToSegment as it was written with Vec2's operators.</summary>
        private static double DistanceTheVec2Way(Vec2 p, Vec2 a, Vec2 b, out double t)
        {
            Vec2 ab = b - a;
            double len2 = ab.SqrLength;
            t = len2 < 1e-12 ? 0.0 : PlanMath.Clamp01(Vec2.Dot(p - a, ab) / len2);
            Vec2 q = a + ab * t;
            return (p - q).Length;
        }

        private static Vec2 Somewhere(Random random, double size) =>
            new Vec2((random.NextDouble() - 0.5) * size, (random.NextDouble() - 0.5) * size);

        [Test]
        public void DistanceToASegmentIsTheVec2FormsToTheLastBit()
        {
            var random = new Random(20261126);
            for (int i = 0; i < 200000; i++)
            {
                double size = i % 3 == 0 ? 12000.0 : i % 3 == 1 ? 40.0 : 0.01;
                Vec2 a = Somewhere(random, size);
                Vec2 p = i % 13 == 0 ? a : Somewhere(random, size);
                // Some segments with no length, some all but none, some running through the point.
                Vec2 b = i % 7 == 0 ? a : i % 11 == 0 ? a + new Vec2(3e-7, -1e-7) : i % 17 == 0 ? p + (p - a) : Somewhere(random, size);
                double distance = PlanMath.DistanceToSegment(p, a, b, out double t);
                double expected = DistanceTheVec2Way(p, a, b, out double expectedT);
                if (BitConverter.DoubleToInt64Bits(distance) != BitConverter.DoubleToInt64Bits(expected) ||
                    BitConverter.DoubleToInt64Bits(t) != BitConverter.DoubleToInt64Bits(expectedT))
                {
                    Assert.Fail($"p {p.X:R},{p.Y:R} a {a.X:R},{a.Y:R} b {b.X:R},{b.Y:R}: {distance:R} at {t:R}, the Vec2 form {expected:R} at {expectedT:R}");
                }
            }
        }

        [Test]
        public void APolygonHoldsTheSamePointsReadAsAnArrayOrAsAList()
        {
            var random = new Random(20261217);
            int inside = 0, tested = 0;
            for (int k = 0; k < 4000; k++)
            {
                var corners = new Vec2[3 + random.Next(9)];
                for (int i = 0; i < corners.Length; i++) corners[i] = Somewhere(random, 80.0);
                var list = new List<Vec2>(corners);
                for (int j = 0; j < 20; j++)
                {
                    // Scattered about it, on its corners, and level with a corner (where a count of crossings goes wrong first).
                    Vec2 p = j == 0 ? corners[0] : j == 1 ? new Vec2(random.NextDouble() * 80.0 - 40.0, corners[1].Y) : Somewhere(random, 80.0);
                    bool expected = PlanMath.PointInPolygon(p, list);
                    Assert.AreEqual(expected, PlanMath.PointInPolygon(p, corners), $"polygon {k}, point {p.X:R},{p.Y:R}");
                    tested++;
                    if (expected) inside++;
                }
            }
            Assert.Greater(inside, tested / 10, "hardly any of the points were inside: the test proves little");
        }

        [Test]
        public void TheNearestPointOfALineIsTheOneFoundByMeasuringAllOfIt()
        {
            var random = new Random(33294469);
            for (int k = 0; k < 60; k++)
            {
                ViaductPath path = WindingDeck(random);
                for (int j = 0; j < 300; j++)
                {
                    // Close about the line, far from it, and on it.
                    Vec2 at = path.P[random.Next(path.Count)];
                    Vec2 p = j % 10 == 0 ? at : at + Somewhere(random, j % 2 == 0 ? 60.0 : 4000.0);
                    double nearest = double.MaxValue, along = 0.0;
                    for (int i = 0; i < path.Segments; i++)
                    {
                        double d = PlanMath.DistanceToSegment(p, path.P[i], path.P[i + 1], out double t);
                        if (d >= nearest) continue;
                        nearest = d;
                        along = path.S[i] + (path.S[i + 1] - path.S[i]) * t;
                    }
                    path.Nearest(p, out double foundAlong, out double found);
                    Assert.AreEqual(nearest, found, 0.0, $"line {k}, point {p.X:R},{p.Y:R}: not the nearest");
                    Assert.AreEqual(along, foundAlong, 0.0, $"line {k}, point {p.X:R},{p.Y:R}: another point as near");
                }
            }
        }

        [Test]
        public void ACitysCellsAreSpreadOverATable()
        {
            // A grid of 200 by 200 cells in a table of some sixty thousand buckets: a few to a bucket at the most. .NET's own number for a long
            // puts 200 of them (every cell on the diagonal, whose halves are equal) in one.
            const int buckets = 62851;
            var met = new Dictionary<int, int>();
            var own = new Dictionary<int, int>();
            int most = 0, mostOwn = 0;
            for (int x = 0; x < 200; x++)
            {
                for (int y = 0; y < 200; y++)
                {
                    long key = ((long)x << 32) ^ (uint)y;
                    most = Math.Max(most, met[Bucket(PackedKeys.Same.GetHashCode(key))] = Count(met, Bucket(PackedKeys.Same.GetHashCode(key))) + 1);
                    mostOwn = Math.Max(mostOwn, own[Bucket(key.GetHashCode())] = Count(own, Bucket(key.GetHashCode())) + 1);
                }
            }
            Assert.LessOrEqual(most, 8, "the cells of a grid crowd into a few buckets");
            Assert.Greater(mostOwn, 100, ".NET's own number spreads them now: PackedKeys is no longer needed");

            int Bucket(int hash) => (hash & 0x7FFFFFFF) % buckets;
            int Count(Dictionary<int, int> of, int bucket) => of.TryGetValue(bucket, out int n) ? n : 0;
        }

        [Test]
        public void EveryTableOfThePlansPackedKeysSpreadsThem()
        {
            string[] files = Directory.GetFiles(Path.Combine(UnityEngine.Application.dataPath, "CityX/World/Plan"), "*.cs");
            Assert.Greater(files.Length, 20);
            var plain = new Regex(@"new (Dictionary<long, .*>|HashSet<long>)\((?!PackedKeys\.Same)");
            foreach (string file in files)
            {
                foreach (string line in File.ReadAllLines(file))
                {
                    Assert.IsFalse(plain.IsMatch(line), $"{Path.GetFileName(file)}: a table keyed by two packed numbers without PackedKeys.Same is a crawl: {line.Trim()}");
                }
            }
        }

        /// <summary>A winding deck of uneven widths, its normals unit length as the planner makes them.</summary>
        private static ViaductPath WindingDeck(Random random)
        {
            const int samples = 80;
            var path = new ViaductPath
            {
                P = new Vec2[samples],
                N = new Vec2[samples],
                S = new double[samples],
                HalfLeft = new double[samples],
                HalfRight = new double[samples],
            };
            Vec2 at = Somewhere(random, 3000.0);
            Vec2 heading = new Vec2(1.0, 0.0);
            for (int i = 0; i < samples; i++)
            {
                heading = PlanMath.RotateSteps(heading, random.Next(-2, 3));
                at += heading * (2.0 + random.NextDouble() * 12.0);
                path.P[i] = at;
                path.N[i] = heading.Perp;
                path.S[i] = i == 0 ? 0.0 : path.S[i - 1] + (path.P[i] - path.P[i - 1]).Length;
                path.HalfLeft[i] = 3.0 + random.NextDouble() * 9.0;
                path.HalfRight[i] = 3.0 + random.NextDouble() * 9.0;
            }
            return path;
        }

        [Test]
        public void ADeckFootprintHoldsExactlyThePointsItsPolygonDoes()
        {
            var random = new Random(48398181);
            int inside = 0, tested = 0;
            for (int deck = 0; deck < 12; deck++)
            {
                ViaductPath path = WindingDeck(random);
                for (int seg = 0; seg < path.Segments; seg++)
                {
                    foreach (double margin in new[] { 0.0, 0.5, 1.2, 7.3 })
                    {
                        Vec2[] corners = path.Footprint(seg, margin);
                        Vec2 middle = (path.P[seg] + path.P[seg + 1]) * 0.5;
                        for (int k = 0; k < 40; k++)
                        {
                            // Scattered round the segment, and exactly on its corners and the middles of its sides.
                            Vec2 p = k < 4 ? corners[k] : k < 8 ? (corners[k - 4] + corners[(k - 3) % 4]) * 0.5 : middle + Somewhere(random, 50.0);
                            bool expected = PlanMath.PointInPolygon(p, corners);
                            Assert.AreEqual(expected, path.FootprintContains(seg, margin, p), $"deck {deck}, segment {seg}, margin {margin}, point {p.X:R},{p.Y:R}");
                            tested++;
                            if (expected) inside++;
                        }
                    }
                }
            }
            Assert.Greater(inside, tested / 10, "hardly any of the points were on a deck: the test proves little");
            Assert.Less(inside, tested - tested / 10, "nearly every point was on a deck: the test proves little");
        }
    }
}
