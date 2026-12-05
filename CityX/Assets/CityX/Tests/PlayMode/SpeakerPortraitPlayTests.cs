using System.Collections;
using CityX.Character;
using CityX.UI;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The picture of whoever the player talks to (SpeakerPortrait) shows him alone: anything else kept on the portrait layer (the player's own
    /// body, which PlayerHudBuilder puts there) stays out of it (owner, 2026-12-01: "i can see myself visible in the picture of the person im
    /// talking to"). Checked only with a graphics device (-Graphics); without one there is no picture.
    /// </summary>
    public sealed class SpeakerPortraitPlayTests
    {
        [UnityTest]
        public IEnumerator SomethingElseOnThePortraitLayerBehindHimIsNotInHisPicture()
        {
#if UNITY_EDITOR
            int layer = LayerMask.NameToLayer(PlayerHud.PortraitLayerName);
            GameObject hobo = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Hobos/Hobo_1_Pole.prefab"),
                Vector3.zero, Quaternion.identity);
            hobo.GetComponent<SwordsmanBrain>().enabled = false;
            // A red wall on the portrait layer right behind him, filling the picture's background, as the player's own body stood behind him.
            var wall = GameObject.CreatePrimitive(PrimitiveType.Quad);
            wall.layer = layer;
            wall.transform.SetPositionAndRotation(new Vector3(0.0f, 1.5f, -1.5f), Quaternion.Euler(0.0f, 180.0f, 0.0f));   // its face toward the camera in front of him
            wall.transform.localScale = new Vector3(30.0f, 30.0f, 1.0f);
            var red = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = Color.red };
            wall.GetComponent<Renderer>().sharedMaterial = red;
            RenderTexture target = SpeakerPortrait.NewTarget();
            var picture = new Texture2D(SpeakerPortrait.Width, SpeakerPortrait.Height, TextureFormat.RGBA32, false);
            try
            {
                for (int i = 0; i < 5; i++) yield return null;
                if (!SpeakerPortrait.Take(hobo.transform, target))
                {
                    Assert.AreEqual(UnityEngine.Rendering.GraphicsDeviceType.Null, SystemInfo.graphicsDeviceType, "no picture taken with a graphics device");
                    yield break;
                }
                RenderTexture before = RenderTexture.active;
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                RenderTexture.active = before;
                int redPixels = 0, drawn = 0;
                foreach (Color32 pixel in picture.GetPixels32())
                {
                    if (pixel.a > 128) drawn++;
                    if (pixel.a > 128 && pixel.r > 200 && pixel.g < 60 && pixel.b < 60) redPixels++;
                }
                Assert.Greater(drawn, 1000, "he is not in his own picture");
                Assert.AreEqual(0, redPixels, "something else on the portrait layer shows in his picture");
                Assert.IsFalse(wall.GetComponent<Renderer>().forceRenderingOff, "what was hidden for the shot was not shown again");
            }
            finally
            {
                Object.Destroy(picture);
                target.Release();
                Object.Destroy(target);
                Object.Destroy(red);
                Object.Destroy(wall);
                Object.Destroy(hobo);
            }
#else
            yield break;
#endif
        }

        /// <summary>
        /// Whatever he is doing, he is as big in his picture as he always is (owner, 2026-12-02: "it showed a stretched version of his face"): one knocked
        /// down or bent double had the camera come right up to his face.
        /// </summary>
        [Test]
        public void HeIsFramedByHisStandingHeightWhateverHisPose()
        {
            const float standing = 2.6f;
            Assert.AreEqual(2.7f, SpeakerPortrait.HeightShown(2.7f, standing), 1e-4f, "standing, with his hair");
            Assert.AreEqual(standing * SpeakerPortrait.LeastHeightShare, SpeakerPortrait.HeightShown(0.5f, standing), 1e-4f, "lying down");
            Assert.AreEqual(standing * SpeakerPortrait.LeastHeightShare, SpeakerPortrait.HeightShown(-1.0f, standing), 1e-4f, "his head under his feet");
            Assert.AreEqual(standing * SpeakerPortrait.MostHeightShare, SpeakerPortrait.HeightShown(9.0f, standing), 1e-4f, "something far over his head");
        }

        /// <summary>A pole held upright is in the picture and does not make him smaller in it. Needs -Graphics.</summary>
        [UnityTest]
        public IEnumerator APoleHeldUprightDoesNotMakeHimSmall()
        {
#if UNITY_EDITOR
            GameObject hobo = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Hobos/Hobo_3_Bottle.prefab"),
                Vector3.zero, Quaternion.identity);
            hobo.GetComponent<SwordsmanBrain>().enabled = false;
            RenderTexture target = SpeakerPortrait.NewTarget();
            var picture = new Texture2D(SpeakerPortrait.Width, SpeakerPortrait.Height, TextureFormat.RGBA32, false);
            GameObject pole = null;
            try
            {
                for (int i = 0; i < 5; i++) yield return null;
                if (!SpeakerPortrait.Take(hobo.transform, target))
                {
                    Assert.AreEqual(UnityEngine.Rendering.GraphicsDeviceType.Null, SystemInfo.graphicsDeviceType, "no picture taken with a graphics device");
                    yield break;
                }
                int without = Drawn(target, picture);
                Transform hand = hobo.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
                pole = GameObject.CreatePrimitive(PrimitiveType.Cube);
                // Its top 0.7 m over his head, as a pole carried upright has it.
                float top = System.Array.Find(hobo.GetComponentsInChildren<Renderer>(), r => r.name == BodySurface.HeadName).bounds.max.y + 0.7f;
                pole.transform.SetPositionAndRotation(new Vector3(hand.position.x, top - 1.1f, hand.position.z), Quaternion.identity);
                pole.transform.localScale = new Vector3(0.04f, 2.2f, 0.04f);
                pole.transform.SetParent(hand, true);
                Assert.IsTrue(SpeakerPortrait.Take(hobo.transform, target));
                int with = Drawn(target, picture);
                Assert.That(with / (float)without, Is.InRange(0.97f, 1.15f), "he is another size with a pole in his hand");
            }
            finally
            {
                Object.Destroy(picture);
                target.Release();
                Object.Destroy(target);
                Object.Destroy(pole);
                Object.Destroy(hobo);
            }
#else
            yield break;
#endif
        }

        /// <summary>
        /// The talk's picture is taken again a moment after the talk opens, and again at the second (DialogueFrame.RetakeAfter): taken in the
        /// opening frame alone it once showed a hobo's hair and nothing else of him, and was whole the next time (owner, 2026-12-04).
        /// </summary>
        [UnityTest]
        public IEnumerator TheTalksPictureIsTakenAgainAMomentAfterItOpens()
        {
#if UNITY_EDITOR
            // (Somebody with no head to frame: what is counted is how often the picture is asked for, with a graphics device or without. A
            // hobo here talked to nobody but stayed about for the next test's talk.)
            var speaker = new GameObject("Speaker");
            var frameObject = new GameObject("TalkFrame");
            DialogueFrame frame = frameObject.AddComponent<DialogueFrame>();
            try
            {
                yield return null;
                frame.Show(speaker.transform, "Zayler");
                Assert.AreEqual(1, frame.PicturesTaken, "no picture taken as the talk opened");
                float until = Time.realtimeSinceStartup + DialogueFrame.RetakeAfter[DialogueFrame.RetakeAfter.Length - 1] + 0.5f;
                while (Time.realtimeSinceStartup < until) yield return null;
                Assert.AreEqual(1 + DialogueFrame.RetakeAfter.Length, frame.PicturesTaken, "the picture was not taken again");
                // And no more than that: a picture a frame would cost a render each.
                for (int i = 0; i < 10; i++) yield return null;
                Assert.AreEqual(1 + DialogueFrame.RetakeAfter.Length, frame.PicturesTaken, "the picture is taken over and over");
            }
            finally
            {
                Object.Destroy(frameObject);
                Object.Destroy(speaker);
            }
#else
            yield break;
#endif
        }

        /// <summary>How many pixels of the picture something is drawn in.</summary>
        private static int Drawn(RenderTexture target, Texture2D picture)
        {
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = before;
            int drawn = 0;
            foreach (Color32 pixel in picture.GetPixels32())
            {
                if (pixel.a > 128) drawn++;
            }
            return drawn;
        }
    }
}
