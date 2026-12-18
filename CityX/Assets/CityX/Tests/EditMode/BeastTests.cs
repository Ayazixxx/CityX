using System.Linq;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The Beast as data (docs/SPECIES.md, SourceArt/BeastPerson): our own body unmoved under a coat of locks that each stand on a triangle of our
    /// skin, none on its belly, hands or feet, tufts hanging out over the belly's edge; locks all round its head but its face, which is shaped as
    /// Curious George's is; a dark coat and paler bare skin before anybody paints it.
    /// </summary>
    public sealed class BeastTests
    {
        private static Mesh Body => AssetDatabase.LoadAssetAtPath<Mesh>("Assets/CityX/Character/FusedBody.asset");

        [Test]
        public void TheBodyIsOursUnmovedAndItsCoatStandsOnItAllButTheBellyTheHandsAndTheFeet()
        {
            SpeciesBodyData data = SpeciesBodyData.Load("Species/BeastBody");
            Assert.IsNotNull(data);
            Mesh body = Body, skin = data.BodyFrom(body);
            CollectionAssert.AreEqual(body.vertices, skin.vertices, "a Beast is the same size as a human: no point of the body moves");
            Assert.AreEqual(data.PartTriangleCorners / 3, data.PartsLieBy.Length, "a lock's triangle does not know which of the skin's it stands on: clothes could not hide it");
            Assert.IsTrue(data.PartsLieBy.All(t => t >= 0 && t < data.TriangleCount));

            Mesh coat = data.Parts(Enumerable.Repeat(Matrix4x4.identity, data.BodyBones.Length).ToArray());
            Assert.Less(coat.triangles.Length / 3, 24000, "the coat is more than a crowd of Beasts can be drawn with");
            var stoodOn = new System.Collections.Generic.HashSet<string>(coat.boneWeights.Select(weight => data.BodyBones[weight.boneIndex0].Split('_')[0]));
            foreach (string part in new[] { "hips", "spine", "arm", "forearm", "thigh", "shin" })
            {
                Assert.IsTrue(stoodOn.Contains(part), $"no fur on the {part}");
            }
            // A lock at a wrist or an ankle may be held partly by the hand or the foot beside it; none is theirs outright.
            foreach (BoneWeight weight in coat.boneWeights)
            {
                string bone = data.BodyBones[weight.boneIndex0].Split('_')[0];
                bool bare = bone == "hand" || bone == "foot" || bone.StartsWith("index") || bone.StartsWith("middle") || bone.StartsWith("ring") || bone.StartsWith("little") || bone.StartsWith("thumb");
                Assert.IsFalse(bare && weight.weight0 > 0.8f, $"fur stands on the {bone} (owner: fur \"except for on the face, tummy, hands, and feet\")");
            }
            // The belly: the patch down the front of the trunk that a lizard person's pale belly is. No lock stands in it (on a triangle of the
            // skin there), and tufts of the coat beside it hang out over its edge.
            Vector3[] skinPoints = body.vertices, points = coat.vertices;
            int[] skinTriangles = body.triangles;
            foreach (int stoodOnTriangle in data.PartsLieBy.Distinct())
            {
                Vector3 foot = (skinPoints[skinTriangles[stoodOnTriangle * 3]] + skinPoints[skinTriangles[stoodOnTriangle * 3 + 1]] + skinPoints[skinTriangles[stoodOnTriangle * 3 + 2]]) / 3.0f;
                Assert.IsFalse(OverTheBelly(foot, BareHalfWidth - 0.03f), "fur stands on the belly");
            }
            Assert.IsTrue(points.Any(p => OverTheBelly(p, BareHalfWidth)), "no fur hangs over the belly's edge (owner: \"some fur bits hanging over just so its not such a hard line\")");
            Assert.IsFalse(points.Any(p => OverTheBelly(p, 0.05f)), "the fur beside the belly hangs right across it");
            Assert.IsTrue(points.Any(p => p.z < -0.2f && p.y > 1.0f && p.y < 1.7f), "no fur on the back");
        }

        /// <summary>Half the width of the belly that is wholly bare, metres (SourceArt/SpeciesTools/belly.py).</summary>
        private const float BareHalfWidth = 0.15f;

        private static bool OverTheBelly(Vector3 point, float halfWidth)
        {
            return Mathf.Abs(point.x) < halfWidth && point.z > 0.2f && point.y > 1.05f && point.y < 1.75f;
        }

        [Test]
        public void TheHeadsLocksStandAllRoundItButTheFaceWhichIsShapedAsCuriousGeorgesIs()
        {
            SpeciesBodyData data = SpeciesBodyData.Load("Species/BeastHead");
            Assert.IsNotNull(data);
            Mesh locks = data.PartsAtRest("HeadSpines");
            Assert.AreEqual(locks.triangles.Length / 3, data.PartsLieBy.Length, "a triangle of the head's fur does not name its lock");
            Vector3[] feet = SpineCover.Feet(locks.vertices, locks.triangles, data.PartsLieBy);
            Assert.Greater(feet.Length, 200);
            Assert.IsTrue(feet.Any(f => f.z < -0.25f) && feet.Any(f => f.x > 0.25f) && feet.Any(f => f.x < -0.25f) && feet.Any(f => f.y > 0.3f), "the fur does not go round the head: back, both sides and the top");
            Assert.IsFalse(feet.Any(f => f.z > 0.3f && Mathf.Abs(f.y) < 0.08f && Mathf.Abs(f.x) < 0.1f), "fur stands on the face");

            // Not a box (owner: "make the monkeys face skin shaped like curious george's face"): the hair comes down to a point between the eyes,
            // lower than it is over either of them, and the muzzle under them is wider than the eyes' part. Degrees round from straight ahead, and up.
            (float Round, float Up)[] where = feet.Select(f => (Mathf.Atan2(Mathf.Abs(f.x), f.z) * Mathf.Rad2Deg, Mathf.Asin(f.y / f.magnitude) * Mathf.Rad2Deg)).ToArray();
            float betweenTheEyes = where.Where(w => w.Round < 13.0f && w.Up > 0.0f).Min(w => w.Up), overAnEye = where.Where(w => w.Round >= 13.0f && w.Round < 21.0f && w.Up > 0.0f).Min(w => w.Up);
            Assert.Less(betweenTheEyes, overAnEye - 8.0f, "the hairline is level across the forehead");
            float byTheEyes = where.Where(w => w.Up > 12.0f && w.Up < 26.0f).Min(w => w.Round), byTheMuzzle = where.Where(w => w.Up > -28.0f && w.Up < -12.0f).Min(w => w.Round);
            Assert.Greater(byTheMuzzle, byTheEyes + 8.0f, "the muzzle is no wider than the eyes' part of the face");
        }

        [Test]
        public void ItsCoatIsDarkAndItsBareSkinPalerAndTheFleeceIsAPictureUnderThePaint()
        {
            SpeciesPaint paint = SpeciesPaint.Of(Species.Beast);
            Assert.AreNotSame(SpeciesPaint.Of(Species.Human), paint, "the Beast's own colours are not in the game's resources");
            int dark = paint.Texels.Count(t => t.r < 90), pale = paint.Texels.Count(t => t.r > 140);
            Assert.Greater(dark, paint.Texels.Length / 2, "the Beast's coat is not dark");
            Assert.Greater(pale, paint.Texels.Length / 100, "nothing of the Beast is bare");
            var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/CityX/Character/Resources/Species/BeastSkin.png");
            Assert.IsNotNull(importer, "the fleece's picture is not in the game's resources");
            Assert.IsFalse(importer.sRGBTexture, "the fleece is read as colour: its slopes would be bent");
        }
    }
}
