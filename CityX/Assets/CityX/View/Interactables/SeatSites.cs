using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// A place to sit drawn into the city: the middle of its front edge, on the seat's top (a body sits back from it as far as its
    /// thighs are long: PlayerSitting.BackFromEdge), the way a sitter faces (level), and what it is called. A seat with no back has a
    /// place for each side it can be sat on from.
    /// </summary>
    public readonly struct SeatSite
    {
        public readonly Vector3 At;
        public readonly Vector3 Facing;
        public readonly string Name;

        public SeatSite(Vector3 at, Vector3 facing, string name)
        {
            At = at;
            Facing = facing;
            Name = name;
        }
    }

    /// <summary>
    /// WHERE THE SEATS OF THE STREETS AND ROOFS ARE (owner, 2026-12-10: "make it so you can press E to sit on chairs/couches/seats"), chunk
    /// by chunk, as the chunks that draw them say. The benches, chairs and sofas out of doors are drawn into the chunk's mesh, not objects:
    /// whatever draws one (CityProps) notes each place to sit on it here as it draws it, so a seat that can be sat on is always one that is
    /// there, grown and turned as it was drawn. SeatTargets stands the ones near the player as things E works on.
    /// </summary>
    public static class SeatSites
    {
        public const string Bench = "Bench", Chair = "Chair", Sofa = "Sofa", Seat = "Seat", LoungeChair = "Lounge chair";

        private static readonly SitesByChunk<SeatSite> Sites = new SitesByChunk<SeatSite>(site => site.At);

        /// <summary>The chunk being built on this thread: its seats so far, and where it stands. Null while nothing asks (a far chunk, a storey, a capture).</summary>
        [ThreadStatic] private static List<SeatSite> _noting;
        [ThreadStatic] private static List<SeatSite> _scratch;
        [ThreadStatic] private static Vector3 _origin;

        /// <summary>How many seats the chunk being built has noted (to grow those noted since: <see cref="Grow"/>).</summary>
        public static int Noted => _noting != null ? _noting.Count : 0;

        /// <summary>A chunk standing at <paramref name="origin"/> begins to be built on this thread; its seats are kept when <paramref name="wanted"/>.</summary>
        public static void Begin(Vector3 origin, bool wanted)
        {
            _noting = wanted ? (_scratch ?? (_scratch = new List<SeatSite>())) : null;
            _noting?.Clear();
            _origin = origin;
        }

        /// <summary>The chunk is built: what it noted is its seats from now on (none: it has none, or is the distant version).</summary>
        public static void End(int chunkX, int chunkY)
        {
            Sites.Report(chunkX, chunkY, _noting);
            _noting = null;
        }

        /// <summary>
        /// A place to sit on what is being drawn into <paramref name="buffer"/>: the middle of its front edge at (x, y, z), on the
        /// seat's top, and the way a sitter faces (fx, fz), in the buffer's frame as it stands.
        /// </summary>
        internal static void Note(MeshBuffer buffer, string name, float x, float y, float z, float fx, float fz)
        {
            if (_noting == null)
            {
                return;
            }
            Vector3 at = buffer.FramePoint(new Vector3(x, y, z));
            Vector3 facing = buffer.FramePoint(new Vector3(x + fx, y, z + fz)) - at;
            facing.y = 0.0f;
            _noting.Add(new SeatSite(_origin + at, facing.normalized, name));
        }

        /// <summary>The seats noted since <paramref name="from"/> moved as CityProps.Grow moves what was drawn with them: <paramref name="size"/> times as far from <paramref name="about"/> (a point of the buffer, as its frame put it).</summary>
        public static void Grow(int from, Vector3 about, float size)
        {
            if (_noting == null)
            {
                return;
            }
            Vector3 pivot = _origin + about;
            for (int i = from; i < _noting.Count; i++)
            {
                SeatSite site = _noting[i];
                _noting[i] = new SeatSite(pivot + (site.At - pivot) * size, site.Facing, site.Name);
            }
        }

        public static void Near(Vector3 point, float reach, List<SeatSite> into) => Sites.Near(point, reach, into);

        public static void Clear() => Sites.Clear();
    }
}
