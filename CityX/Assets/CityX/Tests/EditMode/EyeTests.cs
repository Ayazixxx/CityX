using System.Collections.Generic;
using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The premade eyes (docs/FACE_PARTS.md): the round ones and the slanting ones as they were asked for, each the other's mirror image however they are
    /// put; lids that cover them without moving them; when they blink; and a save and the creator's FACE tab keeping to it.
    /// </summary>
    public sealed class EyeTests
    {
        private const float Reach = FusedBodyShape.HeadRadius + EyeShape.Off;

        private static IEnumerable<string> Shapes() => Eyes.All.Select(e => e.Key).Where(key => key != Eyes.None);

        internal static Mesh Eye(string eyes, int side, float shut, string pupil = Pupils.Circle, int turn = 0, bool flipped = false, int size = 0)
        {
            return EyeShape.For(new FaceLook { Eyes = eyes, PupilShape = pupil, EyesTurn = turn, EyesFlipped = flipped, EyesSize = size }, side).At(shut);
        }

        /// <summary>The points of an eye that are drawn: not those of pieces with no size, which is what is left of a part where a lid covers it.</summary>
        internal static HashSet<int> DrawnPointsOf(Mesh eye)
        {
            Vector3[] points = eye.vertices;
            int[] corners = eye.triangles;
            var drawn = new HashSet<int>();
            for (int i = 0; i < corners.Length; i += 3)
            {
                if (Across(points, corners, i).magnitude > 1e-8f) drawn.UnionWith(new[] { corners[i], corners[i + 1], corners[i + 2] });
            }
            return drawn;
        }

        /// <summary>The points of an eye drawn as <paramref name="part"/>, each as how far over the head it is from the eye's middle, metres, and which way round.</summary>
        private static List<(float Off, float Round)> PointsOf(Mesh eye, FaceColours.Part part)
        {
            Vector3[] points = eye.vertices;
            Vector2[] places = eye.uv;
            return DrawnPointsOf(eye).Where(v => places[v] == FaceColours.PlaceOf(part)).Select(v =>
                (Vector3.Angle(points[v], Vector3.forward) * Mathf.Deg2Rad * FusedBodyShape.HeadRadius, Mathf.Atan2(points[v].y, points[v].x) * Mathf.Rad2Deg)).ToList();
        }

        [Test]
        public void NoEyesComeFirstAndTheOthersAreForHumansPlastivoresRobotsAndLizardPeople()
        {
            Assert.AreEqual(Eyes.None, Eyes.All[0].Key);
            string[] with = { Species.Human, Species.Plastivore, Species.Robot, Species.Lizard };
            foreach (Species.Entry species in Species.All)
            {
                Assert.IsTrue(Eyes.Fits(Eyes.None, species.Key));
                foreach (string eyes in Shapes()) Assert.AreEqual(with.Contains(species.Key), Eyes.Fits(eyes, species.Key), $"{eyes} on {species.Key}");
            }
            Assert.IsFalse(Eyes.Fits("not eyes", Species.Human));
        }

        [Test]
        public void TheWhiteIsARoundCircleAndThePupilARoundOneInItsMiddle()
        {
            Mesh eye = Eye(Eyes.Round, -1, 0.0f);
            Assert.AreSame(eye, Eye(Eyes.Round, 1, 0.0f), "every eye makes its own copy");
            foreach ((FaceColours.Part part, float radius) in new[]
            {
                (FaceColours.Part.Pupil, EyeOutline.PupilRadius), (FaceColours.Part.EyeWhite, EyeOutline.RoundRadius),
                (FaceColours.Part.Inside, EyeOutline.RoundRadius + EyeOutline.Edge),
            })
            {
                List<(float Off, float Round)> points = PointsOf(eye, part);
                Assert.Less(points.Max(p => p.Off), radius + 0.0002f, $"the {part} bulges");
                for (int way = -180; way < 180; way += 20)
                {
                    float reaches = points.Where(p => Mathf.Abs(Mathf.DeltaAngle(p.Round, way)) <= 10.0f).Max(p => p.Off);
                    Assert.AreEqual(radius, reaches, 0.0015f, $"the {part} is not round at {way} degrees");
                }
            }
        }

        /// <summary>The owner's drawing (2026-12-15): a straight lid slanting down to the nose, and the white round underneath it, hanging deepest towards the outside.</summary>
        [Test]
        public void TheSlantingEyeHasAStraightLidDownToTheNoseAndABellyUnderIt()
        {
            EyeOutline eye = EyeOutline.Of(Eyes.Slant);
            EyeOutline.Cut[] white = eye.Cuts.Where(c => c.High > c.Low + 1e-5f).ToArray();
            EyeOutline.Cut inner = white.First(), outer = white.Last(), deepest = white.OrderByDescending(c => c.High - c.Low).First();
            Assert.IsTrue(white.All(c => Mathf.Abs(c.High - inner.High) < 1e-5f), "the upper lid is not straight");
            Vector2 lid = eye.Place(outer.Along, outer.High) - eye.Place(inner.Along, inner.High);
            Assert.AreEqual(31.0f, Mathf.Atan2(lid.y, lid.x) * Mathf.Rad2Deg, 2.0f, "the slant in the drawing");
            float along = (deepest.Along - inner.Along) / (outer.Along - inner.Along), deep = (deepest.High - deepest.Low) / lid.magnitude;
            Assert.AreEqual(0.61f, along, 0.05f, "how far along the lid the white is deepest");
            Assert.AreEqual(0.44f, deep, 0.02f, "how deep it is there");
            for (int i = 1; i + 1 < white.Length; i++)
            {
                Vector2 before = eye.Place(white[i - 1].Along, white[i - 1].Low), at = eye.Place(white[i].Along, white[i].Low), after = eye.Place(white[i + 1].Along, white[i + 1].Low);
                Assert.Less(Vector2.SignedAngle(before - at, after - at), 0.0f, $"the belly is dented at {at}");
            }
        }

        [Test]
        public void TheEdgeIsAsWideAllRoundAndThePupilIsOnTheWhiteHoweverBigTheyAre([ValueSource(nameof(Shapes))] string eyes,
            [Values(0, Eyes.Smallest, Eyes.Largest)] int size)
        {
            EyeOutline outline = EyeOutline.Of(eyes, size), first = EyeOutline.Of(eyes);
            Assert.AreEqual(FacePart.ScaleOf(size), outline.Reach / first.Reach, 0.001f, "the white is not as big as it was made");
            foreach (EyeOutline.Cut cut in outline.Cuts)
            {
                foreach (float edge in new[] { cut.Under, cut.Over })
                {
                    Vector2 at = outline.Place(cut.Along, edge);
                    Assert.AreEqual(EyeOutline.Edge, outline.PastTheWhite(at), 0.0012f, $"the edge at {at}");
                }
            }
            for (int way = 0; way < 360; way += 15)
            {
                var off = new Vector2(Mathf.Cos(way * Mathf.Deg2Rad), Mathf.Sin(way * Mathf.Deg2Rad)) * (EyeOutline.PupilRadius * outline.Scale);
                Assert.Less(outline.PastTheWhite(off), 0.0f, "the pupil is cut off by a lid");
            }
            Assert.Less(first.Reach, IrisPupil.Reach, "the picture of the iris does not reach the end of the white");
        }

        [TestCaseSource(nameof(Shapes))]
        public void HoweverTheyArePutTheTwoAreMirrorImagesOnTheHead(string eyes)
        {
            foreach (bool flipped in new[] { false, true })
            {
                foreach ((int apart, int up, int turn, int size) in new[]
                {
                    (0, 0, 0, 0), (Eyes.Nearest, Eyes.Highest, 90, Eyes.Largest), (Eyes.Furthest, Eyes.Lowest, -35, Eyes.Smallest), (20, 30, 180, 5),
                })
                {
                    Vector3[] On(int side) => Eye(eyes, side, 0.0f, flipped: flipped, size: size).vertices
                        .Select(p => Eyes.TurnTo(apart, up, side) * Quaternion.AngleAxis(side * turn, Vector3.forward) * p).ToArray();
                    Vector3[] right = On(1), left = On(-1).Select(p => Vector3.Reflect(p, Vector3.right)).ToArray();
                    Assert.IsTrue(right.All(p => Mathf.Abs(p.magnitude - Reach) < 0.0001f), "something is off the head");
                    Assert.IsTrue(right.All(p => left.Any(l => (l - p).sqrMagnitude < 1e-8f)), $"at {apart}, {up}, turned {turn}, the right eye is not the left one's mirror image");
                }
            }
        }

        /// <summary>A flip makes each eye what the other was; a turned iris is upright still, so the light falls on it from where it does on everything.</summary>
        [Test]
        public void AFlipSwapsTheSlantingEyesAndAnIrisStaysUprightHoweverTheyAreTurned()
        {
            Assert.AreSame(Eye(Eyes.Slant, 1, 0.0f), Eye(Eyes.Slant, -1, 0.0f, flipped: true));
            Assert.AreSame(Eye(Eyes.Slant, -1, 0.0f), Eye(Eyes.Slant, 1, 0.0f, flipped: true));
            Assert.AreNotSame(Eye(Eyes.Slant, -1, 0.0f), Eye(Eyes.Slant, 1, 0.0f));
            foreach (int side in new[] { -1, 1 })
            {
                foreach (int turn in new[] { 0, 30, -90, 180 })
                {
                    Mesh eye = Eye(Eyes.Slant, side, 0.0f, Pupils.Iris, turn);
                    Vector2[] places = eye.uv;
                    Vector3[] points = eye.vertices;
                    foreach (int i in DrawnPointsOf(eye).Where(v => places[v] != EyePicture.PlaceOfEdge))
                    {
                        Vector2 onTheHead = EyeShape.PlaceOn(Quaternion.AngleAxis(side * turn, Vector3.forward) * points[i]);
                        Assert.Less((EyePicture.PlaceOf(onTheHead, IrisPupil.Reach) - places[i]).magnitude, 0.001f, $"turned {turn}, the iris is not upright");
                    }
                }
            }
        }

        /// <summary>Out of the triangle whose first corner is the <paramref name="i"/>th, twice as long as it has square metres.</summary>
        private static Vector3 Across(Vector3[] points, int[] corners, int i)
        {
            return Vector3.Cross(points[corners[i + 1]] - points[corners[i]], points[corners[i + 2]] - points[corners[i]]);
        }

        private static float AreaOf(Mesh eyes, FaceColours.Part part)
        {
            Vector3[] points = eyes.vertices;
            Vector2[] places = eyes.uv;
            int[] corners = eyes.triangles;
            float area = 0.0f;
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector3 across = Across(points, corners, i);
                Assert.GreaterOrEqual(Vector3.Dot(across, points[corners[i]]), -1e-7f, "a piece of the eye is folded over");
                if (places[corners[i]] == FaceColours.PlaceOf(part)) area += across.magnitude * 0.5f;
            }
            return area;
        }

        [Test]
        public void TheLidsCoverTheEyeWithoutMovingItAndLeaveALineWhenShut([ValueSource(nameof(Shapes))] string of, [Values(-1, 1)] int side,
            [Values(0, Eyes.Smallest, Eyes.Largest)] int size)
        {
            float white = float.MaxValue, pupil = float.MaxValue;
            for (int step = 0; step <= EyeShape.Steps; step++)
            {
                Mesh eyes = Eye(of, side, step / (float)EyeShape.Steps, size: size);
                float whiteNow = AreaOf(eyes, FaceColours.Part.EyeWhite), pupilNow = AreaOf(eyes, FaceColours.Part.Pupil);
                Assert.Less(whiteNow, white, $"step {step} is no further shut");
                Assert.LessOrEqual(pupilNow, pupil + 1e-7f);
                Assert.IsTrue(PointsOf(eyes, FaceColours.Part.Pupil).All(p => p.Off < EyeOutline.PupilRadius * FacePart.ScaleOf(size) + 0.005f), "the pupil went with the lids");
                white = whiteNow;
                pupil = pupilNow;
            }
            Assert.AreEqual(0.0f, white, 1e-6f, "shut, the white still shows");
            Assert.AreEqual(0.0f, pupil, 1e-6f, "shut, the pupil still shows");
            Assert.Greater(AreaOf(Eye(of, side, 1.0f, size: size), FaceColours.Part.Inside), 1e-4f, "shut, nothing is left of the eyes");
        }

        [Test]
        public void APlaceOnTheHeadIsFoundAgainFromEitherEye()
        {
            for (int apart = Eyes.Nearest; apart <= Eyes.Furthest; apart += 8)
            {
                for (int up = Eyes.Lowest; up <= Eyes.Highest; up += 8)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        (float away, float over) = Eyes.PlaceOf(Eyes.TurnTo(apart, up, side) * Vector3.forward);
                        Assert.AreEqual((apart, up), Eyes.StepsTo(side * away, over));
                    }
                }
            }
            Assert.AreEqual((Eyes.Furthest, Eyes.Lowest), Eyes.StepsTo(200.0f, -200.0f), "eyes can be put off the face");
        }

        [Test]
        public void TheyBlinkEveryFourToTwelveSecondsAndNotAllBodiesTogether()
        {
            const float Frame = 1.0f / 60.0f;
            var firsts = new HashSet<float>();
            for (int seed = 0; seed < 8; seed++)
            {
                var eyes = new EyeMotion(seed);
                float open = 0.0f, shut = 0.0f, longest = 0.0f;
                int blinks = 0;
                bool was = false;
                for (float t = 0.0f; t < 120.0f; t += Frame)
                {
                    eyes.Tick(Frame, dead: false);
                    bool now = eyes.Shut >= 1.0f;
                    if (now && !was && ++blinks == 1) firsts.Add(t);
                    was = now;
                    if (eyes.Shut > 0.0f && open > 0.2f) Assert.Greater(open, 3.9f, "they blink again too soon");   // (but for two together)
                    open = eyes.Shut <= 0.0f ? open + Frame : 0.0f;
                    shut = eyes.Shut > 0.0f ? shut + Frame : 0.0f;
                    longest = Mathf.Max(longest, shut);
                    Assert.Less(open, 12.1f, "they stare");
                }
                Assert.That(blinks, Is.InRange(120 / 13, 120 / 4), "blinks in two minutes");
                Assert.Less(longest, 0.4f, "a blink is slow");
            }
            Assert.Greater(firsts.Count, 5, "everybody blinks at once");
        }

        [Test]
        public void TheDeadShutTheirEyesAndTheLivingOpenThemAgain()
        {
            var eyes = new EyeMotion(1);
            void Run(int frames, bool dead)
            {
                for (int i = 0; i < frames; i++) eyes.Tick(1.0f / 60.0f, dead);
            }
            Run(60, dead: true);
            Assert.AreEqual(1.0f, eyes.Shut);
            Run(1000, dead: true);
            Assert.AreEqual(1.0f, eyes.Shut, "a corpse opened its eyes");
            Run(12, dead: false);
            Assert.AreEqual(0.0f, eyes.Shut, 0.01f);
        }

        [Test]
        public void ASaveKeepsTheEyesWhereTheyWerePutAndNeverOffTheHead()
        {
            var old = JsonUtility.FromJson<CharacterSave>("{\"Name\":\"Old\",\"Face\":{\"Mouth\":\"slit\"}}");
            old.Repair();
            Assert.AreEqual(new FaceLook { Mouth = Mouths.Slit }.On(Species.Human), old.Face, "a save from before there were eyes");
            Assert.AreEqual(Eyes.None, old.Face.Eyes);

            FaceLook look = new FaceLook { Eyes = Eyes.Slant, EyesApart = 12, EyesUp = -7, EyesTurn = 25, EyesFlipped = true, EyesSize = 6, EyeWhite = Color.yellow, Pupil = Color.red }.On(Species.Robot);
            var kept = JsonUtility.FromJson<CharacterSave>(JsonUtility.ToJson(new CharacterSave { Species = Species.Robot, Face = look }));
            kept.Repair();
            Assert.AreEqual(look, kept.Face);
            Assert.AreEqual((12, -7, 25, true, 6), (kept.Face.EyesApart, kept.Face.EyesUp, kept.Face.EyesTurn, kept.Face.EyesFlipped, kept.Face.EyesSize));

            look.EyesApart = 100000;
            look.EyesUp = -100000;
            look.EyesTurn = 725;
            look.EyesSize = 1000;
            look = look.On(Species.Robot);
            Assert.AreEqual((Eyes.Furthest, Eyes.Lowest, 5, Eyes.Largest), (look.EyesApart, look.EyesUp, look.EyesTurn, look.EyesSize));
            Assert.AreEqual(Eyes.None, look.On(Species.Cyclops).Eyes, "a cyclops was given two more eyes");
        }

        [Test]
        public void TheFaceTabOffersTheEyesWithTheirPicturesAndWhatPutsThemWhereTheyAreWanted()
        {
            var page = new GameObject("FacePage", typeof(RectTransform));
            try
            {
                FacePage.BuildFrom(page.transform, FacePartCatalog.Current);
                MouthTests.TheTilesAre(page, FacePartTiles.Kind.Eyes, FacePage.EyesKey, ButtonAction.Kind.CreatorEyes);
                FacePlacing[] placing = page.GetComponentsInChildren<FacePlacing>(true);
                CollectionAssert.AreEquivalent(new[] { CharacterCreator.Part.Eyes, CharacterCreator.Part.Mouth, CharacterCreator.Part.Nose }, placing.Select(p => p.Part));
                foreach (FacePlacing of in placing)
                {
                    Assert.AreEqual(CharacterCreator.Knob.Size, of.Size.Does);
                    Assert.AreEqual(of.Part == CharacterCreator.Part.Eyes, of.Flip != null, "a mouth or a nose is its own mirror image");
                    Assert.AreEqual(of.Part == CharacterCreator.Part.Eyes, of.Turn != null);
                    Assert.AreEqual(ButtonAction.Kind.CreatorResetPart, of.Reset.GetComponent<ButtonAction>().Action);
                    if (of.Flip != null) Assert.AreEqual(ButtonAction.Kind.CreatorFlipEyes, of.Flip.GetComponent<ButtonAction>().Action);
                }
                Assert.IsEmpty(page.GetComponentsInChildren<UnityEngine.UI.Slider>(true).Where(s => s.name.StartsWith("Eyes")), "the old sliders are still there");
            }
            finally
            {
                Object.DestroyImmediate(page);
            }
        }
    }
}
