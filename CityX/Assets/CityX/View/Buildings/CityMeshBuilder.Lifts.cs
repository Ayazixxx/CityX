using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// A LIFT AS IT IS BUILT (World.LiftPlan, docs/BUILDING_TYPES.md "Elevators"): the shaft is a real hole through every floor with its own
    /// walls from the street to the roof, in the chunk's mesh, since whoever is in it sees all of it; the doorway in it on every storey;
    /// and the pieces that move, made once each for LiftView to stand where they belong: the cabin and a door's leaf.
    /// </summary>
    public static partial class CityMeshBuilder
    {
        /// <summary>A door leaf's thickness: it slides inside the shaft's wall, out of sight when open.</summary>
        public const float LiftLeafThickness = 0.05f;

        private static readonly Color LiftSteel = new Color(0.62f, 0.64f, 0.66f), LiftPanelDark = new Color(0.16f, 0.17f, 0.19f),
            LiftButtonBrass = new Color(0.78f, 0.66f, 0.36f), LiftCabinFloor = new Color(0.30f, 0.31f, 0.33f);

        private static Color32 LiftLook(Color colour) => SurfaceLook.Pack(colour, (int)WallMaterial.Metal, 0.1f, indoors: true);

        /// <summary>
        /// The shaft's walls from the ground floor to the underside of the roof, the doorway cut in its door wall on every storey. In
        /// the builder's frame (the building's, moved by its centre). A side along one of the building's outer walls is walled too, half
        /// in that wall: a shaft has no windows. A monorail station's lift is built with this too (CitySurfaceBuilder.BuildStationLift):
        /// two storeys, the one as high over the other as the platform is over the street.
        /// </summary>
        internal static void AddLiftShaft(MeshBuffer buffer, LiftPlan lift, float centreX, float centreZ, float baseY, float topY,
            float storey, Color32 look)
        {
            float half = FloorPlan.WallThickness * 0.5f;
            Rect shaft = lift.Shaft;
            buffer.Look = look;
            for (int side = 0; side < 4; side++)
            {
                bool alongZ = side < 2;
                float line = side == 0 ? shaft.xMin : side == 1 ? shaft.xMax : side == 2 ? shaft.yMin : shaft.yMax;
                float from = (alongZ ? shaft.yMin : shaft.xMin) - half, to = (alongZ ? shaft.yMax : shaft.xMax) + half;
                void Box(float a, float b, float y0, float y1, bool underside)
                {
                    Vector3 min = alongZ ? new Vector3(centreX + line - half, y0, centreZ + a) : new Vector3(centreX + a, y0, centreZ + line - half);
                    Vector3 max = alongZ ? new Vector3(centreX + line + half, y1, centreZ + b) : new Vector3(centreX + b, y1, centreZ + line + half);
                    buffer.AddBox(min, max, underside);
                }
                if (side != lift.DoorSide)
                {
                    Box(from, to, baseY, topY, false);
                    continue;
                }
                Box(from, lift.DoorFrom, baseY, topY, false);
                Box(lift.DoorTo, to, baseY, topY, false);
                for (int floor = 0; floor < lift.Floors; floor++)
                {
                    float over = floor + 1 < lift.Floors ? baseY + (floor + 1) * storey : topY;
                    Box(lift.DoorFrom, lift.DoorTo, baseY + floor * storey + FloorPlan.DoorHeight, over, true);
                }
            }
        }

        /// <summary>
        /// A floor slab with two openings in it, the stair's and the lift shaft's: cut in two between them, each half holed like any
        /// slab. With one opening or none, the slab as it always was.
        /// </summary>
        private static void AddSlabHoledTwice(MeshBuffer buffer, float x0, float x1, float z0, float z1, Rect stair, Rect shaft, float topY,
            MeshBuffer topBuffer, InteriorLooks inside)
        {
            bool hasStair = stair.width > 0.0f && stair.height > 0.0f, hasShaft = shaft.width > 0.0f && shaft.height > 0.0f;
            if (!hasStair || !hasShaft)
            {
                AddSlab(buffer, x0, x1, z0, z1, hasShaft ? shaft : stair, topY, topBuffer, inside);
                return;
            }
            if (stair.xMax <= shaft.xMin || shaft.xMax <= stair.xMin)
            {
                bool stairFirst = stair.xMax <= shaft.xMin;
                float cut = stairFirst ? (stair.xMax + shaft.xMin) * 0.5f : (shaft.xMax + stair.xMin) * 0.5f;
                AddSlab(buffer, x0, cut, z0, z1, stairFirst ? stair : shaft, topY, topBuffer, inside);
                AddSlab(buffer, cut, x1, z0, z1, stairFirst ? shaft : stair, topY, topBuffer, inside);
            }
            else if (stair.yMax <= shaft.yMin || shaft.yMax <= stair.yMin)
            {
                bool stairFirst = stair.yMax <= shaft.yMin;
                float cut = stairFirst ? (stair.yMax + shaft.yMin) * 0.5f : (shaft.yMax + stair.yMin) * 0.5f;
                AddSlab(buffer, x0, x1, z0, cut, stairFirst ? stair : shaft, topY, topBuffer, inside);
                AddSlab(buffer, x0, x1, cut, z1, stairFirst ? shaft : stair, topY, topBuffer, inside);
            }
            else
            {
                AddSlab(buffer, x0, x1, z0, z1, stair, topY, topBuffer, inside);   // (they never overlap: the stairwell and the shaft are two rooms)
            }
        }

        /// <summary>
        /// Whether a wall of a storey's floor plan is the lift shaft's own (built with the shaft, in the chunk): then what is left of the
        /// stretch either side of the shaft is handed back, to build with the storey.
        /// </summary>
        private static bool IsShaftWall(LiftPlan lift, PlannedSpan wall, out PlannedSpan before, out PlannedSpan after)
        {
            before = after = default;
            if (lift == null)
            {
                return false;
            }
            Rect shaft = lift.Shaft;
            float half = FloorPlan.WallThickness * 0.5f;
            bool onLine = wall.AlongX
                ? Mathf.Abs(wall.At - shaft.yMin) < 0.005f || Mathf.Abs(wall.At - shaft.yMax) < 0.005f
                : Mathf.Abs(wall.At - shaft.xMin) < 0.005f || Mathf.Abs(wall.At - shaft.xMax) < 0.005f;
            float from = (wall.AlongX ? shaft.xMin : shaft.yMin) - half, to = (wall.AlongX ? shaft.xMax : shaft.yMax) + half;
            if (!onLine || wall.To <= from + 0.01f || wall.From >= to - 0.01f)
            {
                return false;
            }
            if (wall.From < from - 0.01f)
            {
                before = new PlannedSpan(wall.AlongX, wall.At, wall.From, from);
            }
            if (wall.To > to + 0.01f)
            {
                after = new PlannedSpan(wall.AlongX, wall.At, to, wall.To);
            }
            return true;
        }

        /// <summary>
        /// The shaft's ladder between two heights (World.LiftPlan.TryLadder): two rails and a rung every Ladders.Pitch counted from the
        /// pit, so the rungs of one storey carry on from the storey's below.
        /// </summary>
        private static void AddLiftLadder(MeshBuffer buffer, LiftPlan lift, float fromY, float toY)
        {
            const float Rail = 0.025f, Rung = 0.018f;
            Vector2 middle = lift.LadderLine;
            Vector2 across = lift.DoorOut * Ladders.RungHalfWidth;
            buffer.Look = LiftLook(LiftSteel);
            void Bar(Vector2 a, Vector2 b, float y0, float y1, float half)
            {
                Vector2 min = Vector2.Min(a, b) - new Vector2(half, half), max = Vector2.Max(a, b) + new Vector2(half, half);
                buffer.AddBox(new Vector3(min.x, y0, min.y), new Vector3(max.x, y1, max.y), true);
            }
            Bar(middle - across, middle - across, fromY, toY, Rail);
            Bar(middle + across, middle + across, fromY, toY, Rail);
            float pit = lift.FloorY(0);
            // (Each rung whole within the two heights: one that would straddle a storey's floor is left to neither.)
            int first = Mathf.Max(0, Mathf.CeilToInt((fromY + 2.0f * Rung - pit - Ladders.FirstRung) / Ladders.Pitch));
            for (int rung = first; pit + Ladders.FirstRung + rung * Ladders.Pitch < toY - 2.0f * Rung; rung++)
            {
                float y = pit + Ladders.FirstRung + rung * Ladders.Pitch;
                Bar(middle - across, middle + across, y - Rung, y + Rung, Rung);
            }
        }

        /// <summary>The call button on a landing: a dark plate on the wall beside the lift's doorway, a brass button on it.</summary>
        private static void AddLiftCallButton(MeshBuffer buffer, LiftPlan lift, int floor)
        {
            AddLiftButton(buffer, lift.CallButton(floor), lift.DoorOut, lift.DoorSide < 2);
        }

        internal static void AddLiftButton(MeshBuffer buffer, Vector3 centre, Vector2 facing, bool wallAlongZ)
        {
            float s = LiftPlan.ButtonSize * 0.5f, d = LiftPlan.ButtonDepth * 0.5f;
            Vector3 half = wallAlongZ ? new Vector3(d, s * 1.6f, s) : new Vector3(s, s * 1.6f, d);
            buffer.Look = LiftLook(LiftPanelDark);
            buffer.AddBox(centre - half, centre + half, true);
            Vector3 button = wallAlongZ ? new Vector3(0.012f, 0.04f, 0.04f) : new Vector3(0.04f, 0.04f, 0.012f);
            Vector3 at = centre + new Vector3(facing.x, 0.0f, facing.y) * (d + 0.01f);
            buffer.Look = LiftLook(LiftButtonBrass);
            buffer.AddBox(at - button, at + button, true);
        }

        /// <summary>
        /// One leaf of a lift's doors (a landing's, or the cabin's own), about its own middle at floor level: half the doorway wide and a
        /// little more, so two of them meet.
        /// </summary>
        public static void BuildLiftLeaf(LiftPlan lift, MeshBuffer buffer)
        {
            float halfWidth = (lift.DoorTo - lift.DoorFrom) * 0.25f + 0.01f, t = LiftLeafThickness * 0.5f;
            Vector3 half = lift.DoorSide < 2 ? new Vector3(t, 0.0f, halfWidth) : new Vector3(halfWidth, 0.0f, t);
            buffer.Look = LiftLook(LiftSteel);
            buffer.AddBox(new Vector3(-half.x, 0.0f, -half.z), new Vector3(half.x, FloorPlan.DoorHeight, half.z), true);
            buffer.Look = SurfaceLook.Default;
        }

        /// <summary>
        /// The cabin, in the building's frame with its floor at height 0: a floor, a roof, three walls just inside the shaft's, and a
        /// front with the doorway in it and the panel beside it. Its doors are two leaves of their own.
        /// </summary>
        public static void BuildLiftCabin(LiftPlan lift, MeshBuffer buffer)
        {
            float wall = LiftPlan.CabinWall, top = LiftPlan.CabinHeight;
            Rect outer = lift.Cabin;
            // The floor stands a finger over the landing's, so at the street it is not in the lobby's own floor.
            buffer.Look = LiftLook(LiftCabinFloor);
            buffer.AddBox(new Vector3(outer.xMin, -LiftPlan.CabinSlab, outer.yMin), new Vector3(outer.xMax, LiftPlan.CabinSill, outer.yMax), true);
            buffer.Look = LiftLook(LiftSteel);
            buffer.AddBox(new Vector3(outer.xMin, top, outer.yMin), new Vector3(outer.xMax, top + LiftPlan.CabinSlab, outer.yMax), true);
            for (int side = 0; side < 4; side++)
            {
                bool alongZ = side < 2;
                bool low = side == 0 || side == 2;
                float face = alongZ ? (low ? outer.xMin : outer.xMax) : (low ? outer.yMin : outer.yMax);
                float from = alongZ ? outer.yMin : outer.xMin, to = alongZ ? outer.yMax : outer.xMax;
                void Panel(float a, float b, float y0, float y1, float inFrom, float thick)
                {
                    float near = face + (low ? inFrom : -inFrom), far = near + (low ? thick : -thick);
                    Vector3 min = alongZ ? new Vector3(Mathf.Min(near, far), y0, a) : new Vector3(a, y0, Mathf.Min(near, far));
                    Vector3 max = alongZ ? new Vector3(Mathf.Max(near, far), y1, b) : new Vector3(b, y1, Mathf.Max(near, far));
                    buffer.AddBox(min, max, true);
                }
                if (side != lift.DoorSide)
                {
                    Panel(from, to, 0.0f, top, 0.0f, wall);
                    continue;
                }
                // The front: beside the doorway and over it, far enough in for the cabin's own doors to slide behind it.
                Panel(from, Mathf.Max(from, lift.DoorFrom), 0.0f, top, LiftPlan.CabinFront, wall);
                Panel(lift.DoorTo, to, 0.0f, top, LiftPlan.CabinFront, wall);
                Panel(lift.DoorFrom, lift.DoorTo, FloorPlan.DoorHeight, top, LiftPlan.CabinFront, wall);
            }
            Vector3 panel = lift.Panel(0);
            panel.y -= lift.FloorY(0);
            AddLiftButton(buffer, panel, -lift.DoorOut, lift.DoorSide < 2);
            buffer.Look = SurfaceLook.Default;
        }
    }
}
