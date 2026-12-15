using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// THE INSIDE OF A BLOCK OF FLATS (docs/BUILDING_TYPES.md): from the outline of its floor, where the corridors run, where the stairwell and
    /// the lift stand, and the flats between, each with its rooms. Pure: the same for every machine from the building's size and seed.
    ///
    /// STRIPS AND SLOTS. The floor is cut along its long side into strips: a corridor with a band of rooms on one or both sides, and on a deep
    /// floor several such spines side by side with links through the bands between them. Each band is cut across into slots: the stairwell, the
    /// lift, a link, the entrance hall on the ground floor, and the flats that fill what is left. So every room is a rectangle and every wall
    /// lies on a line between two of them.
    ///
    /// NO WALL ENDS IN A WINDOW. Every line that runs out to an outer wall stands on one of that wall's column lines (the solid strip between
    /// two panes), which is why the strips and slots are counted in window columns.
    ///
    /// The stairwell, the lift and the links stand in the same place on every storey; the flats are laid out for the ground floor (round its
    /// entrance), a typical floor, and the top floor (fewer, bigger flats).
    /// </summary>
    public static partial class ApartmentLayout
    {
        /// <summary>Everything the layout is made from.</summary>
        public struct Input
        {
            /// <summary>The footprint, outside to outside, metres: along x (the street front) and along z.</summary>
            public float Width, Depth;

            /// <summary>How many window columns the walls along x (front and back) and along z (the sides) have (WindowPlan.ColumnsFor).</summary>
            public int ColumnsX, ColumnsZ;

            public int Seed;

            /// <summary>The stair's own footprint (BuildingStairs.CoreSize): along its flights, and across both of them.</summary>
            public float StairLength, StairWidth;

            /// <summary>False where a building needs no stair at all (one storey, nothing on the roof to climb to, no basement).</summary>
            public bool Stair;

            public bool Lift;

            /// <summary>Balconies along the back wall, at -z (ApartmentFront): the stairwell and the lift keep off it where they can.</summary>
            public bool Balconies;

            /// <summary>How wide the street door is, in the middle of the front wall (+z).</summary>
            public float EntranceWidth;

            /// <summary>
            /// Where another volume of the building stands on this one's roof (in the building's frame; zero for none): the stairwell keeps
            /// out from under it where it can, so its top flight comes out on the open roof, which is the way into what stands there.
            /// </summary>
            public Rect RoofObstacle;

            /// <summary>What the floors are laid out as: flats, offices off a corridor, open floors of desks.</summary>
            public FloorProgramme Programme;
        }

        /// <summary>A building's floors, and what stands in the same place on all of them.</summary>
        public sealed class Result
        {
            public FloorPlan Ground, Typical, Top;

            /// <summary>The stair's own footprint (inside its shaft walls), and the side its doorway is in: 0 -x, 1 +x, 2 -z, 3 +z.</summary>
            public bool HasStair;
            public Rect Stair;
            public int StairDoorSide;

            /// <summary>The lift shaft, wall middle to wall middle, and the side its doors are in (as <see cref="StairDoorSide"/>).</summary>
            public bool HasLift;
            public Rect Lift;
            public int LiftDoorSide;

            public EntranceKind Entrance;
        }

        // --- the numbers (metres; the city is 1.3 times life size and its people 2.6 m tall) ---

        /// <summary>The narrowest a corridor is.</summary>
        public const float MinCorridor = 2.3f;

        /// <summary>The shallowest band a flat fits in, and the deepest before the floor gets a second spine.</summary>
        public const float MinBand = 5.2f;

        public const float MaxBand = 16.5f;

        /// <summary>With several spines, the depth their bands aim to stay under.</summary>
        public const float ManySpinesBand = 13.5f;

        /// <summary>The narrowest flat along its corridor; a shorter stretch is a store room.</summary>
        public const float MinFlat = 5.8f;

        /// <summary>
        /// A lift shaft, wall middle to wall middle, both ways at the least (owner, 2026-12-04, from inside one 2.6 m across: "make it so
        /// the smallest elevators can be is a bit bigger, this is pretty tight"; 2026-12-14, of 3.1 m: "make the minimum elevator size a bit
        /// larger, as it is right now feels too small"). A lift across a corridor's end is as wide as the
        /// corridor, so it goes there only where the corridor is this wide.
        /// </summary>
        public const float LiftShaft = 3.7f;

        /// <summary>The recess in front of a stairwell that lies along its corridor, for its doorway.</summary>
        public const float StairRecess = 2.1f;

        /// <summary>How far each side of the street door the entrance hall reaches, at least.</summary>
        public const float HallBesideDoor = 0.9f;

        /// <summary>The entrance lobby of a floor whose spines run away from the street: this deep, along the front wall.</summary>
        public const float LobbyDepth = 3.0f;

        /// <summary>A floor this long gets two links between neighbouring spines.</summary>
        public const float TwoLinksFrom = 70.0f;

        public const float FlatDoor = 1.5f;
        public const float RoomDoor = 1.3f;
        public const float SmallDoor = 1.1f;
        public const float LiftDoor = 1.4f;

        private const ulong Salt = 0x464C415453UL;   // "FLATS"

        /// <summary>
        /// The layout, or null where the floor is too small for a corridor, a stairwell and a flat (such a building keeps one open room a
        /// floor: BuildingInterior).
        /// </summary>
        public static Result Plan(in Input input)
        {
            // A stairwell under the volume that stands on the roof cannot come out on it (InteriorPlan gives such a building no plan):
            // a throw that puts it there is passed over while another may not, and taken only if none does better.
            Result underTheRoofVolume = null;
            for (int attempt = 0; attempt < Attempts; attempt++)
            {
                var builder = new Builder(input, attempt);
                Result result = builder.Build();
                if (result != null && Sound(input, result))
                {
                    if (!StairIsUnderTheRoofVolume(input, result))
                    {
                        return result;
                    }
                    underTheRoofVolume = underTheRoofVolume ?? result;
                }
                if (builder.TooSmall)
                {
                    return null;
                }
            }
            return underTheRoofVolume;
        }

        private static bool StairIsUnderTheRoofVolume(in Input input, Result result)
        {
            if (!result.HasStair || input.RoofObstacle.width <= 0.0f)
            {
                return false;
            }
            Rect shaft = result.Stair;
            float t = BuildingStairs.CoreWall;
            return Rect.MinMaxRect(shaft.xMin - t, shaft.yMin - t, shaft.xMax + t, shaft.yMax + t).Overlaps(input.RoofObstacle);
        }

        /// <summary>The narrowest a room is (a closet, a corridor and a piece of a room of several pieces may be the second).</summary>
        public const float LeastRoom = 1.9f, LeastNook = 1.15f;

        /// <summary>
        /// The rules of this class, checked on what was built: every wall that runs out to an outer wall stands on one of that wall's
        /// column lines, and no room is narrower than a room is. A plan that breaks one (an odd floor none of the builder's cases
        /// covers) is not used: the next attempt is tried, and after the last the building keeps one open room a floor.
        /// </summary>
        private static bool Sound(in Input input, Result result)
        {
            const float E = 0.003f;
            float halfX = input.Width * 0.5f, halfZ = input.Depth * 0.5f;
            float reachX = halfX - BuildingInterior.WallThickness, reachZ = halfZ - BuildingInterior.WallThickness;
            float sizeX = input.Width / input.ColumnsX, sizeZ = input.Depth / input.ColumnsZ;
            foreach (FloorPlan floor in new[] { result.Ground, result.Typical, result.Top })
            {
                if (floor == null)
                {
                    continue;
                }
                foreach (PlannedRoom room in floor.Rooms)
                {
                    float least = room.Type == RoomType.Closet || room.Type == RoomType.Corridor || room.Parts > 1 ? LeastNook : LeastRoom;
                    for (int p = 0; p < room.Parts; p++)
                    {
                        Rect part = room.Part(p);
                        if (part.width < least || part.height < least)
                        {
                            return false;
                        }
                    }
                }
                foreach (PlannedSpan span in floor.Walls)
                {
                    float reach = span.AlongX ? reachX : reachZ;
                    if (span.From > -reach + E && span.To < reach - E)
                    {
                        continue;
                    }
                    // (A wall along x ends on a side wall, whose columns run along z.)
                    float size = span.AlongX ? sizeZ : sizeX, columns = (span.At + (span.AlongX ? halfZ : halfX)) / size;
                    if (System.Math.Abs(columns - System.Math.Round(columns)) * size > 0.03)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        /// <summary>How many throws of the dice a floor gets before it is given up as too small (a throw can put the stairwell where no flat is left).</summary>
        private const int Attempts = 12;
    }
}
