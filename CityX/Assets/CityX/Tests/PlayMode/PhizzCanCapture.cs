using System.Collections;
using NUnit.Framework;
using CityX.Weapons;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the PHIZZ can (docs/PHIZZ_CAN.md) standing, from the front, the back, above (its lid and tab) and below, beside the soda
    /// bottle for its size. Written to Logs/CityShots/can-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class PhizzCanCapture
    {
        [UnityTest]
        public IEnumerator RenderTheCan()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(35.0f, 200.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 30.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            string folder = BuildingShapeCapture.ShotsFolder;

            GameObject can = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/Cans/phizz_can.prefab"),
                new Vector3(40.0f, 0.0f, 40.0f), Quaternion.identity);
            Assert.IsNotNull(can, "run CityX/Rebuild PHIZZ Can");
            GameObject lying = Object.Instantiate(can, new Vector3(41.0f, 0.08f, 40.0f), Quaternion.Euler(0.0f, 0.0f, 90.0f));
            var middle = new Vector3(40.0f, 0.15f, 40.0f);
            yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "can-front", middle + new Vector3(0.0f, 0.12f, 1.4f), middle);
            BuildingShapeCapture.Shoot(camera, folder, "can-back", middle + new Vector3(0.0f, 0.12f, -1.4f), middle);
            BuildingShapeCapture.Shoot(camera, folder, "can-side", middle + new Vector3(1.4f, 0.12f, 0.0f), middle);
            BuildingShapeCapture.Shoot(camera, folder, "can-above", middle + new Vector3(0.25f, 0.9f, 0.6f), middle + Vector3.up * 0.12f);
            BuildingShapeCapture.Shoot(camera, folder, "can-lid", middle + new Vector3(0.02f, 0.65f, 0.12f), middle + Vector3.up * 0.15f);
            var under = new Vector3(41.0f, 0.08f, 40.0f);
            BuildingShapeCapture.Shoot(camera, folder, "can-under", under + new Vector3(0.9f, 0.2f, 0.4f), under + Vector3.left * 0.15f);
            Object.Destroy(lying);
            Object.Destroy(can);
            Object.Destroy(camera.gameObject);
            Object.Destroy(sun.gameObject);
            Object.Destroy(ground);
#else
            Assert.Ignore("needs the editor to load the prefab.");
            yield break;
#endif
        }

        /// <summary>The drink, moment by moment, from in front (close on the hands and the face) and from the game's camera behind: can-drink-*.png.</summary>
        [UnityTest]
        public IEnumerator RenderTheDrink() => RenderDrinking("Assets/CityX/Weapons/Cans/phizz_can.prefab", "can-drink");

        /// <summary>The full PHIZZ bottle drunk the same way: bottle-drink-*.png (the cap off, the drink going down, the bottle kept).</summary>
        [UnityTest]
        public IEnumerator RenderTheBottleDrink() => RenderDrinking("Assets/CityX/Weapons/Cans/phizz_bottle.prefab", "bottle-drink");

        /// <summary>The plastic PHIZZ bottle drunk the same way: plastic-bottle-drink-*.png (the cap off, the drink moving and going down).</summary>
        [UnityTest]
        public IEnumerator RenderThePlasticBottleDrink() => RenderDrinking("Assets/CityX/Weapons/Cans/phizz_plastic_bottle.prefab", "plastic-bottle-drink");

        /// <summary>
        /// The plastic PHIZZ bottle standing: full, half drunk, and the empty one kept to trade, with the glass bottle beside them for
        /// size, from in front and from the side: plastic-bottle-*.png.
        /// </summary>
        [UnityTest]
        public IEnumerator RenderThePlasticBottle()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(40.0f, 1.0f, 40.0f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(35.0f, 160.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 30.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            var made = new System.Collections.Generic.List<GameObject> { ground, sun.gameObject, camera.gameObject };
            GameObject Stand(string path, float x)
            {
                GameObject thing = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path), new Vector3(x, 0.0f, 0.0f), Quaternion.Euler(0.0f, 90.0f, 0.0f));
                if (thing.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
                made.Add(thing);
                return thing;
            }
            Stand("Assets/CityX/Weapons/Cans/phizz_bottle.prefab", -0.75f);
            Stand("Assets/CityX/Weapons/Cans/phizz_plastic_bottle.prefab", -0.25f);
            Stand("Assets/CityX/Weapons/Cans/phizz_plastic_bottle.prefab", 0.25f).GetComponent<HeldDrink>().SetDrunk(0.5f);
            Stand("Assets/CityX/Weapons/Cans/plastic_bottle.prefab", 0.75f);
            yield return null;
            yield return null;
            var middle = new Vector3(0.0f, 0.32f, 0.0f);
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, "plastic-bottle-front", middle + new Vector3(0.0f, 0.15f, 3.6f), middle);
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, "plastic-bottle-back", middle + new Vector3(0.0f, 0.15f, -3.6f), middle);
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, "plastic-bottle-close", new Vector3(0.0f, 0.42f, 0.0f) + new Vector3(0.4f, 0.1f, 1.7f), new Vector3(0.0f, 0.38f, 0.0f));
            foreach (GameObject thing in made) Object.Destroy(thing);
#else
            yield break;
#endif
        }

        /// <summary>The oil can drunk: oil-can-drink-*.png.</summary>
        [UnityTest]
        public IEnumerator RenderTheOilCanDrink() => RenderDrinking("Assets/CityX/Weapons/Cans/oil_can.prefab", "oil-can-drink");

        [UnityTest]
        public IEnumerator RenderTheTwoLitreDrink() => RenderDrinking("Assets/CityX/Weapons/Cans/phizz_two_litre.prefab", "two-litre-drink");

        /// <summary>
        /// The two-litre PHIZZ standing: the small plastic bottle for size, the two-litre full, half drunk, and its empty, from in
        /// front and from the back: two-litre-*.png.
        /// </summary>
        [UnityTest]
        public IEnumerator RenderTheTwoLitre() => RenderStanding("phizz_two_litre", "two_litre_bottle", "two-litre");

        /// <summary>The water bottle the same way: water-*.png.</summary>
        [UnityTest]
        public IEnumerator RenderTheWaterBottle() => RenderStanding("water_bottle", "empty_water_bottle", "water");

        [UnityTest]
        public IEnumerator RenderTheWaterDrink() => RenderDrinking("Assets/CityX/Weapons/Cans/water_bottle.prefab", "water-drink");

        private static IEnumerator RenderStanding(string full, string empty, string prefix)
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(40.0f, 1.0f, 40.0f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(35.0f, 160.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 30.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            var made = new System.Collections.Generic.List<GameObject> { ground, sun.gameObject, camera.gameObject };
            GameObject Stand(string path, float x)
            {
                GameObject thing = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path), new Vector3(x, 0.0f, 0.0f), Quaternion.identity);   // (the label toward the camera)
                if (thing.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
                made.Add(thing);
                return thing;
            }
            Stand("Assets/CityX/Weapons/Cans/phizz_plastic_bottle.prefab", -0.9f);
            Stand($"Assets/CityX/Weapons/Cans/{full}.prefab", -0.3f);
            Stand($"Assets/CityX/Weapons/Cans/{full}.prefab", 0.3f).GetComponent<HeldDrink>().SetDrunk(0.5f);
            Stand($"Assets/CityX/Weapons/Cans/{empty}.prefab", 0.9f);
            yield return null;
            yield return null;
            var middle = new Vector3(0.0f, 0.42f, 0.0f);
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, prefix + "-front", middle + new Vector3(0.0f, 0.2f, 4.6f), middle);
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, prefix + "-back", middle + new Vector3(0.0f, 0.2f, -4.6f), middle);
            foreach (GameObject thing in made) Object.Destroy(thing);
#else
            yield break;
#endif
        }

        private static IEnumerator RenderDrinking(string prefabPath, string prefix)
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(35.0f, 160.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 30.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            string folder = BuildingShapeCapture.ShotsFolder;
            GameObject body = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            body.GetComponent<CityX.Character.PlayerInputReader>().enabled = false;
            var drinker = body.GetComponent<Drinker>() ?? body.AddComponent<Drinker>();
            var can = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath),
                new Vector3(5.0f, 1.0f, 5.0f), Quaternion.identity).GetComponent<HeldDrink>();
            can.OnEquip(body, CityX.Items.ItemInstanceData.None);
            var locomotion = body.GetComponent<CityX.Character.PlayerLocomotion>();
            for (int i = 0; i < 40; i++)
            {
                locomotion.Tick(new CityX.Character.LocomotionInput(), 1.0f / 60.0f);
                yield return null;
            }
            Shoot(camera, folder, prefix, "carry");
            can.Drink();
            float seconds = 0.0f;
            int next = 0;
            float[] moments = { 0.2f, 0.32f, 0.42f, 0.6f, 1.0f, 1.36f, 1.7f, 2.1f, 2.4f, 2.8f, 3.1f, 3.3f, 3.6f };
            while (next < moments.Length)
            {
                locomotion.Tick(new CityX.Character.LocomotionInput(), 1.0f / 60.0f);
                yield return null;
                seconds += 1.0f / 60.0f;
                if (seconds >= moments[next])
                {
                    Shoot(camera, folder, prefix, $"{moments[next]:0.00}s");
                    next++;
                }
            }
            Object.Destroy(body);
            Object.Destroy(camera.gameObject);
            Object.Destroy(sun.gameObject);
            Object.Destroy(ground);
            foreach (DroppedCan dropped in Object.FindObjectsByType<DroppedCan>(FindObjectsSortMode.None))
            {
                Object.Destroy(dropped.gameObject);
            }
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            Assert.Ignore("needs the editor to load the prefab.");
            yield break;
#endif
        }

        private static void Shoot(Camera camera, string folder, string prefix, string moment)
        {
            var face = new Vector3(0.0f, 2.0f, 0.0f);
            BuildingShapeCapture.Shoot(camera, folder, $"{prefix}-front-{moment}", face + new Vector3(1.3f, 0.3f, 2.6f), face + new Vector3(0.1f, 0.0f, 0.2f));
            BuildingShapeCapture.Shoot(camera, folder, $"{prefix}-game-{moment}", new Vector3(0.87f, 2.9f, -5.0f), new Vector3(0.3f, 1.6f, 1.0f));
            // Close on the can before the chest, where the left hand opens it (as the owner's photo of a can being opened is taken).
            var lid = new Vector3(0.25f, 1.6f, 0.5f);
            BuildingShapeCapture.Shoot(camera, folder, $"{prefix}-tab-{moment}", lid + new Vector3(-0.35f, 0.75f, 0.85f), lid);
        }

        /// <summary>
        /// A full bottle thrown onto the ground and the stain it leaves (owner, 2026-11-23: "make a stain like this appear on the floor ... and have it
        /// fade within a minute"), from a player's height and from above, just after it burst, at half a minute and at fifty seconds, and
        /// by night: drink-stain-*.png.
        /// </summary>
        [UnityTest]
        public IEnumerator RenderTheStain()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
            ground.GetComponent<Renderer>().material.color = new Color(0.72f, 0.71f, 0.68f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(50.0f, 160.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 40.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            string folder = BuildingShapeCapture.ShotsFolder;
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(FullBottle.ThrownPrefabPath);
            ThrownBottle.Spawn(prefab, new Vector3(0.0f, 1.8f, 0.5f), Quaternion.identity, new Vector3(0.0f, -2.0f, 6.0f), 0, null);
            float seconds = 0.0f;
            foreach ((float at, string name) in new[] { (1.5f, "fresh"), (30.0f, "30s"), (50.0f, "50s") })
            {
                while (seconds < at)
                {
                    yield return null;
                    seconds += 1.0f / 60.0f;
                }
                BuildingShapeCapture.Shoot(camera, folder, $"drink-stain-{name}-eye", new Vector3(-2.5f, 2.6f, -1.0f), new Vector3(0.0f, 0.0f, 2.5f));
                BuildingShapeCapture.Shoot(camera, folder, $"drink-stain-{name}-above", new Vector3(0.0f, 4.5f, 1.2f), new Vector3(0.0f, 0.0f, 2.5f));
                if (name == "fresh")
                {
                    // By night: it must stay darker than the ground, not glow (the owner's rule for marks at night).
                    Color ambient = RenderSettings.ambientLight;
                    float day = sun.intensity;
                    sun.intensity = 0.05f;
                    RenderSettings.ambientLight = new Color(0.06f, 0.07f, 0.1f);
                    BuildingShapeCapture.Shoot(camera, folder, "drink-stain-night-eye", new Vector3(-2.5f, 2.6f, -1.0f), new Vector3(0.0f, 0.0f, 2.5f));
                    sun.intensity = day;
                    RenderSettings.ambientLight = ambient;
                }
            }
            DrinkStains.Clear();
            foreach (BottleShatter pieces in Object.FindObjectsByType<BottleShatter>(FindObjectsSortMode.None))
            {
                Object.Destroy(pieces.gameObject);
            }
            Object.Destroy(camera.gameObject);
            Object.Destroy(sun.gameObject);
            Object.Destroy(ground);
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }

        /// <summary>A full bottle and a can thrown at a wall, moment by moment from beside: drink-splash-*.png (the pieces, the yellow splash, the can left).</summary>
        [UnityTest]
        public IEnumerator RenderTheSplash()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(0.0f, 2.0f, 4.0f);
            wall.transform.localScale = new Vector3(8.0f, 4.0f, 0.4f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(35.0f, 160.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 40.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            string folder = BuildingShapeCapture.ShotsFolder;
            foreach (string kind in new[] { "bottle", "can" })
            {
                GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(kind == "bottle" ? FullBottle.ThrownPrefabPath : PhizzCan.ThrownPrefabPath);
                ThrownBottle.Spawn(prefab, new Vector3(0.0f, 1.8f, 0.5f), Quaternion.identity, new Vector3(0.0f, 1.0f, 12.0f), 0, null);
                float seconds = 0.0f;
                int shot = 0;
                float[] moments = { 0.2f, 0.3f, 0.4f, 0.55f, 0.8f, 1.2f };
                while (shot < moments.Length)
                {
                    yield return null;
                    seconds += 1.0f / 60.0f;
                    if (seconds >= moments[shot])
                    {
                        BuildingShapeCapture.Shoot(camera, folder, $"drink-splash-{kind}-{shot}", new Vector3(4.0f, 2.2f, 1.5f), new Vector3(0.0f, 1.4f, 3.5f));
                        shot++;
                    }
                }
                foreach (BottleShatter pieces in Object.FindObjectsByType<BottleShatter>(FindObjectsSortMode.None))
                {
                    Object.Destroy(pieces.gameObject);
                }
                foreach (DroppedCan left in Object.FindObjectsByType<DroppedCan>(FindObjectsSortMode.None))
                {
                    Object.Destroy(left.gameObject);
                }
                yield return null;
            }
            Object.Destroy(camera.gameObject);
            Object.Destroy(sun.gameObject);
            Object.Destroy(wall);
            Object.Destroy(ground);
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }
    }
}
