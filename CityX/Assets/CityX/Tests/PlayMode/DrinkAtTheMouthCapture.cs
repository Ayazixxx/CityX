using System.Collections;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: drinks poured into every kind of mouth (docs/PHIZZ_CAN.md), from ahead and to the left, from the side and from the game's camera,
    /// as it begins, half way and at its last: pour-*.png.
    /// </summary>
    public sealed class DrinkAtTheMouthCapture
    {
        [UnityTest, Explicit("writes pour-*.png for judging by eye; needs -Graphics")]
        public IEnumerator RenderDrinksPouredIntoEveryMouth()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(35.0f, 160.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 30.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            (string name, string species, string mouth, int up, string drink)[] shots =
            {
                ("slit-water", Species.Human, Mouths.Slit, 0, "water_bottle"),
                ("slit-can", Species.Human, Mouths.Slit, 0, "phizz_can"),
                ("slit-glass", Species.Human, Mouths.Slit, 0, "phizz_bottle"),
                ("slit-two-litre", Species.Human, Mouths.Slit, 0, "phizz_two_litre"),
                ("high-water", Species.Human, Mouths.Slit, Mouths.Highest, "water_bottle"),
                ("low-can", Species.Human, Mouths.Slit, Mouths.Lowest, "phizz_can"),
                ("lizard-water", Species.Lizard, Mouths.Grin, 0, "water_bottle"),
                ("cyclops-can", Species.Cyclops, Mouths.None, 0, "phizz_can"),
                ("robot-oil", Species.Robot, Mouths.Slit, 0, "oil_can"),
                ("none-water", Species.Human, Mouths.None, 0, "water_bottle"),
            };
            float[] moments = { 1.1f, 1.45f, 1.9f, 2.4f, 2.65f };
            foreach ((string name, string species, string mouth, int up, string drink) in shots)
            {
                var stage = new DrinkStage(new Vector3(0.0f, 0.05f, 0.0f), species, DrinkStage.With(mouth, up), drink);
                for (int i = 0; i < 40; i++)
                {
                    stage.Stand();
                    yield return null;
                }
                stage.Drink.Drink();
                int next = 0;
                for (float seconds = 1.0f / 60.0f; next < moments.Length; seconds += 1.0f / 60.0f)
                {
                    stage.Stand();
                    yield return null;
                    if (seconds < moments[next])
                    {
                        continue;
                    }
                    var face = new Vector3(0.1f, 2.4f, 0.2f);
                    string at = $"{name}-{moments[next++]:0.00}s";
                    BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, "pour-ahead-" + at, face + new Vector3(-1.5f, 0.0f, 2.4f), face);
                    BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, "pour-side-" + at, face + new Vector3(-2.8f, 0.0f, 0.2f), face);
                    BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, "pour-game-" + at, new Vector3(0.87f, 2.9f, -5.0f), new Vector3(0.3f, 1.6f, 1.0f));
                }
                stage.Destroy();
                yield return null;
            }
            Object.Destroy(camera.gameObject);
            Object.Destroy(sun.gameObject);
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            yield break;
#endif
        }
    }
}
