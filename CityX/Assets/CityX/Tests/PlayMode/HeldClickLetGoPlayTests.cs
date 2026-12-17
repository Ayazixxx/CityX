using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// What a held click was doing is let go of when the body is taken out of its owner's hands, with the real mouse on the real body. A bow
    /// drawn when its archer was staggered stayed drawn (nothing that reads the click runs while a body is staggered, limp or dead), and
    /// loosed its arrow by itself the moment control came back. And a bow drawn with the click alone, from the hip, turns its archer to the
    /// shot as aiming does (docs/ARCHERY.md): its body is posed round the arrow's line, which is the camera's.
    /// </summary>
    public sealed class HeldClickLetGoPlayTests : InputTestFixture
    {
        private readonly List<GameObject> _made = new List<GameObject>();
        private Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        [TearDown]
        public void TearDownScene()
        {
            foreach (GameObject go in _made)
            {
                if (go != null) Object.Destroy(go);
            }
            _made.Clear();
            foreach (ArrowProjectile arrow in Object.FindObjectsByType<ArrowProjectile>(FindObjectsSortMode.None)) Object.Destroy(arrow.gameObject);
        }

#if UNITY_EDITOR
        /// <summary>The ground, a camera looking north from behind, and the real player with a bow, turned <paramref name="yawDegrees"/>.</summary>
        private BowWeapon Archer(float yawDegrees, out GameObject player)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(200.0f, 1.0f, 200.0f);
            _made.Add(ground);
            var cameraObject = new GameObject("Camera") { tag = "MainCamera" };
            cameraObject.AddComponent<Camera>();
            cameraObject.transform.SetPositionAndRotation(new Vector3(0.0f, 3.0f, -5.0f), Quaternion.identity);
            _made.Add(cameraObject);

            player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.Euler(0.0f, yawDegrees, 0.0f));
            _made.Add(player);
            GameObject bowObject = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/Bow.prefab"));
            Assert.IsNotNull(bowObject, "no Bow.prefab -- rebuild the scene");
            _made.Add(bowObject);
            var bow = bowObject.GetComponent<BowWeapon>();
            bow.OnEquip(player, ItemInstanceData.None);
            return bow;
        }

        /// <summary>The bow is drawn, then <paramref name="take"/> gives the body to something else: it is let down, and looses nothing once the click is let go.</summary>
        private IEnumerator TakenWithTheBowDrawn(System.Action<GameObject> take)
        {
            BowWeapon bow = Archer(0.0f, out GameObject player);
            int shots = 0;
            bow.ShotResolved += shot => shots++;
            for (int i = 0; i < 30; i++)
            {
                yield return null;
            }
            Press(_mouse.leftButton);
            for (int i = 0; i < 30; i++)
            {
                yield return null;
            }
            Assert.IsTrue(bow.IsDrawing, "setup: holding the click does not draw the bow");

            take(player);
            yield return null;
            yield return null;
            Assert.IsFalse(bow.IsDrawing, "the bow is still drawn");
            Release(_mouse.leftButton);
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }
            Assert.AreEqual(0, shots, "the bow loosed");
        }
#endif

        [UnityTest]
        public IEnumerator ABowDrawnFromTheHipTurnsItsArcherToTheShotUntilTheNextArrowIsOnTheString()
        {
#if UNITY_EDITOR
            BowWeapon bow = Archer(130.0f, out GameObject player);
            int loosed = 0;
            bow.ShotResolved += shot => loosed += shot.Fired ? 1 : 0;
            for (int i = 0; i < 30; i++)
            {
                yield return null;
            }
            Assert.Less(Vector3.Dot(player.transform.forward, Vector3.forward), 0.0f, "setup: the archer already faces the camera's way");

            // The click alone, no right-click: the bow is taken off the back and drawn, and the archer turns to where the camera looks.
            Press(_mouse.leftButton);
            for (int i = 0; i < 70; i++)
            {
                yield return null;
            }
            Assert.IsTrue(bow.IsDrawing, "holding the click alone does not draw the bow");
            Assert.Greater(Vector3.Dot(player.transform.forward, Vector3.forward), 0.95f, "drawing from the hip did not turn the archer to the shot");
            Assert.Greater(player.GetComponent<PlayerLocomotion>().BowRaise, 0.99f, "the bow is not up");

            Release(_mouse.leftButton);
            for (int i = 0; i < 12; i++)
            {
                yield return null;
            }
            Assert.AreEqual(1, loosed, "letting go of the click did not loose");
            Assert.IsTrue(bow.Raised, "the bow came down the moment it loosed");
            Assert.Greater(Vector3.Dot(player.transform.forward, Vector3.forward), 0.95f, "the archer turned away while fetching the next arrow");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator ABowDrawnWhenItsArcherSitsDownIsLetDown()
        {
#if UNITY_EDITOR
            yield return TakenWithTheBowDrawn(player =>
            {
                var sitting = player.AddComponent<PlayerSitting>();   // (PlayerAbilityWiring gives the game's bodies theirs)
                Assert.IsTrue(sitting.Sit(new Vector3(0.0f, 0.6f, 0.6f), Vector3.back), "setup: there was no sitting down");
            });
#else
            yield break;
#endif
        }

        /// <summary>A vault, and by the same way a climb, a mantle and a ladder (PlayerInputReader.BodyIsTaken).</summary>
        [UnityTest]
        public IEnumerator ABowDrawnWhenItsArcherVaultsIsLetDown()
        {
#if UNITY_EDITOR
            yield return TakenWithTheBowDrawn(player =>
            {
                var fence = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fence.transform.position = new Vector3(0.0f, 0.7f, 1.0f);
                fence.transform.localScale = new Vector3(10.0f, 1.4f, 0.4f);
                _made.Add(fence);
                Physics.SyncTransforms();
                Assert.IsTrue(player.GetComponent<PlayerVaulting>().TryStart(true, true, true, 5.0f, 1.0f / 60.0f), "setup: the fence was not vaultable");
            });
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator ABowDrawnWhenItsArcherIsStaggeredIsLetDownAndDoesNotLooseByItself()
        {
#if UNITY_EDITOR
            BowWeapon bow = Archer(0.0f, out GameObject player);
            var vitals = player.GetComponent<PlayerVitals>();
            int shots = 0;
            bow.ShotResolved += shot => shots++;
            for (int i = 0; i < 30; i++)
            {
                yield return null;
            }

            Press(_mouse.leftButton);
            for (int i = 0; i < 30; i++)
            {
                yield return null;
            }
            Assert.IsTrue(bow.IsDrawing, "setup: holding the click does not draw the bow");

            // Staggered with the bow drawn; the click is let go while the stagger lasts.
            vitals.Stun(0.4f);
            yield return null;
            yield return null;
            Release(_mouse.leftButton);
            for (int i = 0; i < 200 && vitals.IsStunned; i++)
            {
                yield return null;
            }
            Assert.IsFalse(vitals.IsStunned, "setup: the stagger never ended");
            for (int i = 0; i < 20; i++)
            {
                yield return null;
            }
            Assert.AreEqual(0, shots, "the bow loosed by itself when its archer came out of the stagger");
            Assert.IsFalse(bow.IsDrawing, "the bow is still drawn with nobody holding the click");
#else
            yield break;
#endif
        }
    }
}
