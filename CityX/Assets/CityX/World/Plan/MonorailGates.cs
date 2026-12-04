using System;

namespace CityX.World.Plan
{
    /// <summary>
    /// A GATE BLOCK: a block of a few storeys standing astride the street between two stations, the trains running through it without
    /// stopping (docs/LAYERED_CITY_PLAN.md, trains through buildings). As narrow as the two beams' trains let it be, a deck under the
    /// beams, an arcade either side of them, storeys over them. Laid by <see cref="MonorailPlanner"/> from the plan alone.
    /// </summary>
    public sealed class MonorailGate
    {
        public int Id, Line;

        /// <summary>Its middle: how far along its line, where, and which way the line runs through it (it stands only where the line is straight).</summary>
        public double S;
        public Vec2 P, Along;

        /// <summary>The top of the beams through it, and the street under its middle.</summary>
        public double Top, Ground;

        /// <summary>Half its length along the line, how many storeys it has over the trains, and which of the blocks' looks it wears.</summary>
        public double HalfLength;
        public int Storeys, Look;

        /// <summary>The deck under the beams is this deep; the ceiling over the trains this far over their doorway's top.</summary>
        public const double Deck = 0.6, OverTheDoorway = 0.3;

        /// <summary>The share of the places a gate could stand that have one, the least distance from one to the next, and how many storeys.</summary>
        public const double Share = 0.3, Apart = 420.0;
        public const int FewestStoreys = 3, MostStoreys = 9;

        /// <summary>Half the width of the trains' doorway, and from the line's middle to the outside of its long walls.</summary>
        public static double PortalHalf => MonorailNetwork.BeamOut + MonorailNetwork.CarHalfWidth + StationShape.PortalBeside;
        public static double HalfWidth => PortalHalf + StationShape.BlockWall;

        /// <summary>The underside of its deck, the top of the trains' doorway, the ceiling over the trains, and the top of its roof.</summary>
        public double Under => Top - MonorailNetwork.BeamDepth - Deck;
        public double DoorTop => Top + MonorailNetwork.CarHeight + StationShape.PortalOver;
        public double Ceiling => DoorTop + OverTheDoorway;
        public double BlockTop => Ceiling + StationShape.BlockFloor + Storeys * StationShape.BlockStorey;

        /// <summary>A point of it: so far along the line from its middle, so far to the left of it.</summary>
        public Vec2 At(double along, double left) => P + Along * along + Along.Perp * left;
    }
}
