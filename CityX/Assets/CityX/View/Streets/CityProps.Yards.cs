using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// What stands in the alleys and yards inside a block (World/Ground/BlockGrounds): fences of four kinds, a span at a time, and the dumpsters,
    /// crates and pallets against their walls. All boxes and quads in the chunk's own mesh.
    /// </summary>
    public static partial class CityProps
    {
        /// <summary>A fence's posts stand this far apart at the most, metres.</summary>
        public const float FenceSpan = 2.4f;

        private static readonly Color[] SheetPaints =
        {
            new Color(0.47f, 0.30f, 0.20f), new Color(0.36f, 0.42f, 0.46f), new Color(0.30f, 0.40f, 0.33f), new Color(0.55f, 0.53f, 0.50f),
        };

        private static readonly Color[] Timbers =
        {
            new Color(0.44f, 0.32f, 0.21f), new Color(0.36f, 0.27f, 0.19f), new Color(0.52f, 0.43f, 0.31f),
        };

        /// <summary>How tall a fence of a kind stands, metres.</summary>
        public static float FenceHeight(FenceKind kind)
        {
            switch (kind)
            {
                case FenceKind.Concrete: return 2.0f;
                case FenceKind.Planks: return 1.9f;
                case FenceKind.Corrugated: return 2.4f;
                default: return (float)FenceRun.Height;
            }
        }

        /// <summary>
        /// One span of a fence from the foot of one post (<paramref name="a"/>) to the foot of the next (<paramref name="c"/>), following the
        /// ground between them: the post at a (and at c, for a run's last span), and its panel, unless the span is a gate's gap
        /// (<paramref name="open"/>), which keeps its posts alone.
        /// </summary>
        public static void AddFenceSpan(MeshBuffer b, Vector3 a, Vector3 c, FenceKind kind, int seed, bool open, bool lastPost)
        {
            Color32 saved = b.Look;
            float h = FenceHeight(kind);
            Vector3 run = c - a;
            var flat = new Vector3(run.x, 0.0f, run.z);
            if (flat.sqrMagnitude < 1e-6f) return;
            Vector3 side = Vector3.Cross(Vector3.up, flat.normalized);

            b.Look = kind == FenceKind.Concrete ? DarkConcrete : kind == FenceKind.Planks ? Wood : DarkMetal;
            float post = kind == FenceKind.Concrete ? 0.11f : 0.05f;
            float over = open ? 0.25f : 0.06f;   // a gate's posts stand a little taller
            b.AddBox(new Vector3(a.x - post, a.y - 0.15f, a.z - post), new Vector3(a.x + post, a.y + h + over, a.z + post));
            if (lastPost)
            {
                b.AddBox(new Vector3(c.x - post, c.y - 0.15f, c.z - post), new Vector3(c.x + post, c.y + h + over, c.z + post));
            }
            if (open)
            {
                b.Look = saved;
                return;
            }

            switch (kind)
            {
                case FenceKind.Corrugated:
                    b.Look = SurfaceLook.Pack(SheetPaints[(int)(Hash(seed, 1, 211) % (uint)SheetPaints.Length)], (int)WallMaterial.Metal, 0.75f);
                    AddFencePanel(b, a, c, side, 0.06f, h, 0.02f);
                    break;
                case FenceKind.Concrete:
                    b.Look = Concrete;
                    AddFencePanel(b, a, c, side, -0.1f, h - 0.12f, 0.06f);
                    b.Look = DarkConcrete;
                    AddFencePanel(b, a, c, side, h - 0.12f, h, 0.09f);
                    break;
                case FenceKind.Planks:
                    b.Look = SurfaceLook.Pack(Timbers[(int)(Hash(seed, 2, 223) % (uint)Timbers.Length)], (int)WallMaterial.Metal, 0.7f);
                    AddFencePanel(b, a, c, side, 0.05f, h - 0.08f * Unit(seed, (int)(a.x * 7.0f), 227), 0.025f);
                    break;
                default:
                    b.Look = DarkMetal;
                    AddBeam(b, a + Vector3.up * 0.22f, c + Vector3.up * 0.22f, 0.025f);
                    AddBeam(b, a + Vector3.up * (h - 0.12f), c + Vector3.up * (h - 0.12f), 0.025f);
                    int bars = Mathf.Max(2, Mathf.RoundToInt(flat.magnitude / 0.38f));
                    for (int k = 1; k < bars; k++)
                    {
                        Vector3 foot = Vector3.Lerp(a, c, (float)k / bars);
                        b.AddBox(new Vector3(foot.x - 0.014f, foot.y + 0.1f, foot.z - 0.014f), new Vector3(foot.x + 0.014f, foot.y + h, foot.z + 0.014f));
                    }
                    break;
            }
            b.Look = saved;
        }

        /// <summary>A panel between two feet, from <paramref name="bottom"/> to <paramref name="top"/> over each, <paramref name="half"/> thick either side: both faces and the top.</summary>
        private static void AddFencePanel(MeshBuffer b, Vector3 a, Vector3 c, Vector3 side, float bottom, float top, float half)
        {
            Vector3 s = side * half, up0 = Vector3.up * bottom, up1 = Vector3.up * top;
            float length = (c - a).magnitude, height = top - bottom;
            b.AddQuad(a + s + up0, c + s + up0, c + s + up1, a + s + up1, side, new Vector2(0, 0), new Vector2(length, 0), new Vector2(length, height), new Vector2(0, height));
            b.AddQuad(c - s + up0, a - s + up0, a - s + up1, c - s + up1, -side, new Vector2(0, 0), new Vector2(length, 0), new Vector2(length, height), new Vector2(0, height));
            b.AddQuad(a - s + up1, a + s + up1, c + s + up1, c - s + up1, Vector3.up, new Vector2(0, 0), new Vector2(half * 2.0f, 0), new Vector2(half * 2.0f, length), new Vector2(0, length));
        }

        /// <summary>A dumpster against a wall: a steel bin 2 m long with a sloping lid in two halves, one sometimes thrown open.</summary>
        public static void AddDumpster(MeshBuffer b, float cx, float cz, float y, float cos, float sin, int seed)
        {
            Color32 saved = b.Look;
            Color paint = Hash(seed, 3, 229) % 3U == 0U ? new Color(0.16f, 0.27f, 0.38f) : Hash(seed, 3, 229) % 3U == 1U ? new Color(0.17f, 0.33f, 0.22f) : new Color(0.42f, 0.22f, 0.16f);
            b.Look = SurfaceLook.Pack(paint, (int)WallMaterial.Metal, 0.75f);
            AddTurnedBox(b, cx, cz, 1.0f, 0.6f, cos, sin, y + 0.12f, y + 1.25f);
            b.Look = DarkMetal;
            AddTurnedBox(b, cx, cz, 1.04f, 0.64f, cos, sin, y + 1.25f, y + 1.33f);
            // The wheels' blocks at the corners.
            foreach (int sx in new[] { -1, 1 })
            {
                foreach (int sz in new[] { -1, 1 })
                {
                    float lx = sx * 0.85f, lz = sz * 0.48f;
                    AddTurnedBox(b, cx + lx * cos - lz * sin, cz + lx * sin + lz * cos, 0.08f, 0.08f, cos, sin, y, y + 0.12f);
                }
            }
            if (Unit(seed, 4, 233) < 0.35f)
            {
                // One lid thrown back against the wall behind.
                float lx = -0.5f, lz = -0.62f;
                AddTurnedBox(b, cx + lx * cos - lz * sin, cz + lx * sin + lz * cos, 0.5f, 0.03f, cos, sin, y + 1.3f, y + 2.2f);
            }
            b.Look = saved;
        }

        private static readonly Color[] Tarps =
        {
            new Color(0.16f, 0.30f, 0.52f), new Color(0.24f, 0.38f, 0.26f), new Color(0.50f, 0.48f, 0.44f), new Color(0.62f, 0.36f, 0.14f),
        };

        /// <summary>A ridge tent of tarpaulin, 2.6 m long: two sloping sides and a closed back, its front open. Seen from inside too.</summary>
        public static void AddTent(MeshBuffer b, float cx, float cz, float y, float cos, float sin, int seed)
        {
            Color32 saved = b.Look;
            b.Look = SurfaceLook.Pack(Tarps[(int)(Hash(seed, 9, 269) % (uint)Tarps.Length)], (int)WallMaterial.Plaster, 0.85f);
            float hx = 1.3f, hz = 1.0f, ridge = 1.35f + 0.25f * Unit(seed, 10, 271);
            Vector3 P(float x, float z, float h) => new Vector3(cx + x * cos - z * sin, y + h, cz + x * sin + z * cos);
            Vector3 a0 = P(-hx, -hz, 0.0f), a1 = P(hx, -hz, 0.0f), c0 = P(-hx, hz, 0.0f), c1 = P(hx, hz, 0.0f), r0 = P(-hx, 0.0f, ridge), r1 = P(hx, 0.0f, ridge);
            void Sheet(Vector3 p, Vector3 q, Vector3 r, Vector3 s)
            {
                Vector3 n = Vector3.Cross(q - p, s - p).normalized;
                b.AddQuad(p, q, r, s, n, new Vector2(0, 0), new Vector2(2.6f, 0), new Vector2(2.6f, 1.7f), new Vector2(0, 1.7f));
                b.AddQuad(s, r, q, p, -n, new Vector2(0, 1.7f), new Vector2(2.6f, 1.7f), new Vector2(2.6f, 0), new Vector2(0, 0));
            }
            Sheet(a0, a1, r1, r0);
            Sheet(c1, c0, r0, r1);
            Vector3 back = Vector3.Cross(r0 - a0, c0 - a0).normalized;
            b.AddTriangle(a0, r0, c0, back, new Vector2(0, 0), new Vector2(1, 1.4f), new Vector2(2, 0));
            b.AddTriangle(c0, r0, a0, -back, new Vector2(2, 0), new Vector2(1, 1.4f), new Vector2(0, 0));
            b.Look = saved;
        }

        /// <summary>A steel drum, burnt black at the rim: what a camp keeps a fire in.</summary>
        public static void AddBarrel(MeshBuffer b, float cx, float cz, float y, int seed)
        {
            Color32 saved = b.Look;
            b.Look = SurfaceLook.Pack(Unit(seed, 11, 277) < 0.5f ? new Color(0.36f, 0.20f, 0.13f) : new Color(0.18f, 0.24f, 0.30f), (int)WallMaterial.Metal, 0.9f);
            // An eight-sided drum and its rim: two boxes, one turned on the other, had their tops at one height and flickered.
            AddDrum(b, cx, cz, 0.29f, y, y + 0.84f);
            b.Look = DarkMetal;
            AddDrum(b, cx, cz, 0.31f, y + 0.84f, y + 0.90f);
            b.Look = saved;
        }

        /// <summary>An eight-sided upright drum: its sides and its top.</summary>
        private static void AddDrum(MeshBuffer b, float cx, float cz, float radius, float y0, float y1)
        {
            var rim = new Vector3[8];
            for (int k = 0; k < 8; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 0.25f;
                rim[k] = new Vector3(cx + radius * Mathf.Cos(a), 0.0f, cz + radius * Mathf.Sin(a));
            }
            float side = 2.0f * radius * Mathf.Sin(Mathf.PI / 8.0f), height = y1 - y0;
            for (int k = 0; k < 8; k++)
            {
                Vector3 p = rim[k], q = rim[(k + 1) % 8];
                Vector3 outward = new Vector3((p.x + q.x) * 0.5f - cx, 0.0f, (p.z + q.z) * 0.5f - cz).normalized;
                b.AddQuad(new Vector3(p.x, y0, p.z), new Vector3(q.x, y0, q.z), new Vector3(q.x, y1, q.z), new Vector3(p.x, y1, p.z), outward,
                    new Vector2(0, 0), new Vector2(side, 0), new Vector2(side, height), new Vector2(0, height));
            }
            var centre = new Vector3(cx, y1, cz);
            for (int k = 0; k < 8; k++)
            {
                Vector3 p = rim[k], q = rim[(k + 1) % 8];
                b.AddTriangle(centre, new Vector3(q.x, y1, q.z), new Vector3(p.x, y1, p.z), Vector3.up,
                    new Vector2(0, 0), new Vector2(q.x - cx, q.z - cz), new Vector2(p.x - cx, p.z - cz));
            }
        }

        /// <summary>A stack of crates: two or three boxes, the top one askew.</summary>
        public static void AddCrates(MeshBuffer b, float cx, float cz, float y, float cos, float sin, int seed)
        {
            Color32 saved = b.Look;
            b.Look = SurfaceLook.Pack(Timbers[(int)(Hash(seed, 5, 239) % (uint)Timbers.Length)], (int)WallMaterial.Metal, 0.65f);
            AddTurnedBox(b, cx, cz, 0.55f, 0.55f, cos, sin, y, y + 0.9f);
            float turn = 0.5f * (Unit(seed, 6, 241) - 0.5f);
            float c2 = cos * Mathf.Cos(turn) - sin * Mathf.Sin(turn), s2 = sin * Mathf.Cos(turn) + cos * Mathf.Sin(turn);
            AddTurnedBox(b, cx + 0.05f * cos, cz + 0.05f * sin, 0.45f, 0.45f, c2, s2, y + 0.9f, y + 1.65f);
            if (Unit(seed, 7, 251) < 0.5f)
            {
                AddTurnedBox(b, cx + 1.0f * cos, cz + 1.0f * sin, 0.4f, 0.4f, c2, s2, y, y + 0.7f);
            }
            b.Look = saved;
        }

        /// <summary>A pile of pallets: three to six slabs, each a little off the one below.</summary>
        public static void AddPallets(MeshBuffer b, float cx, float cz, float y, float cos, float sin, int seed)
        {
            Color32 saved = b.Look;
            b.Look = SurfaceLook.Pack(Timbers[2], (int)WallMaterial.Metal, 0.8f);
            int count = 3 + (int)(Hash(seed, 8, 257) % 4U);
            for (int k = 0; k < count; k++)
            {
                float off = 0.08f * (Unit(seed, k, 263) - 0.5f);
                AddTurnedBox(b, cx + off * cos, cz + off * sin, 0.6f, 0.5f, cos, sin, y + k * 0.16f, y + k * 0.16f + 0.13f, bottom: k > 0);
            }
            b.Look = saved;
        }
    }
}
