using System;
using System.Collections.Generic;

namespace CityX.World.Plan
{
    /// <summary>What the open middle of a block is (BlockInteriors).</summary>
    public enum CourtRole
    {
        /// <summary>A paved court between the buildings: seats, planters, dead trees. A pedestrian place.</summary>
        Court = 0,

        /// <summary>A car park behind the buildings (the plan gives it a parking lot of its own).</summary>
        Parking = 1,

        /// <summary>A fenced service yard: bare concrete, bins, crates.</summary>
        Yard = 2,

        /// <summary>Waste ground: earth and rubble behind a fence.</summary>
        Vacant = 3,

        /// <summary>The lane round a group of buildings standing in the middle of the block.</summary>
        Lane = 4,
    }

    /// <summary>An open piece of ground inside a block, behind its buildings.</summary>
    public sealed class BlockCourt
    {
        public Vec2[] Poly;
        public CourtRole Role;
        public int Seed;
    }

    /// <summary>An alley: a strip of the block left open between its lots, from <see cref="A"/> to <see cref="B"/>.</summary>
    public sealed class BlockAlley
    {
        public Vec2 A;
        public Vec2 B;
        public double Width;

        /// <summary>Whether each end opens onto a street's pavement (the block's lot line); the other kind of end meets another alley, a court or a lot.</summary>
        public bool OpenA;
        public bool OpenB;

        public int Seed;

        public Vec2 Dir => (B - A).Normalized;

        public double Length => (B - A).Length;

        /// <summary>The strip's four corners, counter-clockwise.</summary>
        public Vec2[] Poly()
        {
            Vec2 side = Dir.Perp * (Width * 0.5);
            return new[] { A - side, B - side, B + side, A + side };
        }
    }
}
