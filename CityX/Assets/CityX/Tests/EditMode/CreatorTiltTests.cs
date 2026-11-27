using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The creator's camera raised over the body or sunk under it (CreatorTilt; owner, 2026-11-27: "just have his feet stuck to the ground
    /// and the ability to rotate him around horizontally ... ability to change the camera angle"): it goes round the point of the body
    /// the view's middle is on, and its level place can always be read back from where it is.
    /// </summary>
    public sealed class CreatorTiltTests
    {
        // The creator's own: the camera 4 m in front of the body at +z, looking back at it and a little down; the body's upright line through its middle.
        private static readonly Vector3 Forward = Quaternion.Euler(11.0f, 180.0f, 0.0f) * Vector3.forward;
        private static readonly Vector3 Axis = new Vector3(0.0f, 1.3f, 0.0f);
        private static readonly Vector3 Home = new Vector3(0.0f, 1.6f, 4.0f);

        private static readonly Vector3[] Levels =
        {
            Home, new Vector3(0.0f, 2.3f, 1.1f), new Vector3(0.0f, 0.3f, 1.4f), new Vector3(0.0f, 1.0f, 2.5f), new Vector3(0.0f, 1.6f, 8.0f),
        };

        private static readonly float[] Tilts = { -80.0f, -45.0f, -10.0f, 0.0f, 20.0f, 64.0f };

        [Test]
        public void UntiltedTheCameraIsWhereItIsLevel()
        {
            foreach (Vector3 level in Levels)
            {
                Assert.Less(Vector3.Distance(level, CreatorTilt.Tilted(level, 0.0f, Forward, Axis)), 1e-5f);
                Assert.Less(Vector3.Distance(level, CreatorTilt.Level(level, 0.0f, Forward, Axis)), 1e-5f);
            }
        }

        [Test]
        public void ItGoesRoundThePointTheViewsMiddleIsOnAndKeepsItInTheMiddle()
        {
            foreach (Vector3 level in Levels)
            {
                Vector3 centre = CreatorTilt.Centre(level, Forward, Axis);
                Assert.AreEqual(Axis.x, centre.x, 1e-5f, "the middle point is off the body's upright line");
                Assert.AreEqual(Axis.z, centre.z, 1e-5f, "the middle point is off the body's upright line");
                Assert.Less(Vector3.Cross(centre - level, Forward).magnitude, 1e-4f, "the level view's middle does not look at it");
                foreach (float tilt in Tilts)
                {
                    Vector3 tilted = CreatorTilt.Tilted(level, tilt, Forward, Axis);
                    Vector3 looks = CreatorTilt.Turn(tilt, Forward) * Forward;
                    Assert.AreEqual(Vector3.Distance(level, centre), Vector3.Distance(tilted, centre), 1e-4f, $"tilted {tilt}, it is nearer or further from what it looks at");
                    Assert.Less(Vector3.Cross(centre - tilted, looks).magnitude, 1e-3f, $"tilted {tilt}, the view's middle has left what it was on");
                }
            }
        }

        [Test]
        public void APositiveTiltRaisesTheCameraAndLooksFurtherDown()
        {
            Vector3 up = CreatorTilt.Tilted(Home, 40.0f, Forward, Axis), down = CreatorTilt.Tilted(Home, -40.0f, Forward, Axis);
            Assert.Greater(up.y, Home.y + 1.0f);
            Assert.Less(down.y, Home.y - 1.0f);
            Assert.Less((CreatorTilt.Turn(40.0f, Forward) * Forward).y, Forward.y - 0.3f);
            Assert.Greater((CreatorTilt.Turn(-40.0f, Forward) * Forward).y, Forward.y + 0.3f);
            // From the other side of the body, the same.
            Vector3 behind = Quaternion.Euler(11.0f, 0.0f, 0.0f) * Vector3.forward;
            Assert.Greater(CreatorTilt.Tilted(new Vector3(0.0f, 1.6f, -4.0f), 40.0f, behind, Axis).y, Home.y + 1.0f);
        }

        [Test]
        public void TheLevelPlaceIsReadBackFromWhereTheCameraIs()
        {
            foreach (Vector3 level in Levels)
            {
                foreach (float tilt in Tilts)
                {
                    Vector3 tilted = CreatorTilt.Tilted(level, tilt, Forward, Axis);
                    Assert.Less(Vector3.Distance(level, CreatorTilt.Level(tilted, tilt, Forward, Axis)), 1e-3f, $"level {level}, tilted {tilt}");
                }
            }
        }

        [Test]
        public void APlaceSeenIsTurnedBackAndForthAboutTheSamePoint()
        {
            var place = new Vector3(0.3f, 2.2f, 0.1f);
            foreach (float tilt in Tilts)
            {
                Vector3 levelled = CreatorTilt.Levelled(place, Home, tilt, Forward, Axis);
                Assert.Less(Vector3.Distance(place, CreatorTilt.TiltedWith(levelled, Home, tilt, Forward, Axis)), 1e-4f);
                // What the tilted camera sees of the place is what the level camera sees of the levelled one.
                Vector3 tilted = CreatorTilt.Tilted(Home, tilt, Forward, Axis);
                Assert.AreEqual(Vector3.Distance(tilted, place), Vector3.Distance(Home, levelled), 1e-4f);
            }
        }

        [Test]
        public void TheViewNeverLooksStraightDownTheBodysUprightLine()
        {
            float levelLooksDown = CreatorTilt.LooksDownDegrees(Forward);
            Assert.AreEqual(11.0f, levelLooksDown, 0.01f);
            Assert.AreEqual(CreatorTilt.SteepestDegrees - 11.0f, CreatorTilt.Kept(500.0f, levelLooksDown), 1e-3f);
            Assert.AreEqual(-CreatorTilt.SteepestDegrees - 11.0f, CreatorTilt.Kept(-500.0f, levelLooksDown), 1e-3f);
            Assert.AreEqual(12.0f, CreatorTilt.Kept(12.0f, levelLooksDown), 1e-5f);
        }
    }
}
