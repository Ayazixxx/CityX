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
    /// The brick and the rock on the real player (docs/BRICK_AND_ROCK.md; owner, 2026-11-27: "click to bash into someone or hold right click to aim
    /// and click throw it"): swung, they land and do not break; aimed and thrown, they leave the hand, hurt the body they hit, and then lie there as
    /// an item to pick up again; another player's copy throws the same one and leaves nothing behind (the thrower's machine lays it down, shared).
    /// </summary>
    public sealed class ThrowingStonePlayTests
    {
        private const float Dt = 1.0f / 60.0f;

        private sealed class Dummy : MonoBehaviour, IDamageable
        {
            public int Hits;
            public float LastDamage = -1.0f;

            public bool IsAlive => true;

            public HitResponse ApplyHit(float amount, Vector3 fromPosition, float hitstunSeconds)
            {
                Hits++;
                LastDamage = amount;
                return HitResponse.Landed;
            }
        }

        private readonly List<Object> _made = new List<Object>();
        private GameObject _body;
        private ThrowingStone _stone;

        [SetUp]
        public void SetUp()
        {
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(100.0f, 1.0f, 100.0f);
            _made.Add(ground);
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            foreach (Object made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            foreach (ThrownBottle left in Object.FindObjectsByType<ThrownBottle>(FindObjectsSortMode.None))
            {
                Object.Destroy(left.gameObject);
            }
            foreach (DroppedItem left in Object.FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
            {
                Object.Destroy(left.gameObject);
            }
        }

#if UNITY_EDITOR
        private static GameObject Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);

        private GameObject Player(Vector3 at)
        {
            GameObject body = Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), at, Quaternion.identity);
            _made.Add(body);
            body.GetComponent<PlayerInputReader>().enabled = false;
            body.GetComponent<PlayerVitals>().InfiniteStamina = true;
            // (On the game's player from the start: PlayerAbilityWiring. Here the bottles' and the stones' throws are given.)
            var thrower = body.GetComponent<BottleThrower>();
            if (thrower == null)
            {
                thrower = body.AddComponent<BottleThrower>();
            }
            var thrown = new GameObject[BottleThrower.Throwables.Length];
            for (int i = 0; i < thrown.Length; i++)
            {
                string id = BottleThrower.Throwables[i];
                thrown[i] = ThrowingStoneKinds.IsStone(id) ? Load(ThrowingStoneKinds.ThrownPrefabPath(id))
                    : GlassBottleKinds.IsBottle(id) ? Load(GlassBottleKinds.ThrownPrefabPath(id)) : null;
            }
            thrower.ThrownPrefabs = thrown;
            return body;
        }

        private void Hold(string itemId)
        {
            _body = Player(new Vector3(0.0f, 0.05f, 0.0f));
            GameObject prefab = Load(ThrowingStoneKinds.PrefabPath(itemId));
            Assert.IsNotNull(prefab, $"no prefab for {itemId} -- rebuild the scene");
            _stone = Object.Instantiate(prefab, new Vector3(20.0f, 1.0f, 20.0f), Quaternion.identity).GetComponent<ThrowingStone>();
            _made.Add(_stone.gameObject);
            // (The scene's player lists every item's prefab, the stones too: CityMassingSceneBuilder. A drop is shown from that list.)
            var inventory = _body.GetComponent<Inventory>() ?? _body.AddComponent<Inventory>();   // (the scene builder gives the player its bag)
            var prefabs = new List<Inventory.ItemPrefabEntry>(inventory.ItemPrefabs ?? new Inventory.ItemPrefabEntry[0])
            {
                new Inventory.ItemPrefabEntry { ItemId = itemId, Prefab = prefab },
            };
            inventory.ItemPrefabs = prefabs.ToArray();
            _stone.OnEquip(_body, ItemInstanceData.None);
            _body.GetComponent<SoulsSwordCombat>().HitStopSeconds = 0.0f;
        }

        private Dummy Target(Vector3 at)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.transform.position = at;
            go.transform.localScale = new Vector3(1.0f, 1.3f, 1.0f);
            _made.Add(go);
            Physics.SyncTransforms();
            return go.AddComponent<Dummy>();
        }

        private IEnumerator Frames(int count, bool aiming = false)
        {
            for (int i = 0; i < count; i++)
            {
                _body.GetComponent<SoulsSwordCombat>().Tick(Dt);
                _body.GetComponent<PlayerVitals>().TickHitstun(Dt);
                _body.GetComponent<PlayerLocomotion>().Tick(new LocomotionInput { ThrowAiming = aiming }, Dt);
                yield return null;
            }
        }
#endif

        [UnityTest]
        public IEnumerator ASwungBrickLandsAndDoesNotBreak()
        {
#if UNITY_EDITOR
            Hold(ThrowingStoneKinds.Brick);
            Dummy target = Target(new Vector3(0.0f, 1.3f, 1.3f));
            yield return Frames(20);
            var souls = _body.GetComponent<SoulsSwordCombat>();
            float swing = StoneShape.For(ThrowingStoneKinds.Brick).SwingDamage;
            for (int blow = 1; blow <= 3; blow++)
            {
                souls.RequestLight(0.0f);
                yield return Frames(70);
                Assert.AreEqual(blow, target.Hits, $"swing {blow} did not land");
                Assert.That(target.LastDamage, Is.InRange(swing * 0.7f, swing * 1.6f), "the blow is not the brick's");
            }
            Assert.IsTrue(_stone != null && _stone.transform.IsChildOf(_body.transform), "the brick is not still in the hand");
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator ThrownItHurtsWhatItHitsAndThenLiesThereToBePickedUp([Values(ThrowingStoneKinds.Brick, ThrowingStoneKinds.Rock)] string id)
        {
#if UNITY_EDITOR
            Hold(id);
            Dummy target = Target(new Vector3(0.0f, 1.3f, 6.0f));
            yield return Frames(30);
            _stone.SetAiming(_body, true);
            yield return Frames(30, aiming: true);
            Assert.IsTrue(_body.GetComponent<BottleThrower>().Driver.IsAiming, "the arm did not wind back");
            Vector3 chest = _body.transform.position + Vector3.up * 1.7f;
            _stone.Throw(_body, chest, Vector3.forward);
            Assert.IsTrue(_stone.IsThrowing);
            yield return Frames(Mathf.CeilToInt(BottlePoseDriver.ReleaseSeconds / Dt) + 2);
            ThrownBottle inTheAir = Object.FindAnyObjectByType<ThrownBottle>();
            Assert.IsNotNull(inTheAir, "it never left the hand");
            Assert.IsTrue(_stone == null, "it is still in the hand");
            Assert.AreEqual(id, inTheAir.LandsAsItem);
            Assert.Greater(inTheAir.GetComponent<Rigidbody>().linearVelocity.z, StoneShape.For(id).ThrowSpeed * 0.6f, "it is not thrown where it was aimed");

            for (int i = 0; i < 90 && target.Hits == 0; i++)
            {
                yield return Frames(1);
            }
            Assert.AreEqual(1, target.Hits, "it missed the body it was thrown at");
            Assert.AreEqual(CombatTuning.DamageFor(StoneShape.For(id).ThrowDamage, _body.GetComponent<PlayerVitals>().Strength), target.LastDamage, 0.01f);
            yield return null;
            Assert.IsNull(Object.FindAnyObjectByType<ThrownBottle>(), "the thrown one is still flying after it hit");

            DroppedItem lying = null;
            foreach (DroppedItem each in Object.FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
            {
                if (each.ItemId == id) lying = each;
            }
            Assert.IsNotNull(lying, "nothing was left lying where it hit");
            Assert.Less(Vector3.Distance(lying.transform.position, target.transform.position), 2.5f, "it was left somewhere else than where it hit");
            for (int i = 0; i < 120; i++)
            {
                yield return new WaitForFixedUpdate();
            }
            Assert.Greater(lying.transform.position.y, -0.2f, "it fell through the ground");
            var inventory = _body.GetComponent<Inventory>() ?? _body.AddComponent<Inventory>();   // (the scene builder gives the player its bag)
            Assert.IsTrue(DroppedItems.Shared.Take(lying.Id, inventory), "it could not be picked up again");
            Assert.IsTrue(inventory.HasItem(id) || inventory.EquippedItemId(Inventory.PrimarySlot) == id || inventory.EquippedItemId(Inventory.SecondarySlot) == id,
                "picked up, it is neither in the hand nor in the bag");
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator LetGoOfByAHandThatReachesThroughAWallItStaysOnThisSideOfIt()
        {
#if UNITY_EDITOR
            Hold(ThrowingStoneKinds.Brick);
            yield return Frames(30);
            _stone.SetAiming(_body, true);
            yield return Frames(30, aiming: true);

            // Put there as the hand opens (heard before the brick hears it), its face 10 cm short of the brick: however the arm swings, it is through it.
            const float thickness = 0.05f;
            float face = float.NaN;
            _body.GetComponent<BottleThrower>().Driver.Released += () =>
            {
                face = _stone.transform.TransformPoint(StoneShape.For(ThrowingStoneKinds.Brick).Centre).z - 0.1f;
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.position = new Vector3(0.0f, 4.0f, face + thickness * 0.5f);
                wall.transform.localScale = new Vector3(20.0f, 8.0f, thickness);
                _made.Add(wall);
                Physics.SyncTransforms();
            };
            _stone.Throw(_body, _body.transform.position + Vector3.up * 1.7f, Vector3.forward);
            float farthest = float.MinValue;
            for (int i = 0; i < 40; i++)
            {
                yield return Frames(1);
                foreach (ThrownBottle thrown in Object.FindObjectsByType<ThrownBottle>(FindObjectsSortMode.None))
                {
                    farthest = Mathf.Max(farthest, thrown.transform.position.z);
                }
            }
            Assert.Greater(face, 0.2f, "setup: the hand is not out before the body when it lets go");
            Assert.Greater(farthest, float.MinValue, "setup: it never left the hand");
            Assert.Less(farthest, face + thickness, "it began on the far side of the wall and flew on");
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator AnotherPlayersCopyThrowsTheSameOneAndLeavesNothingBehind()
        {
#if UNITY_EDITOR
            _body = Player(new Vector3(0.0f, 0.05f, 0.0f));
            var copy = _body.GetComponent<BottleThrower>();
            Dummy target = Target(new Vector3(0.0f, 1.3f, 5.0f));
            yield return null;
            int brick = System.Array.IndexOf(BottleThrower.Throwables, ThrowingStoneKinds.Brick);
            copy.PlayRemote(new AbilityEvent(BottleThrower.Thrown, new Vector3(0.0f, 2.0f, 0.5f), Vector3.forward, 16.0f, 0.0f, brick));
            ThrownBottle thrown = Object.FindAnyObjectByType<ThrownBottle>();
            Assert.IsNotNull(thrown, "the copy threw nothing");
            Assert.AreEqual(ThrowingStoneKinds.Brick, thrown.LandsAsItem, "the copy threw something else than a brick");
            Assert.IsTrue(thrown.Harmless, "a copy's brick would hurt: the thrower's machine dealt the blow");
            for (int i = 0; i < 80 && thrown != null; i++)
            {
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(thrown == null, "the copy's brick never landed");
            Assert.AreEqual(0, target.Hits, "a copy's brick hurt someone");
            foreach (DroppedItem lying in Object.FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
            {
                Assert.AreNotEqual(ThrowingStoneKinds.Brick, lying.ItemId, "the copy left a brick of its own: two players could each pick one up");
            }
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }
    }
}
