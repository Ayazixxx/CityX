using System.Collections;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: what each species does by itself (docs/SPECIES.md "By level"), to Logs/CityShots/own-*.png: the cyclops's burning eye and whom it sees
    /// through a wall, the lizard camouflaged beside one that is not, the robot's laser eyes and rocket boosters. Explicit; run by name with -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class SpeciesAbilityCapture
    {
        private const float Frame = 1.0f / 60.0f;

        private Camera _camera;
        private Light _sun;

        [UnityTest]
        public IEnumerator RenderEveryOne()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            Box("Ground", new Vector3(0.0f, -0.5f, 0.0f), new Vector3(200.0f, 1.0f, 200.0f), new Color(0.42f, 0.43f, 0.45f));
            for (int i = -3; i <= 3; i++)   // something behind them to be seen through them
            {
                Box("Post", new Vector3(i * 1.6f, 2.0f, 7.0f), new Vector3(0.7f, 4.0f, 0.7f), Color.HSVToRGB((i + 3) / 7.0f, 0.55f, 0.8f));
            }
            _sun = new GameObject("Sun").AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.intensity = 1.3f;
            _sun.shadows = LightShadows.Soft;
            _sun.transform.rotation = Quaternion.Euler(40.0f, 150.0f, 0.0f);
            _camera = new GameObject("Cam") { tag = "MainCamera" }.AddComponent<Camera>();
            _camera.fieldOfView = 34.0f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);

            yield return TheEye();
            yield return TheCamouflage();
            yield return TheRobot();
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            yield break;
#endif
        }

        private IEnumerator TheEye()
        {
            GameObject cyclops = Body(Species.Cyclops, Vector3.zero);
            GameObject wall = Box("Wall", new Vector3(0.0f, 2.0f, 4.5f), new Vector3(9.0f, 4.0f, 0.4f), new Color(0.5f, 0.45f, 0.42f));
            GameObject[] others = { Body(Species.Human, new Vector3(-2.2f, 0.0f, 8.5f)), Body(Species.Robot, new Vector3(1.2f, 0.0f, 12.0f)), Body(Species.Lizard, new Vector3(3.0f, 0.0f, 8.0f)) };
            Its<Inventory>(others[0]).EquipItemId(ItemRegistry.AK47, others[0]);
            Its<CamouflageAbility>(others[2]).TryCast();
            yield return Stand(0.5f, cyclops, others[0], others[1], others[2]);
            Vector3 eye = new Vector3(0.0f, 2.2f, 0.0f);
            Shoot("own-eye-before", new Vector3(0.87f, 2.9f, -5.0f), new Vector3(0.3f, 1.9f, 8.0f));
            Its<GlowingEyeAbility>(cyclops).TryCast();
            yield return Stand(1.0f, cyclops, others[0], others[1], others[2]);
            Shoot("own-eye-walls", new Vector3(0.87f, 2.9f, -5.0f), new Vector3(0.3f, 1.9f, 8.0f));
            _camera.tag = "Untagged";   // (its outlines are for its own player: the pictures of the eye are what others see)
            Shoot("own-eye-close", eye + new Vector3(0.5f, 0.1f, 2.4f), eye + Vector3.down * 0.15f);
            Shoot("own-eye-side", eye + new Vector3(2.4f, 0.2f, 1.2f), eye + Vector3.down * 0.15f);
            _sun.enabled = false;
            Shoot("own-eye-night", eye + new Vector3(0.9f, 0.1f, 4.0f), eye + Vector3.down * 0.5f);
            _sun.enabled = true;
            _camera.tag = "MainCamera";
            Remove(cyclops, wall, others[0], others[1], others[2]);
            yield return null;
        }

        private IEnumerator TheCamouflage()
        {
            GameObject plain = Body(Species.Lizard, new Vector3(-1.3f, 0.0f, 0.0f)), hidden = Body(Species.Lizard, new Vector3(1.3f, 0.0f, 0.0f));
            foreach (GameObject body in new[] { plain, hidden })
            {
                Its<Inventory>(body).EquipItemId(ItemRegistry.AK47, body);
            }
            yield return Stand(0.5f, plain, hidden);
            void Views(string name)
            {
                Shoot(name, new Vector3(0.0f, 1.9f, -7.5f), new Vector3(0.0f, 1.3f, 0.0f));
                Shoot(name + "-near", new Vector3(1.6f, 1.9f, -3.2f), new Vector3(1.2f, 1.4f, 0.0f));
            }
            var camouflage = Its<CamouflageAbility>(hidden);
            camouflage.TryCast();
            yield return Stand(4.0f * Frame, plain, hidden);
            Views("own-camouflage-going");
            yield return Stand(1.2f, plain, hidden);
            Views("own-camouflage-itself");
            camouflage.End();
            camouflage.PlayRemote(new AbilityEvent(TimedAbility.Started, hidden.transform.position, Vector3.zero, 10.0f));
            yield return Stand(1.2f, plain, hidden);
            Views("own-camouflage-to-others");
            Remove(plain, hidden);
            yield return null;
        }

        private IEnumerator TheRobot()
        {
            GameObject robot = Body(Species.Robot, Vector3.zero);
            FaceParts.Wear(robot, new FaceLook { Eyes = Eyes.Slant });
            yield return Stand(0.4f, robot);
            var eyes = Its<LaserEyes>(robot);
            eyes.PlayRemote(new AbilityEvent(TimedAbility.Started, robot.transform.position, Vector3.zero, 2.5f));
            eyes.PlayRemote(new AbilityEvent(LaserEyes.Aimed, robot.transform.position, new Vector3(0.22f, -0.12f, 1.0f)));
            yield return Stand(0.5f, robot);
            Shoot("own-laser-game", new Vector3(0.87f, 2.9f, -5.0f), new Vector3(0.6f, 1.9f, 6.0f));
            Shoot("own-laser-side", new Vector3(-6.0f, 2.4f, 3.0f), new Vector3(0.4f, 1.8f, 3.0f));
            Shoot("own-laser-close", new Vector3(1.3f, 2.4f, 2.2f), new Vector3(0.0f, 2.2f, 0.0f));
            eyes.End();
            var boosters = Its<RocketBoosters>(robot);
            var body = robot.GetComponent<PlayerLocomotion>();
            yield return Stand(0.3f, robot);
            for (int i = 0; i < 60; i++)
            {
                boosters.Tick(i == 0, true, Frame);
                body.Tick(new LocomotionInput { Move = Vector2.up }, Frame);
                yield return null;
                if (i == 12 || i == 50)
                {
                    Vector3 at = robot.transform.position;
                    Shoot("own-boosters-" + i, at + new Vector3(4.6f, 1.4f, 3.6f), at + Vector3.up * 1.0f);
                    Shoot("own-boosters-behind-" + i, at + new Vector3(0.87f, 2.9f, -5.0f), at + Vector3.up * 1.1f);
                }
            }
            Remove(robot);
            yield return null;
        }

        private static T Its<T>(GameObject body) where T : Component => body.TryGetComponent(out T had) ? had : body.AddComponent<T>();

        private static GameObject Body(string species, Vector3 at)
        {
#if UNITY_EDITOR
            GameObject body = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                at + Vector3.up * 0.05f, Quaternion.identity);
            body.GetComponent<PlayerInputReader>().enabled = false;
            var save = new CharacterSave { Name = species, Species = species };
            if (species != Species.Human)
            {
                var paint = new BodyPaint(CharacterCreator.EraseColour);
                paint.StandOn(SpeciesPaint.Of(species));
                save.SetPaint(paint.Encode());
            }
            body.GetComponent<CharacterIdentity>().ApplyLook(save);
            return body;
#else
            return null;
#endif
        }

        private static GameObject Box(string name, Vector3 at, Vector3 size, Color colour)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.position = at;
            box.transform.localScale = size;
            var material = new Material(LitShader.Find()) { color = colour };
            LitShader.MakeMatte(material);
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            return box;
        }

        private static IEnumerator Stand(float seconds, params GameObject[] bodies)
        {
            for (float t = 0.0f; t < seconds - 0.5f * Frame; t += Frame)
            {
                foreach (GameObject body in bodies)
                {
                    body.GetComponent<PlayerLocomotion>().Tick(default, Frame);
                }
                yield return null;
            }
        }

        private void Shoot(string name, Vector3 from, Vector3 at) => BuildingShapeCapture.Shoot(_camera, BuildingShapeCapture.ShotsFolder, name, from, at);

        private static void Remove(params GameObject[] things)
        {
            foreach (GameObject thing in things)
            {
                Object.Destroy(thing);
            }
        }
    }
}
