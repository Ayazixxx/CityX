using System.Collections.Generic;
using System.Linq;
using CityX.Wearables;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The brown Hooded Cloak as it is in the game (docs/BROWN_CLOAK.md; owner, 2026-12-17: "there are some missing bits or "rips" in the cloak toward
    /// the bottom"): cloth all the way round, with nothing open but where the hem, the two hands and the face are.
    /// </summary>
    public sealed class HoodedCloakMeshTests
    {
        private static Mesh Cloak()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/CityX/Wearables/HoodedCloakMesh.asset");
            Assert.IsNotNull(mesh, "HoodedCloakMesh.asset is missing: run its builder");
            return mesh;
        }

        [Test]
        public void ItIsWholeButForTheHemTheTwoSleevesAndTheFace()
        {
            Mesh mesh = Cloak();
            Vector3[] points = mesh.vertices;
            var number = new Dictionary<Vector3Int, int>();
            int[] welded = points.Select(p => Vector3Int.RoundToInt(p * 10000.0f)).Select(key =>
            {
                if (!number.TryGetValue(key, out int n)) number[key] = n = number.Count;
                return n;
            }).ToArray();
            var sides = new Dictionary<(int, int), int>();
            int[] triangles = mesh.triangles;
            for (int t = 0; t < triangles.Length; t++)
            {
                int a = welded[triangles[t]], b = welded[triangles[t - t % 3 + (t + 1) % 3]];
                (int, int) edge = a < b ? (a, b) : (b, a);
                sides[edge] = sides.TryGetValue(edge, out int had) ? had + 1 : 1;
            }
            Assert.IsFalse(sides.Values.Any(n => n > 2), "cloth grows out of cloth somewhere");

            var beside = new Dictionary<int, List<int>>();
            foreach ((int a, int b) in sides.Where(edge => edge.Value == 1).Select(edge => edge.Key))
            {
                (beside.TryGetValue(a, out List<int> of) ? of : beside[a] = new List<int>()).Add(b);
                (beside.TryGetValue(b, out of) ? of : beside[b] = new List<int>()).Add(a);
            }
            Assert.IsTrue(beside.Values.All(next => next.Count == 2), "an opening's rim is torn");
            var seen = new HashSet<int>();
            int openings = 0;
            foreach (int start in beside.Keys)
            {
                if (!seen.Add(start)) continue;
                openings++;
                var left = new Stack<int>(new[] { start });
                while (left.Count > 0)
                {
                    foreach (int next in beside[left.Pop()].Where(seen.Add)) left.Push(next);
                }
            }
            Assert.AreEqual(4, openings, "the hem, two sleeves and the face are all that is open");
        }

        [Test]
        public void ItsSkirtHangsOnTheRobesOwnPoints()
        {
            Mesh mesh = Cloak();
            int from = SkinnedGarment.Bones.Length + GarmentHelperBones.Helpers.Length;
            int strandPoints = mesh.bindposes.Length - from;
            Assert.Greater(strandPoints, 0);
            Assert.Zero(strandPoints % RobeSkirt.Columns, "the robe's points are not whole rings");
            Vector3[] points = mesh.vertices;
            BoneWeight[] weights = mesh.boneWeights;
            for (int v = 0; v < points.Length; v++)
            {
                BoneWeight w = weights[v];
                Assert.AreEqual(1.0f, w.weight0 + w.weight1 + w.weight2 + w.weight3, 0.01f);
                if (points[v].y < 0.8f && Mathf.Abs(points[v].x) < 0.6f)
                {
                    Assert.GreaterOrEqual(w.boneIndex0, from, $"the cloth at {points[v]:F2} moves with a leg, not with the robe");
                }
            }
        }

        /// <summary>Owner, 2026-12-17, of the first hood: "it looks bad way too big hovering over the head".</summary>
        [Test]
        public void TheHoodLiesCloseOnTheHead()
        {
            var head = new Vector3(0.0f, 2.251f, 0.0f);
            const float headRadius = 0.35f;
            float[] off = Cloak().vertices.Where(p => p.y > head.y).Select(p => Vector3.Distance(p, head) - headRadius).ToArray();
            Assert.IsNotEmpty(off);
            Assert.Greater(off.Min(), 0.0f, "the head comes through the hood");
            Assert.Less(off.Max(), 0.11f, "the hood stands off the head");
        }

        [Test]
        public void ItIsWithinWhatAGarmentMayCost()
        {
            Assert.LessOrEqual(Cloak().triangles.Length / 3, 8000);
        }
    }
}
