using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>The premade noses (docs/FACE_PARTS.md): the lizard person's two slits as they are on its model, where they can be, and a save and the creator's FACE tab keeping to it.</summary>
    public sealed class NoseTests
    {
        private static FaceLook Slits(int up = 0, int size = 0) => new FaceLook { Nose = Noses.Slits, NoseUp = up, NoseSize = size }.On(Species.Lizard);

        [Test]
        public void NoNoseComesFirstAndTheSlitsAreForEverySpeciesWithAFace()
        {
            Assert.AreEqual(Noses.None, Noses.All[0].Key);
            foreach (Species.Entry species in Species.All)
            {
                Assert.IsTrue(Noses.Fits(Noses.None, species.Key));
                Assert.AreEqual(Eyes.Fits(Eyes.Round, species.Key), Noses.Fits(Noses.Slits, species.Key), species.Key);
            }
            Assert.IsFalse(Noses.Fits("not a nose", Species.Human));
            Assert.IsNull(NoseShape.For(FaceLook.None));
        }

        /// <summary>Owner, 2026-12-16: "its just like two slits pretty much". On the model they are 5 cm tall, under 1 cm wide and 4 cm apart, on a head as big as ours.</summary>
        [Test]
        public void ItIsTwoUprightSlitsEachTheOthersMirrorImage([Values(0, Noses.Smallest, Noses.Largest)] int size)
        {
            Mesh nose = NoseShape.For(Slits(size: size)).Mesh;
            Assert.AreSame(nose, NoseShape.For(Slits(up: 5, size: size)).Mesh, "every head makes its own copy");
            float scale = FacePart.ScaleOf(size);
            Vector3[] points = nose.vertices;
            Assert.IsTrue(points.All(p => Mathf.Abs(p.magnitude - FusedBodyShape.HeadRadius - NoseShape.Off) < 1e-5f), "it does not lie on the head");
            Vector2[] places = points.Select(EyeShape.PlaceOn).ToArray(), left = places.Where(p => p.x < 0.0f).ToArray(), right = places.Where(p => p.x > 0.0f).ToArray();
            Assert.AreEqual(left.Length, right.Length);
            foreach (Vector2 at in left) Assert.Less(right.Min(r => Vector2.Distance(r, new Vector2(-at.x, at.y))), 1e-5f, "the slits are not alike");
            float tall = right.Max(p => p.y) - right.Min(p => p.y), wide = right.Max(p => p.x) - right.Min(p => p.x), apart = right.Min(p => p.x) * 2.0f;
            Assert.AreEqual(0.049f * scale, tall, 0.001f);
            Assert.Less(wide, 0.012f * scale);
            Assert.AreEqual(0.036f * scale, apart, 0.003f * scale);

            int[] corners = nose.triangles;
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector3 a = points[corners[i]], across = Vector3.Cross(points[corners[i + 1]] - a, points[corners[i + 2]] - a);
                Assert.IsTrue(across.magnitude < 1e-9f || Vector3.Dot(across, a) > 0.0f, "a piece of it faces into the head");
            }
        }

        /// <summary>All of a face as it is first put: the nose is between the eyes and over the mouth, on none of them.</summary>
        [Test]
        public void WhereItIsFirstPutItIsClearOfTheEyesAndTheMouth()
        {
            FaceLook look = Slits();
            Vector3[] nose = NoseShape.For(look).Mesh.vertices.Select(p => (NoseShape.TurnTo(look) * p).normalized).ToArray();
            foreach (string eyes in Eyes.All.Select(e => e.Key).Where(key => key != Eyes.None))
            {
                EyeOutline outline = EyeOutline.Of(eyes);
                float nearest = nose.Min(way => outline.PastTheWhite(EyeShape.PlaceOn(Quaternion.Inverse(Eyes.TurnTo(0, 0, -1)) * way)));
                Assert.Greater(nearest, EyeOutline.Edge, $"it is on the {eyes} eyes");
            }
            float foot = nose.Min(way => Mathf.Atan2(way.y, way.z) * Mathf.Rad2Deg);
            foreach (string mouth in Mouths.All.Select(m => m.Key).Where(key => key != Mouths.None))
            {
                Assert.Greater(foot, MiddleOfTheUpperLip(MouthShape.Load(mouth)), $"it is in the {mouth}");
            }
        }

        /// <summary>How far up the head the highest of the mouth's hole is between the slits' outsides, degrees.</summary>
        private static float MiddleOfTheUpperLip(MouthShape mouth)
        {
            Mesh open = mouth.At(mouth.RestsOpen ? 1.0f : 0.0f);
            Vector3[] points = open.vertices;
            return open.GetTriangles(1).Select(i => points[i]).Where(p => p.z > 0.0f && Mathf.Abs(EyeShape.PlaceOn(p).x) < 0.028f).Max(p => Mathf.Atan2(p.y, p.z) * Mathf.Rad2Deg);
        }

        [Test]
        public void ASaveKeepsItWhereItWasPutAndAnOldOneHasNone()
        {
            var old = JsonUtility.FromJson<CharacterSave>("{\"Name\":\"Old\",\"Face\":{\"Mouth\":\"slit\"}}");
            old.Repair();
            Assert.AreEqual((Noses.None, 0, 0), (old.Face.Nose, old.Face.NoseUp, old.Face.NoseSize), "a save from before there were noses");

            FaceLook look = Slits(12, -3);
            var kept = JsonUtility.FromJson<CharacterSave>(JsonUtility.ToJson(new CharacterSave { Species = Species.Lizard, Face = look }));
            kept.Repair();
            Assert.AreEqual(look, kept.Face);
            Assert.AreEqual((Noses.Slits, 12, -3), (kept.Face.Nose, kept.Face.NoseUp, kept.Face.NoseSize));
            Assert.AreNotEqual(look, Slits(13, -3));
            Assert.AreNotEqual(look, Slits(12, -2));

            FaceLook most = Slits(100000, 100000), least = Slits(-100000, -100000);
            Assert.AreEqual((Noses.Highest, Noses.Largest, Noses.Lowest, Noses.Smallest), (most.NoseUp, most.NoseSize, least.NoseUp, least.NoseSize));
            Assert.AreEqual(Noses.None, look.On(Species.Cyclops).Nose, "a cyclops was given a nose in its eye");
        }

        [Test]
        public void TheFaceTabOffersEveryNoseWithItsPicture()
        {
            var page = new GameObject("FacePage", typeof(RectTransform));
            try
            {
                FacePage.BuildFrom(page.transform, FacePartCatalog.Current);
                MouthTests.TheTilesAre(page, FacePartTiles.Kind.Nose, FacePage.NoseKey, ButtonAction.Kind.CreatorNose);
            }
            finally
            {
                Object.DestroyImmediate(page);
            }
        }
    }
}
