using System.Collections;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// THE PLASTIVORES ON THEIR OWN BODIES (docs/PLASTIVORES.md): the civilized one leaves a player beside him alone and trades a thing
    /// only for a plastic thing; the feral one goes for a player he sees, his plastic knife in his hand; and when a Plastivore's cutlery
    /// snaps, what is left of it is in his list, the whole one is not, and the next of his set is in his hand.
    /// </summary>
    public sealed class PlastivorePlayTests
    {
#if UNITY_EDITOR
        private const float Dt = 1.0f / 60.0f;
        private GameObject _ground, _player, _plastivore;

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            foreach (GameObject made in new[] { _player, _plastivore, _ground })
            {
                if (made != null) Object.Destroy(made);
            }
            foreach (Rigidbody loose in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            {
                if (loose.name.EndsWith("(snapped off)")) Object.Destroy(loose.gameObject);
            }
        }

        private PlayerVitals SetUp(string kind, float apart)
        {
            Time.captureFramerate = 60;
            _ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            _ground.transform.localScale = new Vector3(200.0f, 1.0f, 200.0f);
            _player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            var vitals = _player.GetComponent<PlayerVitals>();
            vitals.InfiniteHealth = true;
            // The game's player has a bag that lists every item's prefab; the bare one has none, and the next of a set is found there.
            Inventory bag = _player.GetComponent<Inventory>() ?? _player.AddComponent<Inventory>();
            bag.ItemPrefabs = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab").GetComponent<Inventory>().ItemPrefabs;
            string path = $"Assets/CityX/Character/Plastivores/{PlastivoreKinds.PrefabNameOf(kind)}.prefab";
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, $"{path} is missing: rebuild the scene");
            _plastivore = Object.Instantiate(prefab, new Vector3(0.0f, 0.05f, apart), Quaternion.LookRotation(Vector3.back));
            _plastivore.GetComponent<SwordsmanBrain>().Seed = 20261209;
            return vitals;
        }

        private static IEnumerator Run(float seconds, PlayerVitals vitals)
        {
            for (float clock = 0.0f; clock < seconds; clock += Dt)
            {
                vitals.TickHitstun(Dt);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator TheCivilizedOneLeavesAPlayerAloneAndTradesOnlyForPlastic()
        {
            PlayerVitals player = SetUp(PlastivoreKinds.Civil, 2.5f);
            var brain = _plastivore.GetComponent<SwordsmanBrain>();
            float health = player.Health;
            yield return Run(4.0f, player);
            Assert.IsNull(brain.Target, "he took a player beside him for an enemy");
            Assert.IsFalse(brain.WeaponDrawn, "his knife is out with nobody to fight");
            Assert.AreEqual(health, player.Health, 0.01f);
            Assert.AreEqual(Species.Plastivore, SpeciesBody.Of(_plastivore), "he is not one by his body");
            SkinnedMeshRenderer skin = BodySurface.Skin(_plastivore.transform);
            Assert.AreNotSame(SpeciesBody.On(_plastivore).Built, skin.sharedMesh, "his skin is a human's");
            Assert.IsTrue(skin.sharedMaterial.IsKeywordEnabled(SpeciesBody.ScalesKeyword), "his bones do not show");

            var talk = _plastivore.GetComponent<NpcTalk>();
            Assert.IsTrue(talk.CanTalk);
            CollectionAssert.Contains(PlastivoreLines.Greetings, talk.Greeting());
            CollectionAssert.Contains(PlastivoreLines.Stories, talk.Story);
            string[] name = talk.Name.Split(' ');
            CollectionAssert.Contains(HoboNames.PlastivoreFirst, name[0], "he is not named from the owner's list");
            CollectionAssert.Contains(HoboNames.PlastivoreLast, name[1]);

            CollectionAssert.Contains(talk.Stock, ItemRegistry.PhizzCan, "he has nothing to trade away");
            int had = talk.Stock.Count;
            Assert.IsFalse(talk.TakeTrade(new[] { ItemRegistry.ButterKnife }, new[] { ItemRegistry.PhizzCan }), "he traded for a butter knife");
            Assert.AreEqual(PlastivoreLines.WantsPlastic, talk.WhyNot(new[] { ItemRegistry.ButterKnife }, new[] { ItemRegistry.PhizzCan }));
            Assert.AreEqual(had, talk.Stock.Count, "a trade he refused changed what he has");
            Assert.IsTrue(talk.TakeTrade(new[] { ItemRegistry.PlasticBottle }, new[] { ItemRegistry.PhizzCan }), "he would not trade for a plastic bottle");
            CollectionAssert.Contains(talk.Stock, ItemRegistry.PlasticBottle);
            Assert.AreEqual(had, talk.Stock.Count);
        }

        /// <summary>
        /// Owner, 2026-12-11, with the lines: "If the dialogue is a question then make it so you can answer yes or no and if you say yes then
        /// it opens up the trade".
        /// </summary>
        [UnityTest]
        public IEnumerator AskedForPlasticThePlayerAnswersYesOrNoAndYesOpensTheTrade()
        {
            SetUp(PlastivoreKinds.Civil, 2.5f);
            yield return null;
            var talk = _plastivore.GetComponent<NpcTalk>();
            NpcTalker talker = _player.GetComponent<NpcTalker>();
            if (talker == null) talker = _player.AddComponent<NpcTalker>();
            int questions = 0;
            foreach (string line in PlastivoreLines.Greetings)
            {
                talker.Talk(talk, line);
                Assert.AreEqual(line, talker.Said);
                if (!PlastivoreLines.IsQuestion(line))
                {
                    CollectionAssert.AreEqual(NpcTalker.Answers, talker.AnswersNow, $"\"{line}\" is no question and is answered yes or no");
                    talker.Close();
                    continue;
                }
                questions++;
                CollectionAssert.AreEqual(NpcTalker.YesOrNo, talker.AnswersNow, $"\"{line}\" is a question and is not answered yes or no");
                Assert.AreEqual(NpcTalker.YesAnswer, talker.Chosen);
                talker.MoveChoice(1);
                talker.MoveChoice(1);
                Assert.AreEqual(NpcTalker.YesAnswer, talker.Chosen, "the choice did not roll round the two answers");
                talker.Answer(NpcTalker.NoAnswer);
                Assert.AreEqual(NpcTalker.Page.Closed, talker.Showing, "no did not end the talk");

                talker.Talk(talk, line);
                talker.Answer(NpcTalker.YesAnswer);
                Assert.AreEqual(NpcTalker.Page.Trading, talker.Showing, "yes did not open the trade");
                talker.BackToTalk();
                talker.Close();
            }
            Assert.AreEqual(3, questions, "the owner's list has three questions in it");
            Assert.AreEqual(8, PlastivoreLines.Greetings.Length);
        }

        [UnityTest]
        public IEnumerator TheFeralOneGoesForAPlayerHeSeesCutleryInHand()
        {
            PlayerVitals player = SetUp(PlastivoreKinds.Feral, 9.0f);
            _player.GetComponent<PlayerInputReader>().enabled = true;   // a player he could take on (PlayerBodies)
            var brain = _plastivore.GetComponent<SwordsmanBrain>();
            float nearest = float.MaxValue;
            for (float clock = 0.0f; clock < 6.0f; clock += Dt)
            {
                player.TickHitstun(Dt);
                yield return null;
                nearest = Mathf.Min(nearest, Vector3.Distance(_plastivore.transform.position, _player.transform.position));
            }
            Assert.IsNotNull(brain.Target, "six seconds with a player in front of him, he has taken nobody on");
            Assert.IsTrue(brain.WeaponDrawn, "his cutlery is not out");
            Assert.IsTrue(ItemRegistry.IsPlastic(brain.BladeItemId), $"he fights with {brain.BladeItemId}");
            SwordWeapon held = _plastivore.GetComponentInChildren<SwordWeapon>();
            Assert.IsTrue(held != null || brain.FightsWithFists, "nothing in his hand, and he is not down to his fists");
            Assert.Less(nearest, 5.0f, "he never came at the player");
        }

        [UnityTest]
        public IEnumerator HisCutlerySnapsAndTheNextOfHisSetIsInHisHand()
        {
            PlayerVitals player = SetUp(PlastivoreKinds.Feral, 30.0f);
            var brain = _plastivore.GetComponent<SwordsmanBrain>();
            var carried = _plastivore.GetComponent<CarriedLoot>();
            yield return Run(0.5f, player);
            SwordWeapon knife = _plastivore.GetComponentInChildren<SwordWeapon>();
            Assert.IsNotNull(knife, "the feral one has no knife in his hand");
            Assert.AreEqual(ItemRegistry.PlasticKnife, knife.ItemId);
            for (int blow = 0; blow < knife.BlowsToSnap; blow++)
            {
                knife.RegisterLandedMeleeHit();
            }
            yield return Run(1.0f, player);

            Assert.IsTrue(knife == null, "his knife did not snap on its third blow");
            Assert.AreEqual(1, carried.Count(ItemRegistry.BrokenPlasticKnife), "what is left of his knife is not in his list");
            Assert.IsFalse(carried.Items.Exists(token => ItemToken.IdOf(token) == ItemRegistry.PlasticKnife), "the whole knife is still in his list");
            Assert.AreEqual(ItemRegistry.PlasticFork, brain.BladeItemId, "he did not take the next of his set");
            SwordWeapon next = _plastivore.GetComponentInChildren<SwordWeapon>();
            Assert.IsNotNull(next, "nothing is in his hand after the knife snapped, with a fork and a spoon in his list");
            Assert.AreEqual(ItemRegistry.PlasticFork, next.ItemId);
        }
#endif
    }
}
