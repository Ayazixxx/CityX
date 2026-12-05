using System.Collections.Generic;
using CityX.Character;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// A STATION JOINED TO THE BUILDING BESIDE IT (World.StationJoins; docs/LAYERED_CITY_PLAN.md): where a wall runs along a platform a
    /// few metres off, a doorway on the storey nearest the platform's height, a landing, a flight along the wall and a landing the
    /// platform opens onto. Where each stands, that its steps are steps, and that its doorway is one of its building's doors: to the
    /// wall's builder, the windows, the facade and the session.
    /// </summary>
    public sealed class StationJoinTests
    {
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));

        private static Vector2 InStation(StationShape shape, double sign, Vector2 world)
        {
            Vec2 from = new Vec2(world.x, world.y) - shape.Station.P;
            Vec2 way = shape.Station.Along, perp = way.Perp;
            return new Vector2((float)(from.X * way.X + from.Y * way.Y), (float)(sign * (from.X * perp.X + from.Y * perp.Y)));
        }

        private static Vector2 OnWall(BuildingSite site, WindowGrid.Wall wall, float u, float outOf)
        {
            Footbridges.WallFrame(site, wall, out Vector2 start, out Vector2 along, out Vector2 outward, out _);
            Vector2 local = start + along * u + outward * outOf;
            site.LocalToWorld(local.x, local.y, out double x, out double z);
            return new Vector2((float)x, (float)z);
        }

        [Test]
        public void AJoinStandsBetweenItsPlatformAndTheWallWithStepsThatAreSteps()
        {
            // In the tests' city and in the one that is played.
            foreach (PlanWorld plan in new[] { World.Plan, PlanWorld.Create(CitySeed.Default, PlanConfig.For(CityScale.Default)) })
            {
                MonorailNetwork monorail = MonorailPlan.For(plan);
                var joined = new HashSet<int>();
                int joins = 0;
                foreach (StationJoin join in StationJoins.All(plan))
                {
                    joins++;
                    string where = $"station {join.Station}, platform {join.Platform}, building {join.Site}";
                    StationShape shape = monorail.ShapeOf(plan, join.Station);
                    double sign = join.Platform == 0 ? 1.0 : -1.0, half = StationShape.HalfLength;
                    BuildingSite site = plan.Buildings[join.Site];
                    Assert.AreSame(join, StationJoins.For(plan, join.Station, join.Platform), where);
                    Assert.AreSame(join, StationJoins.On(plan, site), where);
                    Assert.IsTrue(joined.Add(join.Site), where + ": a second join to one building");
                    Assert.IsTrue(Footbridges.Eligible(site), where + ": a building that takes no bridge's doorway");

                    // Between the platform's outside and the wall, a few metres apart; all of it beside the platform.
                    Assert.AreEqual(StationJoins.InnerOf(shape), join.Inner, 1e-9, where);
                    Assert.That(join.Outer - join.Inner, Is.InRange(StationJoins.LeastGap, StationJoins.MostGap), where + ": the wall's distance from the platform");
                    Assert.GreaterOrEqual(join.From, -half + StationJoins.FromTheEnds - 1e-6, where + ": it runs past the platform's back end");
                    Assert.LessOrEqual(join.To, half - StationJoins.FromTheEnds + 1e-6, where + ": it runs past the platform's front end");
                    Assert.IsFalse(StationJoins.NearAPost(shape, join.PlatformFrom, join.PlatformTo), where + ": the platform opens onto it where a post or a pier stands");
                    Assert.AreEqual(StationJoins.Landing, join.DoorTo - join.DoorFrom, 1e-6, where);
                    Assert.AreEqual(StationJoins.Landing, join.PlatformTo - join.PlatformFrom, 1e-6, where);

                    // The storey's floor and the platform's, and steps between them that a body takes.
                    float storey = BuildingInterior.StoreyHeight(site.Params.Height);
                    Assert.AreEqual(site.BaseHeight + join.Floor * storey, join.FloorY, 1e-3, where + ": the doorway is not at its storey's floor");
                    Assert.That(join.Floor, Is.InRange(Footbridges.LowestFloor, BuildingInterior.FloorCountFor(site.Params.Height) - 1), where);
                    Assert.AreEqual(shape.PlatformTop, join.PlatformY, 1e-9, where);
                    double rise = System.Math.Abs(join.FloorY - join.PlatformY);
                    Assert.LessOrEqual(rise, StationJoins.MostRise, where);
                    Assert.LessOrEqual(rise, storey * 0.5 + 0.01, where + ": a nearer storey was passed over");
                    if (join.Risers == 0)
                    {
                        Assert.Less(rise, StationJoins.Level, where + ": no steps between two levels");
                        Assert.AreEqual(join.DoorFrom, join.PlatformFrom, 1e-9, where);
                    }
                    else
                    {
                        Assert.LessOrEqual(rise / join.Risers, StationJoins.MaxRiser + 1e-6, where + ": a step higher than a step");
                        Assert.Greater(rise / join.Risers, 0.08, where + ": steps too low to be steps");
                        Assert.AreEqual(join.Risers * StationJoins.Tread, System.Math.Abs(join.FlightTo - join.FlightFrom), 1e-6, where + ": the flight's run is not its steps'");
                        Assert.IsTrue(join.DoorTo <= join.PlatformFrom + 1e-9 || join.PlatformTo <= join.DoorFrom + 1e-9, where + ": the two landings overlap");
                    }

                    // The doorway is in the wall, at the middle of the door's landing, in the middle of its window column.
                    Footbridges.WallFrame(site, join.Wall, out _, out _, out _, out float length);
                    CellLayout columns = WindowPlan.For(site).ColumnsFor(length);
                    Assert.That(join.Column, Is.InRange(Footbridges.CornerColumns, columns.Count - 1 - Footbridges.CornerColumns), where);
                    Assert.AreEqual((join.Column + 0.5f) * columns.Size, join.U, 1e-3f, where);
                    Vector2 door = InStation(shape, sign, OnWall(site, join.Wall, join.U, 0.0f));
                    Assert.AreEqual((join.DoorFrom + join.DoorTo) * 0.5, door.x, 0.02, where + ": the doorway is not at the middle of its landing");
                    Assert.AreEqual(join.Outer, door.y, 0.13, where + ": the wall is not where the join ends");
                    Assert.Greater(InStation(shape, sign, OnWall(site, join.Wall, join.U, -1.0f)).y, door.y, where + ": the wall faces away from the platform");
                    Assert.That(InStation(shape, sign, OnWall(site, join.Wall, join.WallFrom, 0.0f)).x, Is.InRange(join.From - 0.02, join.To + 0.02), where);
                    Assert.That(InStation(shape, sign, OnWall(site, join.Wall, join.WallTo, 0.0f)).x, Is.InRange(join.From - 0.02, join.To + 0.02), where);
                    Assert.AreEqual(join.To - join.From, join.WallTo - join.WallFrom, 0.02, where);

                    // Nothing else stands in it, and the wall is this building's all along it.
                    for (double along = join.From; along <= join.To; along += 0.5)
                    {
                        Vec2 inAir = shape.At(along, sign * (join.Inner + join.Outer) * 0.5), inWall = shape.At(along, sign * (join.Outer + 0.3));
                        Assert.Less(plan.BuildingAt(inAir.X, inAir.Y), 0, where + $": a building in the join, {along:F1} m along the station");
                        Assert.AreEqual(join.Site, plan.BuildingAt(inWall.X, inWall.Y), where + $": another wall behind it, {along:F1} m along the station");
                    }
                }
                Debug.Log($"CityX station joins: {joins} of {monorail.Stations.Count * 2} platforms");
                Assert.Greater(joins, 0, "no station of this city is joined to a building");
            }
        }

        [Test]
        public void AJoinsDoorwayIsOneOfItsBuildingsDoors()
        {
            CityWorld was = CurrentWorld.Instance;
            CurrentWorld.Instance = World;
            try
            {
                int joins = 0;
                var doors = new List<BalconyDoor>();
                var clearings = new List<FacadeClearing>();
                foreach (StationJoin join in StationJoins.All(World.Plan))
                {
                    joins++;
                    string where = $"station {join.Station}, platform {join.Platform}, building {join.Site}";
                    BuildingSite site = World.Building(join.Site);
                    WindowPlan plan = WindowPlan.For(World, site);
                    Footbridges.WallFrame(site, join.Wall, out _, out _, out _, out float length);
                    CellLayout columns = plan.ColumnsFor(length);
                    int row = join.Floor * BuildingInterior.StoreyHeightRows;

                    // Its doors, as the wall's builder and a hand at the door ask for them.
                    doors.Clear();
                    Footbridges.DoorsOf(World, site, plan, doors);
                    int found = BalconyDoors.Find(doors, StationJoins.DoorUnit, row);
                    Assert.GreaterOrEqual(found, 0, where + ": the join's doorway is not among its building's doors");
                    BalconyDoor door = doors[found];
                    Assert.AreEqual(join.Wall, door.Wall, where);
                    Assert.AreEqual(join.Column, door.Column, where);
                    Assert.IsTrue(door.Opens, where + ": the door is locked");
                    Assert.AreEqual(join.U - length * 0.5f, (door.U0 + door.U1) * 0.5f, 1e-3f, where + ": the door is not at the middle of the join's landing");
                    Assert.GreaterOrEqual(door.U1 - door.U0, BalconyDoors.MinSingleWidth, where);
                    Assert.AreEqual(join.FloorY - site.BaseHeight, door.Y0, 1e-2, where + ": the door's sill is not at the landing");

                    // No window in its cell, and nothing hung on the wall where the join stands.
                    Assert.IsTrue(GlassDamage.IsDoorCell(site, join.Wall, columns, join.Column, row), where + ": a window in the doorway");
                    Assert.IsFalse(GlassDamage.IsDoorCell(site, join.Wall, columns, join.Column, row + BuildingInterior.StoreyHeightRows), where + ": the storey above lost its window");
                    clearings.Clear();
                    Footbridges.ClearingsOn(site, join.Wall, clearings, 0.0f);
                    bool cleared = false;
                    foreach (FacadeClearing c in clearings)
                    {
                        cleared |= c.U0 <= door.U0 && c.U1 >= door.U1 && c.Y0 <= door.Y0 && c.Y1 >= door.Y1 - 0.01f
                            && c.U0 <= join.WallFrom - length * 0.5f + 0.01f && c.U1 >= join.WallTo - length * 0.5f - 0.01f;
                    }
                    Assert.IsTrue(cleared, where + ": the facade is not kept clear where the join stands");

                    // No footbridge of the building lands on that stretch of the wall.
                    foreach (Footbridge bridge in Footbridges.For(World, site))
                    {
                        bridge.EndOn(site.Id, out WindowGrid.Wall wall, out _, out _, out float u);
                        Assert.IsFalse(wall == join.Wall && u > join.WallFrom - 1.5f && u < join.WallTo + 1.5f, where + ": a footbridge lands where the join stands");
                    }

                    // Over the wire: a door that exists, like a flat's balcony door.
                    var scratch = new List<BalconyDoor>();
                    Assert.IsTrue(BalconyDoorsNetwork.Acceptable(new BalconyDoorMessage { Building = site.Id, Unit = StationJoins.DoorUnit, Row = row, Open = true }, scratch),
                        where + ": the server refuses the join's door");
                    Assert.IsFalse(BalconyDoorsNetwork.Acceptable(new BalconyDoorMessage { Building = site.Id, Unit = StationJoins.DoorUnit, Row = row + 2, Open = true }, scratch),
                        where + ": a door on a storey the join has none on");
                }
                Assert.Greater(joins, 0, "setup: no join in the tests' city");
            }
            finally
            {
                CurrentWorld.Instance = was;
            }
        }
    }
}
