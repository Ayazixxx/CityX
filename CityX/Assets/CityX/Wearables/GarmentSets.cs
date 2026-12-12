using System.Collections.Generic;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// THE CLOTHES OF ONE SET, COMBINED ONCE (SkinnedGarmentCombiner): all who wear the same garments, put on in the same order, draw the same mesh, as
    /// the skin under them is shared (BodyCover). Each body made its own before, one more with every garment it put on, and nothing destroyed them: a
    /// street of hobos coming and going left some megabytes behind for each (2026-12-03, docs/PERFORMANCE.md). A set nobody wears any more is kept for
    /// the next who does, up to <see cref="Spares"/> of them; then the one unworn the longest goes.
    /// </summary>
    public static class GarmentSets
    {
        public const int Spares = 40;

        private sealed class Set
        {
            public Mesh[] Garments;
            public Mesh Combined;
            public int Wearers;
        }

        /// <summary>The unworn ones in the order they were taken off.</summary>
        private static readonly List<Set> Sets = new List<Set>();

        /// <summary>How many combined meshes are kept, worn or spare (for tests).</summary>
        public static int Count => Sets.Count;

        /// <summary>One more wears <paramref name="garments"/>, in this order: their combined mesh, made by <paramref name="combine"/> if there is none.</summary>
        public static Mesh Wear(Mesh[] garments, System.Func<Mesh> combine)
        {
            Set worn = null;
            foreach (Set set in Sets)
            {
                if (set.Combined != null && IsOf(set, garments))
                {
                    worn = set;
                    break;
                }
            }
            if (worn == null)
            {
                worn = new Set { Garments = garments, Combined = combine() };
                Sets.Add(worn);
            }
            worn.Wearers++;
            return worn.Combined;
        }

        /// <summary>One fewer draws <paramref name="combined"/> (what <see cref="Wear"/> gave; null is nothing).</summary>
        public static void TakeOff(Mesh combined)
        {
            int at = combined != null ? Sets.FindIndex(set => set.Combined == combined) : -1;
            if (at < 0 || --Sets[at].Wearers > 0)
            {
                return;
            }
            Set off = Sets[at];
            Sets.RemoveAt(at);
            Sets.Add(off);
            int spare = 0;
            for (int i = Sets.Count - 1; i >= 0; i--)
            {
                if (Sets[i].Wearers <= 0 && ++spare > Spares)
                {
                    if (Application.isPlaying) Object.Destroy(Sets[i].Combined); else Object.DestroyImmediate(Sets[i].Combined);
                    Sets.RemoveAt(i);
                }
            }
        }

        private static bool IsOf(Set set, Mesh[] garments)
        {
            if (set.Garments.Length != garments.Length)
            {
                return false;
            }
            for (int i = 0; i < garments.Length; i++)
            {
                if (!ReferenceEquals(set.Garments[i], garments[i]))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
