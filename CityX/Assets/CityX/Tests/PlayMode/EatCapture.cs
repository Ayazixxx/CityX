using System.Collections;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>Not a test: a Plastivore eating each kind of plastic (docs/SPECIES.md "Eating"), from ahead, from the side and from the game's camera: eat-*.png.</summary>
    public sealed class EatCapture
    {
        [UnityTest, Explicit("writes eat-*.png for judging by eye; needs -Graphics")]
        public IEnumerator RenderAPlastivoreEating()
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
            float[] moments = { 0.2f, 0.45f, 0.62f, 0.80f, 1.10f, 1.28f, 1.46f, 1.70f };
            foreach (string itemId in new[]
            {
                ItemRegistry.PlasticFork, ItemRegistry.PlasticSpoon, ItemRegistry.BrokenPlasticKnife, ItemRegistry.PhizzPlasticBottle, ItemRegistry.WaterBottle,
                ItemRegistry.TwoLitreBottle, ItemRegistry.PlasticBag,
            })
            {
                var stage = new EatStage(new Vector3(0.0f, 0.05f, 0.0f), Species.Plastivore, Mouths.Slit);
                stage.Bag.AddItem(itemId, 1);
                yield return stage.Wait(40);
                stage.Eater.Eat(itemId);
                foreach (float moment in moments)
                {
                    yield return stage.Until(moment);
                    var face = new Vector3(0.1f, 2.15f, 0.2f);
                    string at = $"{itemId}-{moment:0.00}s";
                    BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, "eat-ahead-" + at, face + new Vector3(-1.8f, 0.1f, 3.0f), face);
                    BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, "eat-side-" + at, face + new Vector3(3.4f, 0.1f, 0.4f), face);
                    BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, "eat-game-" + at, new Vector3(0.87f, 2.9f, -5.0f), new Vector3(0.3f, 1.6f, 1.0f));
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
