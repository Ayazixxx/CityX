using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A sword held into a corner is in neither of its walls (PlayerLocomotion.KeepTheBladeOutOfWalls). Turned off one wall at a time, each
    /// turn on the side the blade was already on, a blade in a corner was turned off the first wall into the second and off the second back
    /// into the first, and where it lay when the turns ran out was through a wall: a swordsman at the side of a window stood a frame with
    /// his sword through the glass (SwordsmenAtAWallPlayTests, one run in three).
    /// </summary>
    public sealed class BladeInACornerPlayTests
    {
        private const float Dt = 1.0f / 60.0f;

        /// <summary>The wall ahead has its face on z = 0 and the wall beside on x = 0: a blade's end may come this near either plane, metres.</summary>
        private const float NoNearer = 0.005f;

        private readonly List<GameObject> _made = new List<GameObject>();

        /// <summary>Read after every body's own posing in the frame (the last LateUpdate), as the blade is drawn.</summary>
        [DefaultExecutionOrder(32000)]
        private sealed class CornerProbe : MonoBehaviour
        {
            public PlayerLocomotion Body;
            public float Side;
            public float DeepestAhead = float.MinValue;
            public float DeepestBeside = float.MinValue;
            public string Note = "";

            private void LateUpdate()
            {
                ISwordBlade blade = Body != null ? Body.HeldSword : null;
                if (blade == null)
                {
                    return;
                }
                Vector3 tip = blade.BladeTipWorld, grip = blade.BladeBaseWorld;
                float ahead = Mathf.Max(tip.z, grip.z), beside = Mathf.Max(Side * tip.x, Side * grip.x);
                if (ahead > DeepestAhead || beside > DeepestBeside)
                {
                    Note = $"at {Time.frameCount}: body {Body.transform.position} facing {Body.transform.eulerAngles.y:F0}, hilt {grip}, tip {tip}";
                }
                DeepestAhead = Mathf.Max(DeepestAhead, ahead);
                DeepestBeside = Mathf.Max(DeepestBeside, beside);
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made) if (go != null) Object.Destroy(go);
            _made.Clear();
        }

        [UnityTest]
        public IEnumerator PressedIntoACornerOnItsRightTheBladeIsInNeitherWall()
        {
            yield return PressedIntoACorner(1.0f);
        }

        [UnityTest]
        public IEnumerator PressedIntoACornerOnItsLeftTheBladeIsInNeitherWall()
        {
            yield return PressedIntoACorner(-1.0f);
        }

#if UNITY_EDITOR
        /// <summary>
        /// A corner between a wall ahead (its face on z = 0) and one on the body's <paramref name="side"/> (1 right, -1 left; its face on
        /// x = 0), and the real player facing into it from a step off with the combat sword in hand.
        /// </summary>
        public static PlayerLocomotion Corner(List<GameObject> made, float side)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(60.0f, 1.0f, 60.0f);
            made.Add(ground);
            var ahead = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ahead.transform.position = new Vector3(0.0f, 3.0f, 0.5f);
            ahead.transform.localScale = new Vector3(40.0f, 6.0f, 1.0f);
            made.Add(ahead);
            var beside = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beside.transform.position = new Vector3(side * 0.5f, 3.0f, 0.0f);
            beside.transform.localScale = new Vector3(1.0f, 6.0f, 40.0f);
            made.Add(beside);

            var player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(-side * 1.5f, 0.05f, -1.5f), Quaternion.Euler(0.0f, side * 45.0f, 0.0f));
            made.Add(player);
            player.GetComponent<PlayerInputReader>().enabled = false;
            var sword = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/CombatSword.prefab"),
                new Vector3(40.0f, 1.0f, 40.0f), Quaternion.identity).GetComponent<SwordWeapon>();
            made.Add(sword.gameObject);
            sword.OnEquip(player, CityX.Items.ItemInstanceData.None);
            return player.GetComponent<PlayerLocomotion>();
        }

        /// <summary>The body pressing on into the corner for <paramref name="frames"/>, facing <paramref name="yaw"/>.</summary>
        public static IEnumerator Press(PlayerLocomotion locomotion, int frames, System.Func<int, float> yaw)
        {
            for (int i = 0; i < frames; i++)
            {
                locomotion.Tick(new LocomotionInput { Move = Vector2.up, YawDegrees = yaw(i), Sword1HEquipped = true }, Dt);
                yield return null;
            }
        }
#endif

        /// <summary>
        /// The body walks into the corner, sword in hand, and looks from one wall round to the other while it presses in: every way a blade
        /// can be held into a corner.
        /// </summary>
        private IEnumerator PressedIntoACorner(float side)
        {
#if UNITY_EDITOR
            PlayerLocomotion locomotion = Corner(_made, side);
            var probe = new GameObject("CornerProbe").AddComponent<CornerProbe>();
            _made.Add(probe.gameObject);
            yield return Press(locomotion, 90, _ => side * 45.0f);
            Assert.Less(Mathf.Abs(locomotion.transform.position.x), 1.0f, "setup: the body did not reach the corner");
            Assert.Greater(locomotion.transform.position.z, -1.0f, "setup: the body did not reach the corner");
            probe.Body = locomotion;
            probe.Side = side;
            // From the wall ahead round to the wall beside and back.
            yield return Press(locomotion, 241, i => side * (45.0f + 50.0f * Mathf.Sin(i / 240.0f * Mathf.PI * 2.0f)));
            Debug.Log($"CityX blade in a corner, side {side:F0}: nearest the wall ahead {-probe.DeepestAhead * 100.0f:F1} cm, the wall beside {-probe.DeepestBeside * 100.0f:F1} cm; {probe.Note}");
            Assert.Less(probe.DeepestAhead, -NoNearer, $"the blade is in the wall ahead: {probe.Note}");
            Assert.Less(probe.DeepestBeside, -NoNearer, $"the blade is in the wall beside: {probe.Note}");
#else
            Assert.Ignore("the prefabs can only be loaded by path inside the editor");
            yield break;
#endif
        }
    }
}
