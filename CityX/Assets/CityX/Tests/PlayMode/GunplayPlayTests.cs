using System.Collections;
using CityX.Character;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>What a shot shows and leaves (docs/FIREARMS.md): a flame, a thread of smoke, and where it lands, dust and a hole, but not in a body.</summary>
    public sealed class GunplayPlayTests
    {
        private GameObject _player;
        private GameObject _gunObject;
        private GameObject _target;
        private PistolWeapon _gun;

        [SetUp]
        public void SetUp()
        {
            _player = new GameObject("Shooter");
            _player.transform.position = new Vector3(500.0f, 0.0f, 500.0f);
            _gunObject = new GameObject("Gun");
            _gunObject.AddComponent<SphereCollider>().isTrigger = true;   // its pickup's reach, as on the prefabs: solid, it stops the gun's own shot
            _gun = _gunObject.AddComponent<PistolWeapon>();
            _gunObject.transform.position = new Vector3(500.0f, 1.0f, 500.0f);
            var flash = new GameObject("MuzzleFlash");
            flash.transform.SetParent(_gunObject.transform, false);
            _gun.MuzzleFlashObject = flash;
            _target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _target.transform.position = _gunObject.transform.position + Vector3.forward * 10.0f;
            _target.transform.localScale = new Vector3(6.0f, 6.0f, 1.0f);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_player);
            Object.DestroyImmediate(_gunObject);
            Object.DestroyImmediate(_target);
        }

        private bool Fire() => _gun.Fire(_gunObject.transform.position, Vector3.forward, true, _player);

        [UnityTest]
        public IEnumerator AShotIntoAWallShowsWhereItLanded()
        {
            yield return null;
            int shown = BulletImpacts.Shown, holes = BulletImpacts.HolesLeft;
            Assert.IsTrue(Fire());
            Assert.AreEqual(shown + 1, BulletImpacts.Shown, "a shot into a wall shows nothing");
            Assert.AreEqual(holes + 1, BulletImpacts.HolesLeft, "it left no hole");
            Assert.AreEqual(_target.transform.position.z - 0.5f, BulletImpacts.LastPoint.z, 0.01f, "the dust is not where it landed");
        }

        [UnityTest]
        public IEnumerator AShotIntoABodyOrTheAirLeavesNoHole()
        {
            _target.AddComponent<SparringDummy>();
            yield return null;
            int shown = BulletImpacts.Shown;
            Assert.IsTrue(Fire());
            Assert.AreEqual(shown, BulletImpacts.Shown, "a body was chipped like a wall");
            Object.DestroyImmediate(_target);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(Fire());
            Assert.AreEqual(shown, BulletImpacts.Shown, "the air was chipped");
        }

        [UnityTest]
        public IEnumerator AShotIntoSomethingLooseLeavesNoHoleHangingBehindIt()
        {
            _target.AddComponent<Rigidbody>().useGravity = false;
            yield return null;
            int shown = BulletImpacts.Shown, holes = BulletImpacts.HolesLeft;
            Assert.IsTrue(Fire());
            Assert.AreEqual(shown + 1, BulletImpacts.Shown);
            Assert.AreEqual(holes, BulletImpacts.HolesLeft, "a hole was left on something that moves off");
        }

        /// <summary>A body with a head on it, as the game's are: a narrower capsule under a wide head.</summary>
        private SparringDummy ABodyWithAHead()
        {
            Object.DestroyImmediate(_target);
            _target = new GameObject("Body");
            _target.transform.position = new Vector3(500.0f, 0.0f, 510.0f);
            var capsule = _target.AddComponent<CapsuleCollider>();
            capsule.height = 2.6f;
            capsule.radius = 0.26f;
            capsule.center = Vector3.up * 1.3f;
            var head = new GameObject("head");
            head.transform.SetParent(_target.transform, false);
            head.transform.localPosition = Vector3.up * 2.25f;
            var body = _target.AddComponent<SparringDummy>();
            Physics.SyncTransforms();
            return body;
        }

        [UnityTest]
        public IEnumerator AShotInTheHeadHurtsHalfAsMuchAgainAndSaysSoAndTheWholeHeadCounts()
        {
            SparringDummy body = ABodyWithAHead();
            yield return null;
            GunShot last = default;
            _gun.ShotResolved += shot => last = shot;
            float Shot(float height, float aside)
            {
                float before = body.Health;
                _gunObject.transform.position = new Vector3(500.0f + aside, height, 500.0f);
                _player.transform.position = new Vector3(500.0f + aside, 0.0f, 500.0f);
                Physics.SyncTransforms();
                Assert.IsTrue(Fire());
                return before - body.Health;
            }
            float chest = Shot(1.4f, 0.0f);
            Assert.Greater(chest, 0.0f, "setup: the body was missed");
            Assert.IsFalse(last.Headshot, "a shot in the chest is called a headshot");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(chest * Headshot.Multiplier, Shot(2.25f, 0.0f), 0.01f, "a shot in the head");
            Assert.IsTrue(last.Headshot);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(chest * Headshot.Multiplier, Shot(2.25f, 0.31f), 0.01f, "a shot through the side of the head, past the body's capsule");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0.0f, Shot(2.25f, 0.4f), "a shot past the head hurt");
        }

        [UnityTest]
        public IEnumerator TheFlameIsOutAndTheSmokeGoneSoonAfterAShot()
        {
            yield return null;
            int smoke = BulletWake.Live;
            Assert.IsTrue(Fire());
            MuzzleFlame flame = _gunObject.GetComponentInChildren<MuzzleFlame>();
            Assert.IsNotNull(flame, "no flame");
            Assert.IsTrue(flame.gameObject.activeInHierarchy);
            Assert.AreEqual(smoke + 1, BulletWake.Live, "the bullet left no smoke");
            yield return new WaitForSeconds(0.15f);
            Assert.IsFalse(flame.gameObject.activeInHierarchy, "the flame is still burning");
            yield return new WaitForSeconds(BulletWake.LifeSeconds + 0.1f);
            Assert.LessOrEqual(BulletWake.Live, smoke, "the smoke never goes");
        }
    }
}
