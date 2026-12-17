using System.Collections.Generic;
using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>The premade noses (docs/FACE_PARTS.md): the lizard person's two slits as they are on its model, the hole of one cut off, a person's that stands out of the face, where they can be, and a save and the creator's FACE tab keeping to it.</summary>
    public sealed class NoseTests
    {
        private static FaceLook Slits(int up = 0, int size = 0) => Wearing(Noses.Slits, up, size);

        private static FaceLook Wearing(string nose, int up = 0, int size = 0) => new FaceLook { Nose = nose, NoseUp = up, NoseSize = size }.On(Species.Lizard);

        [Test]
        public void NoNoseComesFirstAndTheOthersAreForEverySpeciesWithAFace()
        {
            Assert.AreEqual(Noses.None, Noses.All[0].Key);
            foreach (Species.Entry species in Species.All)
            {
                Assert.IsTrue(Noses.Fits(Noses.None, species.Key));
                foreach (FacePart nose in Noses.All.Skip(1)) Assert.AreEqual(Eyes.Fits(Eyes.Round, species.Key), Noses.Fits(nose.Key, species.Key), nose.Key + " on " + species.Key);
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

            LiesOnTheHead(nose);
        }

        /// <summary>Every piece of it faces out, and the middle of none is under the skin.</summary>
        private static void LiesOnTheHead(Mesh nose)
        {
            Vector3[] points = nose.vertices;
            int[] corners = nose.triangles;
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector3 a = points[corners[i]], b = points[corners[i + 1]], c = points[corners[i + 2]], across = Vector3.Cross(b - a, c - a);
                Assert.IsTrue(across.magnitude < 1e-9f || Vector3.Dot(across, a) > 0.0f, "a piece of it faces into the head");
                Assert.Greater(((a + b + c) / 3.0f).magnitude, FusedBodyShape.HeadRadius + 0.5f * NoseShape.Off, "the head comes through it");
            }
        }

        /// <summary>Owner, 2026-12-16, over a picture of a face: "make this sliced off/animal looking nose as a nose option". One hole, sharp at the top and widest low down, with a ridge of the head's own skin up its middle.</summary>
        [Test]
        public void TheSlicedOneIsAHoleSharpAtTheTopWithARidgeUpItsMiddle([Values(0, Noses.Smallest, Noses.Largest)] int size)
        {
            NoseShape shape = NoseShape.For(Wearing(Noses.Sliced, size: size));
            LiesOnTheHead(shape.Mesh);
            float scale = FacePart.ScaleOf(size);
            Vector2[] places = shape.Mesh.vertices.Select(EyeShape.PlaceOn).ToArray();
            foreach (Vector2 at in places)
            {
                Assert.Less(places.Min(p => Vector2.Distance(p, new Vector2(-at.x, at.y))), 1e-5f, "its halves are not alike");
                Assert.IsTrue(at.x > shape.Box.xMin - 1e-5f && at.x < shape.Box.xMax + 1e-5f && at.y > shape.Box.yMin - 1e-5f && at.y < shape.Box.yMax + 1e-5f, "it is out of its box");
            }
            float top = places.Max(p => p.y), foot = places.Min(p => p.y), widest = places.Max(p => p.x);
            Assert.AreEqual(0.101f * scale, top - foot, 0.002f * scale);
            Assert.AreEqual(0.0f, places.Where(p => p.y > top - 1e-5f).Max(p => Mathf.Abs(p.x)), 1e-5f, "its top is not sharp");
            Assert.AreEqual(0.067f * scale, 2.0f * widest, 0.002f * scale);
            Assert.Less(places.First(p => p.x > widest - 1e-5f).y, Mathf.Lerp(foot, top, 0.4f), "it is not widest low down");
            float Ridge(float from, float to) => places.Where(p => p.y >= Mathf.Lerp(foot, top, from) && p.y <= Mathf.Lerp(foot, top, to)).Min(p => Mathf.Abs(p.x));
            Assert.Less(Ridge(0.8f, 1.0f), 1e-5f, "it is not one hole at the top");
            Assert.Greater(Ridge(0.0f, 0.2f), 0.005f * scale, "there is no ridge at its foot");
        }

        /// <summary>Owner, 2026-12-16: "a basic human nose option fitting the games artstyle". One skin, closed into the head all round, standing furthest out at its tip, alike on both sides.</summary>
        [Test]
        public void TheHumanOneStandsOutOfTheHead([Values(0, Noses.Smallest, Noses.Largest)] int size, [Values(Noses.Human, Noses.HumanLow)] string nose)
        {
            FaceLook look = Wearing(nose, size: size);
            NoseShape shape = NoseShape.For(look);
            Mesh skin = shape.SkinOf(look);
            float scale = FacePart.ScaleOf(size);
            Vector3[] points = skin.vertices, normals = skin.normals;
            float[] off = points.Select(p => p.magnitude - FusedBodyShape.HeadRadius).ToArray();
            Assert.AreEqual((nose == Noses.Human ? 0.053f : 0.0185f) * scale, off.Max(), 0.002f * scale);
            Vector2 tip = EyeShape.PlaceOn(points[System.Array.IndexOf(off, off.Max())]);
            Assert.IsTrue(Mathf.Abs(tip.x) < 0.001f && tip.y < shape.Box.center.y, "its tip is not low down in the middle");

            int[] corners = skin.triangles;
            var sides = new Dictionary<(int, int), int>();
            for (int i = 0; i < corners.Length; i += 3)
            {
                (int a, int b, int c) = (corners[i], corners[i + 1], corners[i + 2]);
                Vector3 faces = Vector3.Cross((points[b] - points[a]) * 1000.0f, (points[c] - points[a]) * 1000.0f).normalized;
                Assert.Greater(Vector3.Dot(faces, (normals[a] + normals[b] + normals[c]).normalized), 0.7f, "a piece of it is not lit the way it faces");
                foreach ((int from, int to) in new[] { (a, b), (b, c), (c, a) })
                {
                    var side = (Mathf.Min(from, to), Mathf.Max(from, to));
                    sides[side] = sides.TryGetValue(side, out int met) ? met + 1 : 1;
                }
            }
            foreach ((int from, int to) in sides.Where(s => s.Value == 1).Select(s => s.Key))
            {
                Assert.Less(Mathf.Max(off[from], off[to]), -0.002f * scale, "its edge is not under the head's skin");
            }
            Assert.IsTrue(sides.Values.All(met => met <= 2) && sides.Values.Any(met => met == 1));
            foreach (Vector3 at in points)
            {
                Assert.Less(points.Min(p => Vector3.Distance(p, new Vector3(-at.x, at.y, at.z))), 0.0005f * scale, "its halves are not alike");
                Vector2 place = EyeShape.PlaceOn(at);
                Assert.IsTrue(place.x > shape.Box.xMin - 1e-4f && place.x < shape.Box.xMax + 1e-4f && place.y > shape.Box.yMin - 1e-4f && place.y < shape.Box.yMax + 1e-4f, "it is out of its box");
            }
        }

        /// <summary>Owner, 2026-12-16: "make a flat version". Lines lying on the head as the eyes do, and nothing that stands out.</summary>
        [Test]
        public void TheFlatOneIsLinesOnTheHead([Values(0, Noses.Smallest, Noses.Largest)] int size)
        {
            FaceLook look = Wearing(Noses.HumanFlat, size: size);
            NoseShape shape = NoseShape.For(look);
            Assert.IsNull(shape.SkinOf(look));
            LiesOnTheHead(shape.Mesh);
            float scale = FacePart.ScaleOf(size);
            Vector2[] places = shape.Mesh.vertices.Select(EyeShape.PlaceOn).ToArray();
            foreach (Vector2 at in places)
            {
                Assert.Less(places.Min(p => Vector2.Distance(p, new Vector2(-at.x, at.y))), 0.0002f * scale, "its halves are not alike");
                Assert.IsTrue(at.x > shape.Box.xMin - 0.001f && at.x < shape.Box.xMax + 0.001f && at.y > shape.Box.yMin - 0.001f && at.y < shape.Box.yMax + 0.001f, "it is out of its box");
            }
        }

        /// <summary>The paint of the head goes on over it without a break: each place on it is painted as the head is straight under it, wherever it has been slid to.</summary>
        [Test]
        public void TheHumanOneWearsThePaintOfTheHeadUnderIt([Values(0, Noses.Lowest, Noses.Highest)] int up)
        {
            FaceLook look = Wearing(Noses.Human, up);
            Mesh skin = NoseShape.For(look).SkinOf(look);
            Assert.AreSame(skin, NoseShape.For(look).SkinOf(look), "every head makes its own copy");
            Vector3[] points = skin.vertices;
            Vector2[] places = skin.uv;
            for (int i = 0; i < points.Length; i++)
            {
                Assert.Less(Vector2.Distance(HeadMesh.PaintPlaceOf((NoseShape.TurnTo(look) * points[i]).normalized), places[i]), 1e-5f);
            }
        }

        [Test]
        public void ItsNostrilsAreUnderTheTipOnItsSkin()
        {
            FaceLook look = Wearing(Noses.Human);
            NoseShape shape = NoseShape.For(look);
            Mesh dark = shape.Mesh, skin = shape.SkinOf(look);
            Vector3[] on = skin.vertices, points = dark.vertices, normals = dark.normals;
            int[] corners = skin.triangles;
            float DownTo(Vector3 from, Vector3 way) => Enumerable.Range(0, corners.Length / 3).Select(t => MeshRays.Meets(from, way, on[corners[t * 3]], on[corners[t * 3 + 1]], on[corners[t * 3 + 2]], 0.001f)).Where(d => d > 0.0f).DefaultIfEmpty(float.MaxValue).Min();
            for (int i = 0; i < points.Length; i++)
            {
                Assert.That(DownTo(points[i] + normals[i] * 0.02f, -normals[i]) - 0.02f, Is.InRange(0.0002f, 0.0022f), "a nostril is not on the skin");
            }
            Vector3 looks = normals.Aggregate((a, b) => a + b).normalized;
            Assert.Less(looks.y, -0.5f, "the nostrils are not on the underside");
            Assert.AreEqual(0.0f, looks.x, 0.01f);
            Assert.Less(points.Max(p => p.magnitude), on.Max(p => p.magnitude), "they are round the front of the tip");
        }

        /// <summary>All of a face as it is first put: the nose is between the eyes and over the mouth, on none of them.</summary>
        [Test]
        public void WhereItIsFirstPutItIsClearOfTheEyesAndTheMouth([Values(Noses.Slits, Noses.Sliced, Noses.Human, Noses.HumanLow, Noses.HumanFlat)] string key)
        {
            FaceLook look = Wearing(key);
            NoseShape shape = NoseShape.For(look);
            Mesh whole = shape.SkinOf(look) != null ? shape.SkinOf(look) : shape.Mesh;
            Vector3[] nose = whole.vertices.Where(p => p.magnitude > FusedBodyShape.HeadRadius).Select(p => (NoseShape.TurnTo(look) * p).normalized).ToArray();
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
