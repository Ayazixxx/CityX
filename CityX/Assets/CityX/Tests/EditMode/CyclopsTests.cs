using System.Linq;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>The cyclops's own pieces (docs/SPECIES.md): the veins that hold its eyeball, the iris on it, its colours, and how the eye turns.</summary>
    public sealed class CyclopsTests
    {
        private static Mesh Veins(out SpeciesBodyData data)
        {
            data = SpeciesBodyData.Load("Species/CyclopsBody");
            return data.Parts(Enumerable.Repeat(Matrix4x4.identity, data.BodyBones.Length + data.TailBones).ToArray());
        }

        [Test]
        public void TheVeinsLieOnTheUndersideOfTheBallNeitherOffItNorThroughIt()
        {
            Mesh veins = Veins(out SpeciesBodyData data);
            int neck = System.Array.IndexOf(data.BodyBones, "neck");
            Assert.IsTrue(veins.boneWeights.All(w => w.boneIndex0 == neck && w.weight0 > 0.99f), "a vein hangs on something else than the neck, and is pulled off the ball");
            Assert.AreEqual(0, data.TailBones);
            Assert.IsEmpty(data.PartsLieBy, "clothes would hide pieces of the veins");

            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab");
            Vector3 middle = BodySurface.Skin(player.transform).transform.InverseTransformPoint(BodySurface.Head(player.transform).transform.position);
            float highest = veins.vertices.Max(p => Vector3.Angle(Vector3.down, p - middle));
            Assert.Less(highest + Iris.HalfAngle, EyeTurn.NearestUnder, "looking down, the iris goes under the veins");
            Assert.Greater(highest + Iris.HalfAngle, EyeTurn.NearestUnder - 4.0f, "looking down, the iris stops well short of the veins");
            Vector3[] points = veins.vertices.Select(p => p - middle).ToArray();
            Vector3[] under = points.Where(p => p.magnitude < FusedBodyShape.HeadRadius).ToArray();
            foreach (Vector3 p in points)
            {
                Assert.That(p.magnitude, Is.InRange(FusedBodyShape.HeadRadius - 0.02f, FusedBodyShape.HeadRadius + 0.016f), "a vein runs through the ball, or stands off it");
                Assert.IsTrue(under.Any(u => (u - p).sqrMagnitude < 0.03f * 0.03f), "a vein hovers off the ball: it does not go into it beside where it is highest");
            }
        }

        [Test]
        public void TheIrisIsADomeOnTheFrontOfTheBall()
        {
            Mesh iris = Iris.Dome(FusedBodyShape.HeadRadius);
            Vector3[] points = iris.vertices, normals = iris.normals;
            for (int v = 0; v < points.Length; v++)
            {
                Assert.That(points[v].magnitude, Is.InRange(FusedBodyShape.HeadRadius + 0.001f, FusedBodyShape.HeadRadius + 0.02f));
                Assert.Less(Vector3.Angle(Vector3.forward, points[v]), Iris.HalfAngle + 0.1f);
                Assert.Greater(Vector3.Dot(normals[v], points[v].normalized), 0.8f, "its light is wrong way round");
            }
            int[] corners = iris.triangles;
            for (int c = 0; c < corners.Length; c += 3)
            {
                Vector3 across = Vector3.Cross(points[corners[c + 1]] - points[corners[c]], points[corners[c + 2]] - points[corners[c]]);
                Assert.GreaterOrEqual(Vector3.Dot(across, points[corners[c + 2]]), 0.0f, "the iris can only be seen from inside the ball");
            }
            Object.DestroyImmediate(iris);
        }

        [Test]
        public void ACyclopsStartsAllRedUnderTheWhiteOfItsEye()
        {
            SpeciesPaint paint = SpeciesPaint.Of(Species.Cyclops);
            int head = paint.Texels.Length * 256 / 1792;
            Assert.IsTrue(paint.Texels.Take(head).All(t => t.r > 220 && t.g > 220 && t.b > 220), "the white of its eye is not white");
            Assert.IsTrue(paint.Texels.Skip(head).All(t => t.r > 2 * t.g && t.r > 2 * t.b), "a place on its body is not red");
        }

        [Test]
        public void TheFleshIsSlimyAndALizardsScalesAreDry()
        {
            foreach ((string picture, bool slimy) in new[] { ("CyclopsFlesh", true), ("LizardScales", false) })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath($"Assets/CityX/Character/Resources/Species/{picture}.png");
                Assert.AreEqual(slimy, importer.DoesSourceTextureHaveAlpha() && importer.alphaSource == TextureImporterAlphaSource.FromInput, picture);
                Assert.IsFalse(importer.sRGBTexture, picture + " is read as a colour");
            }
        }

        [Test]
        public void TheEyeTurnsToAnythingRoundItAndStaysThere()
        {
            foreach (Vector3 look in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.up, new Vector3(0.3f, 0.95f, -0.1f), new Vector3(-0.5f, -0.1f, 0.2f) })
            {
                Quaternion eye = Quaternion.Euler(0.0f, 10.0f, 0.0f);
                for (int i = 0; i < 60; i++) eye = EyeTurn.Step(eye, look, Vector3.up, Vector3.down, 1.0f / 60.0f);
                Assert.Less(Vector3.Angle(eye * Vector3.forward, look), 1.0f, $"it does not get round to {look}");
            }
            Quaternion still = Quaternion.Euler(12.0f, 30.0f, 0.0f);
            Assert.AreEqual(still, EyeTurn.Step(still, Vector3.zero, Vector3.up, Vector3.down, 1.0f));
        }

        /// <summary>Owner, 2026-12-15: "make it so the pupil never goes under the veins it just stops there".</summary>
        [Test]
        public void LookingDownTheEyeStopsAtTheVeinsOnTheSideThatIsLookedTo()
        {
            foreach (Vector3 under in new[] { Vector3.down, new Vector3(0.2f, -1.0f, -0.4f).normalized })   // a straight neck, and a bent one
            {
                Quaternion eye = Quaternion.identity;
                foreach (Vector3 look in new[] { new Vector3(0.0f, -0.9f, 0.5f), new Vector3(0.0f, -1.0f, 0.1f), Vector3.down, new Vector3(0.7f, -0.7f, 0.0f), new Vector3(-0.2f, -0.8f, -0.6f), new Vector3(0.1f, -0.6f, 0.9f) })
                {
                    for (int i = 0; i < 60; i++)
                    {
                        eye = EyeTurn.Step(eye, look, Vector3.up, under, 1.0f / 60.0f);
                        Assert.Greater(Vector3.Angle(eye * Vector3.forward, under), EyeTurn.NearestUnder - 0.1f, "it went over the veins");
                    }
                    Vector3 aside = Vector3.ProjectOnPlane(look, under);
                    if (aside.magnitude > 0.2f)
                    {
                        Assert.Less(Vector3.Angle(Vector3.ProjectOnPlane(eye * Vector3.forward, under), aside), 1.5f, $"looking to {look}, it stopped on another side");
                        Assert.Less(Vector3.Angle(eye * Vector3.forward, under), EyeTurn.NearestUnder + 1.0f, "it stopped before it got to the veins");
                    }
                }
            }
            Quaternion fallen = EyeTurn.KeptClear(Quaternion.identity, Vector3.forward);
            Assert.AreEqual(EyeTurn.NearestUnder, Vector3.Angle(fallen * Vector3.forward, Vector3.forward), 0.1f, "a bent neck laid the veins over it");
        }

        [Test]
        public void TheEyeTurnsAsFastAtThirtyFramesASecondAsAtAHundredAndTwenty()
        {
            Quaternion slow = Quaternion.identity, fast = Quaternion.identity;
            for (int i = 0; i < 3; i++) slow = EyeTurn.Step(slow, Vector3.right, Vector3.up, Vector3.down, 1.0f / 30.0f);
            for (int i = 0; i < 12; i++) fast = EyeTurn.Step(fast, Vector3.right, Vector3.up, Vector3.down, 1.0f / 120.0f);
            Assert.Less(Quaternion.Angle(slow, fast), 0.5f);
            Assert.That(Quaternion.Angle(slow, Quaternion.identity), Is.InRange(50.0f, 85.0f), "a tenth of a second on");
        }

        [Test]
        public void ASteepLookDownTurnsTheEyeTheWayTheCameraFacesNotToOneSide()
        {
            Vector3 look = new Vector3(0.0f, -0.97f, 0.24f).normalized;
            var eye = new Vector3(0.0f, 2.2f, 0.0f);
            Vector3 camera = eye + Vector3.right * 0.87f - look * 5.0f;
            Assert.Less(Vector3.Angle(PlayerGaze.Toward(eye, camera, look, camera + look * 7.0f), look), 0.5f);
        }

        [Test]
        public void TheGazeIsFromTheEyeToWhatTheCrosshairIsOnAndAWallAtArmsLengthDoesNotTurnItAside()
        {
            var eye = new Vector3(0.0f, 2.2f, 0.0f);
            var camera = new Vector3(0.87f, 2.4f, -5.0f);
            Vector3 far = camera + Vector3.forward * 60.0f;
            Assert.Less(Vector3.Angle(PlayerGaze.Toward(eye, camera, Vector3.forward, far), far - eye), 0.1f);
            Vector3 wall = camera + Vector3.forward * 5.4f;
            Assert.Less(Vector3.Angle(PlayerGaze.Toward(eye, camera, Vector3.forward, wall), Vector3.forward), 15.0f);
        }
    }
}
