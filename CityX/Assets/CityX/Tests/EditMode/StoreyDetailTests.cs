using System.Collections.Generic;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// A building with a floor plan as the game builds it (docs/BUILDING_TYPES.md, step 3): its stairs, its storeys and whatever asks about
    /// them follow the plan; its rooms' walls are built storey by storey for a viewer who is near (StoreyDetailRules, CityMeshBuilder.BuildStorey);
    /// its balconies and their doors are its flats'; and enemies indoors stand in its corridors.
    /// </summary>
    public sealed class StoreyDetailTests
    {
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));

        private static IEnumerable<BuildingSite> Planned(int stride = 1)
        {
            int seen = 0;
            for (int id = 0; id < World.BuildingCount; id++)
            {
                BuildingSite site = World.Building(id);
                if (site.Exists && InteriorPlan.For(site) != null && seen++ % stride == 0)
                {
                    yield return site;
                }
            }
        }

        [Test]
        public void ItsStairsAndItsStoreysAreThePlans()
        {
            int tried = 0;
            foreach (BuildingSite site in Planned(9))
            {
                tried++;
                InteriorPlan plan = InteriorPlan.For(site);
                Assert.AreSame(plan.Stairs, BuildingStairs.PlanFor(site), $"building {site.Id}: other stairs than its plan's");
                Assert.AreEqual(plan.FloorCount, BuildingInterior.FloorCountFor(site), $"building {site.Id}");
                Assert.AreEqual(plan.FloorCount, MobHabitats.Floors(site), $"building {site.Id}");
                Assert.IsNull(HomeRoom.Of(site, 1), $"building {site.Id}: a corner room in a building laid out in flats");
                // The only lights the building as a whole plans are its stairwell's: one for every storey with a flight.
                int flights = 0;
                foreach (StairPlan flight in plan.Stairs.Floors)
                {
                    flights += flight != null ? 1 : 0;
                }
                Assert.AreEqual(flights, RoomLighting.PlansFor(site).Count, $"building {site.Id}: its lights");
            }
            Assert.Greater(tried, 100);
        }

        [Test]
        public void AStoreyIsBuiltForAViewerLevelWithItAndNear()
        {
            BuildingSite site = default;
            InteriorPlan plan = null;
            foreach (BuildingSite candidate in Planned())
            {
                if (InteriorPlan.For(candidate).FloorCount >= 8)
                {
                    site = candidate;
                    plan = InteriorPlan.For(candidate);
                    break;
                }
            }
            Assert.IsNotNull(plan, "no planned building of eight storeys");
            Vector3 At(double localX, double localZ, float storeys)
            {
                site.LocalToWorld(localX, localZ, out double x, out double z);
                return new Vector3((float)x, site.BaseHeight + storeys * plan.Storey, (float)z);
            }

            Assert.IsTrue(StoreyDetailRules.Storeys(site, plan, At(0.0, 0.0, 4.4f), false, out int first, out int last));
            Assert.AreEqual(3, first);
            Assert.AreEqual(5, last);
            // In the street outside: the ground floor and the one over it.
            Assert.IsTrue(StoreyDetailRules.Storeys(site, plan, At(0.0, site.Params.Depth * 0.5 + 10.0, 0.3f), false, out first, out last));
            Assert.AreEqual(0, first);
            Assert.AreEqual(1, last);
            // Over the roof: the top floor and the one under it.
            Assert.IsTrue(StoreyDetailRules.Storeys(site, plan, At(0.0, 0.0, plan.FloorCount + 3.0f), false, out first, out last));
            Assert.AreEqual(plan.FloorCount - 2, first);
            Assert.AreEqual(plan.FloorCount - 1, last);

            // Too far to build, near enough to keep what is built; then too far for that.
            float between = (StoreyDetailRules.BuildWithin + StoreyDetailRules.DropBeyond) * 0.5f;
            Vector3 edge = At(0.0, site.Params.Depth * 0.5 + between, 4.4f);
            Assert.That(StoreyDetailRules.Outside(site, edge.x, edge.z), Is.EqualTo(between).Within(0.01f));
            Assert.IsFalse(StoreyDetailRules.Storeys(site, plan, edge, false, out _, out _));
            Assert.IsTrue(StoreyDetailRules.Storeys(site, plan, edge, true, out first, out last));
            Assert.AreEqual(2, first);
            Assert.AreEqual(6, last);
            Assert.IsFalse(StoreyDetailRules.Storeys(site, plan, At(0.0, site.Params.Depth * 0.5 + StoreyDetailRules.DropBeyond + 1.0, 4.4f), true, out _, out _));
            Assert.AreEqual(0.0f, StoreyDetailRules.Outside(site, At(1.0, -1.0, 0.0f).x, At(1.0, -1.0, 0.0f).z));
        }

        [Test]
        public void AStoreysWallsStandBetweenItsFloorAndItsCeilingInsideTheBuilding()
        {
            var buffer = new MeshBuffer();
            int tried = 0;
            foreach (BuildingSite site in Planned(40))
            {
                InteriorPlan plan = InteriorPlan.For(site);
                foreach (int floor in new[] { 0, plan.FloorCount / 2, plan.FloorCount - 1 })
                {
                    tried++;
                    FloorPlan rooms = plan.Floor(floor);
                    buffer.Clear();
                    CityMeshBuilder.BuildStorey(site, floor, buffer);
                    // A box for every wall and one with an underside over every doorway; then every room's light: its fittings (a cord to
                    // those that hang) and its switch's plate and rocker. (A building with a lift leaves the shaft's walls to the chunk
                    // and has a ladder up it: LiftTests.)
                    bool lift = LiftPlan.For(site) != null;
                    int triangles = rooms.Walls.Count * 10 + rooms.Doors.Count * 12;
                    triangles += RoomDoors.Of(site, floor).Count * 36;   // a door: its leaf and a handle on each face
                    foreach (RoomLightPlan lights in RoomLighting.PlansFor(site, floor))
                    {
                        foreach (Fixture fitting in lights.Fixtures)
                        {
                            triangles += fitting.HasCord ? 22 : 12;
                        }
                        triangles += 24;
                    }
                    if (!lift)
                    {
                        Assert.AreEqual(triangles * 3, buffer.Triangles.Count, $"building {site.Id}, storey {floor}");
                    }
                    Assert.Greater(buffer.Triangles.Count, 0, $"building {site.Id}, storey {floor}: nothing built");
                    float floorY = site.BaseHeight + floor * plan.Storey;
                    float ceilingY = site.BaseHeight + BuildingInterior.FloorTop(floor, plan.FloorCount, site.Params.Height, plan.Storey) - BuildingInterior.SlabThickness;
                    float halfX = site.Params.Width * 0.5f, halfZ = site.Params.Depth * 0.5f;
                    foreach (Vector3 vertex in buffer.Vertices)
                    {
                        Assert.GreaterOrEqual(vertex.y, floorY - 0.001f, $"building {site.Id}, storey {floor}: a wall under its floor");
                        Assert.LessOrEqual(vertex.y, (lift ? Mathf.Max(ceilingY, floorY + plan.Storey + 0.02f) : ceilingY) + 0.001f, $"building {site.Id}, storey {floor}: a wall through its ceiling");
                        Assert.LessOrEqual(Mathf.Abs(vertex.x), halfX - BuildingInterior.WallThickness + FloorPlan.WallThickness, $"building {site.Id}: a wall outside it");
                        Assert.LessOrEqual(Mathf.Abs(vertex.z), halfZ - BuildingInterior.WallThickness + FloorPlan.WallThickness, $"building {site.Id}: a wall outside it");
                    }
                }
            }
            Assert.Greater(tried, 30);
            buffer.Clear();
            CityMeshBuilder.BuildStorey(default, 0, buffer);
            Assert.IsTrue(buffer.IsEmpty, "walls for no building");
        }

        [Test]
        public void ABalconyIsOneFlatsAndItsDoorOpensOffItsLivingRoomOrABedroom()
        {
            var doors = new List<BalconyDoor>();
            int blocks = 0, counted = 0;
            foreach (BuildingSite site in Planned())
            {
                WindowPlan windows = WindowPlan.For(site);
                ApartmentFront front = ApartmentFront.For(site, windows);
                if (!front.Balconies)
                {
                    continue;
                }
                blocks++;
                InteriorPlan plan = InteriorPlan.For(site);
                BalconyDoors.For(site, windows, doors);
                float hz = site.Params.Depth * 0.5f - BuildingInterior.WallThickness;
                foreach (BalconyDoor door in doors)
                {
                    counted++;
                    Assert.IsTrue(door.Opens, $"building {site.Id}: a balcony door that does not open");
                    Assert.AreEqual(0, door.Row % BuildingInterior.StoreyHeightRows, $"building {site.Id}: a balcony door between two floors");
                    FloorPlan floor = plan.Floor(door.Row / BuildingInterior.StoreyHeightRows);
                    BalconyUnit unit = floor.Balconies[door.Unit];
                    Assert.GreaterOrEqual(door.U0, unit.DoorFrom - 0.01f, $"building {site.Id}: a balcony door outside its room's stretch of wall");
                    Assert.LessOrEqual(door.U1, unit.DoorTo + 0.01f, $"building {site.Id}: a balcony door outside its room's stretch of wall");
                    int behind = floor.RoomAt(new Vector2((door.U0 + door.U1) * 0.5f, -hz + 0.6f));
                    Assert.GreaterOrEqual(behind, 0, $"building {site.Id}: nothing behind a balcony door");
                    RoomType type = floor.Rooms[behind].Type;
                    Assert.IsTrue(type == RoomType.LivingRoom || type == RoomType.Bedroom || type == RoomType.Kitchen, $"building {site.Id}: a balcony door into a {type}");
                    Assert.AreEqual(unit.Flat, floor.Rooms[behind].Flat, $"building {site.Id}: a balcony door into another flat");
                    Assert.IsTrue(BalconyDoors.IsDoorCell(site, windows, door.Column, door.Row), $"building {site.Id}: its door's window cell is still a window");
                }

                // The band on a floor's row: a stretch for every flat's balcony, none anywhere else.
                CellLayout columns = windows.ColumnsFor(site.Params.Width);
                var edges = new float[ApartmentFront.MaxRowEdges(site, columns)];
                var balcony = new bool[edges.Length];
                int row = BuildingInterior.StoreyHeightRows;
                int n = front.RowEdges(site, -site.Params.Width * 0.5f, columns, row, edges, balcony);
                int stretches = 0;
                for (int k = 0; k + 1 < n; k++)
                {
                    Assert.Less(edges[k], edges[k + 1], $"building {site.Id}: the band's edges are out of order");
                    stretches += balcony[k] ? 1 : 0;
                }
                Assert.LessOrEqual(stretches, plan.Floor(1).Balconies.Count, $"building {site.Id}: more balconies than flats along the back wall");
            }
            Assert.Greater(blocks, 20, "hardly a planned block with balconies to try");
            Assert.Greater(counted, 200);
        }

        [Test]
        public void EnemiesIndoorsStandInItsCorridors()
        {
            int tried = 0;
            foreach (BuildingSite site in Planned(25))
            {
                if (!MobHabitats.Holds(site))
                {
                    continue;
                }
                InteriorPlan plan = InteriorPlan.For(site);
                for (int i = 0; i < 12; i++)
                {
                    float across = (i * 0.37f + 0.05f) % 1.0f, along = (i * 0.61f + 0.11f) % 1.0f;
                    if (!MobHabitats.TryIndoorSpot(World.Plan, site, across, along, out double x, out double z))
                    {
                        continue;
                    }
                    tried++;
                    site.WorldToLocal(x, z, out double localX, out double localZ);
                    var at = new Vector2((float)localX, (float)localZ);
                    foreach (FloorPlan floor in new[] { plan.Ground, plan.Typical, plan.Top })
                    {
                        int room = floor.RoomAt(at);
                        Assert.GreaterOrEqual(room, 0, $"building {site.Id}: an indoor spot in no room");
                        Assert.AreEqual(RoomType.Corridor, floor.Rooms[room].Type, $"building {site.Id}: an indoor spot not in a corridor");
                    }
                }
            }
            Assert.Greater(tried, 100);
        }
    }
}
