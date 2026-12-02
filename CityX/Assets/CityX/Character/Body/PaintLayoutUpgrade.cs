using System.Threading.Tasks;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// PAINT SAVED IN THE OLD LAYOUT, CARRIED OVER TO THE NEW ONE (PaintLayout, 2026-11-27): every character, design and NPC look painted
    /// before then keeps what was on it where it was. For each texel of the new layout it finds the place on the body that texel shows (the body
    /// mesh's triangles and their new UVs), works out where that place was in the old layout (PaintAtlas.LegacyCoordinate: the old unwrap is
    /// a pure function of the place and its part), and takes the old texel there. Worked out once from the body mesh and kept.
    ///
    /// The body mesh is told by whoever has a body (CharacterIdentity, CharacterCreator, the editor's builders: <see cref="Know"/>); with none
    /// told, it is looked for among what is loaded.
    /// </summary>
    public static class PaintLayoutUpgrade
    {
        /// <summary>The name the body mesh asset goes by (FusedBodyBuilder).</summary>
        public const string BodyMeshName = "FusedBody";

        /// <summary>How many rings of texels round the skin's own take their nearest skin texel's old place, so filtering never mixes in a stranger.</summary>
        private const int EdgePasses = 2;

        private static Mesh s_mesh;
        private static readonly object s_lock = new object();
        private static readonly System.Collections.Generic.Dictionary<int, Task<int[]>> s_tables = new System.Collections.Generic.Dictionary<int, Task<int[]>>();

        /// <summary>Tells the body mesh paint is laid out on.</summary>
        public static void Know(Mesh body)
        {
            if (body != null && body.name == BodyMeshName && body.isReadable && s_mesh != body)
            {
                s_mesh = body;
                lock (s_lock)
                {
                    s_tables.Clear();
                }
            }
        }

        /// <summary>
        /// Main thread: starts the table (nearly a second's work) on a worker, so paint can then be unpacked on any thread and nothing waits for it later. The
        /// title asks for it while the city is planned (docs/PERFORMANCE.md, 2026-12-02).
        /// </summary>
        public static void Prepare() => Building(PaintAtlas.Width, PaintAtlas.Height);

        /// <summary>
        /// Carries a whole atlas in the old layout over, <paramref name="width"/> by <paramref name="height"/> (the paint atlas's own size, or
        /// Godot's for a skin kept at that size); false, changing nothing, with no body mesh to go by.
        /// </summary>
        public static bool Upgrade(Color32[] texels, int width, int height)
        {
            int[] from = Table(width, height);
            if (from == null || texels == null || texels.Length != from.Length)
            {
                return false;
            }
            var old = (Color32[])texels.Clone();
            for (int i = 0; i < texels.Length; i++)
            {
                texels[i] = old[from[i]];
            }
            return true;
        }

        /// <summary>The same, at the paint atlas's own size.</summary>
        public static bool Upgrade(Color32[] texels) => Upgrade(texels, PaintAtlas.Width, PaintAtlas.Height);

        /// <summary>For each texel of the new layout at that size, the old layout's texel it is carried over from (itself where no skin is drawn).</summary>
        public static int[] Table(int width, int height) => Building(width, height)?.Result;

        /// <summary>The table, made or being made. The first to ask for a size has to be on the main thread: it reads the body mesh.</summary>
        private static Task<int[]> Building(int width, int height)
        {
            int size = width * 100000 + height;
            lock (s_lock)
            {
                if (s_tables.TryGetValue(size, out Task<int[]> known))
                {
                    return known;
                }
            }
            if (s_mesh == null)
            {
                foreach (Mesh loaded in Resources.FindObjectsOfTypeAll<Mesh>())
                {
                    Know(loaded);
                    if (s_mesh != null)
                    {
                        break;
                    }
                }
            }
#if UNITY_EDITOR
            if (s_mesh == null)
            {
                Know(UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Assets/CityX/Character/FusedBody.asset"));   // an editor builder, a test
            }
#endif
            if (s_mesh == null)
            {
                Debug.LogWarning("CityX: paint in the old layout cannot be carried over: no body mesh is loaded to go by.");
                return null;
            }
            Vector3[] vertices = s_mesh.vertices;
            int[] triangles = s_mesh.triangles;
            Vector2[] uvs = s_mesh.uv;
            Task<int[]> building = Task.Run(() => Build(vertices, triangles, uvs, width, height));
            lock (s_lock)
            {
                s_tables[size] = building;
            }
            return building;
        }

        /// <summary>The table, from a body surface (positions, triangles, and its UVs in the new layout), at the paint atlas's own size.</summary>
        public static int[] Build(Vector3[] vertices, int[] triangles, Vector2[] uvs) => Build(vertices, triangles, uvs, PaintAtlas.Width, PaintAtlas.Height);

        /// <summary>The table at an atlas size of <paramref name="width"/> by <paramref name="height"/>.</summary>
        public static int[] Build(Vector3[] vertices, int[] triangles, Vector2[] uvs, int width, int height)
        {
            int rowHeight = height / PaintAtlas.PartCount;
            var from = new int[width * height];
            var drawn = new bool[from.Length];
            for (int i = 0; i < from.Length; i++)
            {
                from[i] = i;
            }
            var size = new Vector2(width, height);
            for (int t = 0; t + 2 < triangles.Length; t += 3)
            {
                Vector3 a = vertices[triangles[t]], b = vertices[triangles[t + 1]], c = vertices[triangles[t + 2]];
                Vector2 na = uvs[triangles[t]], nb = uvs[triangles[t + 1]], nc = uvs[triangles[t + 2]];
                int row = Mathf.Clamp(Mathf.FloorToInt((na.y + nb.y + nc.y) / 3.0f * PaintAtlas.PartCount), 0, PaintAtlas.PartCount - 1);
                PaintAtlas.AxisOf(PaintAtlas.Parts[row], out Vector3 axisA, out Vector3 axisB);
                Vector2 oa = PaintAtlas.LegacyCoordinate(a, axisA, axisB, row);
                Vector2 ob = PaintAtlas.LegacyCoordinate(b, axisA, axisB, row);
                Vector2 oc = PaintAtlas.LegacyCoordinate(c, axisA, axisB, row);
                PaintAtlas.FixThetaSeam(ref oa, ref ob, ref oc);

                Vector2 pa = Vector2.Scale(na, size), pb = Vector2.Scale(nb, size), pc = Vector2.Scale(nc, size);
                float area = (pb.x - pa.x) * (pc.y - pa.y) - (pb.y - pa.y) * (pc.x - pa.x);
                if (Mathf.Abs(area) < 1e-9f)
                {
                    continue;
                }
                int fromX = Mathf.FloorToInt(Mathf.Min(pa.x, Mathf.Min(pb.x, pc.x)));
                int toX = Mathf.CeilToInt(Mathf.Max(pa.x, Mathf.Max(pb.x, pc.x)));
                int fromY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(pa.y, Mathf.Min(pb.y, pc.y))));
                int toY = Mathf.Min(height - 1, Mathf.CeilToInt(Mathf.Max(pa.y, Mathf.Max(pb.y, pc.y))));
                for (int y = fromY; y <= toY; y++)
                {
                    for (int x = fromX; x <= toX; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        float wa = ((pb.x - p.x) * (pc.y - p.y) - (pb.y - p.y) * (pc.x - p.x)) / area;
                        float wb = ((pc.x - p.x) * (pa.y - p.y) - (pc.y - p.y) * (pa.x - p.x)) / area;
                        float wc = 1.0f - wa - wb;
                        if (wa < -1e-4f || wb < -1e-4f || wc < -1e-4f)
                        {
                            continue;
                        }
                        Vector2 old = oa * wa + ob * wb + oc * wc;
                        int ox = (Mathf.FloorToInt(old.x * width) % width + width) % width;
                        int oy = Mathf.Clamp(Mathf.FloorToInt(old.y * height), 0, height - 1);
                        int index = y * width + ((x % width) + width) % width;
                        from[index] = oy * width + ox;
                        drawn[index] = true;
                    }
                }
            }

            // Round the skin's own texels, the nearest one's old place, within the row, as the brush's texel map does (BodyPaint.EnsureTexelMap).
            for (int pass = 0; pass < EdgePasses; pass++)
            {
                var before = (bool[])drawn.Clone();
                var was = (int[])from.Clone();
                for (int y = 0; y < height; y++)
                {
                    int row = y / rowHeight;
                    for (int x = 0; x < width; x++)
                    {
                        int index = y * width + x;
                        if (before[index])
                        {
                            continue;
                        }
                        for (int dy = -1; dy <= 1 && !drawn[index]; dy++)
                        {
                            int ny = y + dy;
                            if (ny < 0 || ny >= height || ny / rowHeight != row)
                            {
                                continue;
                            }
                            for (int dx = -1; dx <= 1 && !drawn[index]; dx++)
                            {
                                int neighbour = ny * width + ((x + dx) % width + width) % width;
                                if (before[neighbour])
                                {
                                    from[index] = was[neighbour];
                                    drawn[index] = true;
                                }
                            }
                        }
                    }
                }
            }
            return from;
        }
    }
}
