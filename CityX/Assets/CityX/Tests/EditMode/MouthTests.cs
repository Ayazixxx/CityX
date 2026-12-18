using System.Collections.Generic;
using System.IO;
using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using CityX.UIEditor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.Tests
{
    /// <summary>
    /// The premade mouths (docs/FACE_PARTS.md): each has its shape, which stays on the round head however far it opens and wears the paint where
    /// the plain head does; who can have which; how a mouth moves; and a save, the server and the creator's FACE tab keeping to it.
    /// </summary>
    public sealed class MouthTests
    {
        private static IEnumerable<string> Shapes() => Mouths.All.Select(m => m.Key).Where(key => key != Mouths.None);

        [Test]
        public void NoMouthComesFirstAndHasNoShape()
        {
            Assert.AreEqual(Mouths.None, Mouths.All[0].Key);
            CollectionAssert.AllItemsAreUnique(Mouths.All.Select(m => m.Key));
            Assert.IsNull(MouthShape.Load(Mouths.None));
            Assert.IsNull(MouthShape.Load("not a mouth"));
        }

        [Test]
        public void TheSlitRestsShutAndTheGrinOpen()
        {
            Assert.IsFalse(MouthShape.Load(Mouths.Slit).RestsOpen);
            Assert.IsTrue(MouthShape.Load(Mouths.Grin).RestsOpen);
        }

        /// <summary>Where it is first put, and at the ends of how far it can be slid and how small and large it can be made, all of them together.</summary>
        private static IEnumerable<TestCaseData> Placed()
        {
            foreach (string mouth in Shapes())
            {
                foreach (int up in new[] { 0, Mouths.Lowest, Mouths.Highest })
                {
                    foreach (int size in new[] { 0, Mouths.Smallest, Mouths.LargestOf(mouth) }) yield return new TestCaseData(mouth, up, size);
                }
            }
        }

        private static MouthShape At(string mouth, int up, int size)
        {
            MouthShape shape = MouthShape.Load(mouth);
            Assert.IsNotNull(shape, $"{mouth} has no file in Resources/Faces");
            if (up == 0 && size == 0) return shape;
            MouthShape own = shape.Own();
            own.Put(up, size);
            return own;
        }

        [TestCaseSource(nameof(Placed))]
        public void HoweverFarItOpensItIsTheSameRoundHeadWithNoTearAndNoFold(string mouth, int up, int size)
        {
            MouthShape shape = At(mouth, up, size);
            float radius = FusedBodyShape.HeadRadius;
            foreach (float open in new[] { 0.0f, 0.5f, 1.0f })
            {
                Mesh head = shape.At(open);
                Assert.AreSame(head, shape.At(open), "every head makes its own copy");
                Assert.AreEqual(2, head.subMeshCount);
                Assert.Less((head.GetIndexCount(0) + head.GetIndexCount(1)) / 3, 9000, "more triangles than a head is worth");
                Vector3[] points = head.vertices;
                int[] skin = head.GetTriangles(0);
                Assert.Less(points.Max(p => p.magnitude), radius + 0.0005f, $"{open} open, something stands off the head");
                Assert.Greater(skin.Min(v => points[v].magnitude), radius - 0.0005f, $"{open} open, the skin is dented");
                for (int i = 0; i < skin.Length; i += 3)
                {
                    Vector3 a = points[skin[i]], b = points[skin[i + 1]], c = points[skin[i + 2]];
                    Assert.Greater(Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c), 0.0f, $"{open} open, the skin is folded over at {a}");
                }
            }
        }

        [TestCaseSource(nameof(Shapes))]
        public void TheLipsAreWhereItIsPutAndAsBigAsItIsMadeAndEveryHeadWithItSharesIt(string mouth)
        {
            MouthShape first = MouthShape.Load(mouth), put = MouthShape.Load(mouth, up: 8, size: -6), under = MouthShape.Load(mouth, Mouths.Lowest, Mouths.LargestOf(mouth));
            Assert.Greater(under.Bottom, -80.0f, "it goes under the head");
            Assert.AreSame(put, MouthShape.Load(mouth, 8, -6), "every head makes its own copy");
            Assert.AreNotSame(first, put);
            float scale = FacePart.ScaleOf(-6);
            Assert.AreEqual(first.Aside * scale, put.Aside, 0.01f);
            Assert.AreEqual((first.Top + first.Bottom) * 0.5f + 8.0f, (put.Top + put.Bottom) * 0.5f, 0.01f);
            Assert.AreEqual((first.Top - first.Bottom) * scale, put.Top - put.Bottom, 0.01f);

            // And so is what is drawn: the inside, which is all that the lips go round.
            float rest = first.RestsOpen ? 1.0f : 0.0f;
            (float Aside, float Top, float Bottom) Seen(MouthShape shape)
            {
                Mesh head = shape.At(rest);
                Vector3[] points = head.vertices;
                Vector3[] inside = head.GetTriangles(1).Distinct().Select(v => points[v].normalized).ToArray();
                return (inside.Max(p => Mathf.Asin(p.x)) * Mathf.Rad2Deg, inside.Max(p => Mathf.Atan2(p.y, p.z)) * Mathf.Rad2Deg, inside.Min(p => Mathf.Atan2(p.y, p.z)) * Mathf.Rad2Deg);
            }
            (float Aside, float Top, float Bottom) was = Seen(first), now = Seen(put);
            Assert.AreEqual(was.Aside * scale, now.Aside, 0.5f);
            float middle = (first.Top + first.Bottom) * 0.5f;
            Assert.AreEqual(middle + (was.Top - middle) * scale + 8.0f, now.Top, 0.5f);
            Assert.AreEqual(middle + (was.Bottom - middle) * scale + 8.0f, now.Bottom, 0.5f);
        }

        /// <summary>The creator's body keeps one shape and puts it elsewhere again and again; what others wear stays as it is.</summary>
        [Test]
        public void AShapeOfOnesOwnIsDrawnAnewOnTheSameMeshWhereverItIsPut()
        {
            MouthShape shared = MouthShape.Load(Mouths.Slit), own = shared.Own();
            Mesh head = own.At(0.0f);
            Vector3[] before = head.vertices, others = shared.At(0.0f).vertices;
            CollectionAssert.AreEqual(others, before);
            own.Put(10, 4);
            Assert.AreSame(head, own.At(0.0f), "a mesh more for every place it is dragged over");
            CollectionAssert.AreNotEqual(before, head.vertices);
            CollectionAssert.AreEqual(others, shared.At(0.0f).vertices, "the others' mouths went with it");
            own.Put(0, 0);
            CollectionAssert.AreEqual(before, own.At(0.0f).vertices, "it did not come back");
        }

        [TestCaseSource(nameof(Placed))]
        public void AtRestThePaintLiesWhereItDoesOnAPlainHead(string mouth, int up, int size)
        {
            MouthShape shape = At(mouth, up, size);
            Mesh head = shape.At(shape.RestsOpen ? 1.0f : 0.0f), plain = HeadMesh.Build();
            Vector2[] places = head.uv, plainPlaces = plain.uv;
            Vector3[] points = head.vertices;
            float crown = plainPlaces.Min(p => p.y), chin = plainPlaces.Max(p => p.y);
            foreach (int v in head.GetTriangles(0).Distinct())
            {
                Vector3 way = points[v].normalized;
                Assert.AreEqual(Mathf.Lerp(crown, chin, Mathf.Acos(Mathf.Clamp(way.y, -1.0f, 1.0f)) / Mathf.PI), places[v].y, 0.0002f, $"at {way}");
                if (new Vector2(way.x, way.z).magnitude > 0.02f)   // round a pole every place is the same
                {
                    float round = Mathf.Atan2(way.z, way.x) / (2.0f * Mathf.PI);
                    Assert.Less(Mathf.Abs(Mathf.DeltaAngle(round * 360.0f, places[v].x * 360.0f)), 0.5f, $"at {way}");
                }
            }
            Object.DestroyImmediate(plain);
        }

        [Test]
        public void TheGrinIsForAllButARobotAndTheSlitForEveryoneWithAFace()
        {
            foreach (Species.Entry species in Species.All)
            {
                Assert.IsTrue(Mouths.Fits(Mouths.None, species.Key));
                if (species.Playable) Assert.AreEqual(species.Key != Species.Cyclops, Mouths.Fits(Mouths.Slit, species.Key), species.Key);
                // (Owner, 2026-12-18: "make the lizard mouth available for every race besides eyeball and robot".)
                if (species.Playable) Assert.AreEqual(species.Key != Species.Cyclops && species.Key != Species.Robot, Mouths.Fits(Mouths.Grin, species.Key), species.Key);
            }
            Assert.IsFalse(Mouths.Fits("not a mouth", Species.Human));
        }

        private static void Run(MouthMotion mouth, float seconds, bool dead = false)
        {
            for (float t = 0.0f; t < seconds; t += 1.0f / 60.0f) mouth.Tick(1.0f / 60.0f, dead);
        }

        [Test]
        public void AStrikeOpensAShutMouthAndShutsAnOpenOneAndBothGoBackToRest()
        {
            var slit = new MouthMotion(restsOpen: false);
            var grin = new MouthMotion(restsOpen: true);
            foreach (MouthMotion.Act act in new[] { MouthMotion.Strike, MouthMotion.Struck, MouthMotion.Shown })
            {
                slit.Do(act);
                grin.Do(act);
                Run(slit, act.Seconds);
                Run(grin, act.Seconds);
                Assert.AreEqual(act.Away, slit.Open, 0.01f);
                Assert.AreEqual(1.0f - act.Away, grin.Open, 0.01f);
                Run(slit, 0.5f);
                Run(grin, 0.5f);
                Assert.AreEqual(0.0f, slit.Open);
                Assert.AreEqual(1.0f, grin.Open);
            }
        }

        [Test]
        public void AVoiceOpensItAsLoudAsItIsAndAQuietRoomLeavesItAtRest()
        {
            var grin = new MouthMotion(restsOpen: true);
            for (int i = 0; i < 60; i++)
            {
                grin.Hear(0.0f);   // an open microphone, nobody speaking
                grin.Tick(1.0f / 60.0f, dead: false);
            }
            Assert.AreEqual(1.0f, grin.Open, "a quiet room shut the grin");
            var slit = new MouthMotion(restsOpen: false);
            foreach (float loudness in new[] { 0.9f, 0.3f })
            {
                for (int i = 0; i < 15; i++)
                {
                    slit.Hear(loudness);
                    slit.Tick(1.0f / 60.0f, dead: false);
                }
                Assert.AreEqual(loudness, slit.Open, 0.01f);
            }
            Run(slit, 1.0f);
            Assert.AreEqual(0.0f, slit.Open, "it did not shut once the voice stopped");
        }

        [Test]
        public void SpeechIsLouderThanARoomAndAShoutLouderThanSpeech()
        {
            float Loud(float height) => MouthMotion.LoudnessOf(Enumerable.Range(0, 320).Select(i => height * Mathf.Sin(i * 0.2f)).ToArray());
            Assert.AreEqual(0.0f, Loud(0.005f));
            Assert.Greater(Loud(0.06f), 0.3f);
            Assert.Less(Loud(0.06f), 0.9f);
            Assert.AreEqual(1.0f, Loud(0.4f));
            Assert.AreEqual(0.0f, MouthMotion.LoudnessOf(new float[0]));
        }

        [Test]
        public void ADrinkPouredInHoldsItOpenThroughABlowAndLeavesAnOpenOneAsItIs()
        {
            var slit = new MouthMotion(restsOpen: false) { Drinks = true };
            var grin = new MouthMotion(restsOpen: true) { Drinks = true };
            Run(slit, 0.5f);
            Assert.AreEqual(1.0f, slit.Open, 0.01f, "it does not open for a drink");
            foreach (MouthMotion mouth in new[] { slit, grin })
            {
                mouth.Do(MouthMotion.Struck);
                Run(mouth, 0.2f);
                Assert.AreEqual(1.0f, mouth.Open, 0.01f, "it shuts on what is poured into it");
                mouth.Drinks = false;
            }
            Run(slit, 1.0f);
            Run(grin, 1.0f);
            Assert.AreEqual(0.0f, slit.Open, 0.01f, "the drink gone, it does not shut again");
            Assert.AreEqual(1.0f, grin.Open, 0.01f, "a grin does not stay open");
        }

        [Test]
        public void AJawThatBitesOpensAndShutsWhateverItRestsAsAndIsItselfAgainAfter()
        {
            var slit = new MouthMotion(restsOpen: false);
            var grin = new MouthMotion(restsOpen: true);
            foreach (MouthMotion mouth in new[] { slit, grin })
            {
                float rests = mouth.Open;
                foreach (float open in new[] { 1.0f, 0.0f, 0.4f })
                {
                    mouth.Chews = open;
                    Run(mouth, 0.1f);
                    Assert.AreEqual(open, mouth.Open, 0.01f, "it does not follow the bite");
                }
                mouth.Chews = null;
                Run(mouth, 1.0f);
                Assert.AreEqual(rests, mouth.Open, 0.01f, "done eating, it is not as it was");
            }
        }

        /// <summary>Where a drink goes in is on the head between the lips, with none of the skin in the way, wherever the mouth is put.</summary>
        [TestCaseSource(nameof(Placed))]
        public void ItsOpeningIsBetweenTheLipsInTheMiddleOfTheFace(string mouth, int up, int size)
        {
            MouthShape shape = At(mouth, up, size);
            Vector3 way = shape.Opening.normalized;
            Assert.AreEqual(FusedBodyShape.HeadRadius, shape.Opening.magnitude, 1e-4f);
            Mesh open = shape.At(1.0f);
            Vector3[] points = open.vertices;
            int[] skin = open.GetTriangles(0);
            for (int i = 0; i < skin.Length; i += 3)
            {
                Assert.IsFalse(Crosses(way, points[skin[i]], points[skin[i + 1]], points[skin[i + 2]]), "the skin of the face is where a drink is to go in");
            }
        }

        /// <summary>Whether a line out from the middle of the head goes through the triangle.</summary>
        private static bool Crosses(Vector3 way, Vector3 a, Vector3 b, Vector3 c)
        {
            float ab = Vector3.Dot(way, Vector3.Cross(a, b)), bc = Vector3.Dot(way, Vector3.Cross(b, c)), ca = Vector3.Dot(way, Vector3.Cross(c, a));
            return Vector3.Dot(way, a) > 0.0f && ((ab > 0.0f && bc > 0.0f && ca > 0.0f) || (ab < 0.0f && bc < 0.0f && ca < 0.0f));
        }

        [Test]
        public void TheDeadGapeAndStopTalking()
        {
            var slit = new MouthMotion(restsOpen: false);
            slit.Do(MouthMotion.Struck);
            Run(slit, 1.0f, dead: true);
            Assert.AreEqual(MouthMotion.Slack, slit.Open, 0.01f);
        }

        [Test]
        public void ASaveKeepsTheFaceAndAnOldOneHasNone()
        {
            var old = JsonUtility.FromJson<CharacterSave>("{\"Name\":\"Old\"}");
            old.Repair();
            Assert.AreEqual(FaceLook.None, old.Face, "a save from before there were mouths");

            Assert.AreEqual((0, 0), (old.Face.MouthUp, old.Face.MouthSize));

            FaceLook green = new FaceLook { Mouth = Mouths.Grin, MouthUp = 7, MouthSize = -4, Teeth = Color.green }.On(Species.Lizard);
            var kept = JsonUtility.FromJson<CharacterSave>(JsonUtility.ToJson(new CharacterSave { Species = Species.Lizard, Face = green }));
            kept.Repair();
            Assert.AreEqual(green, kept.Face);
            Assert.AreEqual((7, -4), (kept.Face.MouthUp, kept.Face.MouthSize));
            green.MouthUp = -1000;
            green.MouthSize = 1000;
            FaceLook most = green.On(Species.Lizard);
            Assert.AreEqual((Mouths.Lowest, Mouths.LargestOf(Mouths.Grin)), (most.MouthUp, most.MouthSize), "a mouth can be put off the head");

            var robot = new CharacterSave { Species = Species.Robot, Face = green };
            robot.Repair();
            Assert.AreEqual(Mouths.None, robot.Face.Mouth, "a robot kept a mouth it cannot have");
            Assert.AreEqual(Color.green, robot.Face.Teeth);
        }

        [Test]
        public void TheFaceTabOffersEveryMouthWithItsPicture()
        {
            var page = new GameObject("FacePage", typeof(RectTransform));
            try
            {
                FacePage.BuildFrom(page.transform, FacePartCatalog.Current);
                TheTilesAre(page, FacePartTiles.Kind.Mouth, FacePage.MouthKey, ButtonAction.Kind.CreatorMouth);
            }
            finally
            {
                Object.DestroyImmediate(page);
            }
        }

        /// <summary>A kind's page has a tile for every one of its parts, with its picture, that puts that one on.</summary>
        internal static void TheTilesAre(GameObject page, FacePartTiles.Kind kind, string key, ButtonAction.Kind action)
        {
            FacePartTiles tiles = page.GetComponentsInChildren<FacePartTiles>(true).Single(t => t.Of == kind);
            FacePart[] parts = FacePartTiles.PartsOf(kind);
            Assert.AreEqual(parts.Length, tiles.Frames.Length);
            for (int i = 0; i < tiles.Frames.Length; i++)
            {
                string part = parts[i].Key;
                Assert.IsNotNull(tiles.Frames[i].GetComponent<Button>(), $"{part} cannot be clicked");
                var wiring = tiles.Frames[i].GetComponent<ButtonAction>();
                Assert.AreEqual(action, wiring.Action);
                Assert.AreEqual(i, wiring.Value, $"{part}'s tile puts another one on");
                Assert.IsTrue(File.Exists(HairIconBaker.FacePathFor(key, part)), $"no picture of {part} -- run CityX/Bake Face Icons");
                Assert.AreSame(FaceIcons.For(key, part), tiles.Frames[i].GetComponentInChildren<RawImage>(true).texture);
            }
        }
    }
}
