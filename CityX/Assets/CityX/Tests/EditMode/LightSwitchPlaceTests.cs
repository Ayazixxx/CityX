using System.Collections.Generic;
using CityX.Character;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// A light switch is where somebody coming into the room looks for it (owner, 2026-12-11: "they should be on the wall by the entrance
    /// like real life light switches"): beside the doorway the room is entered by (RoomEntrances), and on a storey above the ground where
    /// its stairs come out; and E is the switch's while the prompt names it, not the door's beside it.
    /// </summary>
    public sealed class LightSwitchPlaceTests
    {
        private const int Seed = CitySeed.Default;

        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(Seed));

        /// <summary>How far from a doorway's jamb a switch may be and still be beside it, metres.</summary>
        private const float Beside = 1.2f;

        [Test]
        public void ARoomsSwitchIsBesideTheDoorwayItIsEnteredBy()
        {
            int rooms = 0, beside = 0, noWay = 0, buildings = 0;
            var offs = new List<float>();
            foreach (BuildingSite site in TestSites.NearSpawn(World, 16))
            {
                InteriorPlan interior = InteriorPlan.For(site);
                if (interior == null)
                {
                    continue;
                }
                buildings++;
                foreach (int floor in new SortedSet<int> { 0, Mathf.Min(1, interior.FloorCount - 1), interior.FloorCount - 1 })
                {
                    FloorPlan plan = interior.Floor(floor);
                    PlannedSpan[] ways = RoomEntrances.For(site, interior, floor);
                    for (int index = 0; index < plan.Rooms.Count; index++)
                    {
                        if (!RoomLighting.IsLitByItsStorey(plan.Rooms[index].Type))
                        {
                            continue;
                        }
                        RoomShell shell = RoomShell.Of(site, interior, floor, index);
                        if (!shell.HasSwitch)
                        {
                            continue;
                        }
                        rooms++;
                        PlannedSpan way = ways[index];
                        if (way.Length <= 0.0f)
                        {
                            noWay++;
                            continue;
                        }
                        Vector2 at = shell.SwitchAt;
                        float along = way.AlongX ? at.x : at.y, across = Mathf.Abs((way.AlongX ? at.y : at.x) - way.At);
                        float past = Mathf.Max(0.0f, Mathf.Max(way.From - along, along - way.To));
                        float off = Mathf.Sqrt(past * past + across * across);
                        offs.Add(off);
                        if (off <= Beside)
                        {
                            beside++;
                        }
                    }
                }
            }
            offs.Sort();
            Assert.Greater(rooms, 200, "few rooms looked at");
            Debug.Log($"CityX light switches: {buildings} buildings with a floor plan, {rooms} rooms with a switch, {beside} within {Beside} m of the "
                + $"doorway they are entered by, {noWay} that nothing leads to; nine in ten within {offs[offs.Count * 9 / 10]:0.0} m, 99 in 100 within "
                + $"{offs[offs.Count * 99 / 100]:0.0} m, the furthest {offs[offs.Count - 1]:0.0} m");
            Assert.Less(noWay, rooms / 50 + 1, "rooms that no doorway leads to from the street door, the stairs or the lift");
            Assert.Greater(beside, (rooms - noWay) * 17 / 20, "switches not beside their room's way in");
            Assert.Less(offs[offs.Count * 9 / 10], 1.5f, "one switch in ten is further than this from its room's way in");
        }

        [Test]
        public void OnAStoreyAboveTheGroundTheFirstRoomsSwitchIsByTheStairs()
        {
            int storeys = 0, byTheStairs = 0;
            foreach (BuildingSite site in TestSites.NearSpawn(World, 16))
            {
                InteriorPlan interior = InteriorPlan.For(site);
                if (interior == null || interior.FloorCount < 2)
                {
                    continue;
                }
                FloorPlan plan = interior.Floor(1);
                PlannedSpan[] ways = RoomEntrances.For(site, interior, 1);
                for (int index = 0; index < plan.Rooms.Count; index++)
                {
                    // The room the stairwell's doorway opens into: its way in lies along a side of the shaft.
                    PlannedSpan way = ways[index];
                    bool fromTheStairs = false;
                    foreach (PlannedRoom other in plan.Rooms)
                    {
                        Rect a = other.Area;
                        fromTheStairs |= other.Type == RoomType.Stairwell && way.Length > 0.0f
                            && (way.AlongX ? Mathf.Abs(way.At - a.yMin) < 0.01f || Mathf.Abs(way.At - a.yMax) < 0.01f
                                           : Mathf.Abs(way.At - a.xMin) < 0.01f || Mathf.Abs(way.At - a.xMax) < 0.01f)
                            && (way.AlongX ? way.From >= a.xMin - 0.01f && way.To <= a.xMax + 0.01f : way.From >= a.yMin - 0.01f && way.To <= a.yMax + 0.01f);
                    }
                    if (!fromTheStairs || !RoomLighting.IsLitByItsStorey(plan.Rooms[index].Type))
                    {
                        continue;
                    }
                    RoomShell shell = RoomShell.Of(site, interior, 1, index);
                    if (!shell.HasSwitch)
                    {
                        continue;
                    }
                    storeys++;
                    Vector2 at = shell.SwitchAt;
                    float mid = (way.From + way.To) * 0.5f;
                    Vector2 door = way.AlongX ? new Vector2(mid, way.At) : new Vector2(way.At, mid);
                    if (Vector2.Distance(at, door) <= 3.5f)
                    {
                        byTheStairs++;
                    }
                }
            }
            Debug.Log($"CityX light switches: {storeys} first storeys entered from their stairwell, {byTheStairs} with the switch within 3.5 m of its doorway");
            Assert.Greater(storeys, 10, "few storeys looked at");
            Assert.Greater(byTheStairs, storeys * 9 / 10);
        }

        [Test]
        public void AHallsSwitchAboveTheGroundIsWhereItsStairsComeOut()
        {
            int halls = 0, nearer = 0;
            var before = new List<float>();
            var after = new List<float>();
            foreach (BuildingSite site in TestSites.NearSpawn(World, 16))
            {
                if (InteriorPlan.For(site) != null || site.Shell || site.Sides >= 3)
                {
                    continue;
                }
                BuildingStairs.Layout stairs = BuildingStairs.PlanFor(site);
                foreach (RoomLightPlan plan in RoomLighting.PlansFor(site))
                {
                    int floor = plan.Key.Floor;
                    if (plan.Key.Room != 0 || floor == 0 || floor > stairs.Floors.Length || stairs.Floors[floor - 1] == null)
                    {
                        continue;
                    }
                    StairPlan arriving = stairs.Floors[floor - 1];
                    Vector2 comesOut = arriving.ExitPoint;
                    var at = new Vector2(plan.Switch.x, plan.Switch.z);
                    var old = new Vector2(BuildingInterior.EntranceWidth(site) * 0.5f + RoomLighting.SwitchBesideDoor,
                        site.Params.Depth * 0.5f - BuildingInterior.WallThickness);
                    halls++;
                    before.Add(Vector2.Distance(old, comesOut));
                    after.Add(Vector2.Distance(at, comesOut));
                    if (Vector2.Distance(at, comesOut) <= Vector2.Distance(old, comesOut) + 0.5f)
                    {
                        nearer++;
                    }
                }
            }
            before.Sort();
            after.Sort();
            Assert.Greater(halls, 20, "few halls looked at");
            Debug.Log($"CityX light switches: {halls} halls above the ground; from where the stairs come out to the switch, the middle one "
                + $"{after[after.Count / 2]:0.0} m (over the street door: {before[before.Count / 2]:0.0} m), nine in ten within {after[after.Count * 9 / 10]:0.0} m "
                + $"({before[before.Count * 9 / 10]:0.0} m)");
            Assert.AreEqual(halls, nearer, "a hall's switch further from its stairs than the old place over the street door");
            Assert.Less(after[after.Count / 2], before[before.Count / 2] * 0.75f, "the switches are not much nearer the stairs than they were");
        }

        /// <summary>While the prompt names something (ItemInspector), a door in reach does not answer E as well.</summary>
        [Test]
        public void ADoorLeavesTheKeyToWhatThePromptNames()
        {
            var named = typeof(ItemInspector).GetProperty(nameof(ItemInspector.NamedOnFrame));
            int door = 0;
            try
            {
                InteractionFocus.Resolve();
                named.SetValue(null, Time.frameCount);
                InteractionFocus.Offer(2.0f, () => door++);
                InteractionFocus.Resolve();
                Assert.AreEqual(0, door, "the door opened while the prompt named a light switch");

                named.SetValue(null, -100);
                InteractionFocus.Offer(2.0f, () => door++);
                InteractionFocus.Resolve();
                Assert.AreEqual(1, door, "with nothing named, the door did not answer");
            }
            finally
            {
                named.SetValue(null, -100);
                InteractionFocus.Resolve();
            }
        }
    }
}
