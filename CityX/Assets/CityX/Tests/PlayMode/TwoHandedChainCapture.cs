using System.Collections;
using System.IO;
using System.Text;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: a two-handed weapon's three clicks as they are played, one straight into the next (SwordStrikeCapture shoots each swing apart),
    /// every other frame, from behind the shoulder as the game's camera sees it, from the right and from the front. What a swing does on its way from
    /// the last one's end into its own wind-up shows here and nowhere else. Written to Logs/CityShots/chain2h-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class TwoHandedChainCapture
    {
        private const float Dt = 1.0f / 60.0f;
        private const int Columns = 12;
        private const int Views = 3;

        [UnityTest]
        public IEnumerator RenderTheWoodPlanksChain()
        {
            yield return RenderTheChainOf("plank", "Assets/CityX/Weapons/WoodPlank.prefab");
        }

        private static IEnumerator RenderTheChainOf(string label, string prefab)
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(200.0f, 1.0f, 200.0f);
            Light sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(45.0f, -35.0f, 0.0f);
            Camera camera = new GameObject("Cam").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.68f, 0.85f);
            camera.nearClipPlane = 0.05f;

            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            player.GetComponent<PlayerInputReader>().enabled = false;
            player.GetComponent<PlayerVitals>().InfiniteStamina = true;
            var locomotion = player.GetComponent<PlayerLocomotion>();
            SwordWeapon weapon = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(prefab),
                new Vector3(40.0f, 1.0f, 40.0f), Quaternion.identity).GetComponent<SwordWeapon>();
            weapon.OnEquip(player, ItemInstanceData.None);
            var combat = player.GetComponent<SoulsSwordCombat>();
            var poser = player.GetComponent<SwordPoseDriver>();
            combat.HitStopSeconds = 0.0f;
            var input = new LocomotionInput { SwordEquipped = true };
            for (int i = 0; i < 60; i++)
            {
                combat.Tick(Dt);
                locomotion.Tick(input, Dt);
                yield return null;
            }

            var sheets = new System.Collections.Generic.List<Texture2D>();
            var log = new StringBuilder();
            Quaternion before = weapon.transform.rotation;
            int shots = 0;
            string animation = null;
            for (int frame = 0; frame < 170; frame++)
            {
                string now = combat.CurrentAttack?.Animation;
                if (now != animation)
                {
                    log.AppendLine($"=== frame {frame}: {now ?? "over"}");
                    animation = now;
                }
                // The clicks as a hand makes them: again while the swing is going, until the third is thrown.
                if (now != combat.LightAttack(2).Animation && frame % 12 == 0 && frame < 110)
                {
                    combat.RequestLight(0.0f);
                }
                combat.Tick(Dt);
                locomotion.Tick(input, Dt);
                yield return null;

                Transform body = player.transform;
                Vector3 along = body.InverseTransformDirection((weapon.BladeTipWorld - weapon.BladeBaseWorld).normalized);
                Quaternion turn = weapon.transform.rotation * Quaternion.Inverse(before);
                before = weapon.transform.rotation;
                turn.ToAngleAxis(out float degrees, out Vector3 axis);
                degrees = degrees > 180.0f ? degrees - 360.0f : degrees;
                float roll = degrees * Vector3.Dot(axis, (weapon.BladeTipWorld - weapon.BladeBaseWorld).normalized);
                Vector3 hand = body.InverseTransformPoint(weapon.transform.position);
                SwordFrame asked = locomotion.CurrentSwordFrame;
                log.AppendLine($"{frame,3} {poser.Progress:0.00} along {along.ToString("0.00")} asked {asked.Blade.ToString("0.00")} edge {asked.Edge.ToString("0.00")} hand {hand.ToString("0.00")} turned {degrees,6:0.0} rolled {roll,6:0.0} " +
                               $"shoulders {asked.TwistDegrees,4:0} hips {asked.HipTwistDegrees,4:0} left off {locomotion.SupportHandError * 100.0f:0}cm");
                if (frame % 2 == 0)
                {
                    if (shots % Columns == 0)
                    {
                        sheets.Add(new Texture2D(SwordStrikeCapture.Cell * Columns, SwordStrikeCapture.Cell * Views, TextureFormat.RGB24, false));
                    }
                    for (int view = 0; view < Views; view++)
                    {
                        SwordStrikeCapture.Shoot(camera, sheets[sheets.Count - 1], shots % Columns, player, view);
                    }
                    shots++;
                }
            }
            for (int i = 0; i < sheets.Count; i++)
            {
                SwordStrikeCapture.Save(sheets[i], Path.Combine(BuildingShapeCapture.ShotsFolder, $"chain2h-{label}-{i}.png"));
            }
            File.WriteAllText(Path.Combine(BuildingShapeCapture.ShotsFolder, $"chain2h-{label}.txt"), log.ToString());
            Object.Destroy(weapon.gameObject);
            Object.Destroy(player);
            Object.Destroy(camera.gameObject);
            Object.Destroy(sun.gameObject);
            Object.Destroy(ground);
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            yield break;
#endif
        }
    }
}
