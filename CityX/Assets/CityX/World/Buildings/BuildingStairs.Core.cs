using UnityEngine;

namespace CityX.World
{
    public static partial class BuildingStairs
    {
        /// <summary>
        /// The footprint of a core's stair (the walled-in U) for a climb of <paramref name="maxRise"/> at most: along its flights, with the
        /// landing at the far end and the cell before the first step, and across both flights. Its shaft is <see cref="CoreWall"/> more all round.
        /// </summary>
        public static void CoreSize(float maxRise, out float length, out float width)
        {
            int need = Mathf.CeilToInt(maxRise / MaxRiser - 0.0001f);
            int steps = FlightSteps(StairKind.Switchback, 2, need);
            length = Cell + steps * Tread + Width;
            width = 2.0f * Width;
        }

        /// <summary>
        /// A building's stairs as one core standing where its floor plan put it (InteriorPlan): the same walled-in U on every one of
        /// <paramref name="floors"/> storeys, its own footprint <paramref name="stair"/> (<see cref="CoreSize"/> for the building's tallest
        /// storey, in the building's frame), its doorway in side <paramref name="doorSide"/> (0 -x, 1 +x, 2 -z, 3 +z). Whether a body walks
        /// from it to the rest of each floor is the floor plan's to see to. No flight to the roof where the roof is covered, or the flight
        /// would come out under <paramref name="roofObstacle"/>.
        /// </summary>
        public static Layout CoreAt(float height, int floors, bool basement, Rect stair, int doorSide, Rect roofObstacle, bool roofCovered)
        {
            float storey = BuildingInterior.StoreyHeight(height);
            var layout = new Layout
            {
                FloorCount = floors,
                Storey = storey,
                Floors = new StairPlan[floors],
                RoofCovered = roofCovered,
                Core = true,
            };
            float maxRise = basement ? storey : 0.0f;
            for (int f = 0; f < floors; f++)
            {
                maxRise = Mathf.Max(maxRise, layout.RiseOf(f, height));
            }
            int need = Mathf.CeilToInt(maxRise / MaxRiser - 0.0001f);
            Shape shape = MakeShape(StairKind.Switchback, 2, FlightSteps(StairKind.Switchback, 2, need));
            Rect own = shape.Bounds();
            bool swap = doorSide >= 2;
            var placement = new Xf
            {
                Swap = swap,
                FlipU = (doorSide & 1) != 0,   // the first step is at the shape's low end: flipped, at the high one
                U0 = own.xMin, U1 = own.xMax, V0 = own.yMin, V1 = own.yMax,
                Dx = stair.xMin - (swap ? own.yMin : own.xMin),
                Dz = stair.yMin - (swap ? own.xMin : own.yMin),
            };
            var context = new Context { Hx = Unbounded, Hz = Unbounded, Pad = CoreWall, OuterHx = Unbounded, OuterHz = Unbounded };

            StairPlan previous = null;
            if (basement)
            {
                context.Rise = storey;
                layout.Basement = previous = Realize(shape, placement, context, true);
            }
            bool hasObstacle = roofObstacle.width > 0.0f && roofObstacle.height > 0.0f;
            for (int f = 0; f < floors; f++)
            {
                bool top = f == floors - 1;
                if (top && roofCovered)
                {
                    break;
                }
                context.Rise = layout.RiseOf(f, height);
                context.Floor = f;
                context.Previous = previous;
                context.Avoid = top && hasObstacle ? roofObstacle : Rect.zero;
                StairPlan flight = Realize(shape, placement, context, true);
                if (flight == null && top)
                {
                    layout.RoofCovered = true;   // it would come out under what stands on the roof
                    break;
                }
                layout.Floors[f] = flight;
                previous = flight ?? previous;
            }
            return layout;
        }

        /// <summary>A floor with no walls for a stair to keep inside of (the floor plan has placed it already).</summary>
        private const float Unbounded = 1.0e5f;
    }
}
