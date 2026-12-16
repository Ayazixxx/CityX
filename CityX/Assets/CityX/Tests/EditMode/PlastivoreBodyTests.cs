using System.Collections.Generic;
using System.Linq;
using CityX.Character;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// A PLASTIVORE'S BODY (owner, 2026-12-08: "a skinny mal nuirished look"; 2026-12-15: "slightly more detailed like a anorexic human being"; "not too
    /// detailed though"): the game's own, as tall, its hands and feet as they were, thin, its ribs standing out over a drawn in belly. That it has the same
    /// triangles and paint is in SpeciesDataTests.
    /// </summary>
    public sealed class PlastivoreBodyTests
    {
        private Vector3[] _human, _thin;

        [OneTimeSetUp]
        public void ReadBoth()
        {
            Mesh body = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/CityX/Character/FusedBody.asset");
            SpeciesBodyData data = SpeciesBodyData.Load("Species/PlastivoreBody");
            Assert.IsFalse(data.HasParts, "it has grown something");
            _human = body.vertices;
            _thin = data.BodyFrom(body).vertices;
        }

        [Test]
        public void ItIsAsTallWithThinnerLimbsAndHandsAndFeetAsTheyWere()
        {
            Assert.AreEqual(_human.Max(p => p.y), _thin.Max(p => p.y), 0.03f, "it is not as tall");
            Assert.AreEqual(_human.Min(p => p.y), _thin.Min(p => p.y), 0.005f, "its feet are not on the ground");
            Assert.AreEqual(Deep(_human, 0.0f, 0.05f), Deep(_thin, 0.0f, 0.05f), 0.01f, "the feet");
            Assert.AreEqual(Deep(_human, 0.80f, 0.90f, IsArm), Deep(_thin, 0.80f, 0.90f, IsArm), 0.01f, "the hands");
            Assert.Less(Deep(_thin, 1.18f, 1.26f, IsArm), Deep(_human, 1.18f, 1.26f, IsArm) * 0.75f, "the forearm");
            Assert.Less(Deep(_thin, 0.30f, 0.36f), Deep(_human, 0.30f, 0.36f) * 0.75f, "the shin");
            Assert.Less(Deep(_thin, 1.4f, 1.6f, IsTrunk), Deep(_human, 1.4f, 1.6f, IsTrunk) * 0.75f, "the chest");
        }

        [Test]
        public void ItsBellyIsDrawnInUnderItsRibsAndItsJointsAreThickerThanItsLimbs()
        {
            float human = Deep(_human, 1.16f, 1.22f, IsTrunk) / Deep(_human, 1.4f, 1.6f, IsTrunk), thin = Deep(_thin, 1.16f, 1.22f, IsTrunk) / Deep(_thin, 1.4f, 1.6f, IsTrunk);
            Assert.Less(thin, human - 0.08f, "its belly is no more drawn in beside its chest than a human's");
            Assert.Less(Wide(1.18f, 1.22f), Wide(1.4f, 1.5f) - 0.02f, "the waist is as wide as the ribs");
            Assert.Less(Wide(1.18f, 1.22f), Wide(1.04f, 1.10f) - 0.02f, "the hip bones do not stand out");
            Assert.Greater(Deep(_thin, 0.48f, 0.55f), Deep(_thin, 0.30f, 0.36f) * 1.15f, "the knee");
            Assert.Greater(Deep(_thin, 1.36f, 1.42f, IsArm), Deep(_thin, 1.18f, 1.26f, IsArm) * 1.1f, "the elbow");
        }

        [Test]
        public void FourRibsASideStandOut()
        {
            // Up the body's side, how far out the skin is, a centimetre at a time: each rib a way out again by more than half a centimetre.
            float[] side = Enumerable.Range(0, 36).Select(i => Wide(1.30f + i * 0.01f, 1.32f + i * 0.01f)).ToArray();
            int ribs = 0;
            float innermost = side[0], outermost = side[0];
            foreach (float reach in side)
            {
                if (reach < outermost - 0.005f) innermost = outermost = reach;   // (into the gap over a rib)
                innermost = Mathf.Min(innermost, reach);
                if (reach > innermost + 0.005f && outermost <= innermost + 0.005f) ribs++;
                outermost = Mathf.Max(outermost, reach);
            }
            Assert.AreEqual(4, ribs, "up its side: " + string.Join(" ", side.Select(s => s.ToString("F3"))));
        }

        /// <summary>The picture of the bones is dry all over (a wet one would shine as a cyclops's meat does), and does nothing to the head.</summary>
        [Test]
        public void ItsPictureIsDryAndLeavesTheHeadAlone()
        {
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            picture.LoadImage(System.IO.File.ReadAllBytes("Assets/CityX/Character/Resources/Species/PlastivoreBones.png"));
            Color32[] texels = picture.GetPixels32();
            int size = picture.width;
            Object.DestroyImmediate(picture);
            Assert.AreEqual(2048, size, "CityXScales.hlsl goes by that size");
            Assert.IsTrue(texels.All(t => t.a == 255), "some of it is wet");
            Assert.IsTrue(texels.Take(size * 256).All(t => Mathf.Abs(t.r - 128) <= 1 && Mathf.Abs(t.g - 128) <= 1 && Mathf.Abs(t.b - 128) <= 1), "the head is drawn on");
            Assert.Greater(texels.Count(t => t.b < 100), 1000, "no line is drawn between the ribs");
        }

        private static bool IsArm(Vector3 p) => Mathf.Abs(p.x) > 0.40f;

        private static bool IsTrunk(Vector3 p) => Mathf.Abs(p.x) < 0.27f;

        private static float Deep(IEnumerable<Vector3> points, float from, float to, System.Func<Vector3, bool> which = null)
        {
            float[] z = points.Where(p => p.y >= from && p.y <= to && (which == null || which(p))).Select(p => p.z).ToArray();
            return z.Max() - z.Min();
        }

        /// <summary>How far to the side its trunk goes between two heights.</summary>
        private float Wide(float from, float to) => _thin.Where(p => p.y >= from && p.y <= to && IsTrunk(p)).Max(p => p.x);
    }
}
