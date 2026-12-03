using System;
using System.Collections.Generic;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// A line lies on the road it marks, never on the one over or under it (owner, 2026-12-03: "ive noticed street decals like the white lines from
    /// the highways appearing on the street below it and vice versa, sometimes street lines will appear on the highway overlapping the natural
    /// highway decal lines"). Every stripe is cut along the asphalt under it (CitySurfaceBuilder.LayPaintOnAsphalt), and was laid on all the asphalt
    /// at its spot, whatever its height. Looked at on roads made by hand, where decks pass over streets in the game's own city, and at its ramps'
    /// feet. The pictures: RoadLinesCapture.
    /// </summary>
    public sealed class PaintLevelTests
    {
        /// <summary>The least one road's surface stands over another's, metres: a ramp's clearance and its slab.</summary>
        private const float LeastOver = (float)(ExpresswayPlanner.RampClearance + ExpresswayPlanner.RampSlab);

        /// <summary>Asphalt this far over or under a line is another road, and one is looked for this far, metres.</summary>
        private const float AnotherRoadFrom = 2.0f, AnotherRoadWithin = 60.0f;

        /// <summary>How many chunks are looked at in the city, and the fewest chunks from one to the next: no one stretch of road decides.</summary>
        private const int Chunks = 24, ChunksApart = 4;

        private CityScale _scaleBefore;

        [SetUp]
        public void SetUp()
        {
            _scaleBefore = CityScale.Active;
            CityScale.Active = CityScale.Default;   // the city that is played
        }

        [TearDown]
        public void TearDown()
        {
            CityScale.Active = _scaleBefore;
        }

        [Test]
        public void ALineIsLaidOnItsOwnRoadNotOnTheOneOverOrUnderIt()
        {
            var asphalt = new MeshBuffer();
            AddFlat(asphalt, 0.0f, 12.0f, 12.0f);
            AddFlat(asphalt, LeastOver, 12.0f, 12.0f);
            foreach (float road in new[] { 0.0f, LeastOver })
            {
                var line = new MeshBuffer();
                AddFlat(line, road + CitySurfaceBuilder.PaintLift, 10.0f, CitySurfaceBuilder.LineWidth);
                float painted = Area(line);
                CitySurfaceBuilder.LayPaintOnAsphalt(line, 0, 0, asphalt, Vector3.zero);
                foreach (Vector3 corner in line.Vertices)
                {
                    Assert.AreEqual(road + CitySurfaceBuilder.PaintOnAsphaltLift, corner.y, 1e-3f, $"the line of the road at {road:0.0} m is not on it");
                }
                Assert.AreEqual(painted, Area(line), painted * 0.01f, $"the line of the road at {road:0.0} m is not laid once, whole");
            }
        }

        /// <summary>A car park's paving is no asphalt: under a deck, the only asphalt at its bays' spot is the deck's, which took them up.</summary>
        [Test]
        public void ABayUnderADeckStaysOnTheGround()
        {
            var deck = new MeshBuffer();
            AddFlat(deck, LeastOver, 12.0f, 12.0f);
            var bay = new MeshBuffer();
            AddFlat(bay, CitySurfaceBuilder.PaintLift, 5.0f, CitySurfaceBuilder.LineWidth);
            float painted = Area(bay);
            CitySurfaceBuilder.LayPaintOnAsphalt(bay, 0, 0, deck, Vector3.zero);
            foreach (Vector3 corner in bay.Vertices)
            {
                Assert.AreEqual(CitySurfaceBuilder.PaintLift, corner.y, 1e-3f, "the bay is not where it was painted");
            }
            Assert.AreEqual(painted, Area(bay), painted * 0.01f, "the bay is not there once, whole");
        }

        /// <summary>
        /// Seen from above, the lines of two roads that cross lie over each other at a few spots: a few hundredths of their paint. While each stripe was
        /// laid on both roads, all of it did.
        /// </summary>
        [Test]
        public void WhereADeckPassesOverAStreetEachHasItsOwnLinesOnly()
        {
            var world = new CityWorld(CitySeed.Default);
            List<(int X, int Y)> chunks = WhereDecksPassOverStreets(world.Plan);
            Assert.AreEqual(Chunks, chunks.Count, "hardly a deck passes over a street in this city");
            float underADeck = 0.0f, overAStreet = 0.0f, onBoth = 0.0f;
            foreach ((int x, int y) in chunks)
            {
                var origin = new Vector3(x * CityLayout.ChunkSize, 0.0f, y * CityLayout.ChunkSize);
                var ground = new MeshBuffer();
                var yellow = new MeshBuffer();
                var white = new MeshBuffer();
                CitySurfaceBuilder.Build(world, x, y, origin, ground, new MeshBuffer(), new MeshBuffer(), yellow, white, new MeshBuffer(), false);
                foreach (MeshBuffer paint in new[] { yellow, white })
                {
                    for (int t = 0; t < paint.Triangles.Count; t += 3)
                    {
                        Vector3 a = paint.Vertices[paint.Triangles[t]], b = paint.Vertices[paint.Triangles[t + 1]], c = paint.Vertices[paint.Triangles[t + 2]];
                        Vector3 middle = (a + b + c) / 3.0f;
                        float area = Vector3.Cross(b - a, c - a).magnitude * 0.5f;
                        foreach (Vector3 way in new[] { Vector3.up, Vector3.down })
                        {
                            if (!MeshRays.Nearest(ground, middle + way * AnotherRoadFrom, way, AnotherRoadWithin, out float further, out _, out _, out _))
                            {
                                continue;
                            }
                            if (way.y > 0.0f) underADeck += area;
                            else overAStreet += area;
                            Vector3 overTheOther = middle + way * (AnotherRoadFrom + further) + Vector3.up * 0.5f;
                            if (MeshRays.Hits(yellow, overTheOther, Vector3.down, 1.0f) || MeshRays.Hits(white, overTheOther, Vector3.down, 1.0f))
                            {
                                onBoth += area;
                            }
                        }
                    }
                }
            }
            float looked = underADeck + overAStreet;
            TestContext.WriteLine($"{chunks.Count} chunks: {underADeck:0.0} m2 of paint under a deck, {overAStreet:0.0} m2 over a street, "
                + $"{onBoth / looked:P1} of it with paint on the other road too");
            Assert.Greater(underADeck, 5.0f, "hardly any paint under the decks: the streets have lost their lines there");
            Assert.Greater(overAStreet, 5.0f, "hardly any paint over the streets: the decks have lost their lines there");
            Assert.Less(onBoth, looked * 0.25f, "the lines of one road lie on the other too");
        }

        /// <summary>
        /// A ramp that meets its street at a slant reaches over the edge of the road in the plan (drawn, it begins at the kerb line: docs/HIGHWAYS.md,
        /// "A ramp's foot"). Nothing is marked there: the street's lanes are further in, and the parking stalls, the only marks that near the kerb,
        /// leave its mouth out.
        /// </summary>
        [Test]
        public void NoParkingStallIsMarkedAcrossTheMouthOfARamp()
        {
            PlanWorld plan = new CityWorld(CitySeed.Default).Plan;
            int ramps = 0;
            foreach (ViaductPath ramp in plan.Data.Expressways.Paths)
            {
                EdgeGeometry street = ramp.StreetEdge >= 0 ? plan.Geometry.Edges[ramp.StreetEdge] : null;
                if (street == null)
                {
                    continue;
                }
                // A step back up the ramp from its foot: on the ramp, however flat it comes in.
                Vec2 onTheRamp = ramp.P[ramp.StreetAtEnd ? ramp.Count - 2 : 1] - street.A;
                int side = Math.Sign(Vec2.Dot(onTheRamp, street.Dir.Perp));
                Assert.IsFalse(CitySurfaceBuilder.StallMarked(plan, street, side, Vec2.Dot(onTheRamp, street.Dir)),
                    $"ramp {ramp.Id}: a stall line across its mouth on road {street.Edge.Id} is marked");
                ramps++;
            }
            Assert.Greater(ramps, 0, "no ramp meets a street in this city");
        }

        /// <summary>The chunks nearest the spawn where the middle of a deck passes over a street's carriageway, spread out.</summary>
        private static List<(int X, int Y)> WhereDecksPassOverStreets(PlanWorld plan)
        {
            plan.TryFindSpawn(out double sx, out double sz);
            var spawn = new Vec2(sx, sz);
            var spots = new List<Vec2>();
            foreach (ViaductPath deck in plan.Data.Expressways.Paths)
            {
                for (int i = 0; i < deck.Count; i++)
                {
                    Vec2 p = deck.P[i];
                    if (deck.Top[i] - plan.GroundHeight(p.X, p.Y) > LeastOver && StreetCrossings.OntoARoad(plan, p) > 1.0)
                    {
                        spots.Add(p);
                    }
                }
            }
            spots.Sort((a, b) => (a - spawn).Length.CompareTo((b - spawn).Length));
            var chunks = new List<(int X, int Y)>();
            foreach (Vec2 p in spots)
            {
                int x = PlanWorld.ChunkOf(p.X), y = PlanWorld.ChunkOf(p.Y);
                if (chunks.Count < Chunks && !chunks.Exists(c => Math.Abs(c.X - x) + Math.Abs(c.Y - y) < ChunksApart))
                {
                    chunks.Add((x, y));
                }
            }
            return chunks;
        }

        /// <summary>A level rectangle about the middle, so long along x and so wide along z.</summary>
        private static void AddFlat(MeshBuffer buffer, float height, float length, float width)
        {
            float x = length * 0.5f, z = width * 0.5f;
            buffer.AddQuad(new Vector3(-x, height, -z), new Vector3(x, height, -z), new Vector3(x, height, z), new Vector3(-x, height, z), Vector3.up,
                Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
        }

        private static float Area(MeshBuffer buffer)
        {
            float area = 0.0f;
            for (int t = 0; t < buffer.Triangles.Count; t += 3)
            {
                Vector3 a = buffer.Vertices[buffer.Triangles[t]], b = buffer.Vertices[buffer.Triangles[t + 1]], c = buffer.Vertices[buffer.Triangles[t + 2]];
                area += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
            }
            return area;
        }
    }
}
