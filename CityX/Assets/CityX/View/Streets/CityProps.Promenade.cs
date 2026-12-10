using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// The promenades' and squares' bigger pieces (docs/OPEN_SPACE.md section 13; owner, 2026-12-10, with pictures of a tiled boulevard with
    /// trees in long beds, a school square of block tables under sails and a pocket park of lawns with red chairs and curved benches): a long
    /// kerbed bed of trees with a seat along each side, a concrete table with a block bench either side, a moulded lounge chair, a curved
    /// timber bench. Drawn at the player's size (a seat 0.6 m up, a table a metre), each with its own +x the way (cos, sin).
    /// </summary>
    public static partial class CityProps
    {
        /// <summary>Lounge chairs: red, mostly; one in four orange.</summary>
        private static readonly Color[] LoungeColours =
        {
            new Color(0.80f, 0.12f, 0.10f), new Color(0.80f, 0.12f, 0.10f), new Color(0.78f, 0.14f, 0.12f), new Color(0.90f, 0.42f, 0.10f),
        };

        /// <summary>A curved bench's arc: its radius, metres, and the angles (radians) its five lengths stand at.</summary>
        private const float ArcRadius = 3.6f;

        private static readonly float[] ArcAngles = { -0.42f, -0.21f, 0.0f, 0.21f, 0.42f };

        /// <summary>A sitter takes this much of a long seat, metres.</summary>
        private const float SeatStride = 1.1f;

        /// <summary>
        /// A long bed of trees: a concrete kerb half a metre high round dry earth, two dead trees standing in it, and a timber seat along each
        /// long side. <paramref name="halfLength"/> along its own +x, <paramref name="halfWidth"/> out to the seats' edges.
        /// </summary>
        public static void AddTreeBed(MeshBuffer b, float cx, float cz, float y, float cos, float sin, float halfLength, float halfWidth, int seed)
        {
            Color32 saved = b.Look;
            float bed = halfWidth - 0.38f;
            AddPlanter(b, cx, cz, y, halfLength, bed, 0.5f, cos, sin);
            b.Look = Wood;
            foreach (float side in new[] { -1.0f, 1.0f })
            {
                float lz = side * (bed + 0.18f);
                AddTurnedBox(b, cx - lz * sin, cz + lz * cos, halfLength - 0.25f, 0.2f, cos, sin, y + 0.52f, y + 0.6f, true);
                // A place every stride along the seat, back to the bed.
                int places = Mathf.Max(1, Mathf.FloorToInt((halfLength - 0.25f) * 2.0f / SeatStride));
                for (int k = 0; k < places; k++)
                {
                    Seat(b, SeatSites.Bench, cx, cz, cos, sin, (k - (places - 1) * 0.5f) * SeatStride, lz + side * 0.2f, y + 0.6f, 0.0f, side);
                }
            }
            b.Look = saved;
            foreach (float along in new[] { -0.5f, 0.5f })
            {
                float lx = along * halfLength;
                AddDeadTree(b, cx + lx * cos, cz + lx * sin, y + 0.42f, seed + (along < 0.0f ? 0 : 7));
            }
        }

        /// <summary>A concrete table a metre high on two block legs, and a block bench along each side of it (the school square's).</summary>
        public static void AddBlockTable(MeshBuffer b, float cx, float cz, float y, float cos, float sin)
        {
            Color32 saved = b.Look;
            b.Look = Concrete;
            foreach (float leg in new[] { -0.8f, 0.8f })
            {
                AddTurnedBox(b, cx + leg * cos, cz + leg * sin, 0.12f, 0.38f, cos, sin, y, y + 0.94f);
            }
            AddTurnedBox(b, cx, cz, 1.1f, 0.45f, cos, sin, y + 0.94f, y + 1.06f, true);
            b.Look = DarkConcrete;
            foreach (float side in new[] { -0.86f, 0.86f })
            {
                AddTurnedBox(b, cx - side * sin, cz + side * cos, 1.0f, 0.22f, cos, sin, y, y + 0.6f);
                // Two to a bench, facing the table: the bench's edge on the table's side is its front.
                float front = side - Mathf.Sign(side) * 0.22f;
                Seat(b, SeatSites.Bench, cx, cz, cos, sin, -0.5f, front, y + 0.6f, 0.0f, -Mathf.Sign(side));
                Seat(b, SeatSites.Bench, cx, cz, cos, sin, 0.5f, front, y + 0.6f, 0.0f, -Mathf.Sign(side));
            }
            b.Look = saved;
        }

        /// <summary>A moulded lounge chair, low and deep, in the park's red: a block of a seat and a back standing behind it (+x is where it looks).</summary>
        public static void AddLoungeChair(MeshBuffer b, float cx, float cz, float y, float cos, float sin, int seed)
        {
            Color32 saved = b.Look;
            b.Look = SurfaceLook.Pack(LoungeColours[(int)(Hash(seed, 3, 107) % (uint)LoungeColours.Length)], (int)WallMaterial.Plaster, 0.3f);
            AddTurnedBox(b, cx + 0.05f * cos, cz + 0.05f * sin, 0.4f, 0.42f, cos, sin, y, y + 0.48f);
            float back = -0.38f;
            AddTurnedBox(b, cx + back * cos, cz + back * sin, 0.09f, 0.42f, cos, sin, y + 0.48f, y + 1.15f);
            foreach (float side in new[] { -0.46f, 0.46f })
            {
                AddTurnedBox(b, cx + 0.02f * cos - side * sin, cz + 0.02f * sin + side * cos, 0.36f, 0.05f, cos, sin, y + 0.48f, y + 0.74f);
            }
            b.Look = saved;
            Seat(b, SeatSites.LoungeChair, cx, cz, cos, sin, 0.45f, 0.0f, y + 0.48f, 1.0f, 0.0f);
        }

        /// <summary>
        /// A curved timber bench without a back: five lengths of it round an arc, on a concrete base. Its own +x runs along its chord; it
        /// curves toward its own -z, the side whoever sits on it faces.
        /// </summary>
        public static void AddArcBench(MeshBuffer b, float cx, float cz, float y, float cos, float sin)
        {
            Color32 saved = b.Look;
            float half = ArcRadius * 0.105f + 0.04f;   // half a length: half the arc between two of them, and a little to close the joint
            foreach (float angle in ArcAngles)
            {
                float lx = ArcRadius * Mathf.Sin(angle), lz = ArcRadius * Mathf.Cos(angle) - ArcRadius;
                // The length's own +x: the arc's tangent here, turned with the bench.
                float tx = Mathf.Cos(angle), tz = -Mathf.Sin(angle);
                float c = tx * cos - tz * sin, s = tx * sin + tz * cos;
                float px = cx + lx * cos - lz * sin, pz = cz + lx * sin + lz * cos;
                b.Look = Concrete;
                AddTurnedBox(b, px, pz, half, 0.2f, c, s, y, y + 0.5f);
                b.Look = Wood;
                AddTurnedBox(b, px, pz, half, 0.3f, c, s, y + 0.5f, y + 0.6f, true);
                // The length's own -z is its front: the inside of the curve.
                Seat(b, SeatSites.Bench, cx, cz, cos, sin, lx - 0.3f * Mathf.Sin(angle), lz - 0.3f * Mathf.Cos(angle), y + 0.6f, -Mathf.Sin(angle), -Mathf.Cos(angle));
            }
            b.Look = saved;
        }
    }
}
