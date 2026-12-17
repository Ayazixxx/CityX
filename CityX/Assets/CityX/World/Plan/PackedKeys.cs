using System.Collections.Generic;

namespace CityX.World.Plan
{
    /// <summary>
    /// How a table is looked up by two whole numbers packed into one long (a grid's cell by its column and row, a path's piece by path and
    /// number). .NET hashes a long as its two halves exclusive-ored, so cell (40, 41) falls together with (41, 40), (0, 1) and every other
    /// whose halves differ by the same bits: a city-wide grid had hundreds of cells to a bucket, and a third of the plan's time went on walking
    /// them (2026-12-17). Every table keyed that way takes <see cref="Same"/>. It changes only how fast a thing is found: what such a table
    /// holds, and the order it is gone through in (the order it was put in), are the same.
    /// </summary>
    public sealed class PackedKeys : IEqualityComparer<long>
    {
        public static readonly PackedKeys Same = new PackedKeys();

        private PackedKeys()
        {
        }

        public bool Equals(long a, long b) => a == b;

        public int GetHashCode(long key) => unchecked((int)(((ulong)key * 0x9E3779B97F4A7C15UL) >> 32));
    }
}
