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
    /// Trouble in the street, on the real bodies (docs/HOBO.md; owner, 2026-12-02): a gunshot sends a hobo running but not a bold one, who turns on whoever
    /// shoots another; shot, most run; another attacked beside them, they watch or join in; hostile or running he cannot be talked to, on another
    /// machine's copy either.
    /// </summary>
    public sealed class HoboStreetPlayTests
    {
        private readonly List<Object> _made = new List<Object>();
        private GameObject _player;

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            foreach (Object made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
        }

#if UNITY_EDITOR
        private static GameObject Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);

        private void SetUpStreet()
        {
            Time.captureFramerate = 60;
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(200.0f, 1.0f, 200.0f);
            _made.Add(ground);
            _player = Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            _player.GetComponent<PlayerVitals>().InfiniteHealth = true;
            _made.Add(_player);
        }

        private SwordsmanBrain Hobo(Vector3 at, System.Predicate<int> nature)
        {
            GameObject hobo = Object.Instantiate(Load("Assets/CityX/Character/Hobos/Hobo_1_Machete.prefab"), at, Quaternion.LookRotation(Vector3.back));
            _made.Add(hobo);
            var brain = hobo.GetComponent<SwordsmanBrain>();
            brain.Seed = 7;
            brain.CalmArmedShare = 0.0f;
            int seed = 0;
            while (!nature(seed)) seed++;
            hobo.GetComponent<NpcPersona>().Settle(seed);
            return brain;
        }

        private static bool Timid(int seed) => !HoboNerves.FightsWhenShot(seed);

        private void Hit(SwordsmanBrain hobo, DamageKind kind) =>
            DamageContext.Strike(hobo.GetComponent<PlayerVitals>(), 3.0f, _player.transform.position, 0.0f, kind, 0.0f, null, _player);

        private static IEnumerator Seconds(float seconds)
        {
            for (float t = 0.0f; t < seconds; t += 1.0f / 60.0f) yield return null;
        }

        [UnityTest]
        public IEnumerator AGunshotSendsHimRunningButNotABoldOne()
        {
            SetUpStreet();
            SwordsmanBrain timid = Hobo(new Vector3(-3.0f, 0.05f, 10.0f), Timid), bold = Hobo(new Vector3(6.0f, 0.05f, 10.0f), HoboNerves.IsBold);
            yield return null;
            float before = Vector3.Distance(timid.transform.position, _player.transform.position);
            StreetNews.TellShot(_player.transform.position, _player);
            yield return Seconds(4.0f);
            Assert.IsTrue(timid.IsFleeing);
            Assert.Greater(Vector3.Distance(timid.transform.position, _player.transform.position), before + 8.0f, "he did not run from the shot");
            Assert.IsFalse(timid.WeaponDrawn, "he runs with his weapon out");
            Assert.IsFalse(timid.GetComponent<NpcTalk>().CanTalk, "he can be talked to as he runs");
            Assert.IsFalse(bold.IsFleeing, "the bold one runs too");
            Assert.IsNull(bold.Target, "a shot alone turned the bold one hostile");
            yield return Seconds(HoboNerves.RunSecondsMax);
            Assert.IsTrue(timid.GetComponent<NpcTalk>().CanTalk, "calm again, he cannot be talked to");
        }

        /// <summary>The one who hit him dead, he goes for nobody: a friend standing by did nothing.</summary>
        [UnityTest]
        public IEnumerator WithTheOneWhoHitHimDeadHeLeavesTheirFriendAlone()
        {
            SetUpStreet();
            SwordsmanBrain hobo = Hobo(new Vector3(0.0f, 0.05f, 6.0f), Timid);
            GameObject friend = Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 16.0f), Quaternion.identity);
            _made.Add(friend);
            var striker = _player.GetComponent<PlayerVitals>();
            yield return null;
            Hit(hobo, DamageKind.Physical);
            yield return Seconds(0.5f);
            Assert.AreSame(striker, hobo.Target, "setup: he did not turn on the one who hit him");

            striker.InfiniteHealth = false;
            striker.TakeDamage(100000.0f);
            yield return Seconds(2.5f);
            Assert.IsNull(hobo.Target, "he went on to the friend, who never touched him");

            DamageContext.Strike(hobo.GetComponent<PlayerVitals>(), 3.0f, friend.transform.position, 0.0f, DamageKind.Physical, 0.0f, null, friend);
            yield return Seconds(0.5f);
            Assert.AreSame(friend.GetComponent<PlayerVitals>(), hobo.Target, "hit by the friend, he does not fight back");
        }

        [UnityTest]
        public IEnumerator ShotHeRunsAndABoldOneTurnsOnTheShooter()
        {
            SetUpStreet();
            SwordsmanBrain shot = Hobo(new Vector3(-3.0f, 0.05f, 10.0f), Timid), bold = Hobo(new Vector3(6.0f, 0.05f, 10.0f), HoboNerves.IsBold);
            yield return null;
            Hit(shot, DamageKind.Bullet);
            yield return Seconds(1.0f);
            Assert.IsTrue(shot.IsFleeing, "shot, he does not run");
            Assert.IsNull(shot.Target);
            Assert.AreSame(_player.GetComponent<PlayerVitals>(), bold.Target, "the bold one lets another hobo be shot");
            Assert.IsFalse(bold.GetComponent<NpcTalk>().CanTalk, "a hostile hobo can be talked to");
        }

        [UnityTest]
        public IEnumerator OneWhoFightsWhenShotDoes()
        {
            SetUpStreet();
            SwordsmanBrain shot = Hobo(new Vector3(0.0f, 0.05f, 10.0f), HoboNerves.FightsWhenShot);
            yield return null;
            Hit(shot, DamageKind.Bullet);
            yield return Seconds(0.5f);
            Assert.IsFalse(shot.IsFleeing);
            Assert.AreSame(_player.GetComponent<PlayerVitals>(), shot.Target);
        }

        [UnityTest]
        public IEnumerator AHoboAttackedIsWatchedAndNowAndThenHelped()
        {
            SetUpStreet();
            SwordsmanBrain struck = Hobo(new Vector3(0.0f, 0.05f, 3.0f), Timid);
            var near = new List<SwordsmanBrain>();
            for (int i = 0; i < 12; i++) near.Add(Hobo(new Vector3(-11.0f + i * 2.0f, 0.05f, 13.0f), Timid));
            yield return null;
            Random.State dice = Random.state;
            Random.InitState(20261202);
            Hit(struck, DamageKind.Physical);
            Random.state = dice;
            yield return Seconds(1.5f);
            Assert.AreSame(_player.GetComponent<PlayerVitals>(), struck.Target, "struck, he does not fight");
            int watch = 0, join = 0;
            foreach (SwordsmanBrain hobo in near)
            {
                if (hobo.Target != null)
                {
                    join++;
                    continue;
                }
                Assert.IsTrue(hobo.IsWatching, "he neither watches nor joins in");
                watch++;
                Vector3 toFight = struck.transform.position - hobo.transform.position;
                Assert.Less(Vector3.Angle(new Vector3(toFight.x, 0.0f, toFight.z), hobo.transform.forward), 35.0f, "he is not looking at the fight");
            }
            Assert.Greater(watch, join, "most of them should only watch");
            Assert.Greater(join, 0, "nobody ever helps");
        }

        [UnityTest]
        public IEnumerator ACopyOnAnotherMachineCannotBeTalkedToEither()
        {
            SetUpStreet();
            SwordsmanBrain hobo = Hobo(new Vector3(0.0f, 0.05f, 8.0f), Timid);
            GameObject copy = Object.Instantiate(Load("Assets/CityX/Character/Hobos/Hobo_1_Machete.prefab"), new Vector3(20.0f, 0.05f, 8.0f), Quaternion.identity);
            _made.Add(copy);
            copy.GetComponent<SwordsmanBrain>().enabled = false;
            var copyDriver = copy.GetComponent<PlayerAnimationDriver>();
            hobo.GetComponent<PlayerAnimationDriver>().TimedStatePlayed += (state, speed, start) =>
            {
                if (state == PlayerAnimationDriver.TalkOverName || state == PlayerAnimationDriver.TalkAgainName) copyDriver.PlayRemoteState(state, speed, start);
            };
            yield return null;
            Assert.IsTrue(copy.GetComponent<NpcTalk>().CanTalk);
            Hit(hobo, DamageKind.Physical);
            yield return Seconds(0.3f);
            Assert.IsFalse(copy.GetComponent<NpcTalk>().CanTalk, "another player can open a talk with a hostile hobo");
        }

        /// <summary>
        /// Every item there is, dropped from the bag, lies in front of the player to be seen, is gone from the bag, and is picked up again (owner, 2026-12-02).
        /// </summary>
        [UnityTest]
        public IEnumerator EveryItemDroppedFromTheBagLiesOnTheGroundToBePickedUp()
        {
            SetUpStreet();
            var inventory = _player.GetComponent<Inventory>();
            if (inventory == null) inventory = _player.AddComponent<Inventory>();
            inventory.ItemPrefabs = Load("Assets/CityX/Character/NetworkedPlayer.prefab").GetComponent<Inventory>().ItemPrefabs;
            Assert.Greater(inventory.ItemPrefabs.Length, 50, "setup");
            var wrong = new List<string>();
            foreach (Inventory.ItemPrefabEntry entry in inventory.ItemPrefabs)
            {
                if (entry.Prefab == null) continue;
                for (int slot = 0; slot < inventory.Storage.Length; slot++) inventory.Storage[slot] = default;
                Assert.IsTrue(inventory.AddItem(entry.ItemId, 1), entry.ItemId);
                if (!inventory.DropOne(0, null, _player) || !inventory.Storage[0].IsEmpty)
                {
                    wrong.Add(entry.ItemId + " is not dropped");
                    continue;
                }
                yield return Seconds(0.8f);
                DroppedItem lying = null;
                foreach (DroppedItem item in DroppedItems.Shared.Shown)
                {
                    if (item != null && item.ItemId == entry.ItemId) lying = item;
                }
                if (lying == null)
                {
                    wrong.Add(entry.ItemId + " is nowhere");
                    continue;
                }
                Bounds seen = default;
                bool any = false;
                foreach (Renderer renderer in lying.GetComponentsInChildren<Renderer>())
                {
                    if (!renderer.enabled || renderer is ParticleSystemRenderer) continue;
                    if (any) seen.Encapsulate(renderer.bounds);
                    else seen = renderer.bounds;
                    any = true;
                }
                Vector3 away = any ? seen.center - _player.transform.position : Vector3.zero;
                if (!any) wrong.Add(entry.ItemId + " cannot be seen");
                else if (away.magnitude > 5.0f || seen.center.y < -0.3f || (seen.size.magnitude > 6.0f && entry.ItemId != ItemRegistry.Chain))   // (the chain is drawn within a wide box of its own: ChainBuilder)
                {
                    wrong.Add($"{entry.ItemId} is shown {seen.size} big at {away}");
                }
                if (!DroppedItems.Shared.Take(lying.Id, inventory)) wrong.Add(entry.ItemId + " cannot be picked up again");
                if (EquipSlotOf(entry.ItemId) is string worn && inventory.EquippedItemId(worn) == entry.ItemId) inventory.UnequipToSlot(worn, _player);
                yield return null;
            }
            for (int slot = 0; slot < inventory.Storage.Length; slot++) inventory.Storage[slot] = default;
            Assert.IsFalse(inventory.DropOne(0, null, _player), "an empty slot dropped something");
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        private static string EquipSlotOf(string itemId) =>
            ItemRegistry.TryGet(itemId, out ItemDefinition item) && !string.IsNullOrEmpty(item.EquipSlot) ? item.EquipSlot : null;
#endif
    }
}
