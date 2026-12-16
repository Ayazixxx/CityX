#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.UI;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>A body that eats (docs/SPECIES.md "Eating"), with what it carries in its bag.</summary>
    internal sealed class EatStage
    {
        public const float Frame = 1.0f / 60.0f;

        public readonly GameObject Body;
        public readonly Eater Eater;
        public readonly Inventory Bag;
        public readonly PlayerVitals Vitals;
        public readonly Transform Head, Hand;

        private readonly PlayerLocomotion _locomotion;
        private readonly GameObject _ground;

        public EatStage(Vector3 at, string species, string mouth = Mouths.None, int up = 0)
        {
            _ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _ground.transform.position = at + Vector3.down * 0.55f;
            _ground.transform.localScale = new Vector3(6.0f, 1.0f, 6.0f);
            Body = Object.Instantiate(Load("Player"), at, Quaternion.identity);
            Body.GetComponent<PlayerInputReader>().enabled = false;
            SpeciesBody.Wear(Body, species);
            FaceParts.Wear(Body, DrinkStage.With(mouth, up));
            Bag = Body.GetComponent<Inventory>() ?? Body.AddComponent<Inventory>();
            Bag.ItemPrefabs = Load("NetworkedPlayer").GetComponent<Inventory>().ItemPrefabs;
            if (Body.GetComponent<Drinker>() == null) Body.AddComponent<Drinker>();
            if (Body.GetComponent<QuickDrink>() == null) Body.AddComponent<QuickDrink>();
            Eater = Body.GetComponent<Eater>() ?? Body.AddComponent<Eater>();
            Vitals = Body.GetComponent<PlayerVitals>();
            _locomotion = Body.GetComponent<PlayerLocomotion>();
            Head = BodySurface.Head(Body.transform).transform;
            Hand = Body.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
        }

        private static GameObject Load(string prefab) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Character/{prefab}.prefab");

        public EatenThing Thing => Hand.GetComponentInChildren<EatenThing>();

        /// <summary>How long the thing in the hand is now, to the highest of its points up out of the fist.</summary>
        public float Length => Thing.GetComponentsInChildren<MeshFilter>().SelectMany(f => f.sharedMesh.vertices).Max(v => v.y);

        public void Stand() => _locomotion.Tick(new LocomotionInput(), Frame);

        /// <summary>Stands until <paramref name="seconds"/> into what is being eaten.</summary>
        public IEnumerator Until(float seconds)
        {
            for (int i = 0; i < 400 && Eater.Eating && Eater.Elapsed < seconds; i++)
            {
                Stand();
                yield return null;
            }
        }

        public IEnumerator Wait(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                Stand();
                yield return null;
            }
        }

        public void Destroy()
        {
            Object.Destroy(Body);
            Object.Destroy(_ground);
            foreach (DroppedCan dropped in Object.FindObjectsByType<DroppedCan>(FindObjectsSortMode.None)) Object.Destroy(dropped.gameObject);
        }
    }

    /// <summary>
    /// Plastic eaten by a Plastivore, on the game's own body (docs/SPECIES.md; owner, 2026-12-14 to 16: plastic heals it and nothing else does, double
    /// damage with plastic weapons): what is in the hand goes away for it and comes back, it goes to this face's own mouth and is bitten off there, it
    /// is used up and heals from the first bite, and another player's copy does the same and heals nobody.
    /// </summary>
    public sealed class EaterPlayTests
    {
        private readonly List<EatStage> _stages = new List<EatStage>();

        [SetUp]
        public void SetUp() => Time.captureFramerate = 60;

        [TearDown]
        public void TearDown()
        {
            foreach (EatStage stage in _stages) stage.Destroy();
            _stages.Clear();
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
        }

        private EatStage Stage(string species, string mouth = Mouths.None, int up = 0)
        {
            var stage = new EatStage(new Vector3(8.0f * _stages.Count, 0.05f, 0.0f), species, mouth, up);
            _stages.Add(stage);
            return stage;
        }

        [UnityTest]
        public IEnumerator APlastivoreEatsAForkOutOfTheBagAndHasItsSwordBack()
        {
            EatStage stage = Stage(Species.Plastivore);
            Assert.IsTrue(stage.Bag.EquipItemId(ItemRegistry.CombatSword, stage.Body));
            Assert.IsTrue(stage.Bag.AddItem(ItemRegistry.PlasticFork, 2));
            yield return stage.Wait(30);
            stage.Vitals.TakeDamage(50.0f);
            string slot = stage.Bag.ActiveWeaponSlot;

            Assert.IsTrue(stage.Eater.Eat(ItemRegistry.PlasticFork), "it does not eat");
            Assert.IsNull(stage.Bag.EquippedInstance(slot), "the sword is still in the hand");
            Assert.AreEqual(ItemRegistry.CombatSword, stage.Bag.EquippedItemId(slot), "the sword has left its slot");
            Assert.IsFalse(stage.Eater.Eat(ItemRegistry.PlasticFork), "a second began in the middle of the first");
            yield return stage.Until(Eater.FirstBiteSeconds - 0.05f);
            Assert.IsNotNull(stage.Thing, "nothing is in the hand");
            Assert.AreEqual(2, stage.Bag.CountInStorage(ItemRegistry.PlasticFork), "it is used up before it is bitten");
            Assert.AreEqual(0.0f, stage.Vitals.HealingToCome, "it heals before it is bitten");
            yield return stage.Until(Eater.FirstBiteSeconds + 0.05f);
            Assert.AreEqual(1, stage.Bag.CountInStorage(ItemRegistry.PlasticFork), "bitten, it is still in the bag");
            Edibles.TryGet(ItemRegistry.PlasticFork, out Edible fork);
            Assert.AreEqual(fork.Heal * SpeciesTraits.PlastivoreHealthTimes, stage.Vitals.HealingToCome, 0.5f, "the same share of its smaller health");
            yield return stage.Until(Eater.GoneSeconds + 0.05f);
            Assert.IsNull(stage.Thing, "eaten, it is still in the hand");
            yield return stage.Until(Eater.Seconds + 1.0f);
            yield return stage.Wait(20);
            Assert.IsFalse(stage.Eater.Eating);
            Assert.IsNotNull(stage.Bag.EquippedInstance(slot), "the hand did not get the sword back");
        }

        private static IEnumerable<TestCaseData> Meals()
        {
            for (int i = 0; i < Edibles.Count; i++)
            {
                yield return new TestCaseData(Edibles.At(i).ItemId, Mouths.Slit, 0).Returns(null);
            }
            foreach (int up in new[] { Mouths.Lowest, Mouths.Highest })
            {
                yield return new TestCaseData(ItemRegistry.PlasticFork, Mouths.Slit, up).Returns(null);
                yield return new TestCaseData(ItemRegistry.WaterBottle, Mouths.Slit, up).Returns(null);
            }
            yield return new TestCaseData(ItemRegistry.PlasticSpoon, Mouths.None, 0).Returns(null);
        }

        /// <summary>Every thing there is to eat, at every height of mouth: it is bitten through at the lips, which shut on it, and is shorter for it.</summary>
        [UnityTest, TestCaseSource(nameof(Meals))]
        public IEnumerator ItIsBittenOffAtThisFacesOwnMouthOnEveryScreen(string itemId, string mouth, int up)
        {
            EatStage mine = Stage(Species.Plastivore, mouth, up), copy = Stage(Species.Plastivore, mouth, up);
            mine.Eater.Fired += copy.Eater.PlayRemote;
            Assert.IsTrue(mine.Bag.AddItem(itemId, 1));
            for (int i = 0; i < 30; i++)
            {
                mine.Stand();
                copy.Stand();
                yield return null;
            }
            Assert.IsTrue(mine.Eater.Eat(itemId));
            var said = new System.Text.StringBuilder($"EATEN AT THE MOUTH: {itemId}, {mouth} {up}:");
            float longest = float.MaxValue, opened = 0.0f;
            int bites = 0;
            var atTheMouth = new float[2];
            while (mine.Eater.Eating)
            {
                float before = mine.Eater.Elapsed;
                var missed = new Vector2(Missed(mine, bites + 1), Missed(copy, bites + 1));
                mine.Stand();
                copy.Stand();
                yield return null;
                FaceMouth face = FaceMouth.On(mine.Body);
                if (face != null) opened = Mathf.Max(opened, face.Open);
                foreach (float bite in new[] { Eater.FirstBiteSeconds, Eater.SecondBiteSeconds })
                {
                    if (before < bite && mine.Eater.Elapsed >= bite)
                    {
                        said.Append($" {missed.x * 100.0f:F1} / {missed.y * 100.0f:F1} cm off, {mine.Thing.Length:F2} m long;");
                        atTheMouth[bites++] = Mathf.Max(missed.x, missed.y);
                        float left = mine.Length;
                        Assert.Less(left, longest - 0.02f, "no shorter for the bite");
                        longest = left;
                        if (face != null)
                        {
                            Assert.Greater(opened, 0.9f, "the mouth did not open for it");
                            Assert.Less(face.Open, 0.35f, "the mouth does not shut on it");
                            opened = 0.0f;
                        }
                    }
                }
            }
            Debug.Log(said);
            Assert.AreEqual(2, bites);
            Assert.Less(Mathf.Max(atTheMouth), 0.04f, "it is not bitten through at the lips: " + said);
            Assert.IsFalse(copy.Eater.Eating && copy.Eater.Elapsed < Eater.Seconds - 0.1f, "the copy is behind");
            Assert.Greater(mine.Vitals.HealingToCome + mine.Vitals.Health, 0.0f);
            Assert.AreEqual(0.0f, copy.Vitals.HealingToCome, "another player's copy healed itself");
            Assert.AreEqual(0, mine.Bag.CountInStorage(itemId), "it is still in the bag");
        }

        /// <summary>How far the place where its <paramref name="bite"/>th bite goes through is from the mouth, metres.</summary>
        private static float Missed(EatStage stage, int bite) => stage.Thing == null || bite > 2 ? 0.0f
            : Vector3.Distance(stage.Thing.transform.TransformPoint(EatenThing.Up(stage.Thing.LengthLeft(Eater.ShareLeft(bite)))),
                stage.Head.TransformPoint(FaceMouth.OpeningOn(stage.Body)));

        [UnityTest]
        public IEnumerator NobodyElseEatsPlasticAndAPlastivoreIsHealedByNoSoda()
        {
            foreach (Species.Entry species in Species.All.Where(s => s.Playable))
            {
                bool eats = species.Key == Species.Plastivore;
                EatStage stage = Stage(species.Key);
                Assert.IsTrue(stage.Bag.AddItem(ItemRegistry.PlasticFork, 1));
                yield return stage.Wait(2);
                Assert.AreEqual(eats, stage.Eater.EatsAnything, species.Key);
                Assert.AreEqual(eats, stage.Eater.Eat(ItemRegistry.PlasticFork), species.Key);
                Assert.IsFalse(stage.Eater.Eat(ItemRegistry.PhizzCan), "a tin can is no food");
            }
        }

        [UnityTest]
        public IEnumerator LeftOffBeforeTheFirstBiteNothingIsLostAndAfterItItIsGone()
        {
            EatStage stage = Stage(Species.Plastivore);
            Assert.IsTrue(stage.Bag.AddItem(ItemRegistry.PlasticSpoon, 2));
            yield return stage.Wait(2);
            int left = 0;
            stage.Eater.Fired += e => left += e.Kind == Eater.LeftOff ? 1 : 0;

            Assert.IsTrue(stage.Eater.Eat(ItemRegistry.PlasticSpoon));
            yield return stage.Until(0.4f);
            Assert.IsTrue(stage.Bag.EquipItemId(ItemRegistry.CombatSword, stage.Body));
            yield return stage.Wait(3);
            Assert.IsFalse(stage.Eater.Eating, "it eats on with a sword in the hand");
            Assert.IsNull(stage.Thing);
            Assert.AreEqual(1, left, "other players are not told");
            Assert.AreEqual(2, stage.Bag.CountInStorage(ItemRegistry.PlasticSpoon), "left off, it was lost");

            Assert.IsTrue(stage.Eater.Eat(ItemRegistry.PlasticSpoon));
            yield return stage.Until(Eater.FirstBiteSeconds + 0.1f);
            stage.Vitals.DieFromNetwork(Vector3.zero);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsFalse(stage.Eater.Eating, "the dead eat on");
            Assert.AreEqual(1, stage.Bag.CountInStorage(ItemRegistry.PlasticSpoon));
        }

        /// <summary>Out of the bag: a thing with no slot by a click, a fork (a click takes it in the hand) by E over it; somebody else is told whose food it is.</summary>
        [UnityTest]
        public IEnumerator InTheBagAClickEatsWhatCannotBeHeldAndEEatsAnything()
        {
            string said = null;
            void Heard(string text) => said = text;
            Homes.Said += Heard;
            try
            {
                foreach (bool eats in new[] { true, false })
                {
                    EatStage stage = Stage(eats ? Species.Plastivore : Species.Human);
                    Assert.IsTrue(stage.Bag.AddItem(ItemRegistry.PlasticBottle, 1));
                    Assert.IsTrue(stage.Bag.AddItem(ItemRegistry.PlasticFork, 1));
                    InventoryPanelView bag = Panel(stage);
                    yield return null;

                    bag.Open();
                    Assert.AreEqual(eats, bag.Hint.text.Contains(InventoryPanelView.EatHintText), "the line of keys");
                    bag.StorageButtons[0].onClick.Invoke();
                    Assert.AreEqual(eats, stage.Eater.Eating, "a click on an empty bottle");
                    Assert.AreEqual(!eats, bag.IsOpen, "the bag is in the way of a meal, or shut on nothing");
                    Assert.AreEqual(eats, said == null, "told: " + said);
                    yield return stage.Until(Eater.Seconds + 1.0f);
                    yield return stage.Wait(3);

                    said = null;
                    bag.Open();
                    Assert.AreEqual(eats, bag.EatUnder(bag.StorageButtons[1].transform.position), "E over a fork");
                    Assert.AreEqual(eats, stage.Eater.Eating);
                    Assert.AreEqual(eats, said == null, "told: " + said);
                    said = null;
                    bag.Close();
                    Object.Destroy(bag.gameObject);
                    yield return null;
                }
            }
            finally
            {
                Homes.Said -= Heard;
            }
        }

        /// <summary>A bag of two slots, side by side on the screen.</summary>
        private static InventoryPanelView Panel(EatStage stage)
        {
            var root = new GameObject("Bag", typeof(Canvas));
            root.SetActive(false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var panel = root.AddComponent<InventoryPanelView>();
            panel.Root = new GameObject("Root", typeof(RectTransform));
            panel.Root.transform.SetParent(root.transform, false);
            (panel.Inventory, panel.Player) = (stage.Bag, stage.Body);
            panel.Hint = Child(panel, "Hint", 0.0f).AddComponent<UnityEngine.UI.Text>();
            panel.StorageButtons = new[] { 100.0f, 200.0f }.Select(x => Child(panel, "Slot", x).AddComponent<UnityEngine.UI.Button>()).ToArray();
            panel.StorageLabels = new UnityEngine.UI.Text[2];
            root.SetActive(true);
            return panel;
        }

        private static GameObject Child(InventoryPanelView panel, string name, float x)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(panel.Root.transform, false);
            ((RectTransform)child.transform).sizeDelta = new Vector2(60.0f, 60.0f);
            child.transform.position = new Vector3(x, 100.0f, 0.0f);
            return child;
        }

        /// <summary>The thing in the hand is eaten itself where the bag has no other.</summary>
        [UnityTest]
        public IEnumerator ItsHotbarKeyEatsItAndTheOneInTheHandWhenThereIsNoOther()
        {
            EatStage stage = Stage(Species.Plastivore);
            var quick = stage.Body.GetComponent<QuickDrink>();
            Assert.IsTrue(stage.Bag.AddItem(ItemRegistry.PhizzPlasticBottle, 1));
            Assert.IsTrue(stage.Bag.EquipItemId(ItemRegistry.PlasticKnife, stage.Body));
            string slot = stage.Bag.ActiveWeaponSlot;
            yield return stage.Wait(2);
            Assert.IsTrue(quick.Use(ItemRegistry.PhizzPlasticBottle), "its key does not eat the bottle");
            Assert.IsTrue(stage.Eater.Eating, "it is drunk instead");
            Assert.IsFalse(quick.Use(ItemRegistry.PlasticKnife), "its mouth is full");
            yield return stage.Until(Eater.Seconds + 1.0f);
            yield return stage.Wait(3);
            Assert.AreEqual(0, stage.Bag.CountInStorage(ItemRegistry.PhizzPlasticBottle));
            Assert.AreEqual(0, stage.Bag.CountInStorage(ItemRegistry.PlasticBottle), "the empty bottle was eaten too");
            Assert.IsNotNull(stage.Bag.EquippedInstance(slot), "the knife did not come back");

            Assert.IsTrue(quick.Use(ItemRegistry.PlasticKnife));
            yield return stage.Until(Eater.Seconds + 1.0f);
            yield return stage.Wait(3);
            Assert.IsTrue(string.IsNullOrEmpty(stage.Bag.EquippedItemId(slot)), "eaten, the knife is still in its slot");
        }

        [UnityTest]
        public IEnumerator PlasticHitsTwiceAsHardFromItsHandAndItHasATenthLessHealth()
        {
            EatStage plastivore = Stage(Species.Plastivore), human = Stage(Species.Human);
            yield return null;
            foreach (EatStage stage in new[] { plastivore, human })
            {
                float times = stage == plastivore ? SpeciesTraits.PlastivorePlasticTimes : 1.0f;
                foreach ((string itemId, float damage) in new[]
                {
                    (ItemRegistry.PlasticKnife, KnifeRules.PlasticDamage * times), (ItemRegistry.ButterKnife, KnifeRules.DullDamage),
                })
                {
                    Assert.IsTrue(stage.Bag.EquipItemId(itemId, stage.Body));
                    Assert.AreEqual(damage, stage.Bag.EquippedInstance(stage.Bag.ActiveWeaponSlot).GetComponent<SwordWeapon>().GetMeleeDamage(), 1e-4f, itemId);
                    Assert.IsTrue(stage.Bag.UnequipToSlot(stage.Bag.ActiveWeaponSlot, stage.Body));
                }
                Assert.AreEqual(PlayerVitals.BaseMaxHealth * (stage == plastivore ? SpeciesTraits.PlastivoreHealthTimes : 1.0f), stage.Vitals.MaxHealth, 1e-3f);
                Assert.AreEqual(stage.Vitals.MaxHealth, stage.Vitals.Health, 1e-3f, "it does not start whole");
            }
            plastivore.Vitals.TakeDamage(45.0f);
            float share = plastivore.Vitals.Health / plastivore.Vitals.MaxHealth;
            SpeciesBody.Wear(plastivore.Body, Species.Human);
            Assert.AreEqual(PlayerVitals.BaseMaxHealth, plastivore.Vitals.MaxHealth, 1e-3f);
            Assert.AreEqual(share, plastivore.Vitals.Health / plastivore.Vitals.MaxHealth, 1e-3f, "becoming something else healed or hurt it");
        }
    }
}
#endif
