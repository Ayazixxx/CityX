using System;
using System.Collections.Generic;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// What the chunks say stands in them (the street lights with power, the wall lamps), kept chunk by chunk for whoever asks what is near
    /// a point. The chunks say it on the streamer's worker threads; a chunk is a pure function of the city, so what it says twice is the
    /// same, and what is kept for a chunk long gone costs a few numbers and is never asked for (only what is near the eye is, and those
    /// chunks are built).
    /// </summary>
    public sealed class SitesByChunk<T>
    {
        private readonly Dictionary<Vector2Int, T[]> _byChunk = new Dictionary<Vector2Int, T[]>();
        private readonly Func<T, Vector3> _at;

        /// <param name="at">Where a site is, in the world's own coordinates.</param>
        public SitesByChunk(Func<T, Vector3> at)
        {
            _at = at;
        }

        /// <summary>A chunk's sites (none: the chunk is forgotten).</summary>
        public void Report(int chunkX, int chunkY, List<T> sites)
        {
            lock (_byChunk)
            {
                var key = new Vector2Int(chunkX, chunkY);
                if (sites == null || sites.Count == 0)
                {
                    _byChunk.Remove(key);
                }
                else
                {
                    _byChunk[key] = sites.ToArray();
                }
            }
        }

        /// <summary>The sites within <paramref name="reach"/> metres of a point, added to <paramref name="into"/>.</summary>
        public void Near(Vector3 eye, float reach, List<T> into)
        {
            float size = (float)PlanWorld.ChunkSize;
            int x0 = Mathf.FloorToInt((eye.x - reach) / size), x1 = Mathf.FloorToInt((eye.x + reach) / size);
            int y0 = Mathf.FloorToInt((eye.z - reach) / size), y1 = Mathf.FloorToInt((eye.z + reach) / size);
            float reachSquared = reach * reach;
            lock (_byChunk)
            {
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        if (!_byChunk.TryGetValue(new Vector2Int(x, y), out T[] sites))
                        {
                            continue;
                        }
                        foreach (T site in sites)
                        {
                            if ((_at(site) - eye).sqrMagnitude <= reachSquared)
                            {
                                into.Add(site);
                            }
                        }
                    }
                }
            }
        }

        /// <summary>Forgets everything (a new world; a test).</summary>
        public void Clear()
        {
            lock (_byChunk)
            {
                _byChunk.Clear();
            }
        }
    }
}
