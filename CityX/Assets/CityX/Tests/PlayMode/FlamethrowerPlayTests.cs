using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A successful TryPickup destroys the flamethrower's own GameObject,
    /// and Destroy() defers to end of frame -- same reason
    /// PistolWeaponPlayTests is PlayMode and not EditMode; every other
    /// Flamethrower behaviour (the stream's own cone/range/damage math) is
    /// covered in FlamethrowerTests (EditMode), which never needs a real
    /// frame at all.
    /// </summary>
    public sealed class FlamethrowerPlayTests
    {
        private GameObject _playerObject;
        private GameObject _flamethrowerObject;
        private GameObject _cameraObject;
        private Flamethrower _flamethrower;
        private Inventory _inventory;
        private readonly List<GameObject> _made = new List<GameObject>();

        private sealed class Dummy : MonoBehaviour, IDamageable
        {
            public int Hits;

            public bool IsAlive => true;

            public HitResponse ApplyHit(float amount, Vector3 fromPosition, float hitstunSeconds)
            {
                Hits++;
                return HitResponse.Landed;
            }
        }

        [SetUp]
        public void SetUp()
        {
            _playerObject = new GameObject("Player");
            _playerObject.transform.position = Vector3.zero;
            _inventory = _playerObject.AddComponent<Inventory>();
            _playerObject.AddComponent<PlayerInputReader>();

            _cameraObject = new GameObject("MainCamera");
            _cameraObject.tag = "MainCamera";
            _cameraObject.AddComponent<Camera>();
            _cameraObject.transform.SetParent(_playerObject.transform, false);

            _flamethrowerObject = new GameObject("Flamethrower");
            _flamethrowerObject.AddComponent<SphereCollider>().isTrigger = true;
            _flamethrower = _flamethrowerObject.AddComponent<Flamethrower>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_playerObject);
            if (_flamethrowerObject != null)
            {
                Object.DestroyImmediate(_flamethrowerObject);
            }
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            FireScene.Clear();
        }

        private Dummy Target(Vector3 at)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.transform.position = at;
            go.transform.localScale = new Vector3(0.6f, 1.0f, 0.6f);
            _made.Add(go);
            return go.AddComponent<Dummy>();
        }

        /// <summary>Its stream began at the camera, metres behind the body: whoever stood between the two burned, and it fell that much short ahead.</summary>
        [UnityTest]
        public IEnumerator TheStreamBeginsAtTheNozzleAndNotAtTheCamera()
        {
#if UNITY_EDITOR
            Vector3 feet = new Vector3(30.0f, 0.0f, 0.0f);
            GameObject wielder = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"), feet, Quaternion.identity);
            _made.Add(wielder);
            wielder.GetComponent<PlayerInputReader>().enabled = false;
            GameObject held = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/Flamethrower.prefab"));
            _made.Add(held);
            var flamethrower = held.GetComponent<Flamethrower>();
            flamethrower.OnEquip(wielder, ItemInstanceData.None);
            Vector3 eye = feet + new Vector3(0.0f, 2.0f, -4.0f);
            Dummy behind = Target(eye + Vector3.forward * 2.0f);
            Dummy ahead = Target(eye + Vector3.forward * (Flamethrower.Range + 1.5f));
            yield return null;
            Physics.SyncTransforms();
            for (int i = 0; i < 10; i++)
            {
                flamethrower.Tick(true, eye, Vector3.forward, wielder, 1.0f / 60.0f);
                yield return null;
            }
            Assert.AreEqual(0, behind.Hits, "the one at the wielder's back burned");
            Assert.Greater(ahead.Hits, 0, "the one in the stream did not");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator StandingCloseWithTheCameraOnItPicksItUp()
        {
            _flamethrowerObject.transform.position = new Vector3(0.0f, 0.0f, 1.5f);
            _cameraObject.transform.LookAt(_flamethrowerObject.transform.position);

            bool picked = _flamethrower.TryPickup(_playerObject.transform, ePressed: true);

            Assert.IsTrue(picked, "standing close with the camera on it should pick up the flamethrower");
            Assert.AreEqual(ItemRegistry.Flamethrower, _inventory.Storage[0].ItemId);

            yield return null;
            Assert.IsTrue(_flamethrowerObject == null, "a picked-up flamethrower should destroy itself");
            _flamethrowerObject = null;
        }

        [UnityTest]
        public IEnumerator TooFarAwayDoesNotPickItUp()
        {
            _flamethrowerObject.transform.position = new Vector3(0.0f, 0.0f, Flamethrower.InteractRange + 1.0f);
            _cameraObject.transform.LookAt(_flamethrowerObject.transform.position);

            bool picked = _flamethrower.TryPickup(_playerObject.transform, ePressed: true);

            Assert.IsFalse(picked);
            Assert.IsTrue(_inventory.Storage[0].IsEmpty);
            yield return null;
        }

        /// <summary>
        /// NO ANIMATOR AT ALL, deliberately -- GetBoneTransform THROWS
        /// rather than returning null on an Animator with no Avatar (HeadWearable.OnEquip guards against
        /// it), so a bare `AddComponent&lt;Animator&gt;()` here would
        /// throw instead of testing anything. Skipping the Animator
        /// entirely still exercises the wiring this test actually cares
        /// about: EquippedFlamethrower gets set/cleared regardless of
        /// whether a hand bone was ever found to parent onto.
        /// </summary>
        [UnityTest]
        public IEnumerator OnEquipWiresPlayerInputReaderEvenWithNoAnimator()
        {
            GameObject rig = new GameObject("Rig");
            var input = rig.AddComponent<PlayerInputReader>();

            Assert.DoesNotThrow(() => _flamethrower.OnEquip(rig, ItemInstanceData.None));
            Assert.AreSame(_flamethrower, input.EquippedFlamethrower,
                "equipping should wire PlayerInputReader.EquippedFlamethrower");

            _flamethrower.OnUnequip(rig);
            Assert.IsNull(input.EquippedFlamethrower, "unequipping should clear it again");

            yield return null; // OnUnequip destroys the flamethrower
            Object.DestroyImmediate(rig);
            _flamethrowerObject = null;
        }
    }
}
