using System.Collections;
using CityX.Character;
using CityX.Items;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: renders the grappling hook at work (docs/GRAPPLE_RAGDOLL.md) to Logs/CityShots/rope-swing-*.png, with the real hook
    /// fired from behind the body as the camera fires it and drawing its rope. A body standing in the street hooks a wall high up: lifted
    /// off its feet, in the swing, come to the wall; fired again higher, under the wall's top, and reeled all the way in, its hand on the
    /// hook's spot; let go with a hop, flipping over the edge; and standing on the roof. Explicit; run by name with -Graphics:
    /// ./tools/unity_tests.ps1 -Platform PlayMode -Graphics -Filter CityX.Tests.RopeSwingCapture
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class RopeSwingCapture
    {
        private const float Step = 1.0f / 60.0f;

        /// <summary>The wall: its face this far ahead of the body, its top this high.</summary>
        private const float WallAhead = 16.0f, WallTop = 24.0f;

        [UnityTest]
        public IEnumerator RenderTheGrapplingHook()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            bool modeBefore = GrappleSwing.RagdollMode;
            GrappleSwing.RagdollMode = true;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(2000.0f, 1.0f, 2000.0f);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(0.0f, WallTop * 0.5f, WallAhead + 10.0f);
            wall.transform.localScale = new Vector3(60.0f, WallTop, 20.0f);
            wall.GetComponent<Renderer>().material.color = new Color(0.55f, 0.5f, 0.46f);
            var sunObject = new GameObject("Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40.0f, -30.0f, 0.0f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 45.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            Physics.SyncTransforms();

            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab");
            GameObject player = Object.Instantiate(prefab, new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            player.GetComponent<PlayerInputReader>().enabled = false;
            var swing = player.GetComponent<GrappleSwing>();
            swing.Bind();
            player.GetComponent<Inventory>().EquipItemId(ItemRegistry.GrapplingHook, player);
            var ragdoll = player.GetComponent<Ragdoll>();
            var locomotion = player.GetComponent<PlayerLocomotion>();
            if (swing.EquippedHook == null)
            {
                swing.EquippedHook = player.GetComponentInChildren<IGrappleLauncher>();
            }
            Assert.IsNotNull(swing.EquippedHook, "no grappling hook in hand to draw the rope");
            for (int i = 0; i < 30; i++)
            {
                locomotion.Tick(new LocomotionInput { YawDegrees = 0.0f }, Step);
                yield return null;
            }

            // Fired as the game fires it: from behind the body, at a spot on the wall.
            bool Fire(Vector3 at)
            {
                Vector3 body = ragdoll.IsLimp ? ragdoll.Torso.position : player.transform.position + Vector3.up * 2.0f;
                Vector3 from = body + new Vector3(0.9f, 0.6f, -5.0f);
                return swing.TryFire(from, (at - from).normalized);
            }
            IEnumerator Run(float seconds, bool reel = false)
            {
                for (float t = 0.0f; t < seconds; t += Step)
                {
                    if (swing.IsActive) swing.Tick(Vector2.zero, 0.0f, false, false, reel, false, Step);
                    else if (!ragdoll.IsLimp) locomotion.Tick(new LocomotionInput { YawDegrees = 0.0f }, Step);
                    ragdoll.Tick(Step);
                    yield return null;
                }
            }
            Vector3 Body() => ragdoll.IsLimp && !ragdoll.IsRecovering ? ragdoll.Torso.position : player.transform.position + Vector3.up * 1.4f;
            IEnumerator Shot(string name, Vector3 from, Vector3 at) => ArcaneOrbCapture.ShootFacing(camera, $"rope-swing-{name}", from, at);

            var first = new Vector3(3.0f, 17.0f, WallAhead);
            Assert.IsTrue(Fire(first), "the hook found nothing on the wall");
            Debug.Log($"CityX grapple capture: hooked at {swing.Anchor} (aimed at {first}), rope {swing.RopeLength:F1} m, taking up {swing.IsTakingUp}");
            yield return Run(0.35f);
            yield return Shot("1-lifted-off-the-street", new Vector3(22.0f, 4.0f, 4.0f), (Body() + swing.Anchor) * 0.5f);
            yield return Run(0.8f);
            yield return Shot("2-in-the-swing", new Vector3(22.0f, 6.0f, 6.0f), (Body() + swing.Anchor) * 0.5f);
            yield return Shot("2-in-the-swing-close", Body() + new Vector3(4.5f, 0.5f, -2.5f), Body());
            yield return Run(2.5f);
            yield return Shot("3-come-to-the-wall", new Vector3(20.0f, 8.0f, 4.0f), (Body() + swing.Anchor) * 0.5f);
            Debug.Log($"CityX grapple capture: after the swing roped {swing.IsRoped}, torso at {ragdoll.Torso.position}, moving {ragdoll.Torso.linearVelocity.magnitude:F1} m/s");

            // The next hook, without letting go: just under the top of the wall. Reeled all the way in.
            var second = new Vector3(1.0f, WallTop - 0.5f, WallAhead);
            Assert.IsTrue(Fire(second), "the second hook found nothing");
            yield return Run(0.5f, reel: true);
            yield return Shot("4-reeling-to-the-next-hook", new Vector3(20.0f, 14.0f, 2.0f), (Body() + swing.Anchor) * 0.5f);
            yield return Run(3.0f, reel: true);
            yield return Shot("5-at-the-hooks-spot", Body() + new Vector3(5.0f, 1.0f, -5.0f), Body() + Vector3.up * 0.5f);
            Debug.Log($"CityX grapple capture: reeled in, rope {swing.RopeLength:F2} m, torso at {ragdoll.Torso.position}");

            // Space: over the edge.
            swing.Tick(Vector2.zero, 0.0f, true, false, false, false, Step);
            yield return Run(0.3f);
            yield return Shot("6-the-hop-flipping", Body() + new Vector3(6.0f, 1.0f, -6.0f), Body());
            yield return Run(0.45f);
            yield return Shot("7-over-the-edge", Body() + new Vector3(7.0f, 2.0f, -7.0f), Body());
            yield return Run(1.5f);
            yield return Shot("8-on-the-roof", player.transform.position + new Vector3(6.0f, 3.0f, -7.0f), player.transform.position + Vector3.up * 1.3f);
            Debug.Log($"CityX grapple capture: limp {ragdoll.IsLimp} at the end, body at {player.transform.position} (the roof at {WallTop})");

            GrappleSwing.RagdollMode = modeBefore;
            Object.Destroy(player);
            Object.Destroy(camera.gameObject);
            Object.Destroy(ground);
            Object.Destroy(wall);
            Object.Destroy(sunObject);
#else
            yield break;
#endif
        }
    }
}
