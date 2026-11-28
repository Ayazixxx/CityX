using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Paint saved before the layout changed (PaintLayout, 2026-11-27) comes back where it was on the body (PaintLayoutUpgrade): a spot painted
    /// in the old layout on a sole, a shoulder and the chest is, once loaded, on the same skin. And paint saved now comes back exactly.
    /// </summary>
    public sealed class PaintLayoutUpgradeTests
    {
        private Mesh _mesh;

        [SetUp]
        public void SetUp()
        {
#if UNITY_EDITOR
            _mesh = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Assets/CityX/Character/FusedBody.asset");
#endif
            Assert.IsNotNull(_mesh, "no body mesh");
            PaintLayoutUpgrade.Know(_mesh);
        }

        /// <summary>Paint as it was saved before the layout's mark: the raw texels, gzipped.</summary>
        private static byte[] SavedTheOldWay(Color32[] texels)
        {
            var raw = new byte[texels.Length * 4];
            for (int i = 0; i < texels.Length; i++)
            {
                raw[i * 4] = texels[i].r;
                raw[i * 4 + 1] = texels[i].g;
                raw[i * 4 + 2] = texels[i].b;
                raw[i * 4 + 3] = texels[i].a;
            }
            using (var output = new System.IO.MemoryStream())
            {
                using (var zip = new System.IO.Compression.GZipStream(output, System.IO.Compression.CompressionLevel.Fastest))
                {
                    zip.Write(raw, 0, raw.Length);
                }
                return output.ToArray();
            }
        }

        /// <summary>A body triangle whose middle is nearest <paramref name="near"/> and faces <paramref name="facing"/>: its middle, and its UVs in both layouts there.</summary>
        private void PlaceOnTheBody(Vector3 near, Vector3 facing, out Vector2 oldUv, out Vector2 newUv, out Vector3 middle)
        {
            Vector3[] vertices = _mesh.vertices;
            int[] triangles = _mesh.triangles;
            Vector2[] uvs = _mesh.uv;
            float best = float.MaxValue;
            oldUv = newUv = Vector2.zero;
            middle = Vector3.zero;
            for (int t = 0; t < triangles.Length; t += 3)
            {
                Vector3 a = vertices[triangles[t]], b = vertices[triangles[t + 1]], c = vertices[triangles[t + 2]];
                Vector3 normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 1e-12f || Vector3.Dot(normal.normalized, facing) < 0.8f)
                {
                    continue;
                }
                Vector3 centre = (a + b + c) / 3.0f;
                float distance = Vector3.Distance(centre, near);
                if (distance >= best)
                {
                    continue;
                }
                Vector2 na = uvs[triangles[t]], nb = uvs[triangles[t + 1]], nc = uvs[triangles[t + 2]];
                int row = Mathf.FloorToInt((na.y + nb.y + nc.y) / 3.0f * PaintAtlas.PartCount);
                PaintAtlas.AxisOf(PaintAtlas.Parts[row], out Vector3 axisA, out Vector3 axisB);
                Vector2 oa = PaintAtlas.LegacyCoordinate(a, axisA, axisB, row), ob = PaintAtlas.LegacyCoordinate(b, axisA, axisB, row), oc = PaintAtlas.LegacyCoordinate(c, axisA, axisB, row);
                PaintAtlas.FixThetaSeam(ref oa, ref ob, ref oc);
                PaintAtlas.FixThetaSeam(ref na, ref nb, ref nc);
                best = distance;
                middle = centre;
                oldUv = (oa + ob + oc) / 3.0f;
                newUv = (na + nb + nc) / 3.0f;
            }
            Assert.Less(best, 0.1f, $"no skin near {near} facing {facing}");
        }

        private static int Texel(Vector2 uv) =>
            Mathf.Clamp(Mathf.FloorToInt(uv.y * PaintAtlas.Height), 0, PaintAtlas.Height - 1) * PaintAtlas.Width
            + ((Mathf.FloorToInt(uv.x * PaintAtlas.Width) % PaintAtlas.Width) + PaintAtlas.Width) % PaintAtlas.Width;

        [Test]
        public void ASpotSavedInTheOldLayoutComesBackOnTheSameSkin()
        {
            var spots = new (Vector3 near, Vector3 facing, Color32 colour, string where)[]
            {
                (new Vector3(-0.2f, 0.0f, 0.12f), Vector3.down, new Color32(255, 0, 0, 255), "the left sole"),
                (new Vector3(0.2f, 1.95f, 0.0f), Vector3.up, new Color32(0, 200, 0, 255), "the top of the right shoulder"),
                (new Vector3(0.0f, 1.4f, 0.27f), Vector3.forward, new Color32(0, 0, 255, 255), "the chest"),
            };
            var old = new Color32[PaintAtlas.Width * PaintAtlas.Height];
            for (int i = 0; i < old.Length; i++)
            {
                old[i] = new Color32(255, 255, 255, 255);
            }
            var placed = new (Vector2 newUv, Color32 colour, string where)[spots.Length];
            for (int s = 0; s < spots.Length; s++)
            {
                PlaceOnTheBody(spots[s].near, spots[s].facing, out Vector2 oldUv, out Vector2 newUv, out Vector3 _);
                int x0 = Mathf.FloorToInt(oldUv.x * PaintAtlas.Width), y0 = Mathf.FloorToInt(oldUv.y * PaintAtlas.Height);
                for (int dy = -3; dy <= 3; dy++)
                {
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        int y = Mathf.Clamp(y0 + dy, 0, PaintAtlas.Height - 1);
                        int x = ((x0 + dx) % PaintAtlas.Width + PaintAtlas.Width) % PaintAtlas.Width;
                        old[y * PaintAtlas.Width + x] = spots[s].colour;
                    }
                }
                placed[s] = (newUv, spots[s].colour, spots[s].where);
            }

            var paint = new BodyPaint(Color.white);
            Assert.IsTrue(paint.Decode(SavedTheOldWay(old)), "paint saved the old way would not load");
            Color32[] loaded = paint.Atlas.GetPixels32();
            foreach (var spot in placed)
            {
                Color32 got = loaded[Texel(spot.newUv)];
                Assert.AreEqual(spot.colour, got, $"the spot on {spot.where} did not come back there");
            }
        }

        [Test]
        public void PaintSavedNowCarriesTheLayoutsMarkAndComesBackExactly()
        {
            Color32[] texels = new BodyPaint(new Color(0.3f, 0.6f, 0.9f)).Atlas.GetPixels32();
            for (int i = 0; i < texels.Length; i += 97)
            {
                texels[i] = new Color32((byte)(i % 251), (byte)(i % 241), (byte)(i % 239), 255);
            }
            Assert.IsTrue(BodyPaint.IsMarked(new BodyPaint(Color.white).Encode()), "saved paint has no layout mark");

            var original = new BodyPaint(Color.white);
            Assert.IsTrue(original.Decode(SavedMarked(texels)));
            Color32[] before = original.Atlas.GetPixels32();
            var again = new BodyPaint(Color.black);
            Assert.IsTrue(again.Decode(original.Encode()));
            CollectionAssert.AreEqual(before, again.Atlas.GetPixels32(), "paint saved now did not come back exactly");
            CollectionAssert.AreEqual(texels, before, "marked paint was carried over as if it were old");
        }

        /// <summary>Paint saved with the current layout's mark.</summary>
        private static byte[] SavedMarked(Color32[] texels)
        {
            byte[] old = SavedTheOldWay(texels);
            var marked = new byte[old.Length + BodyPaint.LayoutMark.Length];
            BodyPaint.LayoutMark.CopyTo(marked, 0);
            old.CopyTo(marked, BodyPaint.LayoutMark.Length);
            return marked;
        }
    }
}
