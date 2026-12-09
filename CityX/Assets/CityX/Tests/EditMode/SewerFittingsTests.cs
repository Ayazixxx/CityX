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
    /// WHAT HANGS IN THE SEWERS' TUNNELS (docs/SEWERS.md "What is in a tunnel"; owner, 2026-12-09, with the reference pictures: "make it
    /// look more like these images"): lamps on a cable, pipes, railings and ribs, worked out from the plan alone, every one inside its
    /// tunnel and clear of a head; some quarters have power and their lamps burn, the rest are dark; and a burning lamp is told to the
    /// director that gives it its light.
    /// </summary>
    public sealed class SewerFittingsTests
    {
        private const int Seed = CitySeed.Default;

        /// <summary>A 2.6 m body walks under everything that hangs over a walkway.</summary>
        private const double HeadRoom = 2.6;

        private static CityWorld _world;

        private static CityWorld World => _world ??= new CityWorld(Seed);

        private static SewerPlan Sewers => SewerPlan.For(World.Plan);

        private static IEnumerable<(RoadEdge Edge, SewerTube Tube)> Tunnels()
        {
            foreach (RoadEdge edge in World.Plan.Data.Edges)
            {
                SewerTube tube = Sewers.Tube(edge.Id);
                if (tube != null) yield return (edge, tube);
            }
        }

        [Test]
        public void TheSameFittingsHangInTheSameTunnelWheneverThePlanIsMade()
        {
            SewerPlan again = SewerPlan.For(new CityWorld(Seed).Plan);
            int compared = 0;
            foreach ((RoadEdge edge, SewerTube tube) in Tunnels())
            {
                SewerFittings a = tube.Fittings, b = again.Tube(edge.Id).Fittings;
                Assert.AreEqual(a.Side, b.Side);
                CollectionAssert.AreEqual(a.Lamps.Select(l => (l.Along, l.Lit)), b.Lamps.Select(l => (l.Along, l.Lit)), $"road {edge.Id}'s lamps");
                CollectionAssert.AreEqual(a.Pipes.Select(p => (p.X, p.Y, p.Radius, p.Paint)), b.Pipes.Select(p => (p.X, p.Y, p.Radius, p.Paint)), $"road {edge.Id}'s pipes");
                CollectionAssert.AreEqual(a.Rails.Select(r => (r.From, r.To)), b.Rails.Select(r => (r.From, r.To)), $"road {edge.Id}'s railings");
                if (++compared >= 400) break;
            }
            Assert.Greater(compared, 100);
        }

        [Test]
        public void EverythingThatHangsInATunnelIsInsideItAndOverAHead()
        {
            int lamps = 0, pipes = 0, rails = 0, ribbed = 0;
            foreach ((RoadEdge edge, SewerTube tube) in Tunnels())
            {
                SewerSection section = tube.Section;
                SewerFittings fittings = tube.Fittings;
                Assert.IsTrue(fittings.Side == 1 || fittings.Side == -1);
                if (fittings.RibEvery > 0) ribbed++;
                foreach (SewerLamp lamp in fittings.Lamps)
                {
                    lamps++;
                    Assert.Greater(lamp.Along, tube.Start + 1.0, $"road {edge.Id}: a lamp at its tunnel's very end");
                    Assert.Less(lamp.Along, tube.End - 1.0, $"road {edge.Id}: a lamp at its tunnel's very end");
                }
                Assert.Greater(section.HalfWidthAt(SewerPlan.LampHeight), section.ChannelHalfWidth + 0.5, $"{section.Kind} {section.Style}: no wall at a lamp's height");
                foreach (SewerPipe pipe in fittings.Pipes)
                {
                    pipes++;
                    string where = $"road {edge.Id} ({section.Kind} {section.Style}): a pipe at {pipe.X:F2}, {pipe.Y:F2}";
                    Assert.LessOrEqual(System.Math.Abs(pipe.X) + pipe.Radius, section.HalfWidthAt(pipe.Y) + 1e-6, where + " is in the wall");
                    Assert.LessOrEqual(pipe.Y + pipe.Radius, section.HeightAt(pipe.X) + 1e-6, where + " is in the vault");
                    Assert.GreaterOrEqual(pipe.Y - pipe.Radius, HeadRoom, where + " is in the way of a head");
                    Assert.AreEqual(-fittings.Side, System.Math.Sign(pipe.X), where + " is on the lamps' side");
                }
                foreach (SewerRail rail in fittings.Rails)
                {
                    rails++;
                    Assert.GreaterOrEqual(rail.From, tube.Start + SewerPlan.RailEndClear - 1e-6, $"road {edge.Id}: a railing across its tunnel's mouth");
                    Assert.LessOrEqual(rail.To, tube.End - SewerPlan.RailEndClear + 1e-6, $"road {edge.Id}: a railing across its tunnel's mouth");
                    Assert.Greater(rail.To - rail.From, 1.0);
                }
                // Past the channel's edge, with room to walk between it and the wall.
                Assert.Greater(section.FloorHalfWidth - section.ChannelHalfWidth - SewerPlan.RailInset, 1.2, $"{section.Kind} {section.Style}: a railing leaves no walkway");
            }
            Assert.Greater(lamps, 200, "hardly a lamp in the city's sewers");
            Assert.Greater(pipes, 200, "hardly a pipe");
            Assert.Greater(rails, 100, "hardly a railing");
            Assert.Greater(ribbed, 200, "hardly a tunnel with ribs");
        }

        [Test]
        public void SomeQuartersHavePowerAndOnlyTheirLampsBurn()
        {
            int burning = 0, dead = 0, powered = 0, dark = 0;
            foreach ((RoadEdge edge, SewerTube tube) in Tunnels())
            {
                bool power = Sewers.PoweredAt(tube.At((tube.Start + tube.End) * 0.5));
                if (power) powered++; else dark++;
                foreach (SewerLamp lamp in tube.Fittings.Lamps)
                {
                    if (lamp.Lit) burning++; else dead++;
                    Assert.IsTrue(power || !lamp.Lit, $"road {edge.Id}: a lamp burns in a quarter without power");
                }
            }
            foreach (SewerRoom room in Sewers.Rooms)
            {
                Assert.IsTrue(!room.LampLit || (room.Lamp && Sewers.PoweredAt(room.Node.P)), $"junction {room.Node.Id}: its lamp burns without power, or it has none");
            }
            float share = powered / (float)(powered + dark);
            Assert.That(share, Is.InRange(0.2f, 0.7f), $"{share:P0} of the tunnels are in a quarter with power");
            Assert.Greater(burning, 100, "hardly a lamp burns");
            Assert.Greater(dead, 100, "hardly a lamp is dead: the sewers are mostly dark (owner, 2026-11-09)");
        }

        [Test]
        public void ABurningLampIsBuiltOnItsWallAndToldToTheDirectorThere()
        {
            (RoadEdge edge, SewerTube tube) = Tunnels().First(t => t.Tube.Fittings.Lamps.Any(l => l.Lit));
            SewerLamp lamp = tube.Fittings.Lamps.First(l => l.Lit);
            Vec2 at = tube.At(lamp.Along);
            int cx = PlanWorld.ChunkOf(at.X), cy = PlanWorld.ChunkOf(at.Y);
            var origin = new Vector3(cx * CityLayout.ChunkSize, 0, cy * CityLayout.ChunkSize);
            var structures = new MeshBuffer();
            SewerLampSites.Clear();
            try
            {
                CitySurfaceBuilder.Build(World, cx, cy, origin, new MeshBuffer(), new MeshBuffer(), structures, new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), false);
                var near = new List<SewerLampSite>();
                var expected = new Vector3((float)at.X, (float)(tube.FloorAt(lamp.Along) + SewerPlan.LampHeight), (float)at.Y);
                SewerLampSites.Near(expected, (float)tube.Section.HalfWidth + 0.5f, near);
                Assert.AreEqual(1, near.Count, $"road {edge.Id}: its burning lamp {lamp.Along:F0} m along was not told to the director (or twice)");
                Vector3 offAxis = near[0].At - expected;
                Assert.Less(Mathf.Abs(offAxis.y), 0.05f);
                Assert.Greater(new Vector2(offAxis.x, offAxis.z).magnitude, (float)tube.Section.ChannelHalfWidth, "the lamp hangs over the channel, not on a wall");
                // It faces across the tunnel, back toward its middle.
                Assert.Less(Vector3.Dot(near[0].Out, new Vector3(offAxis.x, 0.0f, offAxis.z).normalized), -0.9f);

                // And the same chunk built from far off has no tunnels, and says so.
                CitySurfaceBuilder.Build(World, cx, cy, origin, new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), true);
                near.Clear();
                SewerLampSites.Near(expected, 80.0f, near);
                Assert.IsTrue(near.All(site => PlanWorld.ChunkOf(site.At.x) != cx || PlanWorld.ChunkOf(site.At.z) != cy), "a far chunk kept its lamps");
            }
            finally
            {
                SewerLampSites.Clear();
            }
        }
    }
}
