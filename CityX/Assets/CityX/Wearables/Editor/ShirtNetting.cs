using System.Collections.Generic;
using UnityEngine;

namespace CityX.WearablesEditor
{
    /// <summary>
    /// Paints a shirt's texture as netting (the Mesh Shirt, docs/MESH_SHIRT.md): a diamond grid of solid threads with nothing between them, and
    /// a solid band of cloth along every opening (the collar, the cuffs, the hem). Whatever is not thread or band is see-through. The threads
    /// run along the texture's two diagonals: every piece lies upright on it at one scale, so the diamonds are one size all over the shirt.
    /// </summary>
    public sealed class ShirtNetting
    {
        /// <summary>How far past a band's piece its cloth is carried over the texture, texels: wider than the bleed its smaller copies need.</summary>
        private const int Gutter = 16;

        private const float Diagonal = 0.70710678f;

        /// <summary>How far apart two threads running the same way are, and how wide a thread is, metres of cloth.</summary>
        public float CellMetres;
        public float ThreadMetres;

        /// <summary>How many texels a metre of cloth takes on the texture.</summary>
        public float TexelsPerMetre;

        public Color32 Thread;
        public Color32 Band;

        /// <summary>The colour under the see-through part: shown only where the texture is drawn solid (the shirt folded on the ground).</summary>
        public Color32 Between;

        /// <summary>How far the collar's band reaches from the neck's rim over the cloth, and the cuffs' and the hem's from theirs, metres.</summary>
        public float CollarReach;
        public float HemReach;

        /// <summary>How much of the texel at (x, y) a thread covers, 0 to 1: 1 on a thread, 0 in a diamond, between across a thread's edge.</summary>
        public float ThreadCover(float x, float y)
        {
            float cell = CellMetres * TexelsPerMetre;
            float half = ThreadMetres * TexelsPerMetre * 0.5f;
            float toOne = FromLine((x + y) * Diagonal, cell);
            float toOther = FromLine((x - y) * Diagonal, cell);
            return Mathf.Clamp01(half - Mathf.Min(toOne, toOther) + 0.5f);
        }

        /// <summary>How far <paramref name="along"/> is from the nearest of the lines <paramref name="cell"/> apart.</summary>
        private static float FromLine(float along, float cell) => Mathf.Abs(Mathf.Repeat(along + cell * 0.5f, cell) - cell * 0.5f);

        /// <summary>The netting's texels, <paramref name="size"/> square, over <paramref name="shirt"/>'s texture layout; alpha is how solid the cloth is.</summary>
        public Color32[] Paint(Mesh shirt, int size)
        {
            var texels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // The colour between the threads is never seen worn; it is what the shirt folded on the ground, drawn solid, shows there.
                    float cover = ThreadCover(x + 0.5f, y + 0.5f);
                    Color32 colour = Color32.Lerp(Between, Thread, cover);
                    texels[y * size + x] = new Color32(colour.r, colour.g, colour.b, (byte)Mathf.RoundToInt(cover * 255.0f));
                }
            }

            List<(Vector3 From, Vector3 To, float Reach)> rims = Rims(shirt);
            Vector3[] vertices = shirt.vertices;
            Vector2[] uvs = shirt.uv;
            int[] triangles = shirt.triangles;
            var pastBand = new float[vertices.Length];   // how far a point is past the nearest band's edge; negative inside one
            for (int i = 0; i < vertices.Length; i++)
            {
                pastBand[i] = PastBand(vertices[i], rims);
            }

            var band = new bool[size * size];
            var cloth = new bool[size * size];   // in a piece of the shirt, as far from the bands as their cloth is carried
            float gutter = Gutter / TexelsPerMetre;
            for (int t = 0; t < triangles.Length; t += 3)
            {
                int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                float longest = Mathf.Max(Vector3.Distance(vertices[a], vertices[b]),
                    Mathf.Max(Vector3.Distance(vertices[b], vertices[c]), Vector3.Distance(vertices[c], vertices[a])));
                if (Mathf.Min(pastBand[a], Mathf.Min(pastBand[b], pastBand[c])) > longest + gutter)
                {
                    continue;   // nowhere near a band: netting, as painted
                }
                Vector2 ua = uvs[a] * size, ub = uvs[b] * size, uc = uvs[c] * size;
                float area = Cross(ub - ua, uc - ua);
                if (Mathf.Abs(area) < 1e-9f)
                {
                    continue;
                }
                int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ua.x, Mathf.Min(ub.x, uc.x))));
                int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(ua.x, Mathf.Max(ub.x, uc.x))));
                int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ua.y, Mathf.Min(ub.y, uc.y))));
                int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(ua.y, Mathf.Max(ub.y, uc.y))));
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        float wa = Cross(ub - p, uc - p) / area;
                        float wb = Cross(uc - p, ua - p) / area;
                        float wc = 1.0f - wa - wb;
                        if (wa < 0.0f || wb < 0.0f || wc < 0.0f)
                        {
                            continue;
                        }
                        cloth[y * size + x] = true;
                        Vector3 at = wa * vertices[a] + wb * vertices[b] + wc * vertices[c];
                        if (PastBand(at, rims) <= 0.0f)
                        {
                            texels[y * size + x] = Band;
                            band[y * size + x] = true;
                        }
                    }
                }
            }
            Bleed(texels, band, cloth, size);
            return texels;
        }

        /// <summary>The shirt's openings as their rims' edges, each with how far its band reaches: the neck's (the highest) the collar's, the rest the hem's.</summary>
        private List<(Vector3 From, Vector3 To, float Reach)> Rims(Mesh shirt)
        {
            MeshOpenings openings = MeshOpenings.Of(shirt);
            int neck = -1;
            float highest = float.MinValue;
            for (int r = 0; r < openings.Rims.Count; r++)
            {
                float y = 0.0f;
                List<Vector3> rim = openings.Rims[r].Rim;
                rim.ForEach(p => y += p.y / rim.Count);
                if (y > highest)
                {
                    highest = y;
                    neck = r;
                }
            }
            var rims = new List<(Vector3, Vector3, float)>();
            for (int r = 0; r < openings.RimEdges.Count; r++)
            {
                foreach ((Vector3 from, Vector3 to) in openings.RimEdges[r])
                {
                    rims.Add((from, to, r == neck ? CollarReach : HemReach));
                }
            }
            return rims;
        }

        /// <summary>How far <paramref name="point"/> is past the edge of the nearest band, metres; negative inside one.</summary>
        private static float PastBand(Vector3 point, List<(Vector3 From, Vector3 To, float Reach)> rims)
        {
            float past = float.MaxValue;
            foreach ((Vector3 from, Vector3 to, float reach) in rims)
            {
                Vector3 along = to - from;
                float t = along.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector3.Dot(point - from, along) / along.sqrMagnitude) : 0.0f;
                past = Mathf.Min(past, Vector3.Distance(point, from + along * t) - reach);
            }
            return past;
        }

        private static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;

        /// <summary>Carries the bands' cloth out past their pieces' edges, Gutter texels deep, so no seam through a band shows a see-through line.</summary>
        private void Bleed(Color32[] texels, bool[] band, bool[] cloth, int size)
        {
            var next = new bool[band.Length];
            for (int pass = 0; pass < Gutter; pass++)
            {
                System.Array.Copy(band, next, band.Length);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        int i = y * size + x;
                        if (band[i] || cloth[i])
                        {
                            continue;
                        }
                        if ((x > 0 && band[i - 1]) || (x < size - 1 && band[i + 1]) || (y > 0 && band[i - size]) || (y < size - 1 && band[i + size]))
                        {
                            texels[i] = Band;
                            next[i] = true;
                        }
                    }
                }
                System.Array.Copy(next, band, band.Length);
            }
        }
    }
}
