using CityX.Wearables;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The back straps' shape (BackStrapShape; docs/JETPACK_MODEL.md), on the game's own body mesh at rest: a loop over the shoulder, down the chest,
    /// under the arm and back into the pack; just off the skin; lifted over every skinned garment; the pack pushed back only when something is in it.
    /// </summary>
    public sealed class BackStrapShapeTests
    {
        private static readonly Vector3 TopEnd = new Vector3(0.18f, 1.86f, -0.395f);
        private static readonly Vector3 BottomEnd = new Vector3(0.23f, 1.40f, -0.395f);

        private static Mesh Body => AssetDatabase.LoadAssetAtPath<Mesh>("Assets/CityX/Character/FusedBody.asset");

        /// <summary>Cloth this close over the strap's inside is cloth the strap went under (a coat's surface), metres.</summary>
        private const float Covering = 0.03f;

        private static BackStrapShape.Strap OnBareBody(Mesh body) =>
            BackStrapShape.Fit(TopEnd, BottomEnd, BackStrapShape.OnBody, body.vertices, body.normals, null, null, null, null);

        private static int Nearest(Vector3 p, Vector3[] points)
        {
            float best = float.MaxValue;
            int k = -1;
            for (int j = 0; j < points.Length; j++)
            {
                float d = (points[j] - p).sqrMagnitude;
                if (d < best) { best = d; k = j; }
            }
            return k;
        }

        [Test]
        public void TheLineRunsFromEndToEndThroughEveryPointAimedAt()
        {
            var aims = new Vector3[BackStrapShape.OnBody.Length + 2];
            aims[0] = TopEnd;
            BackStrapShape.OnBody.CopyTo(aims, 1);
            aims[aims.Length - 1] = BottomEnd;
            Vector3[] line = BackStrapShape.Spline(aims);
            Assert.AreEqual(BackStrapShape.Points, line.Length);
            for (int a = 0; a < aims.Length; a++)
            {
                Assert.Less(Vector3.Distance(line[a * BackStrapShape.Steps], aims[a]), 1e-5f, $"the line misses the point aimed at {aims[a]}");
            }
        }

        [Test]
        public void OnTheBareBodyItLoopsOverTheShoulderDownTheChestAndLiesJustOffTheSkin()
        {
            Mesh body = Body;
            Vector3[] skin = body.vertices, facing = body.normals;
            BackStrapShape.Strap strap = OnBareBody(body);
            float highest = float.MinValue, mostForward = float.MinValue;
            for (int i = BackStrapShape.FirstOnBody; i <= BackStrapShape.LastOnBody; i++)
            {
                Vector3 p = strap.Line[i];
                highest = Mathf.Max(highest, p.y);
                mostForward = Mathf.Max(mostForward, p.z);
                int k = Nearest(p, skin);
                float off = Vector3.Dot(p - skin[k], facing[k]);
                Assert.Greater(off, BackStrapShape.Thickness * 0.5f, $"the strap is in the body at {p}");
                Assert.Less(Vector3.Distance(p, skin[k]), 0.05f, $"the strap stands off the body at {p}");
            }
            Assert.Greater(highest, CityX.Character.BodyRig.ShoulderY, "the strap does not go over the shoulder");
            Assert.Greater(mostForward, 0.2f, "the strap does not come down the chest");
            Assert.AreEqual(TopEnd, strap.Line[0], "the strap does not start in the pack");
            Assert.AreEqual(BottomEnd, strap.Line[strap.Line.Length - 1], "the strap does not end in the pack");
        }

        /// <summary>Owner, 2026-11-30: "i also want them to fit over all the clothing tops and not clip into them". Every skinned garment the game has.</summary>
        [Test]
        public void OverEverySkinnedGarmentItsInsideLiesOutsideIt()
        {
            Mesh body = Body;
            Vector3[] skin = body.vertices, facing = body.normals;
            int checkedGarments = 0;
            var failures = new System.Collections.Generic.List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/CityX/Wearables" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                var garment = prefab.GetComponent<SkinnedGarment>();
                if (garment == null || garment.GarmentMesh == null || !garment.GarmentMesh.isReadable) continue;
                Vector3[] worn = garment.GarmentMesh.vertices;
                var used = new bool[worn.Length];
                BoneWeight[] weights = garment.GarmentMesh.boneWeights;
                for (int j = 0; j < worn.Length; j++)
                {
                    // As BackStraps: a collar or a hood (on the neck, the head or a garment's own helper bones) lies over the strap, and a sleeve below the shoulder is not under it.
                    used[j] = weights.Length <= j
                        || (On(weights[j], 2, 3) + On(weights[j], SkinnedGarment.Bones.Length, int.MaxValue) < 0.5f && (On(weights[j], 4, 9) < 0.5f || worn[j].y >= BackStrapShape.ShoulderCap));
                }
                int[] triangles = garment.GarmentMesh.triangles;
                BackStrapShape.Strap strap = BackStrapShape.Fit(TopEnd, BottomEnd, BackStrapShape.OnBody, skin, facing, null, worn, triangles, used);
                Vector3[] corners = BackStrapShape.Corners(strap);
                var everywhere = new Bounds(Vector3.up * 1.6f, Vector3.one * 2.0f);
                System.Collections.Generic.List<int> faces = BodyPoints.TrianglesIn(worn, triangles, used, everywhere);
                for (int i = 0; i < strap.Line.Length; i++)
                {
                    for (int c = 0; c < 2; c++)
                    {
                        // Out of the strap from each of its inside edges: cloth crossed just above it is cloth the strap lies under.
                        Vector3 inside = corners[i * 4 + c], outward = (corners[i * 4 + (c == 0 ? 3 : 2)] - inside).normalized;
                        foreach (int t in faces)
                        {
                            if (!BodyPoints.RayCrosses(inside, outward, worn[triangles[t]], worn[triangles[t + 1]], worn[triangles[t + 2]], out float d)) continue;
                            if (d <= 0.0f || d > Covering) continue;
                            // Cloth standing further off the body than CoverHeight (a loose drape, an open coat's front) hangs over the strap.
                            Vector3 hit = inside + outward * d;
                            int s = Nearest(hit, skin);
                            if (Vector3.Dot(hit - skin[s], facing[s]) > BackStrapShape.CoverHeight) continue;
                            failures.Add($"{prefab.name} point {i} under it by {d * 100.0f:F1} cm at {inside}");
                            break;
                        }
                    }
                }
                checkedGarments++;
            }
            Assert.Greater(checkedGarments, 2, "setup: hardly any skinned garments were found");
            Assert.IsEmpty(failures, "the strap is inside: " + string.Join("; ", failures));
        }

        /// <summary>How much of a garment point's weight is on SkinnedGarment.Bones <paramref name="first"/> to <paramref name="last"/> (2-3 the neck and head, 4-9 the arms, past the list a garment's own helpers).</summary>
        private static float On(BoneWeight w, int first, int last)
        {
            float Of(int bone, float weight) => bone >= first && bone <= last ? weight : 0.0f;
            return Of(w.boneIndex0, w.weight0) + Of(w.boneIndex1, w.weight1) + Of(w.boneIndex2, w.weight2) + Of(w.boneIndex3, w.weight3);
        }

        [Test]
        public void ThePackGoesBackOnlyWhenSomethingIsInIt()
        {
            var front = new Vector3(0.0f, 1.65f, -0.27f);
            Assert.AreEqual(0.0f, BackStrapShape.PackPush(front, 0.25f, 1.3f, 2.0f, new[] { new Vector3(0.0f, 1.6f, -0.2f) }, null), 1e-6f,
                "pushed back with nothing in it");
            Assert.AreEqual(0.0f, BackStrapShape.PackPush(front, 0.25f, 1.3f, 2.0f, new[] { new Vector3(0.4f, 1.6f, -0.4f) }, null), 1e-6f,
                "pushed back by something beside it");
            Assert.AreEqual(0.33f - 0.27f + BackStrapShape.PackGap,
                BackStrapShape.PackPush(front, 0.25f, 1.3f, 2.0f, new[] { new Vector3(0.1f, 1.6f, -0.33f) }, null), 1e-5f,
                "not pushed just clear of a coat's back");
            Assert.AreEqual(0.0f, BackStrapShape.PackPush(front, 0.25f, 1.3f, 2.0f, new[] { new Vector3(0.1f, 1.6f, -0.33f) }, new[] { false }), 1e-6f,
                "pushed back by a point left out");
        }

        [Test]
        public void MixedWeightsKeepTheHeaviestFourAndAddToOne()
        {
            var a = new BoneWeight { boneIndex0 = 1, weight0 = 0.5f, boneIndex1 = 2, weight1 = 0.3f, boneIndex2 = 3, weight2 = 0.2f };
            var b = new BoneWeight { boneIndex0 = 4, weight0 = 0.6f, boneIndex1 = 5, weight1 = 0.4f };
            BoneWeight m = BackStrapShape.Mix(a, b, 0.5f);
            Assert.AreEqual(1.0f, m.weight0 + m.weight1 + m.weight2 + m.weight3, 1e-5f);
            Assert.AreEqual(4, m.boneIndex0, "the heaviest bone is not first");
            Assert.AreEqual(1, BackStrapShape.Mix(a, b, 0.0f).boneIndex0);
            Assert.AreEqual(1.0f, BackStrapShape.Mix(a, b, 1.0f).weight0 + BackStrapShape.Mix(a, b, 1.0f).weight1, 1e-5f);
        }
    }
}
