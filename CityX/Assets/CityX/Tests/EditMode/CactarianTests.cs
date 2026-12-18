using System.IO;
using System.Linq;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The Cactarian as data (docs/SPECIES.md, SourceArt/CactarianPerson): our own body unmoved under a ribbed green skin, spines on the body that
    /// each stand on a triangle of it (on the hands and feet too), spines on the head in clusters, and which of those something lies over.
    /// </summary>
    public sealed class CactarianTests
    {
        private const string SkinPath = "Assets/CityX/Character/Resources/Species/CactarianSkin.png";

        private static Mesh Body => AssetDatabase.LoadAssetAtPath<Mesh>("Assets/CityX/Character/FusedBody.asset");

        [Test]
        public void TheBodyIsOursUnmovedAndEverySpineStandsOnATriangleOfItOnTheHandsAndFeetToo()
        {
            SpeciesBodyData data = SpeciesBodyData.Load("Species/CactarianBody");
            Assert.IsNotNull(data);
            Mesh body = Body, skin = data.BodyFrom(body);
            CollectionAssert.AreEqual(body.vertices, skin.vertices, "a Cactarian is the same size as a human: no point of the body moves");
            Assert.IsTrue(data.HasParts, "it has no spines");
            Assert.AreEqual(data.PartTriangleCorners / 3, data.PartsLieBy.Length, "a spine's triangle does not know which of the skin's it stands on: clothes could not hide it");
            Assert.IsTrue(data.PartsLieBy.All(t => t >= 0 && t < data.TriangleCount));

            Mesh spines = data.Parts(Enumerable.Repeat(Matrix4x4.identity, data.BodyBones.Length).ToArray());
            Assert.Less(spines.triangles.Length / 3, 16000, "the spines are more than a crowd of Cactarians can be drawn with");
            var stoodOn = new System.Collections.Generic.HashSet<string>(spines.boneWeights.Select(weight => data.BodyBones[weight.boneIndex0].Split('_')[0]));
            foreach (string part in new[] { "spine", "arm", "forearm", "hand", "thigh", "shin", "foot" })
            {
                Assert.IsTrue(stoodOn.Contains(part), $"nothing stands on the {part} (owner: \"make spikes on his hands and parts of the body that have a lot of blank space\")");
            }
        }

        [Test]
        public void TheHeadsSpinesComeInClustersAllRoundItStandingOnTheSkull()
        {
            SpeciesBodyData data = SpeciesBodyData.Load("Species/CactarianHead");
            Assert.IsNotNull(data);
            Mesh spines = data.PartsAtRest("HeadSpines");
            Assert.AreEqual(spines.triangles.Length / 3, data.PartsLieBy.Length, "a triangle of the head's spines does not name its cluster");
            Vector3[] feet = SpineCover.Feet(spines.vertices, spines.triangles, data.PartsLieBy);
            Assert.Greater(feet.Length, 80);
            foreach (Vector3 foot in feet)
            {
                Assert.AreEqual(FusedBodyShape.HeadRadius, foot.magnitude, 0.012f, "a cluster does not stand on the skull");
            }
            Assert.IsTrue(feet.Any(f => f.z > 0.25f) && feet.Any(f => f.z < -0.25f) && feet.Any(f => f.x > 0.25f) && feet.Any(f => f.x < -0.25f) && feet.Any(f => f.y > 0.3f),
                "the pattern does not go all round the head: front (where a face may be put), back, both sides and the top");
            foreach (Vector3 point in spines.vertices)
            {
                Assert.Less(point.magnitude, FusedBodyShape.HeadRadius + 0.14f, "a spine is longer than the armour's longest");
            }
        }

        [Test]
        public void AClusterIsLeftOutWhenItsFootIsUnderWhatLiesOnTheHeadAndOnlyThen()
        {
            // Two clusters, one triangle each: their feet (the corner nearest the middle) at x = 1 and x = -1.
            var points = new[] { new Vector3(1, 0, 0), new Vector3(2, 0, 0), new Vector3(2, 1, 0), new Vector3(-1, 0, 0), new Vector3(-2, 0, 0), new Vector3(-2, 1, 0) };
            int[] triangles = { 0, 1, 2, 3, 4, 5 }, cluster = { 0, 1 };
            Vector3[] feet = SpineCover.Feet(points, triangles, cluster);
            Assert.AreEqual(new Vector3(1, 0, 0), feet[0]);
            Assert.AreEqual(new Vector3(-1, 0, 0), feet[1]);

            // A patch lying over the first one's foot, a little off it; the second is far from it.
            var patch = new[] { new Vector3(0.9f, -1, -1), new Vector3(0.9f, 1, -1), new Vector3(0.9f, 0, 2) };
            var covered = new bool[2];
            SpineCover.Mark(feet, patch, new[] { 0, 1, 2 }, 0.2f, covered);
            CollectionAssert.AreEqual(new[] { true, false }, covered);
            CollectionAssert.AreEqual(new[] { 3, 4, 5 }, SpineCover.Kept(triangles, cluster, covered));
            Assert.AreEqual(1, SpineCover.Standing(covered));

            covered = new bool[2];
            SpineCover.Mark(feet, patch, new[] { 0, 1, 2 }, 0.05f, covered);
            CollectionAssert.AreEqual(new[] { false, false }, covered, "it is 0.1 off the patch, and was left out at half that");
            Assert.Less(Vector3.Distance(new Vector3(0.9f, 0, 0), SpineCover.NearestOn(new Vector3(1, 0, 0), patch[0], patch[1], patch[2])), 1e-5f);
            Assert.Less(Vector3.Distance(patch[2], SpineCover.NearestOn(new Vector3(0.9f, 0, 9), patch[0], patch[1], patch[2])), 1e-5f, "past a corner, the corner is nearest");
        }

        [Test]
        public void ItStartsCactusGreenWithPalerSpinesAndItsSkinsPictureIsDryAndReadAsNumbers()
        {
            SpeciesPaint paint = SpeciesPaint.Of(Species.Cactarian);
            Assert.Greater(paint.Texels.Count(t => t.g > t.r * 1.5f && t.g > t.b * 1.5f), paint.Texels.Length * 9 / 10, "it is not green all over");
            Assert.Greater(paint.Texels.Count(t => t.r > t.g), 0, "its spines have no colour of their own: they would be green");

            Assert.IsFalse(((TextureImporter)AssetImporter.GetAtPath(SkinPath)).sRGBTexture, "the ribs' picture holds slopes and shares of light, not colours");
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            Assert.IsTrue(picture.LoadImage(File.ReadAllBytes(SkinPath)));
            Color32[] texels = picture.GetPixels32();
            Object.DestroyImmediate(picture);
            Assert.IsTrue(texels.All(t => t.a == 255), "a cactus is not slimy");
            Assert.Greater(texels.Count(t => t.b < 110), texels.Length / 200, "no grooves are drawn between its ribs");
        }
    }
}
