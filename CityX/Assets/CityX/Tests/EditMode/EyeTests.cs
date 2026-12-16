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
    /// The premade eyes (docs/FACE_PARTS.md): two round circles with a round pupil in the middle, each the other's mirror image wherever they are
    /// put; lids that cover them without moving them; when they blink; and a save and the creator's FACE tab keeping to it.
    /// </summary>
    public sealed class EyeTests
    {
        private const float Reach = FusedBodyShape.HeadRadius + EyeShape.Off;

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
        public void NoEyesComeFirstAndTheRoundOnesAreForHumansPlastivoresRobotsAndLizardPeople()
        {
            Assert.AreEqual(Eyes.None, Eyes.All[0].Key);
            string[] with = { Species.Human, Species.Plastivore, Species.Robot, Species.Lizard };
            foreach (Species.Entry species in Species.All)
            {
                Assert.IsTrue(Eyes.Fits(Eyes.None, species.Key));
                Assert.AreEqual(with.Contains(species.Key), Eyes.Fits(Eyes.Round, species.Key), species.Key);
            }
            Assert.IsFalse(Eyes.Fits("not eyes", Species.Human));
        }

        [Test]
        public void TheWhiteIsARoundCircleAndThePupilARoundOneInItsMiddle()
        {
            Mesh eye = EyeShape.At(0.0f);
            Assert.AreSame(eye, EyeShape.At(0.0f), "every head makes its own copy");
            foreach ((FaceColours.Part part, float radius) in new[]
            {
                (FaceColours.Part.Pupil, EyeShape.PupilRadius), (FaceColours.Part.EyeWhite, EyeShape.Radius), (FaceColours.Part.Inside, EyeShape.Radius + EyeShape.Edge),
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

        [Test]
        public void WhereverTheyArePutTheTwoAreMirrorImagesOnTheHeadAndApart()
        {
            Vector3[] eye = EyeShape.At(0.0f).vertices;
            Assert.IsTrue(eye.All(p => Mathf.Abs(p.magnitude - Reach) < 0.0001f), "something is off the head");
            foreach ((int apart, int up) in new[] { (0, 0), (Eyes.Nearest, Eyes.Highest), (Eyes.Furthest, Eyes.Lowest), (Eyes.Nearest, Eyes.Lowest), (20, 30) })
            {
                Vector3[] right = eye.Select(p => Eyes.TurnTo(apart, up, 1) * p).ToArray();
                Vector3[] left = eye.Select(p => Vector3.Reflect(Eyes.TurnTo(apart, up, -1) * p, Vector3.right)).ToArray();
                Assert.IsTrue(right.All(p => left.Any(l => (l - p).sqrMagnitude < 1e-8f)), $"at {apart}, {up} the right eye is not the left one's mirror image");
                Assert.Greater(right.Min(p => p.x), 0.0f, $"at {apart}, {up} the eyes run into each other");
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
        public void TheLidsCoverTheEyeWithoutMovingItAndLeaveALineWhenShut()
        {
            float white = float.MaxValue, pupil = float.MaxValue;
            for (int step = 0; step <= EyeShape.Steps; step++)
            {
                Mesh eyes = EyeShape.At(step / (float)EyeShape.Steps);
                float whiteNow = AreaOf(eyes, FaceColours.Part.EyeWhite), pupilNow = AreaOf(eyes, FaceColours.Part.Pupil);
                Assert.Less(whiteNow, white, $"step {step} is no further shut");
                Assert.LessOrEqual(pupilNow, pupil + 1e-7f);
                Assert.IsTrue(PointsOf(eyes, FaceColours.Part.Pupil).All(p => p.Off < EyeShape.PupilRadius + 0.005f), "the pupil went with the lids");
                white = whiteNow;
                pupil = pupilNow;
            }
            Assert.AreEqual(0.0f, white, 1e-6f, "shut, the white still shows");
            Assert.AreEqual(0.0f, pupil, 1e-6f, "shut, the pupil still shows");
            Assert.Greater(AreaOf(EyeShape.At(1.0f), FaceColours.Part.Inside), 1e-4f, "shut, nothing is left of the eyes");
        }

        [Test]
        public void APlaceOnTheHeadIsFoundAgainFromEitherEye()
        {
            for (int apart = Eyes.Nearest; apart <= Eyes.Furthest; apart += 4)
            {
                for (int up = Eyes.Lowest; up <= Eyes.Highest; up += 4)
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

            FaceLook look = new FaceLook { Eyes = Eyes.Round, EyesApart = 12, EyesUp = -7, EyeWhite = Color.yellow, Pupil = Color.red }.On(Species.Robot);
            var kept = JsonUtility.FromJson<CharacterSave>(JsonUtility.ToJson(new CharacterSave { Species = Species.Robot, Face = look }));
            kept.Repair();
            Assert.AreEqual(look, kept.Face);
            Assert.AreEqual((12, -7), (kept.Face.EyesApart, kept.Face.EyesUp));

            look.EyesApart = 100000;
            look.EyesUp = -100000;
            look = look.On(Species.Robot);
            Assert.AreEqual((Eyes.Furthest, Eyes.Lowest), (look.EyesApart, look.EyesUp));
            Assert.AreEqual(Eyes.None, look.On(Species.Cyclops).Eyes, "a cyclops was given two more eyes");
        }

        [Test]
        public void TheFaceTabOffersTheEyesWithTheirPicturesAndTheSlidersForWhereTheyAre()
        {
            var page = new GameObject("FacePage", typeof(RectTransform));
            try
            {
                FacePage.BuildFrom(page.transform, FacePartCatalog.Current);
                MouthTests.TheTilesAre(page, FacePartTiles.Kind.Eyes, FacePage.EyesKey, ButtonAction.Kind.CreatorEyes);
                var placing = page.GetComponentInChildren<EyePlacing>(true);
                Assert.AreEqual((Eyes.Nearest, Eyes.Furthest), ((int)placing.Apart.minValue, (int)placing.Apart.maxValue));
                Assert.AreEqual((Eyes.Lowest, Eyes.Highest), ((int)placing.Height.minValue, (int)placing.Height.maxValue));
            }
            finally
            {
                Object.DestroyImmediate(page);
            }
        }
    }
}
