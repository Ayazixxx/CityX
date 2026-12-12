using System.Collections.Generic;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The service side of a building (World/Buildings/WallFixtures): pipes, ducts, lamps and meter cabinets on the walls that face an alley, a yard or
    /// a court. Never on the door's wall or a street front, never across glass, never where a body's head goes, and really in the mesh.
    /// </summary>
    public sealed class WallFixtureTests
    {
        private const int Seed = CitySeed.Default;

        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(Seed));

        private static IEnumerable<BuildingSite> Near()
        {
            foreach (BuildingSite site in TestSites.NearSpawn(World, 14))
            {
                if (WallFixtures.Eligible(site, WindowPlan.For(World, site))) yield return site;
            }
        }

        [Test]
        public void ServiceWallsCarryPipesDuctsLampsAndMeters()
        {
            var kinds = new Dictionary<WallFixtureKind, int>();
            int buildings = 0, dressed = 0, lit = 0, dead = 0;
            foreach (BuildingSite site in Near())
            {
                buildings++;
                List<WallFixture> fixtures = WallFixtures.For(World, site);
                if (fixtures.Count > 0) dressed++;
                foreach (WallFixture f in fixtures)
                {
                    kinds.TryGetValue(f.Kind, out int n);
                    kinds[f.Kind] = n + 1;
                    if (f.Kind == WallFixtureKind.Lamp)
                    {
                        if (f.Lit) lit++;
                        else dead++;
                    }
                }
            }
            TestContext.WriteLine($"{buildings} buildings near the spawn, {dressed} with a service side: {string.Join(", ", kinds)}; lamps {lit} lit, {dead} dead");
            Assert.Greater(dressed, buildings / 4, "few buildings have anything on their back walls");
            foreach (WallFixtureKind kind in System.Enum.GetValues(typeof(WallFixtureKind)))
            {
                Assert.IsTrue(kinds.ContainsKey(kind), $"no {kind} on any wall near the spawn");
            }
            Assert.Greater(lit, dead, "most lamps have power");
            Assert.Greater(dead, 0, "every lamp has power: a city that was once alive has dead ones");
        }

        [Test]
        public void NothingHangsOnTheDoorsWallAStreetFrontOrANeighboursWall()
        {
            PlanWorld plan = World.Plan;
            int seen = 0;
            foreach (BuildingSite site in Near())
            {
                foreach (WallFixture f in WallFixtures.For(World, site))
                {
                    seen++;
                    Assert.AreNotEqual(WindowGrid.Wall.North, f.Wall, $"building {site.Id}: a {f.Kind} on the door's wall");
                    Assert.IsTrue(WallFixtures.IsServiceWall(plan, site, f.Wall), $"building {site.Id}: a {f.Kind} on a wall that faces a street");
                    PlanBlock block = plan.Data.Blocks[plan.Data.Lots[plan.LotOfBuilding[site.Id]].BlockIndex];
                    Vec2 before = WallFixtures.WorldAt(site, f.Wall, f.U, 1.0);
                    Assert.IsTrue(PlanMath.PointInPolygon(before, block.Outer), $"building {site.Id}: a {f.Kind} over the pavement");
                    int there = plan.BuildingAt(before.X, before.Y, 0.3);
                    Assert.IsTrue(there < 0 || there == site.Id, $"building {site.Id}: a {f.Kind} in the gap against building {there}");
                    Assert.AreEqual(0.0f, site.ContactTopCentred(f.Wall, f.U - 0.3f, f.U + 0.3f), $"building {site.Id}: a {f.Kind} where another block of it stands");
                }
            }
            Assert.Greater(seen, 100, "need a real sample");
        }

        [Test]
        public void EveryFixtureStandsOnAPierAndClearOfABodysHead()
        {
            int seen = 0;
            foreach (BuildingSite site in Near())
            {
                WindowPlan windows = WindowPlan.For(World, site);
                foreach (WallFixture f in WallFixtures.For(World, site))
                {
                    seen++;
                    float half = WallFixtures.HalfOf(site, f.Wall);
                    CellLayout columns = windows.ColumnsFor(half * 2.0f);
                    float cells = (f.U + half) / columns.Size;
                    Assert.AreEqual(Mathf.Round(cells), cells, 0.001f, $"building {site.Id}: a {f.Kind} not on the line between two window columns");
                    Assert.That(Mathf.RoundToInt(cells), Is.InRange(1, columns.Count - 1), $"building {site.Id}: a {f.Kind} on the wall's corner");
                    float pier = columns.Size * CellLayout.WindowMarginRatio * 2.0f;
                    float width = f.Kind == WallFixtureKind.Duct ? WallFixtures.DuctWidth : f.Kind == WallFixtureKind.MeterBox ? WallFixtures.MeterWidth
                        : f.Kind == WallFixtureKind.Lamp ? WallFixtures.LampWidth : WallFixtures.PipeWidth;
                    Assert.LessOrEqual(width, pier + 0.001f, $"building {site.Id}: a {f.Kind} {width:F2} m wide on a pier of {pier:F2} m: it crosses the glass");
                    // The ground it is counted from is the ground outside the wall there, never far over the floor inside.
                    Assert.Less(f.Ground, site.BaseHeight + 1.0f, $"building {site.Id}: a {f.Kind} counted from ground {f.Ground - site.BaseHeight:F1} m over the floor");
                }
            }
            Assert.Greater(seen, 100, "need a real sample");
            // What a body walks under: 2.6 m and its capsule's skin (the awnings' rule).
            Assert.GreaterOrEqual(WallFixtures.LampHeight - WallFixtures.LampTall * 0.5f, 2.8f, "a lamp at head height");
            Assert.GreaterOrEqual(WallFixtures.DuctBottom, 2.8f, "a duct at head height");
        }

        [Test]
        public void TheFixturesAreInTheMeshAndALitLampIsInTheLitGlass()
        {
            int lamps = 0, ducts = 0, pipes = 0;
            foreach (BuildingSite site in Near())
            {
                List<WallFixture> fixtures = WallFixtures.For(World, site);
                if (fixtures.Count == 0) continue;
                var structures = new MeshBuffer();
                var lit = new MeshBuffer();
                var origin = new Vector3(site.OwnerChunkX * CityLayout.ChunkSize, 0, site.OwnerChunkY * CityLayout.ChunkSize);
                CityMeshBuilder.BuildSite(World, site, origin, structures, new MeshBuffer(), lit, new MeshBuffer(), new MeshBuffer(), null, null, new MeshBuffer(), false);
                foreach (WallFixture f in fixtures)
                {
                    float y = f.Kind == WallFixtureKind.Lamp ? WallFixtures.WalkedFrom(site, f) + WallFixtures.LampHeight
                        : f.Kind == WallFixtureKind.Duct ? WallFixtures.WalkedFrom(site, f) + WallFixtures.DuctBottom + 1.0f
                        : f.Kind == WallFixtureKind.MeterBox ? f.Ground + WallFixtures.MeterBottom + 0.3f : f.Ground + 1.5f;
                    // Something of it stands off the wall there: a vertex within its width of its place, between 3 and 40 cm out.
                    bool PartOf(MeshBuffer buffer, float tall)
                    {
                        for (int i = 0; i < buffer.Vertices.Count; i++)
                        {
                            Vector3 v = buffer.Vertices[i] + origin;
                            if (Mathf.Abs(v.y - y) > tall) continue;
                            site.WorldToLocal(v.x, v.z, out double lx, out double lz);
                            double along = f.Wall == WindowGrid.Wall.South ? lx : lz;
                            double off = f.Wall == WindowGrid.Wall.South ? -lz - site.Params.Depth * 0.5
                                : f.Wall == WindowGrid.Wall.East ? lx - site.Params.Width * 0.5 : -lx - site.Params.Width * 0.5;
                            if (System.Math.Abs(along - f.U) < 0.3 && off > 0.03 && off < 0.45) return true;
                        }
                        return false;
                    }
                    bool power = PowerGrid.IsOn(site);
                    switch (f.Kind)
                    {
                        case WallFixtureKind.Lamp:
                            lamps++;
                            Assert.AreEqual(f.Lit && power, PartOf(lit, 0.15f), $"building {site.Id}: a lamp {(f.Lit && power ? "with power is not" : "without power is")} in the lit glass");
                            Assert.IsTrue(PartOf(structures, 0.3f), $"building {site.Id}: a lamp has no body");
                            break;
                        case WallFixtureKind.Duct:
                            // (A duct too short to be one is left out: under a low cornice.)
                            if (PartOf(structures, 1.0f)) ducts++;
                            break;
                        case WallFixtureKind.Downpipe:
                            if (PartOf(structures, 1.4f)) pipes++;
                            break;
                        default:
                            Assert.IsTrue(PartOf(structures, 0.5f), $"building {site.Id}: a {f.Kind} is not in the mesh");
                            break;
                    }
                }
                if (lamps > 60 && pipes > 30) break;
            }
            Assert.Greater(lamps, 20, "need a real sample of lamps");
            Assert.Greater(pipes, 10, "no pipe in the mesh");
            Assert.Greater(ducts, 0, "no duct in the mesh");
        }

        [Test]
        public void AChunkTellsTheNightsLightsOfItsLampsWithPowerAndTheDistantVersionOfNone()
        {
            // The chunk near the spawn whose buildings have the most lit lamps: built, it has told WallLampSites of each (for the real light
            // WallLampDirector lends the nearest at night); built as the distant version, which hangs no lamps, it has taken them back.
            var perChunk = new Dictionary<(int, int), int>();
            foreach (BuildingSite site in Near())
            {
                if (!PowerGrid.IsOn(site)) continue;
                int lit = WallFixtures.For(World, site).FindAll(f => f.Kind == WallFixtureKind.Lamp && f.Lit).Count;
                perChunk.TryGetValue((site.OwnerChunkX, site.OwnerChunkY), out int n);
                perChunk[(site.OwnerChunkX, site.OwnerChunkY)] = n + lit;
            }
            (int x, int y) best = default;
            int most = 0;
            foreach (KeyValuePair<(int, int), int> pair in perChunk)
            {
                if (pair.Value > most)
                {
                    most = pair.Value;
                    best = pair.Key;
                }
            }
            Assert.Greater(most, 2, "no chunk near the spawn has lit lamps");
            var origin = new Vector3(best.x * CityLayout.ChunkSize, 0, best.y * CityLayout.ChunkSize);
            var middle = origin + new Vector3(CityLayout.ChunkSize * 0.5f, 20.0f, CityLayout.ChunkSize * 0.5f);
            try
            {
                WallLampSites.Clear();
                CityMeshBuilder.BuildChunk(World, best.x, best.y, origin, new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), new MeshBuffer());
                var told = new List<WallLampSite>();
                WallLampSites.Near(middle, 400.0f, told);
                Assert.AreEqual(most, told.Count, "the lamps the night's lights are told of are not the chunk's lamps with power");
                foreach (WallLampSite lamp in told)
                {
                    Assert.AreEqual(1.0f, lamp.Outward.magnitude, 0.01f, "a lamp's wall faces no way");
                    Assert.AreEqual(0.0f, lamp.Outward.y, 1e-4f);
                    // It hangs outside its building, not in it: a step out from it is further from every building than it is.
                    Assert.Less(World.Plan.BuildingAt(lamp.At.x + lamp.Outward.x, lamp.At.z + lamp.Outward.z), 0, "a lamp's light is told of inside a building");
                }
                CityMeshBuilder.BuildChunk(World, best.x, best.y, origin, new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), far: true);
                told.Clear();
                WallLampSites.Near(middle, 400.0f, told);
                Assert.IsEmpty(told, "the distant version of a chunk, which hangs no lamps, keeps their lights");
            }
            finally
            {
                WallLampSites.Clear();
            }
        }

        [Test]
        public void ABuildingsFixturesAreTheSameEachTime()
        {
            int compared = 0;
            foreach (BuildingSite site in Near())
            {
                List<WallFixture> a = WallFixtures.For(World, site), b = WallFixtures.For(new CityWorld(World.Plan), site);
                Assert.AreEqual(a.Count, b.Count);
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.AreEqual(a[i].Kind, b[i].Kind);
                    Assert.AreEqual(a[i].Wall, b[i].Wall);
                    Assert.AreEqual(a[i].U, b[i].U);
                    Assert.AreEqual(a[i].Lit, b[i].Lit);
                }
                if (++compared >= 60) break;
            }
        }
    }
}
