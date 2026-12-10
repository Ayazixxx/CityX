using System.Collections.Generic;
using System.Linq;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// THE OLD WORKS UNDER THE DRAINS (docs/SEWERS.md; owner, 2026-12-09: "it shouldnt just be a giant round walkway right beneath the
    /// street it should go deeper at some point ... start making it so we can later have people living down here with their own sewer
    /// people societies"): halls far under the drains, each under a junction room whose floor has the way down in it, old tunnels
    /// straight between halls, all of it under the ground with rock over it, the same whenever the plan is made; the water there is
    /// the old works' own, not the drain's overhead, and the room with the way down is dry, its tunnels' water running to it.
    /// </summary>
    public sealed class SewerOldWorksTests
    {
        private const int Seed = CitySeed.Default;

        private static CityWorld _world;

        private static CityWorld World => _world ??= new CityWorld(Seed);

        private static SewerPlan Sewers => SewerPlan.For(World.Plan);

        private static List<SewerHall> Halls => Sewers.Halls.OrderBy(h => h.QuarterX).ThenBy(h => h.QuarterY).ToList();

        [Test]
        public void ThereAreHallsAndTheyAreTheSameWheneverThePlanIsMade()
        {
            List<SewerHall> halls = Halls;
            Assert.Greater(halls.Count, 8, "hardly a hall under this city");
            Assert.Greater(Sewers.OldTubes.Count, halls.Count / 3, "the halls are hardly joined");
            SewerPlan again = SewerPlan.For(new CityWorld(Seed).Plan);
            Assert.AreEqual(halls.Count, again.Halls.Count());
            Assert.AreEqual(Sewers.OldTubes.Count, again.OldTubes.Count);
            foreach (SewerHall hall in halls)
            {
                SewerHall twin = again.Hall(hall.QuarterX, hall.QuarterY);
                Assert.IsNotNull(twin);
                Assert.AreEqual(hall.Centre.X, twin.Centre.X);
                Assert.AreEqual(hall.Centre.Y, twin.Centre.Y);
                Assert.AreEqual(hall.Floor, twin.Floor);
                Assert.AreEqual(hall.Radius, twin.Radius);
                Assert.AreEqual(hall.Above.Node.Id, twin.Above.Node.Id);
                CollectionAssert.AreEqual(hall.Plate.Select(p => (p.X, p.Y)), twin.Plate.Select(p => (p.X, p.Y)));
                CollectionAssert.AreEqual(hall.Door, twin.Door);
            }
        }

        [Test]
        public void AHallIsFarUnderTheDrainsWithItsWayDownOnItsDryFloor()
        {
            int doors = 0;
            foreach (SewerHall hall in Halls)
            {
                string name = $"the hall of quarter {hall.QuarterX},{hall.QuarterY}";
                for (int i = 0; i < 16; i++)
                {
                    Vec2 p = hall.Centre + new Vec2(System.Math.Cos(i * 0.3927), System.Math.Sin(i * 0.3927)) * hall.Radius;
                    double ground = World.Plan.GroundHeight(p.X, p.Y);
                    Assert.Greater(ground - hall.Ceiling, SewerPlan.Depth + 3.0, $"{name}: its ceiling is in the drains");
                }
                // The way down: through the floor of the room above, clear of that room's walls, down onto the dry floor between the pillars and the wall.
                SewerShaft drop = hall.Drop;
                Assert.AreSame(drop, hall.Above.Drop);
                Assert.IsTrue(PlanMath.PointInPolygon(drop.Centre, hall.Above.Plate), $"{name}: the way down is outside the room above");
                foreach (Vec2 corner in drop.Ring)
                {
                    Assert.IsTrue(PlanMath.PointInPolygon(corner, hall.Above.Plate), $"{name}: the hole reaches out of the room above");
                }
                Assert.AreEqual(hall.Floor, drop.Bottom, 1e-9);
                Assert.Greater(drop.Top - hall.Ceiling, 3.0, $"{name}: no rock between it and the room above");
                double out_ = (drop.Centre - hall.Centre).Length;
                Assert.Greater(out_, hall.PillarRing + 0.5 + SewerPlan.NeckHalfWidth, $"{name}: the ladder comes down among the pillars");
                Assert.Less(out_, hall.Radius - 1.0 - SewerPlan.NeckHalfWidth, $"{name}: the ladder comes down in the wall");
                Ladder ladder = Ladders.Of(drop);
                Assert.AreEqual(drop.Top - hall.Floor, ladder.Height, 1e-3);
                Assert.IsTrue(PlanMath.PointInPolygon(new Vec2(ladder.StandAtTop.x, ladder.StandAtTop.z), hall.Above.Plate), $"{name}: nowhere to stand at the ladder's top");

                // Its wall: a ring of sides round it, each mouth square across its tunnel.
                Assert.GreaterOrEqual(hall.Plate.Length, 8);
                Assert.Greater(PlanMath.SignedArea(hall.Plate.ToList()), 0.0, $"{name}: its wall does not go round anticlockwise");
                for (int i = 0; i < hall.Plate.Length; i++)
                {
                    Assert.AreEqual(hall.Radius, (hall.Plate[i] - hall.Centre).Length, 1e-6);
                    Vec2 a = hall.Plate[i], b = hall.Plate[(i + 1) % hall.Plate.Length];
                    Assert.Greater(Vec2.Cross(a - hall.Centre, b - hall.Centre), 0.0, $"{name}: side {i} runs backwards (two mouths overlap)");
                    if (hall.Opening[i] != null)
                    {
                        Assert.AreEqual(hall.Opening[i].HalfWidth * 2.0, (b - a).Length, 1e-6, $"{name}: a mouth is not its tunnel's width");
                        Assert.IsFalse(hall.Door[i]);
                    }
                    if (hall.Door[i]) doors++;
                }
                Assert.AreEqual(hall.Links.Count(l => l != null), hall.Opening.Count(o => o != null), $"{name}: a tunnel with no mouth, or a mouth with no tunnel");
            }
            Assert.Greater(doors, Halls.Count, "hardly a door for a room in any hall");
        }

        [Test]
        public void AnOldTunnelRunsFromAHallsWallToItsNeighboursUnderTheDrains()
        {
            foreach (SewerHall hall in Halls)
            {
                for (int way = 0; way < 2; way++)
                {
                    SewerTube tube = hall.Links[way];
                    if (tube == null) continue;
                    SewerHall to = Sewers.Hall(hall.QuarterX + (way == 0 ? 1 : 0), hall.QuarterY + (way == 1 ? 1 : 0));
                    Assert.IsNotNull(to);
                    Assert.AreSame(tube, to.Links[way + 2]);
                    Assert.IsTrue(tube.Old);
                    // Its ends are at the two walls, on their floors.
                    Vec2 start = tube.At(tube.Start), end = tube.At(tube.End);
                    double half = tube.Section.HalfWidth;
                    Assert.AreEqual(hall.Radius, System.Math.Sqrt(System.Math.Pow((start - hall.Centre).Length, 2.0) + half * half), 1e-6);
                    Assert.AreEqual(to.Radius, System.Math.Sqrt(System.Math.Pow((end - to.Centre).Length, 2.0) + half * half), 1e-6);
                    Assert.AreEqual(hall.Floor, tube.Floors[0], 1e-9);
                    Assert.AreEqual(to.Floor, tube.Floors[tube.Floors.Length - 1], 1e-9);
                    Assert.Less(tube.Section.Crown, hall.Height, "the tunnel is taller than the hall it opens into");
                    for (int i = 1; i + 1 < tube.Stations.Length; i++)
                    {
                        Vec2 p = tube.At(tube.Stations[i]);
                        Assert.GreaterOrEqual(World.Plan.GroundHeight(p.X, p.Y) - (tube.Floors[i] + tube.Section.Crown), SewerPlan.OldCover - 1e-6, "an old tunnel comes up into the drains");
                    }
                    Assert.Less(SewerPlan.WaterAlong(tube, tube.Start), 0.0, "an old tunnel's walkways are wet");
                }
            }
        }

        [Test]
        public void TheWaterDownThereIsTheOldWorksOwnAndTheRoomOverAWayDownIsDry()
        {
            int drained = 0;
            foreach (SewerHall hall in Halls)
            {
                // In the basin: the hall's water, whatever drain passes overhead. On the floor beside it: dry. Dark, all of it.
                double y = hall.Floor - 0.2;
                Assert.IsTrue(Sewers.TryWaterAt(hall.Centre.X, y, hall.Centre.Y, out double surface, out double bottom));
                Assert.AreEqual(hall.Floor - SewerPlan.BasinWaterUnder, surface, 1e-9);
                Assert.AreEqual(hall.Floor - SewerPlan.BasinDepth, bottom, 1e-9);
                Vec2 dry = hall.Centre + (hall.Drop.Centre - hall.Centre).Normalized * ((hall.PillarRing + hall.Radius) * 0.5);
                Assert.IsTrue(Sewers.TryWaterAt(dry.X, hall.Floor + 1.0, dry.Y, out surface, out bottom));
                Assert.Less(surface, bottom, "the hall's floor is under water");
                Assert.AreEqual(1.0, Sewers.DarknessAt(dry.X, hall.Floor + 1.5, dry.Y), "daylight in a hall");
                Assert.AreEqual(1.0, Sewers.DarknessAt(hall.Drop.Centre.X, (hall.Ceiling + hall.Drop.Top) * 0.5, hall.Drop.Centre.Y), "daylight in the neck of a way down");
                Assert.IsFalse(Sewers.TryWaterAt(hall.Drop.Centre.X, (hall.Ceiling + hall.Drop.Top) * 0.5, hall.Drop.Centre.Y, out _, out _), "water stands in the neck of a way down");

                // The room above: dry, and the water of every tunnel into it runs to it.
                SewerRoom room = hall.Above;
                Assert.AreEqual(0.0, room.Water);
                foreach (RoadEdge edge in World.Plan.Data.Edges)
                {
                    if (edge.A != room.Node && edge.B != room.Node) continue;
                    SewerTube tube = Sewers.Tube(edge.Id);
                    if (tube == null) continue;
                    Vec2 toRoom = (room.Node.P - tube.At((tube.Start + tube.End) * 0.5)).Normalized;
                    if (Sewers.Room(edge.A.Id)?.Drop != null && Sewers.Room(edge.B.Id)?.Drop != null) continue;   // (drawn both ways: one wins)
                    Assert.Greater(Vec2.Dot(SewerPlan.Downstream(tube), toRoom), 0.5, $"road {edge.Id}'s water runs away from the way down");
                    drained++;
                }
            }
            Assert.Greater(drained, Halls.Count);
        }

        [Test]
        public void TheLadderOfAWayDownIsFoundFromTheHallsFloorAndFromTheRoomAbove()
        {
            CityWorld was = CurrentWorld.Instance;
            try
            {
                CurrentWorld.Instance = World;
                Ladders.Clear();
                SewerHall hall = Halls[0];
                Ladder own = Ladders.Of(hall.Drop);
                Assert.IsTrue(Ladders.TryNearest(own.Foot + Vector3.up * 1.2f - own.Normal * 0.5f, 1.5f, out Ladder below), "no ladder is found at its foot in the hall");
                Assert.AreEqual(own.Foot, below.Foot);
                Assert.IsTrue(Ladders.TryNearest(own.StandAtTop, 1.0f, out Ladder above), "no ladder is found from beside the hole in the room above");
                Assert.AreEqual(own.Foot, above.Foot);
                Assert.IsTrue(above.TopOpen);
                Assert.Greater(own.RungCount, 40, "a way down this deep has hardly a rung");
            }
            finally
            {
                CurrentWorld.Instance = was;
            }
        }

        /// <summary>
        /// The sun's lens flare is drawn on the screen where the sun would be: in a hall, 25 m under the ground, it shone on the ceiling
        /// as a pale disc (rendered, 2026-12-09). Under the ground it is out, and back as the eye comes up.
        /// </summary>
        [Test]
        public void TheSunsFlareGoesOutUnderTheGround()
        {
            float was = DayNightCycle.Underground;
            bool fog = RenderSettings.fog;
            var go = new GameObject("Cycle");
            var sunObject = new GameObject("Sun");
            try
            {
                var cycle = go.AddComponent<DayNightCycle>();
                cycle.Sun = sunObject.AddComponent<Light>();
                cycle.Sun.type = LightType.Directional;
                var flare = sunObject.AddComponent<UnityEngine.Rendering.LensFlareComponentSRP>();
                flare.intensity = 1.4f;
                DayNightCycle.Underground = 0.0f;
                cycle.Apply(SkyCycle.At(SkyCycle.DaySeconds * 0.5f));
                Assert.AreEqual(1.4f, flare.intensity, 1e-5f);
                DayNightCycle.Underground = 1.0f;
                cycle.Apply(SkyCycle.At(SkyCycle.DaySeconds * 0.5f));
                Assert.AreEqual(0.0f, flare.intensity, 1e-5f, "the sun's flare shines under the ground");
                DayNightCycle.Underground = 0.5f;
                cycle.Apply(SkyCycle.At(SkyCycle.DaySeconds * 0.5f));
                Assert.AreEqual(0.7f, flare.intensity, 1e-5f);
            }
            finally
            {
                DayNightCycle.Underground = was;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(sunObject);
                CityHaze.Clear();
                RenderSettings.fog = fog;
            }
        }

        [Test]
        public void AHallIsBuiltIntoItsChunkWithAHoleInTheRoomAboveAndAFloorUnderTheLadder()
        {
            SewerHall hall = Halls[Halls.Count / 2];
            MeshBuffer[] Built(Vec2 at, out Vector3 origin)
            {
                int cx = PlanWorld.ChunkOf(at.X), cy = PlanWorld.ChunkOf(at.Y);
                origin = new Vector3(cx * CityLayout.ChunkSize, 0, cy * CityLayout.ChunkSize);
                var buffers = new[] { new MeshBuffer(), new MeshBuffer(), new MeshBuffer() };
                CitySurfaceBuilder.Build(World, cx, cy, origin, buffers[0], buffers[1], buffers[2], new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), false);
                return buffers;
            }
            bool Covers(MeshBuffer[] buffers, Vector3 origin, Vec2 p, double low, double high)
            {
                var q = new Vector2((float)(p.X - origin.x), (float)(p.Y - origin.z));
                foreach (MeshBuffer buffer in buffers)
                {
                    for (int t = 0; t + 2 < buffer.Triangles.Count; t += 3)
                    {
                        Vector3 a = buffer.Vertices[buffer.Triangles[t]], b = buffer.Vertices[buffer.Triangles[t + 1]], c = buffer.Vertices[buffer.Triangles[t + 2]];
                        var a2 = new Vector2(a.x, a.z);
                        Vector2 v0 = new Vector2(b.x, b.z) - a2, v1 = new Vector2(c.x, c.z) - a2, v2 = q - a2;
                        float det = v0.x * v1.y - v1.x * v0.y;
                        if (Mathf.Abs(det) < 1e-7f) continue;
                        float u = (v2.x * v1.y - v1.x * v2.y) / det, v = (v0.x * v2.y - v2.x * v0.y) / det;
                        if (u < 0.0f || v < 0.0f || u + v > 1.0f) continue;
                        float y = a.y + (b.y - a.y) * u + (c.y - a.y) * v;
                        if (y >= low && y <= high) return true;
                    }
                }
                return false;
            }

            MeshBuffer[] hallChunk = Built(hall.Centre, out Vector3 hallOrigin);
            Vec2 dry = hall.Centre + (hall.Drop.Centre - hall.Centre).Normalized * (hall.PillarRing + 1.6);
            Assert.IsTrue(Covers(hallChunk, hallOrigin, dry, hall.Floor - 0.05, hall.Floor + 0.05), "no floor in the hall");
            Assert.IsTrue(Covers(hallChunk, hallOrigin, dry, hall.Ceiling - 0.05, hall.Ceiling + 0.05), "no ceiling over the hall");
            Assert.IsTrue(Covers(hallChunk, hallOrigin, hall.Centre + new Vec2(0.7, 0.4), hall.Floor - SewerPlan.BasinDepth - 0.05, hall.Floor - SewerPlan.BasinDepth + 0.05), "no bed in the basin");
            Assert.IsFalse(Covers(hallChunk, hallOrigin, hall.Centre + new Vec2(0.7, 0.4), hall.Floor - 0.05, hall.Floor + 0.05), "the basin is floored over");
            Assert.IsFalse(Covers(hallChunk, hallOrigin, hall.Drop.Centre, hall.Ceiling - 0.05, hall.Ceiling + 0.05), "the ceiling is shut under the way down");
            Assert.IsTrue(Covers(hallChunk, hallOrigin, hall.Drop.Centre, hall.Floor - 0.05, hall.Floor + 0.05), "no floor under the way down");

            MeshBuffer[] roomChunk = Built(hall.Above.Node.P, out Vector3 roomOrigin);
            Assert.IsFalse(Covers(roomChunk, roomOrigin, hall.Drop.Centre, hall.Drop.Top - 0.3, hall.Drop.Top + 0.3), "the room's floor is shut over the way down");
            Vec2 beside = hall.Drop.Centre - hall.Drop.Normal * (SewerPlan.NeckHalfWidth + 0.5);
            Assert.IsTrue(Covers(roomChunk, roomOrigin, beside, hall.Drop.Top - 0.3, hall.Drop.Top + 0.3), "no floor beside the way down");
        }
    }
}
