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
    }
}
