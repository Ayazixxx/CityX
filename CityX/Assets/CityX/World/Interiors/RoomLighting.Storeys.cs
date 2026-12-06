using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// The lights of a building with a floor plan (InteriorPlan), a storey at a time: every room has its own fitting and its own switch
    /// beside its doorway, by what the room is -- a warm fitting in a living room, tubes over a kitchen, small lights down a corridor. The
    /// stairwell's are the building's own (<see cref="PlansFor(BuildingSite)"/>); a lift's shaft has none.
    /// </summary>
    public static partial class RoomLighting
    {
        /// <summary>A leg of a room this wide and this deep gets a fitting of its own.</summary>
        private const float LitLegSize = 1.6f;

        /// <summary>How many storeys' lights are kept worked out.</summary>
        private const int StoreyCacheLimit = 96;

        private static readonly Dictionary<(InteriorPlan Building, int Floor), List<RoomLightPlan>> Storeys =
            new Dictionary<(InteriorPlan, int), List<RoomLightPlan>>();

        /// <summary>The kind of lighting a room of a flat or of the building's shared parts has: the shared parts alike through the building.</summary>
        public static LightPattern PatternFor(BuildingSite site, int floor, int room, RoomType type)
        {
            ulong seed = unchecked((ulong)(long)site.Seed);
            double r = WorldHash.Unit01(floor, room, PatternSalt, seed);
            double shared = WorldHash.Unit01(-1, -1, PatternSalt, seed);
            switch (type)
            {
                case RoomType.Corridor:
                case RoomType.EntranceHall:
                case RoomType.MailRoom:
                    return shared < 0.4 ? LightPattern.Downlights : shared < 0.7 ? LightPattern.FluorescentRows
                        : shared < 0.85 ? LightPattern.PanelGrid : LightPattern.CentreFitting;
                case RoomType.Storage:
                case RoomType.WarehouseHall:
                case RoomType.WorkshopFloor:
                case RoomType.LockerRoom:
                    return LightPattern.FluorescentRows;
                case RoomType.Office:
                case RoomType.OpenOffice:
                case RoomType.MeetingRoom:
                    // An office floor is lit alike all over: panels or tubes, by the building.
                    return shared < 0.6 ? LightPattern.PanelGrid : LightPattern.FluorescentRows;
                case RoomType.BreakRoom:
                    return r < 0.5 ? LightPattern.Downlights : LightPattern.FluorescentRows;
                case RoomType.Washroom:
                    return LightPattern.Downlights;
                case RoomType.Kitchen:
                    return r < 0.45 ? LightPattern.FluorescentRows : r < 0.8 ? LightPattern.Downlights : LightPattern.PanelGrid;
                case RoomType.Bathroom:
                    return r < 0.6 ? LightPattern.Downlights : LightPattern.CentreFitting;
                case RoomType.LivingRoom:
                    return r < 0.55 ? LightPattern.CentreFitting : LightPattern.Pendants;
                case RoomType.Bedroom:
                    return r < 0.7 ? LightPattern.CentreFitting : LightPattern.Pendants;
                default:
                    return r < 0.5 ? LightPattern.Downlights : LightPattern.CentreFitting;
            }
        }

        /// <summary>Whether a room of a floor plan has a light of its own here (a stairwell's is the building's, a lift's shaft is dark).</summary>
        public static bool IsLitByItsStorey(RoomType type) => type != RoomType.Stairwell && type != RoomType.LiftShaft;

        /// <summary>
        /// The lights of one storey's rooms in a building with a floor plan, in the building's frame; empty for any other building. A room's
        /// key is its number on the floor (InteriorPlan.RoomNumber).
        /// </summary>
        public static List<RoomLightPlan> PlansFor(BuildingSite site, int floor)
        {
            InteriorPlan interior = InteriorPlan.For(site);
            if (interior == null || floor < 0 || floor >= interior.FloorCount)
            {
                return new List<RoomLightPlan>();
            }
            var key = (interior, floor);
            lock (Storeys)
            {
                if (Storeys.TryGetValue(key, out List<RoomLightPlan> known))
                {
                    return known;
                }
            }
            var plans = new List<RoomLightPlan>();
            FloorPlan plan = interior.Floor(floor);
            for (int index = 0; index < plan.Rooms.Count; index++)
            {
                if (IsLitByItsStorey(plan.Rooms[index].Type))
                {
                    RoomLightPlan lights = PlanOf(RoomShell.Of(site, interior, floor, index), plan.Rooms[index]);
                    if (lights != null)
                    {
                        plans.Add(lights);
                    }
                }
            }
            lock (Storeys)
            {
                if (Storeys.Count >= StoreyCacheLimit)
                {
                    Storeys.Clear();
                }
                Storeys[key] = plans;
            }
            return plans;
        }

        /// <summary>One room's lights: its fittings over its main floor and over any leg big enough, its switch where its shell puts it.</summary>
        private static RoomLightPlan PlanOf(RoomShell shell, PlannedRoom room)
        {
            if (shell.SwitchSide < 0)
            {
                return null;
            }
            int number = InteriorPlan.RoomNumber(shell.Index);
            LightPattern pattern = PatternFor(shell.Site, shell.Floor, number, shell.Type);
            Vector2 on = shell.PointOn(shell.SwitchSide, shell.SwitchAlong, SwitchDepth * 0.5f);
            Vector2 into = RoomShell.Inward(shell.SwitchSide);
            var switchAt = new Vector3(on.x, shell.FloorY + SwitchHeight, on.y);
            RoomLightPlan plan = Plan(shell.Site, shell.Floor, number, shell.Inside, null, shell.FloorY, shell.CeilingY, switchAt,
                new Vector3(into.x, 0.0f, into.y), pattern);

            // Out to the glass of the windows, where a side is an outer wall.
            float toGlass = BuildingInterior.WallThickness - BuildingInterior.GlassSetBack;
            Rect inside = shell.Inside;
            plan.FillArea = Rect.MinMaxRect(
                inside.xMin - (shell.Outer[RoomShell.Left] ? toGlass : 0.0f), inside.yMin - (shell.Outer[RoomShell.Back] ? toGlass : 0.0f),
                inside.xMax + (shell.Outer[RoomShell.Right] ? toGlass : 0.0f), inside.yMax + (shell.Outer[RoomShell.Front] ? toGlass : 0.0f));

            for (int part = 1; part < room.Parts; part++)
            {
                Rect leg = room.Part(part);
                if (leg.width < LitLegSize || leg.height < LitLegSize)
                {
                    continue;
                }
                RoomLightPlan over = Plan(shell.Site, shell.Floor, number, leg, null, shell.FloorY, shell.CeilingY, switchAt, Vector3.zero, pattern);
                for (int i = 0; i < over.Fixtures.Count && plan.Fixtures.Count < MaxFixtures; i++)
                {
                    plan.Fixtures.Add(over.Fixtures[i]);
                }
                for (int i = 0; i < over.LightPoints.Count && plan.LightPoints.Count < MaxLightPoints; i++)
                {
                    plan.LightPoints.Add(over.LightPoints[i]);
                    plan.BouncePoints.Add(over.BouncePoints[i]);
                }
            }
            plan.FillLight = FillFor(plan);
            return plan;
        }

        /// <summary>The storey of a building with a floor plan that somebody standing at height <paramref name="y"/> is on.</summary>
        public static int StoreyAt(BuildingSite site, InteriorPlan interior, float y)
        {
            return Mathf.Clamp(Mathf.FloorToInt((y + 0.5f - site.BaseHeight) / interior.Storey), 0, interior.FloorCount - 1);
        }
    }
}
