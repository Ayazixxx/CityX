using System.Collections;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: renders the bow and the crossbow (docs/ARCHERY.md) to Logs/CityShots/archery-*.png -- the bow carried on the back, taken off it, aimed, through its
    /// draw and at full draw (from the side, the front, above and the game's own aiming camera), drawn from the hip, aimed up and down,
    /// through the loose and the fetching of the next arrow, an arrow stuck in someone, and the crossbow carried and aimed. Explicit; run by name with
    /// -Graphics: ./tools/unity_tests.ps1 -Platform PlayMode -Graphics -Filter CityX.Tests.ArcheryCapture
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class ArcheryCapture
    {
        private const float Step = 1.0f / 60.0f;

        [UnityTest]
        public IEnumerator RenderTheBowAndTheCrossbow()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(2000.0f, 1.0f, 2000.0f);
            var sunObject = new GameObject("Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40.0f, -30.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 40.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);

            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab");
            GameObject archer = Object.Instantiate(prefab, new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            archer.GetComponent<PlayerInputReader>().enabled = false;
            GameObject target = Object.Instantiate(prefab, new Vector3(0.3f, 0.05f, 9.0f), Quaternion.Euler(0.0f, 200.0f, 0.0f));
            target.GetComponent<PlayerInputReader>().enabled = false;
            Vector3 middle = archer.transform.position + Vector3.up * 1.6f;

            archer.GetComponent<Inventory>().EquipItemId(ItemRegistry.Bow, archer);
            var bow = archer.GetComponentInChildren<BowWeapon>();
            // The game's own camera, as the player sees the bow.
            var followObject = new GameObject("FollowCam");
            Camera followCamera = followObject.AddComponent<Camera>();
            followCamera.fieldOfView = 50.0f;
            followCamera.clearFlags = CameraClearFlags.SolidColor;
            followCamera.backgroundColor = camera.backgroundColor;
            followCamera.enabled = false;
            _follow = followObject.AddComponent<ThirdPersonCamera>();
            _follow.Target = archer.transform;
            _follow.Yaw = 0.0f;
            _follow.Pitch = 4.0f;
            Vector3 body = archer.transform.position + Vector3.up * 1.9f;

            yield return Hold(archer, bow, false, false, 0.5f);
            CrouchCapture.Views(camera, archer, "archery-bow-carried");
            yield return ArcaneOrbCapture.ShootFacing(camera, "archery-bow-carried-back", body + new Vector3(-0.6f, 0.2f, -4.2f), body - Vector3.up * 0.4f);
            yield return ArcaneOrbCapture.ShootFacing(camera, "archery-bow-carried-backleft", body + new Vector3(-3.2f, 0.4f, -2.8f), body - Vector3.up * 0.4f);
            // On the run: the arms swing past it.
            var runner = archer.GetComponent<PlayerLocomotion>();
            foreach (float after in new[] { 0.5f, 0.2f })
            {
                for (float t = 0.0f; t < after; t += Step)
                {
                    runner.Tick(new LocomotionInput { YawDegrees = 0.0f, Move = Vector2.up, Sprint = true }, Step);
                    yield return null;
                }
                Vector3 ran = archer.transform.position + Vector3.up * 1.5f;
                yield return ArcaneOrbCapture.ShootFacing(camera, $"archery-bow-carried-run-{Mathf.RoundToInt(after * 10.0f)}-back", ran + new Vector3(-0.6f, 0.2f, -4.2f), ran);
                yield return ArcaneOrbCapture.ShootFacing(camera, $"archery-bow-carried-run-{Mathf.RoundToInt(after * 10.0f)}-side", ran + new Vector3(-4.2f, 0.2f, -0.4f), ran);
            }
            archer.GetComponent<CharacterController>().enabled = false;
            archer.transform.position = new Vector3(0.0f, 0.05f, 0.0f);
            archer.GetComponent<CharacterController>().enabled = true;
            yield return Hold(archer, bow, false, false, 0.6f);
            // Taken off the back: the reach behind the waist, the bow brought round, the arrow from the quiver.
            float taken = 0.0f;
            foreach (float at in new[] { 0.06f, 0.12f, 0.16f, 0.2f, 0.25f, 0.3f })
            {
                yield return Hold(archer, bow, false, true, at - taken);
                taken = at;
                string frame = $"archery-bow-0-take-{Mathf.RoundToInt(at * 100.0f):00}";
                yield return ArcaneOrbCapture.ShootFacing(camera, frame + "-backleft", body + new Vector3(-3.2f, 0.4f, -2.8f), body - Vector3.up * 0.3f);
                yield return ArcaneOrbCapture.ShootFacing(camera, frame + "-front", body + new Vector3(1.3f, 0.4f, 3.8f), body - Vector3.up * 0.3f);
                Shoot(followCamera, frame + "-pov");
            }
            yield return Hold(archer, bow, false, true, 0.6f);
            yield return Four(camera, followCamera, "archery-bow-1-aimed", body);
            yield return Hold(archer, bow, true, true, 0.2f);
            yield return Four(camera, followCamera, "archery-bow-2-drawing", body);
            yield return Hold(archer, bow, true, true, ArcheryRules.FullDrawSeconds + 0.3f);
            yield return Four(camera, followCamera, "archery-bow-3-drawn", body);
            yield return ArcaneOrbCapture.ShootFacing(camera, "archery-bow-3-drawn-above", body + new Vector3(0.2f, 4.0f, 0.4f), body + new Vector3(0.2f, 0.0f, 0.41f));
            yield return ArcaneOrbCapture.ShootFacing(camera, "archery-bow-3-drawn-hands", body + new Vector3(1.6f, 0.5f, -0.5f), body + new Vector3(0.4f, 0.25f, 0.3f));
            // The loose, the hand off the string, to the quiver and back with the next arrow.
            yield return Hold(archer, bow, false, true, Step);
            float since = Step;
            foreach (float at in new[] { 0.03f, 0.1f, 0.2f, 0.28f, 0.38f, 0.5f })
            {
                yield return Hold(archer, bow, false, true, at - since);
                since = at;
                yield return ArcaneOrbCapture.ShootFacing(camera, $"archery-bow-4-loose-{Mathf.RoundToInt(at * 100.0f):00}", body + new Vector3(3.4f, 0.5f, 1.2f), body + Vector3.forward * 0.2f);
                Shoot(followCamera, $"archery-bow-4-loose-{Mathf.RoundToInt(at * 100.0f):00}-pov");
            }
            yield return Hold(archer, bow, false, true, 0.5f);
            // Up and down the aim.
            foreach ((string name, float pitch) in new[] { ("up", -35.0f), ("down", 30.0f) })
            {
                _aimPitch = pitch;
                _follow.Pitch = pitch;
                yield return Hold(archer, bow, true, true, ArcheryRules.FullDrawSeconds + 0.3f);
                yield return ArcaneOrbCapture.ShootFacing(camera, $"archery-bow-5-{name}-side", body + new Vector3(3.6f, 0.3f, 0.6f), body + Vector3.forward * 0.2f);
                Shoot(followCamera, $"archery-bow-5-{name}-pov");
                _letDown = true;
                yield return Hold(archer, bow, true, false, BowWeapon.LetDownSeconds + 0.1f);
                yield return Hold(archer, bow, false, false, 0.4f);
                _letDown = false;
            }
            _aimPitch = 0.0f;
            _follow.Pitch = 4.0f;
            // From the hip: no right-click, the camera out wide.
            _follow.IsAiming = false;
            _hip = true;
            yield return Hold(archer, bow, false, false, 0.8f);
            yield return Hold(archer, bow, true, false, ArcheryRules.FullDrawSeconds + 0.3f);
            Shoot(followCamera, "archery-bow-6-hip-pov");
            _hip = false;
            yield return Hold(archer, bow, false, false, 0.9f);
            Object.Destroy(followObject);
            _follow = null;
            Vector3 chest = target.transform.position + Vector3.up * 1.4f;
            yield return ArcaneOrbCapture.ShootFacing(camera, "archery-arrow-stuck", chest + new Vector3(2.0f, 0.4f, -2.0f), chest);
            archer.GetComponent<Inventory>().UnequipToSlot(EquipSlots.Primary, archer);
            yield return Hold(archer, null, false, false, 0.2f);

            archer.GetComponent<Inventory>().EquipItemId(ItemRegistry.Crossbow, archer);
            var crossbow = archer.GetComponentInChildren<PistolWeapon>();
            yield return Hold(archer, null, false, false, 0.5f);
            CrouchCapture.Views(camera, archer, "archery-crossbow-carried");
            var locomotion = archer.GetComponent<PlayerLocomotion>();
            for (float t = 0.0f; t < 0.6f; t += Step)
            {
                locomotion.Tick(new LocomotionInput { YawDegrees = 0.0f, Aiming = true, GunEquipped = true }, Step);
                yield return null;
            }
            yield return ArcaneOrbCapture.ShootFacing(camera, "archery-crossbow-aimed", middle + new Vector3(3.0f, 0.6f, 2.5f), middle);
            crossbow.Fire(middle + Vector3.forward * 0.3f, Vector3.forward, true, archer);
            yield return null;
            yield return ArcaneOrbCapture.ShootFacing(camera, "archery-crossbow-shot", middle + new Vector3(3.2f, 0.4f, 0.3f), middle + Vector3.forward * 1.5f);

            Object.Destroy(archer);
            Object.Destroy(target);
            Object.Destroy(camera.gameObject);
            Object.Destroy(ground);
            Object.Destroy(sunObject);
#else
            yield break;
#endif
        }

        private static ThirdPersonCamera _follow;
        private static float _aimPitch;
        private static bool _letDown;
        private static bool _hip;

        /// <summary>From the right (the chest's side once the archer is side-on), the front, the back, and the game's own camera.</summary>
        private static IEnumerator Four(Camera camera, Camera followCamera, string name, Vector3 body)
        {
            yield return ArcaneOrbCapture.ShootFacing(camera, name + "-side", body + new Vector3(3.6f, 0.3f, 0.6f), body + Vector3.forward * 0.2f);
            yield return ArcaneOrbCapture.ShootFacing(camera, name + "-front", body + new Vector3(1.3f, 0.4f, 3.8f), body + Vector3.forward * 0.2f);
            yield return ArcaneOrbCapture.ShootFacing(camera, name + "-left", body + new Vector3(-3.6f, 0.3f, 0.6f), body + Vector3.forward * 0.2f);
            Shoot(followCamera, name + "-pov");
        }

        private static void Shoot(Camera camera, string name)
        {
            Texture2D image = BuildingShapeCapture.Render(camera);
            BuildingShapeCapture.Save(image, BuildingShapeCapture.ShotsFolder, name);
            Object.Destroy(image);
        }

        /// <summary>
        /// Holds the bow's click (or not), aiming (or not), for <paramref name="seconds"/>, ticking the body: the shot's line the game camera's
        /// while there is one, as the reader gives it.
        /// </summary>
        private static IEnumerator Hold(GameObject player, BowWeapon bow, bool held, bool aiming, float seconds)
        {
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (float t = 0.0f; t < seconds - 1e-4f; t += Step)
            {
                Vector3 origin = player.transform.position + Vector3.up * 1.6f + player.transform.forward * 0.3f;
                Vector3 look = Quaternion.AngleAxis(_aimPitch, player.transform.right) * player.transform.forward;
                bool bodyAims = aiming || _letDown;
                if (_follow != null)
                {
                    origin = _follow.transform.position;
                    look = _follow.transform.forward;
                    _follow.IsAiming = aiming;
                    _follow.DrawShare = bow != null ? bow.DrawShare : 0.0f;
                }
                if (bow != null)
                {
                    bow.Draw(held, origin, look, aiming, player, Step);
                    bodyAims |= _hip && bow.DrawShare > 0.0f;
                }
                locomotion.Tick(new LocomotionInput { YawDegrees = player.transform.eulerAngles.y, Aiming = bodyAims }, Step);
                yield return null;
            }
        }
    }
}
