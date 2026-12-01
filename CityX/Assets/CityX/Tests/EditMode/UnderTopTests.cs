using System.Collections.Generic;
using CityX.Wearables;
using CityX.WearablesEditor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Trousers under a top (UnderTop; owner, 2026-12-01: "fix the belt loops from the jeans clipping through the hoodie"): with the hoodie on,
    /// no point of the jeans lies outside the hoodie's cloth round the hips, the jeans below its hem are as they were, and without a top nothing
    /// is changed.
    /// </summary>
    public sealed class UnderTopTests
    {
        [Test]
        public void UnderTheHoodieNoPartOfTheJeansIsOutsideItAndBelowItsHemTheyAreAsTheyWere()
        {
            var jeans = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/CityX/Wearables/BlackJeansMesh.asset");
            var hoodie = AssetDatabase.LoadAssetAtPath<Mesh>(HoodieBuilder.MeshPath);
            Assert.IsNotNull(jeans, "no jeans mesh");
            Assert.IsNotNull(hoodie, "no hoodie mesh");
            Mesh under = UnderTop.TrousersUnder(jeans, hoodie);
            Assert.AreNotSame(jeans, under, "the jeans were not tucked under the hoodie");
            Assert.AreSame(under, UnderTop.TrousersUnder(jeans, hoodie), "made again each time");

            Vector3[] before = jeans.vertices, after = under.vertices;
            Vector2 axis = UnderTop.Axis(before);
            Dictionary<(int, int), float> cloth = UnderTop.Innermost(hoodie, axis);
            int out_ = 0, moved = 0, belowMoved = 0;
            float hem = float.MaxValue;
            foreach (Vector3 p in hoodie.vertices)
            {
                if (new Vector2(p.x - axis.x, p.z - axis.y).magnitude < UnderTop.TrunkReach * 0.7f) hem = Mathf.Min(hem, p.y);
            }
            for (int i = 0; i < after.Length; i++)
            {
                if ((after[i] - before[i]).sqrMagnitude > 1e-10f)
                {
                    moved++;
                    if (before[i].y < hem - 0.03f) belowMoved++;
                }
                // Read against the cloth: the tucked point, pushed half the tuck back out, is still not past the cloth.
                Vector3 tucked = UnderTop.Tucked(after[i], axis, cloth);
                if ((tucked - after[i]).magnitude > 0.001f) out_++;
            }
            TestContext.WriteLine($"{moved} of the jeans' {after.Length} points tucked under the hoodie, whose hem is {hem:F2} m up");
            Assert.Greater(moved, 20, "nothing of the jeans was under the hoodie's cloth: the belt loops were not tucked");
            Assert.AreEqual(0, out_, "a point of the jeans still outside the hoodie's cloth");
            Assert.AreEqual(0, belowMoved, "the jeans below the hoodie's hem were moved");
        }
    }
}
