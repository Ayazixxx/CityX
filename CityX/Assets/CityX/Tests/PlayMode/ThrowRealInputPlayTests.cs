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
    /// A grenade aimed and thrown with the real mouse on the real player: thrown at a wall the body is against, it stays on this side of it; and the aim
    /// comes down when right-click is let go of, in a stagger too.
    /// </summary>
    public sealed class ThrowRealInputPlayTests : InputTestFixture
    {
        private readonly List<GameObject> _made = new List<GameObject>();
        private Mouse _mouse;
        private ThirdPersonCamera _camera;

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
            foreach (ThrownGrenade thrown in Object.FindObjectsByType<ThrownGrenade>(FindObjectsSortMode.None)) Object.Destroy(thrown.gameObject);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

#if UNITY_EDITOR
        private void Box(Vector3 centre, Vector3 size)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = centre;
            box.transform.localScale = size;
            _made.Add(box);
        }

        private static GameObject Prefab(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/{path}.prefab");

        /// <summary>The ground, and the real player on it facing north, a grenade in hand and the game's camera behind.</summary>
        private GameObject PlayerWithAGrenade()
        {
            Box(new Vector3(0.0f, -0.5f, 0.0f), new Vector3(200.0f, 1.0f, 200.0f));
            var cameraObject = new GameObject("Camera") { tag = "MainCamera" };
            _made.Add(cameraObject);
            cameraObject.AddComponent<Camera>();
            _camera = cameraObject.AddComponent<ThirdPersonCamera>();
            // Asleep until it has its bag, as the scene's player has: the input reader looks for one as it wakes.
            var asleep = new GameObject("Asleep");
            _made.Add(asleep);
            asleep.SetActive(false);
            GameObject player = Object.Instantiate(Prefab("Character/Player"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity, asleep.transform);
            _made.Add(player);
            var inventory = player.AddComponent<Inventory>();
            player.transform.SetParent(null);
            _camera.Target = player.transform;
            inventory.ItemPrefabs = new[] { new Inventory.ItemPrefabEntry { ItemId = ItemRegistry.Grenade, Prefab = Prefab("Weapons/Grenade") } };
            Assert.IsTrue(inventory.EquipItemId(ItemRegistry.Grenade, player));
            return player;
        }
#endif

        [UnityTest]
        public IEnumerator ThrownAtAWallTheBodyIsPressedIntoItStaysOnThisSideOfIt()
        {
#if UNITY_EDITOR
            GameObject player = PlayerWithAGrenade();
            var level = new GameObject("Level look");
            _made.Add(level);
            player.GetComponent<PlayerInputReader>().YawSource = level.transform;
            yield return Frames(30);

            // Put there as the click comes, before the body is pushed back out of it: thin, and nearer than a throw in the open starts.
            const float thickness = 0.02f;
            float face = player.transform.position.z + 0.45f;
            Box(new Vector3(0.0f, 4.0f, face + thickness * 0.5f), new Vector3(20.0f, 8.0f, thickness));
            Physics.SyncTransforms();
            Press(_mouse.leftButton);
            float farthest = float.MinValue;
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                foreach (ThrownGrenade thrown in Object.FindObjectsByType<ThrownGrenade>(FindObjectsSortMode.None))
                {
                    farthest = Mathf.Max(farthest, thrown.transform.position.z);
                }
            }
            Release(_mouse.leftButton);
            Assert.Greater(farthest, float.MinValue, "setup: a click did not throw the grenade");
            Assert.Less(farthest, face, "the grenade began on the far side of the wall");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator RightClickLetGoOfInAStaggerBringsTheAimDown()
        {
#if UNITY_EDITOR
            var vitals = PlayerWithAGrenade().GetComponent<PlayerVitals>();
            yield return Frames(30);
            Press(_mouse.rightButton);
            yield return Frames(10);
            Assert.IsTrue(_camera.IsAiming, "setup: right-click does not aim the grenade");

            vitals.Stun(0.4f);
            yield return Frames(2);
            Release(_mouse.rightButton);
            for (int i = 0; i < 200 && vitals.IsStunned; i++)
            {
                yield return null;
            }
            Assert.IsFalse(vitals.IsStunned, "setup: the stagger never ended");
            yield return Frames(5);
            Assert.IsFalse(_camera.IsAiming, "still aiming with nobody holding right-click");
#else
            yield break;
#endif
        }
    }
}
