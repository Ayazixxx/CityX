using System.Collections;
using CityX.Character;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The sword wave's two shapes: the whole crescent hurts enemies, and only its centre meets the world (the ground clipping its lower
    /// edge does not end it). Uses the real prefab.
    /// </summary>
    public sealed class SwordWaveProjectilePlayTests
    {
        private sealed class TestDamageable : MonoBehaviour, IDamageable
        {
            public bool IsAlive => true;
            public int Hits;

            public HitResponse ApplyHit(float amount, Vector3 fromPosition, float hitstunSeconds)
            {
                Hits++;
                return HitResponse.Landed;
            }
        }

        private const string PrefabPath = "Assets/CityX/Weapons/SwordWave.prefab";
        private GameObject _prefab;
        private readonly System.Collections.Generic.List<GameObject> _made = new System.Collections.Generic.List<GameObject>();

        [SetUp]
        public void SetUp()
        {
#if UNITY_EDITOR
            _prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
#endif
            Assert.IsNotNull(_prefab, "the sword wave prefab is missing -- run CityX/Rebuild Sword Wave");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made)
            {
                if (go != null) Object.Destroy(go);
            }
            _made.Clear();
            foreach (ArcaneBurst burst in Object.FindObjectsByType<ArcaneBurst>(FindObjectsSortMode.None)) Object.Destroy(burst.gameObject);
        }

        private static int Bursts() => Object.FindObjectsByType<ArcaneBurst>(FindObjectsSortMode.None).Length;

        private GameObject Box(string name, Vector3 position, Vector3 size, bool damageable = false)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.AddComponent<BoxCollider>().size = size;
            if (damageable)
            {
                go.AddComponent<TestDamageable>();
            }
            _made.Add(go);
            return go;
        }

        private SwordWaveProjectile Throw(Vector3 from)
        {
            SwordWaveProjectile wave = SwordWaveProjectile.Spawn(_prefab, from, new Vector3(0.0f, 0.0f, 30.0f), 0, null);
            _made.Add(wave.gameObject);
            return wave;
        }

        private static IEnumerator Fixed(int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                yield return new WaitForFixedUpdate();
            }
        }

        [UnityTest]
        public IEnumerator TheGroundClippingTheLowerEdgeDoesNotEndIt()
        {
            // The ground is a big slab whose top is at y = 0. The wave flies at 0.9 m, so the lower tip of the crescent (about 1.8 m below its
            // centre) is well under the ground the whole way -- but its centre is clear.
            Box("Ground", new Vector3(0.0f, -1.0f, 20.0f), new Vector3(40.0f, 2.0f, 80.0f));
            SwordWaveProjectile wave = Throw(new Vector3(0.0f, 0.9f, 0.0f));
            GameObject waveObject = wave.gameObject;

            yield return Fixed(30);   // 0.6 s: 18 m
            Assert.IsTrue(waveObject != null, "the wave died on the ground with only its edge touching");
            Assert.Greater(waveObject.transform.position.z, 10.0f, "and it flew on");
        }

        [UnityTest]
        public IEnumerator TheCentreMeetingTheGroundEndsIt()
        {
            Box("Ground", new Vector3(0.0f, -1.0f, 20.0f), new Vector3(40.0f, 2.0f, 80.0f));
            SwordWaveProjectile wave = Throw(new Vector3(0.0f, 0.15f, 0.0f));   // its centre is practically on the ground
            GameObject waveObject = wave.gameObject;

            yield return Fixed(10);
            Assert.IsTrue(waveObject == null, "a wave whose centre is in the ground should be gone");
        }

        [UnityTest]
        public IEnumerator AWallInFrontOfItsCentreStopsIt()
        {
            Box("Wall", new Vector3(0.0f, 2.0f, 8.0f), new Vector3(10.0f, 6.0f, 0.5f));
            SwordWaveProjectile wave = Throw(new Vector3(0.0f, 1.8f, 0.0f));
            GameObject waveObject = wave.gameObject;

            yield return Fixed(25);
            Assert.IsTrue(waveObject == null, "the wall should have stopped it");
        }

        [UnityTest]
        public IEnumerator EveryPartOfTheCrescentHurtsAnEnemyAndTheWavePassesThrough()
        {
            // One enemy dead centre, one up where only the top tip of the crescent reaches, one down at the bottom tip, one off to the side
            // at a depth the tail covers; and a wall far beyond them all.
            TestDamageable centre = Box("Centre", new Vector3(0.0f, 1.8f, 6.0f), new Vector3(0.6f, 0.6f, 0.6f), true).GetComponent<TestDamageable>();
            TestDamageable top = Box("Top", new Vector3(-0.5f, 3.3f, 6.0f), new Vector3(0.4f, 0.4f, 0.4f), true).GetComponent<TestDamageable>();
            TestDamageable bottom = Box("Bottom", new Vector3(0.5f, 0.3f, 6.0f), new Vector3(0.4f, 0.4f, 0.4f), true).GetComponent<TestDamageable>();
            SwordWaveProjectile wave = Throw(new Vector3(0.0f, 1.8f, 0.0f));
            GameObject waveObject = wave.gameObject;

            yield return Fixed(20);   // 0.4 s: 12 m, past all of them

            Assert.AreEqual(1, centre.Hits, "the middle of the crescent");
            Assert.AreEqual(1, top.Hits, "the top tip of the crescent");
            Assert.AreEqual(1, bottom.Hits, "the bottom tip of the crescent");
            Assert.IsTrue(waveObject != null, "enemies do not stop it");
        }

        /// <summary>
        /// Owner, 2026-12-10: "work on the sword slash projectile attack make it look cooler". It was a flat sheet standing in the plane it
        /// flew in: a thin line from behind the one who threw it, where the camera is. It is a blade with body now (thick through its middle,
        /// a crescent from the side), and all of it is inside the box that hurts.
        /// </summary>
        [UnityTest]
        public IEnumerator ItIsACrescentWithBodySeenFromBehindToo()
        {
            SwordWaveProjectile wave = Throw(new Vector3(0.0f, 50.0f, 0.0f));
            yield return null;
            var look = wave.GetComponentInChildren<SwordWaveLook>();
            Assert.IsNotNull(look, "the wave has no look -- run CityX/Rebuild Sword Wave");
            MeshFilter blade = null;
            foreach (MeshFilter filter in look.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.name == "Blade") blade = filter;
            }
            Assert.IsNotNull(blade, "the look drew no blade");
            Bounds drawn = blade.sharedMesh.bounds;
            Assert.Greater(drawn.size.x, 0.4f, "from behind it is a line: the blade has no thickness");
            Assert.Greater(drawn.size.y, 3.4f, "it is not a tall crescent");
            Assert.Greater(drawn.size.z, 1.4f, "it is not a crescent from the side: its tips do not sweep back");
            var box = look.GetComponent<BoxCollider>();
            var hurts = new Bounds(box.center, box.size);
            Assert.IsTrue(hurts.Contains(drawn.min) && hurts.Contains(drawn.max), $"the blade is drawn outside the box that hurts ({drawn} in {hurts})");

            // Thick at its middle, nothing at its tips; its trailing edge is torn (dark in places where the leading edge is bright).
            Assert.AreEqual(SwordWaveLook.Depth, SwordWaveLook.DepthAt(0.0f), 1e-4f);
            Assert.AreEqual(0.0f, SwordWaveLook.DepthAt(1.0f), 1e-4f);
            Assert.AreEqual(0.0f, SwordWaveLook.DepthAt(-1.0f), 1e-4f);
            int torn = 0;
            for (int i = 0; i < 64; i++)
            {
                float u = i / 64.0f;
                Assert.Greater(SwordWaveLook.BladeAlpha(u, 0.96f), 0.9f, "the leading edge is not bright all along");
                if (SwordWaveLook.BladeAlpha(u, 0.2f) < 0.05f) torn++;
            }
            Assert.That(torn, Is.InRange(8, 56), "the trailing edge is not torn into tongues");
        }

        /// <summary>It flashes as it leaves the blade, flashes where it cuts through a body, and bursts where the world stops it; a copy of another player's does too, and hurts nothing.</summary>
        [UnityTest]
        public IEnumerator ItFlashesLeavingTheBladeAndCuttingABodyAndBurstsOnTheWorld()
        {
            TestDamageable body = Box("Body", new Vector3(0.0f, 1.8f, 5.0f), new Vector3(0.6f, 0.6f, 0.6f), true).GetComponent<TestDamageable>();
            Box("Wall", new Vector3(0.0f, 2.0f, 12.0f), new Vector3(10.0f, 6.0f, 0.5f));
            int before = Bursts();
            SwordWaveProjectile wave = Throw(new Vector3(0.0f, 1.8f, 0.0f));
            GameObject waveObject = wave.gameObject;
            Assert.AreEqual(before + 1, Bursts(), "no flash as it left the blade");
            yield return Fixed(10);   // past the body, short of the wall
            Assert.AreEqual(1, body.Hits);
            Assert.AreEqual(before + 2, Bursts(), "no flash where it cut through the body");
            yield return Fixed(12);
            Assert.IsTrue(waveObject == null, "the wall should have stopped it");
            Assert.AreEqual(before + 3, Bursts(), "no burst where the wall stopped it");

            // Another player's, shown here.
            yield return new WaitForSeconds(ArcaneBurst.LifetimeSeconds + 0.1f);
            before = Bursts();
            SwordWaveProjectile copy = SwordWaveProjectile.Spawn(_prefab, new Vector3(0.0f, 1.8f, 0.0f), new Vector3(0.0f, 0.0f, 30.0f), 0, null, cosmetic: true);
            _made.Add(copy.gameObject);
            yield return Fixed(10);
            Assert.AreEqual(1, body.Hits, "a copy of another player's wave hurt someone");
            Assert.AreEqual(before + 2, Bursts(), "a copy does not flash as the thrower's own does");
        }

        /// <summary>Where its lower tip runs along the ground it cuts it, and what it left stays a moment after the wave is gone, then goes.</summary>
        [UnityTest]
        public IEnumerator ItsLowerTipCutsTheGroundAndWhatItLeftGoesAfterIt()
        {
            SwordWaveProjectile high = Throw(new Vector3(30.0f, 40.0f, 0.0f));
            yield return Fixed(5);
            Assert.IsFalse(high.GetComponentInChildren<SwordWaveLook>().CutsTheGround, "high in the air it cuts the ground");
            Object.Destroy(high.gameObject);

            Box("Ground", new Vector3(0.0f, -1.0f, 20.0f), new Vector3(40.0f, 2.0f, 80.0f));
            SwordWaveProjectile wave = Throw(new Vector3(0.0f, 1.6f, 0.0f));
            yield return Fixed(8);
            Assert.IsTrue(wave.GetComponentInChildren<SwordWaveLook>().CutsTheGround, "its lower tip runs along the ground and does not cut it");
            Object.Destroy(wave.gameObject);
            yield return null;
            yield return null;
            Assert.IsNotNull(GameObject.Find("SwordWaveLeft"), "what it left went the moment it did");
            yield return new WaitForSeconds(SwordWaveLook.CutSeconds + 0.6f);
            Assert.IsNull(GameObject.Find("SwordWaveLeft"), "what it left never went");
        }
    }
}
