using System;

namespace CityX.World.Plan
{
    /// <summary>
    /// Where the sky hub stands (docs/SKY_HUB.md): a round island as high as the clouds, reached by the tutorial's ending and nothing built
    /// (owner, 2026-11-30: "remove the giant staircase from the hub for now just have the floating island in the sky you teleport to at the end
    /// of tutorial"). It floats beside the spawn, on the far side of it from Old Guy's house, far enough off that neither the house nor anywhere
    /// the new character's fall can land is under it. A pure function of the plan, so every machine puts it in the same place.
    /// </summary>
    public readonly struct SkyHubPlan
    {
        /// <summary>The island's top over the ground at the spawn, metres: cloud height (Character.CloudLayer.HeightMetres; the tests hold them together).</summary>
        public const double IslandHeight = 1500.0;

        public const double IslandRadius = 300.0;

        /// <summary>The island's edge stays this far, in plan, from the house and from where the fall can land: a body falls from the sky to there.</summary>
        public const double ClearOfTheFall = 15.0;

        /// <summary>How far from the spawn the fall can land, metres (Character.IntroCutscene.LandingReach; the tests hold them together).</summary>
        public const double LandingReach = 40.0;

        public readonly bool Found;

        /// <summary>The island's middle.</summary>
        public readonly double CentreX, CentreZ;

        /// <summary>The ground at the spawn: the island's top is <see cref="IslandHeight"/> over it.</summary>
        public readonly double GroundHeight;

        public SkyHubPlan(double centreX, double centreZ, double groundHeight)
        {
            Found = true;
            CentreX = centreX;
            CentreZ = centreZ;
            GroundHeight = groundHeight;
        }

        public double IslandTop => GroundHeight + IslandHeight;

        /// <summary>
        /// The island for a world that starts at the spawn: its middle straight out from the house's through the spawn (east of the spawn in a
        /// world without the house), its edge <see cref="ClearOfTheFall"/> past the furthest the fall can land, and further if a corner of the
        /// house's land would otherwise come under it.
        /// </summary>
        public static SkyHubPlan Find(PlanFields fields, double spawnX, double spawnZ, in TutorialLot house)
        {
            var spawn = new Vec2(spawnX, spawnZ);
            Vec2[] houseCorners = house.Found ? house.Corners() : Array.Empty<Vec2>();
            var away = new Vec2(1.0, 0.0);
            if (house.Found)
            {
                Vec2 fromHouse = spawn - PlanMath.Centroid(houseCorners);
                if (fromHouse.Length > 1e-6) away = fromHouse.Normalized;
            }
            double clear = IslandRadius + ClearOfTheFall;
            double distance = clear + LandingReach;
            foreach (Vec2 corner in houseCorners)
            {
                // Along the line from the spawn, the nearest the middle may come to this corner.
                Vec2 d = corner - spawn;
                double along = Vec2.Dot(d, away), across2 = Vec2.Dot(d, d) - along * along;
                if (across2 < clear * clear) distance = Math.Max(distance, along + Math.Sqrt(clear * clear - across2));
            }
            Vec2 centre = spawn + away * distance;
            return new SkyHubPlan(centre.X, centre.Y, fields.Height(spawnX, spawnZ));
        }
    }
}
