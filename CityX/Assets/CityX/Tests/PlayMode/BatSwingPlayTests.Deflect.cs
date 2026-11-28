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
    /// A BAT HITS THROWN THINGS (owner, 2026-11-27: "make it so baseball bat deflects projectiles like bricks and rocks, not glass bottles those just
    /// shatter ... blocking just blocks it maybe bounces it back a little but swinging actually deflects it back like a baseball hit"): a brick met by
    /// a swing flies back the way the batter faces, faster, as the batter's own throw; a bottle bursts on the bat; another machine takes the struck
    /// throw out of the air when told; and a guard held up stops a brick, which drops off with a little bounce.
    /// </summary>
    public sealed partial class BatSwingPlayTests
    {
#if UNITY_EDITOR
        private static GameObject ThrownPrefab(string itemId) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            ThrowingStoneKinds.IsStone(itemId) ? ThrowingStoneKinds.ThrownPrefabPath(itemId) : GlassBottleKinds.ThrownPrefabPath(itemId));

        /// <summary>The batter able to throw what it strikes back (on the game's player from the start: PlayerAbilityWiring).</summary>
        private void GiveTheBatterAThrower()
        {
            var thrower = _body.GetComponent<BottleThrower>() ?? _body.AddComponent<BottleThrower>();
            var thrown = new GameObject[BottleThrower.Throwables.Length];
            for (int i = 0; i < thrown.Length; i++)
            {
                string id = BottleThrower.Throwables[i];
                thrown[i] = ThrowingStoneKinds.IsStone(id) || GlassBottleKinds.IsBottle(id) ? ThrownPrefab(id) : null;
            }
            thrower.ThrownPrefabs = thrown;
            // (The scene's player lists every item's prefab, the brick's too: a dropped one is shown from that list.)
            var inventory = _body.GetComponent<Inventory>() ?? _body.AddComponent<Inventory>();
            var prefabs = new System.Collections.Generic.List<Inventory.ItemPrefabEntry>(inventory.ItemPrefabs ?? new Inventory.ItemPrefabEntry[0])
            {
                new Inventory.ItemPrefabEntry
                {
                    ItemId = ThrowingStoneKinds.Brick, Prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(ThrowingStoneKinds.PrefabPath(ThrowingStoneKinds.Brick)),
                },
            };
            inventory.ItemPrefabs = prefabs.ToArray();
        }

        /// <summary>Swings, and once the blow is live puts <paramref name="itemId"/> in the air in the bat's way, coming at the batter.</summary>
        private IEnumerator SwingIntoAThrown(string itemId, GameObject throwerBody, System.Action<ThrownBottle> thrown)
        {
            var combat = _body.GetComponent<SoulsSwordCombat>();
            combat.RequestLight(0.0f);
            for (int i = 0; i < 60 && combat.Phase != SoulsPhase.Active; i++)
            {
                yield return Frame(Standing);
            }
            Assert.AreEqual(SoulsPhase.Active, combat.Phase, "the swing never came live");
            Vector3 middle = Vector3.Lerp(_bat.BladeBaseWorld, _bat.BladeTipWorld, 0.8f) + _body.transform.forward * 0.1f;
            thrown(ThrownBottle.Spawn(ThrownPrefab(itemId), middle, Quaternion.identity, -_body.transform.forward * 12.0f, 0, null, 0.0f, throwerBody, false));
            yield return Frame(Standing);
            yield return Frame(Standing);
        }
#endif

        [UnityTest]
        public IEnumerator ASwungBatSendsABrickBackTheWayTheBatterFacesAsTheBattersOwnThrow()
        {
#if UNITY_EDITOR
            MakeBody(false);
            GiveTheBatterAThrower();
            var throwerBody = new GameObject("Thrower");
            throwerBody.transform.position = new Vector3(0.0f, 0.0f, 10.0f);
            _made.Add(throwerBody);
            for (int i = 0; i < 20; i++) yield return Frame(Standing);
            ThrownBottle brick = null;
            yield return SwingIntoAThrown(ThrowingStoneKinds.Brick, throwerBody, made => brick = made);
            Assert.AreEqual(1, _body.GetComponent<BatDeflector>().Struck, "the swing went through the brick without striking it");
            Assert.IsTrue(brick == null, "the brick that was coming is still in the air");
            ThrownBottle back = BottleThrower.InTheAirNear(_body, _bat.BladeTipWorld, 4.0f);
            Assert.IsNotNull(back, "nothing flew back: the brick is not the batter's throw now");
            Assert.AreEqual(ThrowingStoneKinds.Brick, back.LandsAsItem);
            Assert.IsFalse(back.Harmless, "the brick sent back hurts no one");
            Assert.Greater(Vector3.Dot(back.Velocity, _body.transform.forward), BatDeflector.LeastSpeed * 0.8f, "it does not go back the way the batter faces, hard");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator ABottleMetByTheBatBurstsOnIt()
        {
#if UNITY_EDITOR
            MakeBody(false);
            GiveTheBatterAThrower();
            for (int i = 0; i < 20; i++) yield return Frame(Standing);
            ThrownBottle bottle = null;
            yield return SwingIntoAThrown(GlassBottleKinds.Beer, null, made => bottle = made);
            Assert.AreEqual(1, _body.GetComponent<BatDeflector>().Struck);
            Assert.IsTrue(bottle == null, "the bottle is still in the air");
            Assert.IsNull(BottleThrower.InTheAirNear(_body, _bat.BladeTipWorld, 6.0f), "the bottle was sent back: glass bursts on a bat");
            BottleShatter pieces = Object.FindAnyObjectByType<BottleShatter>();
            Assert.IsNotNull(pieces, "it did not burst");
            _made.Add(pieces.gameObject);
#else
            yield break;
#endif
        }

        /// <summary>Told a bat struck a throw out of the air, a machine takes its own of that throw away there (it does not land it as well).</summary>
        [UnityTest]
        public IEnumerator AnotherMachineTakesTheStruckThrowOutOfTheAir()
        {
#if UNITY_EDITOR
            MakeBody(true);
            var copy = _body.GetComponent<BottleThrower>() ?? _body.AddComponent<BottleThrower>();
            var throwerBody = new GameObject("Thrower");
            _made.Add(throwerBody);
            ThrownBottle flying = ThrownBottle.Spawn(ThrownPrefab(ThrowingStoneKinds.Rock), new Vector3(0.0f, 3.0f, 5.0f), Quaternion.identity,
                Vector3.back * 10.0f, 0, null, 0.0f, null, true);
            ThrownBottle elsewhere = ThrownBottle.Spawn(ThrownPrefab(ThrowingStoneKinds.Rock), new Vector3(30.0f, 3.0f, 5.0f), Quaternion.identity,
                Vector3.back * 10.0f, 0, null, 0.0f, null, true);
            _made.Add(elsewhere.gameObject);
            yield return null;
            // (Offline a body has no session id, -1, and is found as no one: the throws with no thrower stand in for the thrower's here.)
            copy.PlayRemote(new AbilityEvent(BottleThrower.StruckOutOfTheAir, flying.transform.position, Vector3.zero, 0.0f, 0.0f, -1));
            yield return null;
            Assert.IsTrue(flying == null, "the struck rock is still in the air on this machine");
            Assert.IsTrue(elsewhere != null, "a rock far from where the bat struck was taken too");
#else
            yield break;
#endif
        }

        /// <summary>A guard held up stops a brick: no harm, and the brick drops by the batter with a little bounce.</summary>
        [UnityTest]
        public IEnumerator AGuardHeldUpStopsABrickWhichDropsOffIt()
        {
#if UNITY_EDITOR
            MakeBody(false);
            GiveTheBatterAThrower();
            var vitals = _body.GetComponent<PlayerVitals>();
            var combat = _body.GetComponent<SoulsSwordCombat>();
            var throwerBody = new GameObject("Thrower");
            throwerBody.transform.position = new Vector3(0.0f, 0.0f, 8.0f);
            _made.Add(throwerBody);
            for (int i = 0; i < 20; i++) yield return Frame(Standing);
            combat.SetBlockHeld(true);
            for (int i = 0; i < 20; i++) yield return Frame(Standing);
            float before = vitals.Health;
            ThrownBottle.Spawn(ThrownPrefab(ThrowingStoneKinds.Brick), _body.transform.position + new Vector3(0.0f, 1.8f, 4.0f), Quaternion.identity,
                Vector3.back * 12.0f, 0, null, 0.0f, throwerBody, false);
            for (int i = 0; i < 60; i++)
            {
                combat.SetBlockHeld(true);
                yield return Frame(Standing);
            }
            // (A guard lets a little of any blocked blow through, a fifth: the brick's 12 hurt 2.5. Unguarded it hurts all 12.)
            Assert.Greater(vitals.Health, before - 0.3f * StoneShape.For(ThrowingStoneKinds.Brick).ThrowDamage, "the guard did not stop the brick");
            Assert.AreEqual(0, _body.GetComponent<BatDeflector>().Struck, "a guard held up swung at the brick");
            bool dropped = false;
            foreach (DroppedItem lying in Object.FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
            {
                if (lying.ItemId == ThrowingStoneKinds.Brick && Vector3.Distance(lying.transform.position, _body.transform.position) < 4.0f)
                {
                    dropped = true;
                    _made.Add(lying.gameObject);
                }
            }
            Assert.IsTrue(dropped, "the brick did not drop off the guard to lie by the batter");
#else
            yield break;
#endif
        }
    }
}
