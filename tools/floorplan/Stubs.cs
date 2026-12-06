using UnityEngine;

namespace CityX.World
{
    /// <summary>The game's world object, which the homes' lookups by world position take: here rooms are asked for by building, so it finds nothing.</summary>
    public sealed class CityWorld
    {
        public int BuildingCount => 0;

        public BuildingSite Building(int id) => BuildingSite.None;

        public Plan.PlanWorld Plan => null;

        public bool TryBuildingAt(Vector3 at, out BuildingSite site, double margin = 0.0)
        {
            site = BuildingSite.None;
            return false;
        }
    }

    /// <summary>A stretch of a wall the facade keeps clear (Footbridges.cs): what a tunnel's mouths are told to the facade as.</summary>
    public readonly struct FacadeClearing
    {
        public readonly float U0, U1, Y0, Y1;

        public FacadeClearing(float u0, float u1, float y0, float y1)
        {
            U0 = u0;
            U1 = u1;
            Y0 = y0;
            Y1 = y1;
        }
    }

    /// <summary>The footbridges' wall frames, which only a balcony door's place in the world asks for: not needed to lay a floor out.</summary>
    public static class Footbridges
    {
        public const int DoorUnitBase = 1000;

        public static void WallFrame(BuildingSite site, WindowGrid.Wall wall, out Vector2 start, out Vector2 run, out Vector2 outward, out float length)
        {
            start = run = outward = default;
            length = 0.0f;
        }
    }
}
