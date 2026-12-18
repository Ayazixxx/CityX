using System.Linq;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The Phantom as data (docs/SPECIES.md, SourceArt/PhantomPerson): our own body unmoved down to the waist, its legs gone, and a tail on eight
    /// bones of its own in their place, one skin that parts into tongues, never wider than the trunk, whose paint and second coordinates are what
    /// the body's shader parts, waves and thins it away by (CityXWisp.hlsl).
    /// </summary>
    public sealed class PhantomTests
    {
        /// <summary>The rows of the paint the tail has to itself, as CityXWisp.hlsl and SourceArt/PhantomPerson/game_data.py know them.</summary>
        private const float StripFrom = 512.0f / 1792.0f, StripTo = 580.0f / 1792.0f;

        /// <summary>Where the tail leaves the trunk, metres up a standing body, and how thick the trunk is there.</summary>
        private const float Waist = 1.2f, Trunk = 0.26f;

        private static Mesh Body => AssetDatabase.LoadAssetAtPath<Mesh>("Assets/CityX/Character/FusedBody.asset");

        private static SpeciesBodyData Data
        {
            get
            {
                SpeciesBodyData data = SpeciesBodyData.Load("Species/PhantomBody");
                Assert.IsNotNull(data, "the Phantom's body is not in the game's resources, or cannot be read");
                return data;
            }
        }

        private static Mesh Tail(SpeciesBodyData data) => data.Parts(Enumerable.Repeat(Matrix4x4.identity, data.BodyBones.Length + data.TailBones).ToArray());

        [Test]
        public void TheBodyIsOursUnmovedItsLegsGoneAndNothingElse()
        {
            SpeciesBodyData data = Data;
            Mesh body = Body, skin = data.BodyFrom(body);
            Assert.IsTrue(data.Fits(body), "the body was rebuilt and the Phantom's files were not: run SourceArt/PhantomPerson/build.sh");
            CollectionAssert.AreEqual(body.vertices, skin.vertices, "above the waist a Phantom is a human: no point of the body moves, so a shirt fits as it did");
            CollectionAssert.AreEqual(body.uv, skin.uv);

            string[] bones = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab").GetComponentInChildren<SkinnedMeshRenderer>().bones.Select(b => b.name).ToArray();
            BoneWeight[] weights = body.boneWeights;
            Vector3[] points = body.vertices;
            int[] ours = body.triangles, theirs = skin.triangles;
            Assert.AreEqual(ours.Length, theirs.Length, "clothes hide the skin triangle by triangle, by number: a Phantom's has to have them all");
            int gone = 0;
            for (int t = 0; t < ours.Length; t += 3)
            {
                bool nothing = theirs[t] == theirs[t + 1] && theirs[t] == theirs[t + 2];
                bool ofALeg = false, ofAnArm = false;
                float top = float.NegativeInfinity;
                for (int c = 0; c < 3; c++)
                {
                    string bone = bones[weights[ours[t + c]].boneIndex0];
                    bool leg = bone.StartsWith("thigh") || bone.StartsWith("shin") || bone.StartsWith("foot");
                    ofALeg |= leg;
                    ofAnArm |= !leg && bone != "hips" && bone != "spine" && bone != "neck";
                    top = Mathf.Max(top, points[ours[t + c]].y);
                }
                if (nothing)
                {
                    gone++;
                    Assert.IsFalse(ofAnArm, "a triangle of an arm or a hand is gone");
                    Assert.Less(top, Waist - 0.02f, "the body is cut away above where the tail covers it");
                }
                else
                {
                    Assert.IsFalse(ofALeg, "a triangle of a leg is still drawn");
                    Assert.IsTrue(theirs[t] == ours[t] && theirs[t + 1] == ours[t + 1] && theirs[t + 2] == ours[t + 2]);
                }
            }
            Assert.Greater(gone, 10000, "the legs are still there");
        }

        [Test]
        public void TheTailLeavesTheTrunkWithoutASeamNeverWiderThanItHangsOnEightBonesAndSweepsBack()
        {
            SpeciesBodyData data = Data;
            Assert.AreEqual(8, data.TailBones);
            CollectionAssert.AreEqual(new[] { "hips", "spine" }, data.BodyBones);
            Assert.IsEmpty(data.PartsLieBy, "clothes would hide pieces of the tail");
            Mesh tail = Tail(data);
            Assert.Less(tail.triangles.Length / 3, 20000, "the tail is more than a crowd of Phantoms can be drawn with");
            Assert.AreEqual(Waist, tail.bounds.max.y, 0.005f);
            Assert.Greater(tail.bounds.min.y, 0.1f, "the tail drags on the ground: a Phantom floats");
            Assert.Less(tail.bounds.min.z, -0.7f, "the tail does not sweep back");
            Assert.Less(Mathf.Max(Mathf.Abs(tail.bounds.min.x), tail.bounds.max.x), Trunk + 0.003f, "the tail is wider than the waist (owner: \"it kinda reads as a skirt\")");
            Assert.Less(tail.bounds.max.z, Trunk + 0.003f, "the tail stands out in front of the belly");

            Vector3[] points = tail.vertices;
            BoneWeight[] weights = tail.boneWeights;
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i].y > Waist - 0.07f)
                {
                    // Held by the hips and the spine as the trunk's own skin is there: by the hips alone, a breath brought that skin out through it.
                    Assert.IsTrue(weights[i].boneIndex0 <= 1 && weights[i].boneIndex1 <= 1, "the tail's top is held by one of its own bones");
                    Assert.AreEqual(1.0f, weights[i].weight0 + weights[i].weight1, 0.01f, "the tail's top would come away from the trunk as it swings");
                    Assert.Greater(Mathf.Min(weights[i].weight0, weights[i].weight1), 0.05f, "the tail's top is not held by the spine as the skin under it is");
                }
                if (points[i].y > Waist - 0.03f)   // (above where the first wisp begins, under the tail's skin)
                {
                    Assert.AreEqual(Trunk, new Vector2(points[i].x, points[i].z).magnitude, 0.006f, "the tail's top does not lie in the trunk's skin: there would be a seam");
                }
            }
        }

        /// <summary>How many tongues the tail parts into, and how far inside its own share of the second coordinates a tongue's edges are (CityXWisp.hlsl, game_data.py).</summary>
        private const int Tongues = 7;
        private const float TongueEdge = 0.02f;

        [Test]
        public void ItsPaintRunsDownTheTailInRowsNoSkinUsesAndItIsOneSkinTillItPartsIntoTongues()
        {
            Mesh tail = Tail(Data);
            Vector2[] paint = tail.uv, place = new Vector2[paint.Length];
            var second = new System.Collections.Generic.List<Vector2>();
            tail.GetUVs(1, second);
            second.CopyTo(place);
            foreach (Vector2 p in paint)
            {
                Assert.IsTrue(p.x >= 0.0f && p.x <= 1.0f && p.y > StripFrom && p.y < StripTo, $"a point of the tail is painted at {p}, outside its own rows");
            }
            Assert.Less(paint.Min(p => p.x), 0.01f, "the shader wears the tail away by how far across the paint a point is: its top is not at the start");
            Assert.Greater(paint.Max(p => p.x), 0.99f);
            // (Three points of the chest, one triangle of no size, have a texel there.)
            Assert.Less(Body.uv.Count(uv => uv.y > StripFrom && uv.y < StripTo), 4, "the skin uses the tail's rows of the paint");

            // Which tongue a point is on, and where across it: every point plainly on one, each tongue running to a tip of its own.
            Assert.IsTrue(place.All(p => p.x >= 0.0f && p.x <= 1.0f && p.y >= 0.0f && p.y <= 1.0f));
            int[] tongue = place.Select(p => Mathf.FloorToInt(p.x * Tongues)).ToArray();
            Assert.IsTrue(place.All(p => Mathf.Repeat(p.x * Tongues, 1.0f) >= TongueEdge - 1e-4f && Mathf.Repeat(p.x * Tongues, 1.0f) <= 1.0f - TongueEdge + 1e-4f),
                "a point lies on the line between two tongues: the shader cannot tell which it is on");
            for (int k = 0; k < Tongues; k++)
            {
                Assert.IsTrue(Enumerable.Range(0, place.Length).Any(i => tongue[i] == k && place[i].y > 0.99f), $"tongue {k} has no tip");
            }
            Assert.Greater(place.Count(p => p.y == 0.0f), 2000, "the tail does not hang whole before it parts");

            // ONE SKIN, nothing of it over anything else of it (owner, 2026-12-18: "theres a visible line when it goes from solid to partly
            // transparent": wisps laid over a tail showed through it): above where they part, every edge of a tongue lies on its neighbour's.
            Vector3[] points = tail.vertices;
            var at = new System.Collections.Generic.Dictionary<Vector3Int, int>();
            foreach (Vector3 p in points)
            {
                Vector3Int key = Vector3Int.RoundToInt(p * 5000.0f);
                at[key] = at.TryGetValue(key, out int n) ? n + 1 : 1;
            }
            for (int i = 0; i < points.Length; i++)
            {
                float across = Mathf.Repeat(place[i].x * Tongues, 1.0f);
                if (place[i].y == 0.0f && (across < 2.0f * TongueEdge || across > 1.0f - 2.0f * TongueEdge))
                {
                    Assert.GreaterOrEqual(at[Vector3Int.RoundToInt(points[i] * 5000.0f)], 2, $"a tongue's edge at {points[i]} is not its neighbour's: the tail is open there");
                }
            }
        }

        [Test]
        public void ItIsPaleBeforeAnybodyPaintsIt()
        {
            SpeciesPaint paint = SpeciesPaint.Of(Species.Phantom);
            Assert.AreNotSame(SpeciesPaint.Of(Species.Human), paint, "the Phantom's own colours are not in the game's resources");
            Assert.Greater(paint.Texels.Count(t => t.r > 180 && t.g > 190 && t.b >= t.r), paint.Texels.Length * 9 / 10, "the Phantom is not pale all over");
            Assert.IsNull(paint.Finish);
        }

        /// <summary>The built game keeps only the versions of the body's shader some material asks for: these two ask for the player's as a tail's solid part and as its thinning one.</summary>
        [Test]
        public void TheBuiltGameKeepsThePlayersShaderWithWispsSolidAndThinning([Values(false, true)] bool thinning)
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab");
            Material skin = BodySurface.Skin(player.transform).sharedMaterial;
            string name = thinning ? "PhantomWispThinning" : "PhantomWisp";
            var kept = Resources.Load<Material>("Species/" + name);
            Assert.IsNotNull(kept);
            Assert.AreSame(skin.shader, kept.shader);
            var worn = new Material(skin);
            SpeciesBody.DrawAsWisps(worn, thinning: false);   // (the thinning one is a copy of the solid one, made see-through)
            if (thinning)
            {
                SpeciesBody.DrawAsWisps(worn, thinning: true);
            }
            CollectionAssert.AreEquivalent(worn.shaderKeywords, kept.shaderKeywords, $"give {name}.mat the keywords that part of a Phantom's tail has in the game");
            Assert.IsTrue(worn.IsKeywordEnabled(SpeciesBody.WispKeyword));
            Assert.AreEqual(thinning, worn.renderQueue >= (int)UnityEngine.Rendering.RenderQueue.Transparent, "which of the two is drawn with the see-through things");
            Object.DestroyImmediate(worn);
        }
    }
}
