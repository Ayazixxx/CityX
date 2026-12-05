using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// THE MONORAIL THROUGH THE BUILDINGS WE HAVE (World.MonorailTunnels, MonorailLine.Inside; docs/LAYERED_CITY_PLAN.md; the owner,
    /// 2026-12-05: "i want to make it go through the buildings we have"). In the city that is played: where the line keeps no strip,
    /// everything built on its way has it through a tunnel that holds the cars, or stands under the beams; a tunnel is whole storeys
    /// of a block that has a storey under it and one over it, clear of the block's stair and lift; its mouths are openings of the two
    /// walls it goes through; and the storeys it takes are laid out round it.
    /// </summary>
    public sealed class MonorailTunnelTests
    {
        /// <summary>A car's roof over the top of its beam, metres (MonorailCarKit's, which View has).</summary>
        private const double CarRoof = 5.05;

        private static PlanWorld _plan;
        private static PlanWorld Plan => _plan ?? (_plan = PlanWorld.Create(CitySeed.Default, PlanConfig.For(CityScale.Default)));

        private static IEnumerable<BuildingSite> Tunnelled()
        {
            foreach (BuildingSite site in Plan.Buildings)
            {
                if (site.Tunnel.Has)
                {
                    yield return site;
                }
            }
        }

        [Test]
        public void WhereTheLineKeepsNoStripWhatIsBuiltOnItsWayHasItThroughATunnelOrStandsUnderIt()
        {
            MonorailNetwork monorail = MonorailPlan.For(Plan);
            MonorailLine line = monorail.Lines[0];
            Assert.IsNotNull(line.Inside, "the game's line goes through no building");
            double inside = 0.0;
            var through = new HashSet<int>();
            var under = new HashSet<int>();
            for (double s = 0.0; s <= line.Length; s += 1.0)
            {
                if (!line.IsInside(s))
                {
                    continue;
                }
                inside += 1.0;
                line.At(s, out Vec2 p, out Vec2 along, out double top);
                double reach = line.Out(s) + MonorailNetwork.CarHalf;
                // Across the cars' width and up their height: every block met there holds all of them in its tunnel, or its roof is under the beams.
                foreach (double across in new[] { -reach, 0.0, reach })
                {
                    Vec2 q = p + along.Perp * across;
                    foreach (double over in new[] { -MonorailNetwork.BeamDepth + 0.05, 1.0, 3.0, CarRoof })
                    {
                        int id = Plan.BuildingAtHeight(q.X, top + over, q.Y);
                        if (id < 0)
                        {
                            continue;
                        }
                        BuildingSite site = Plan.Buildings[id];
                        string where = $"{s:F0} m along, {across:F1} m across, {over:F1} m over the beams' top: building {id}";
                        Assert.IsTrue(site.Tunnel.Has, where + $" ({site.Params.Width:F0} x {site.Params.Depth:F0} x {site.Params.Height:F0}, "
                            + $"its floor at {site.BaseHeight:F1}, the beams' top at {top:F1}) stands in the line's way with no tunnel through it");
                        BuildingTunnel tunnel = MonorailTunnels.Of(site);
                        site.WorldToLocal(q.X, q.Y, out double lx, out double lz);
                        double side = tunnel.AlongX ? lz : lx;
                        Assert.That(side, Is.InRange(tunnel.From - 0.01, tunnel.To + 0.01), where + ": the cars' side is outside its tunnel");
                        Assert.GreaterOrEqual(top + over - site.BaseHeight, tunnel.FloorY - MonorailNetwork.BeamsInTheFloor - 0.01, where + ": the beams are under its tunnel's floor");
                        Assert.LessOrEqual(top + over - site.BaseHeight, tunnel.CeilingY - BuildingInterior.SlabThickness, where + ": the cars' roof is in its tunnel's ceiling");
                        through.Add(id);
                    }
                    int below = Plan.BuildingAt(q.X, q.Y);
                    if (below >= 0 && !Plan.Buildings[below].Tunnel.Has && !through.Contains(below))
                    {
                        BuildingSite low = Plan.Buildings[below];
                        if (low.Top < top - MonorailNetwork.BeamDepth)
                        {
                            under.Add(below);
                        }
                    }
                }
            }
            Debug.Log($"CityX monorail through the buildings: {inside:F0} m of {line.Length:F0} m, through {through.Count} buildings, over {under.Count}");
            Assert.Greater(through.Count, 2, "the line goes through hardly a building");
        }

        [Test]
        public void ATunnelIsWholeStoreysOfABlockWithOneUnderItAndOneOverItClearOfItsStairAndItsLift()
        {
            int tunnels = 0;
            foreach (BuildingSite site in Tunnelled())
            {
                tunnels++;
                string where = $"building {site.Id} ({site.Params.Width:F0} x {site.Params.Depth:F0} x {site.Params.Height:F0})";
                BuildingTunnel tunnel = MonorailTunnels.Of(site);
                float halfX = site.Params.Width * 0.5f, halfZ = site.Params.Depth * 0.5f, half = tunnel.AlongX ? halfZ : halfX;
                int storeys = InteriorPlan.StoreysIn(site.Params.Height);
                Assert.IsFalse(site.Shell || site.Sides >= 3 || site.Params.IsSpecial || site.IsOpenGround, where + ": not a block a tunnel is cut through");
                Assert.GreaterOrEqual(tunnel.FirstStorey, 1, where + ": the tunnel takes its ground floor");
                Assert.Less(tunnel.LastStorey, storeys - 1, where + ": no storey over the tunnel");
                Assert.GreaterOrEqual(tunnel.LastStorey, tunnel.FirstStorey, where);
                Assert.GreaterOrEqual(tunnel.From, -half - 0.01f, where + ": the tunnel's side is outside the block");
                Assert.LessOrEqual(tunnel.To, half + 0.01f, where + ": the tunnel's side is outside the block");
                Assert.Greater(tunnel.To - tunnel.From, 2.0f * (float)MonorailNetwork.CarHalf, where + ": narrower than a car");
                Assert.Greater(tunnel.CeilingY - tunnel.FloorY, (float)(MonorailNetwork.BeamDepth + CarRoof), where + ": lower than a car on its beam");

                // Its stair and its lift: where every storey has them, and where the floors are holed for them.
                Rect band = tunnel.Band(halfX, halfZ);
                InteriorPlan interior = InteriorPlan.For(site);
                if (interior != null)
                {
                    Assert.IsFalse(interior.TunnelInTheCore, where + ": the tunnel goes through its stairwell or its lift shaft");
                    Assert.AreEqual(tunnel.FirstStorey, interior.TunnelFirst, where);
                    Assert.AreEqual(tunnel.LastStorey, interior.TunnelLast, where);
                }
                BuildingStairs.Layout stairs = BuildingStairs.PlanFor(site);
                for (int floor = tunnel.FirstStorey - 1; floor <= tunnel.LastStorey && floor < stairs.Floors.Length; floor++)
                {
                    StairPlan flight = stairs.Floors[floor];
                    if (flight == null)
                    {
                        continue;
                    }
                    // (The flight of the storey under the tunnel comes up through the tunnel's floor.)
                    Assert.IsFalse(FloorPlanCut.Reaches(band, flight.Hole), where + $": the stair's opening over storey {floor} is in the tunnel");
                    if (floor >= tunnel.FirstStorey)
                    {
                        Assert.IsFalse(FloorPlanCut.Reaches(band, flight.Bounds), where + $": the stair of storey {floor} is in the tunnel");
                    }
                }
            }
            Assert.Greater(tunnels, 2, "hardly a tunnel in the game's city");
        }

        [Test]
        public void ATunnelsMouthsAreOpeningsOfTheTwoWallsItGoesThrough()
        {
            var doors = new List<BalconyDoor>();
            foreach (BuildingSite site in Tunnelled())
            {
                string where = $"building {site.Id}";
                BuildingTunnel tunnel = MonorailTunnels.Of(site);
                WindowPlan windows = WindowPlan.For(site);
                CellLayout rows = WindowGrid.RowsFor(site.Params.Height);
                float length = tunnel.AlongX ? site.Params.Depth : site.Params.Width;
                CellLayout columns = windows.ColumnsFor(length);
                doors.Clear();
                Footbridges.DoorsOf(site, windows, Footbridges.Cached(site), doors);
                int rowsTaken = (tunnel.LastStorey - tunnel.FirstStorey + 1) * BuildingInterior.StoreyHeightRows;
                foreach (WindowGrid.Wall wall in new[] { tunnel.WallA, tunnel.WallB })
                {
                    int found = 0;
                    foreach (BalconyDoor door in doors)
                    {
                        if (door.Unit != MonorailTunnels.MouthUnit || door.Wall != wall)
                        {
                            continue;
                        }
                        found++;
                        Assert.AreEqual(BalconyDoorKind.Opening, door.Kind, where);
                        Assert.IsFalse(door.Opens, where + ": a mouth is no door to open");
                        Assert.AreEqual(tunnel.From, door.U0, 1e-4f, where);
                        Assert.AreEqual(tunnel.To, door.U1, 1e-4f, where);
                        Assert.AreEqual(rows.Size, door.Height, 1e-4f, where + ": a row of the mouth is not the whole row high");
                        Assert.LessOrEqual(door.Column * columns.Size - length * 0.5f, door.U0 + 1e-3f, where + ": the mouth begins before its first column");
                        Assert.GreaterOrEqual((door.Column + door.Columns) * columns.Size - length * 0.5f, door.U1 - 1e-3f, where + ": the mouth runs past its last column");
                    }
                    Assert.AreEqual(rowsTaken, found, where + $": the mouth in the {wall} wall is not one opening for each row of its storeys");
                }
                Assert.AreEqual(0, CountOf(doors, tunnel, false), where + ": a mouth in a wall the tunnel does not go through");

                // No window in a mouth; the windows beside it, over it and under it are as they were.
                int column = Mathf.FloorToInt(((tunnel.From + tunnel.To) * 0.5f + length * 0.5f) / columns.Size);
                int row = tunnel.FirstStorey * BuildingInterior.StoreyHeightRows;
                Assert.IsTrue(GlassDamage.IsDoorCell(site, tunnel.WallA, columns, column, row), where + ": a window in the tunnel's mouth");
                Assert.IsTrue(MonorailTunnels.IsMouthCell(site, tunnel.WallB, columns, column, row + rowsTaken - 1), where);
                Assert.IsFalse(MonorailTunnels.IsMouthCell(site, tunnel.WallA, columns, column, row - 1), where + ": the row under the mouth is in it");
                Assert.IsFalse(MonorailTunnels.IsMouthCell(site, tunnel.WallA, columns, column, row + rowsTaken), where + ": the row over the mouth is in it");
                WindowGrid.Wall other = tunnel.AlongX ? WindowGrid.Wall.North : WindowGrid.Wall.East;
                Assert.IsFalse(MonorailTunnels.IsMouthCell(site, other, windows.ColumnsFor(tunnel.AlongX ? site.Params.Width : site.Params.Depth), 1, row), where);
            }
        }

        private static int CountOf(List<BalconyDoor> doors, BuildingTunnel tunnel, bool through)
        {
            int count = 0;
            foreach (BalconyDoor door in doors)
            {
                count += door.Unit == MonorailTunnels.MouthUnit && tunnel.GoesThrough(door.Wall) == through ? 1 : 0;
            }
            return count;
        }

        [Test]
        public void TheStoreysATunnelTakesAreLaidOutRoundIt()
        {
            int planned = 0;
            foreach (BuildingSite site in Tunnelled())
            {
                InteriorPlan interior = InteriorPlan.For(site);
                if (interior == null)
                {
                    continue;
                }
                planned++;
                string where = $"building {site.Id}";
                BuildingTunnel tunnel = MonorailTunnels.Of(site);
                Rect band = tunnel.Band(site.Params.Width * 0.5f, site.Params.Depth * 0.5f);
                FloorPlan storey = interior.Floor(tunnel.FirstStorey);
                Assert.AreSame(interior.Tunnelled, storey, where + ": a storey the tunnel takes has the plan of one it does not");
                Assert.AreSame(storey, interior.Floor(tunnel.LastStorey), where);
                Assert.AreNotSame(storey, interior.Floor(tunnel.FirstStorey - 1), where + ": the storey under the tunnel is laid out round it too");
                Assert.AreNotSame(storey, interior.Floor(tunnel.LastStorey + 1), where + ": the storey over the tunnel is laid out round it too");
                Assert.Less(storey.Rooms.Count, interior.Typical.Rooms.Count, where + ": the tunnel took no room");

                foreach (PlannedRoom room in storey.Rooms)
                {
                    for (int part = 0; part < room.Parts; part++)
                    {
                        Assert.IsFalse(FloorPlanCut.Reaches(band, room.Part(part)), where + $": a {room.Type} in the tunnel");
                    }
                }
                foreach (PlannedSpan wall in storey.Walls)
                {
                    Assert.IsFalse(Inside(band, wall), where + $": a wall of a room stands in the tunnel (on the line {wall.At:F1}, from {wall.From:F1} to {wall.To:F1})");
                }
                // Every doorway that is left leads from a room into a room.
                foreach (PlannedSpan door in storey.Doors)
                {
                    float middle = (door.From + door.To) * 0.5f, off = FloorPlan.WallThickness * 0.5f + 0.2f;
                    Vector2 low = door.AlongX ? new Vector2(middle, door.At - off) : new Vector2(door.At - off, middle);
                    Vector2 high = door.AlongX ? new Vector2(middle, door.At + off) : new Vector2(door.At + off, middle);
                    Assert.IsTrue(storey.RoomAt(low) >= 0 && storey.RoomAt(high) >= 0, where + $": a doorway at {middle:F1} on the line {door.At:F1} opens onto no room");
                }
                foreach (PlannedFlat flat in storey.Flats)
                {
                    Assert.That(flat.FirstRoom, Is.InRange(0, storey.Rooms.Count - flat.RoomCount), where + ": a flat's rooms are not the plan's");
                    for (int i = flat.FirstRoom; i < flat.FirstRoom + flat.RoomCount; i++)
                    {
                        Assert.GreaterOrEqual(storey.Rooms[i].Flat, 0, where + ": a flat's room that is no flat's");
                    }
                }
                foreach (Vector2Int link in storey.Links)
                {
                    Assert.That(link.x, Is.InRange(0, storey.Rooms.Count - 1), where);
                    Assert.That(link.y, Is.InRange(0, storey.Rooms.Count - 1), where);
                }
                if (interior.HasLift)
                {
                    Assert.GreaterOrEqual(interior.Ground.LiftDoor, 0, where);
                }
            }
            Assert.Greater(planned, 0, "no building the line goes through has a floor plan");
        }

        /// <summary>Whether any of a wall stands in the band: its line within the band across it (not on its edge, where the tunnel's lining is), some of its length within it along.</summary>
        private static bool Inside(Rect band, PlannedSpan wall)
        {
            float low = wall.AlongX ? band.yMin : band.xMin, high = wall.AlongX ? band.yMax : band.xMax;
            float from = wall.AlongX ? band.xMin : band.yMin, to = wall.AlongX ? band.xMax : band.yMax;
            return wall.At > low + 0.06f && wall.At < high - 0.06f && Mathf.Min(wall.To, to) - Mathf.Max(wall.From, from) > 0.1f;
        }
    }
}
