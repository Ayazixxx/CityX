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
        /// the smallest elevators can be is a bit bigger, this is pretty tight"). A lift across a corridor's end is as wide as the
        /// corridor, so it goes there only where the corridor is this wide.
        /// </summary>
        public const float LiftShaft = 3.1f;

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
            for (int attempt = 0; attempt < Attempts; attempt++)
            {
                var builder = new Builder(input, attempt);
                Result result = builder.Build();
                if (result != null)
                {
                    return result;
                }
                if (builder.TooSmall)
                {
                    return null;
                }
            }
            return null;
        }

        /// <summary>How many throws of the dice a floor gets before it is given up as too small (a throw can put the stairwell where no flat is left).</summary>
        private const int Attempts = 12;
    }
}
