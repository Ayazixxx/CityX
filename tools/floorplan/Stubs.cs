using UnityEngine;

namespace CityX.World
{
    /// <summary>The game's world object, which the homes' lookups by world position take: here rooms are asked for by building, so it finds nothing.</summary>
    public sealed class CityWorld
    {
        public int BuildingCount => 0;

        public Plan.PlanWorld Plan => null;

        public bool TryBuildingAt(Vector3 at, out BuildingSite site, double margin = 0.0)
        {
            site = BuildingSite.None;
            return false;
        }
    }

    /// <summary>The footbridges' wall frames, which only a balcony door's place in the world asks for: not needed to lay a floor out.</summary>
    public static class Footbridges
    {
        public static void WallFrame(BuildingSite site, WindowGrid.Wall wall, out Vector2 start, out Vector2 run, out Vector2 outward, out float length)
        {
            start = run = outward = default;
            length = 0.0f;
        }
    }
}
