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
    /// Talking to a hobo and trading with him, offline (docs/HOBO_TALK.md; owner, 2026-11-27): E on him and he greets the player with one of the
    /// owner's greetings; asked about himself he tells his story, the same one to a second player and every time; a trade from the player's bag for
    /// one of his bottles always goes through, the bottle into the bag and the brick onto him (found on his body if he falls).
    /// </summary>
    public sealed class HoboTalkPlayTests
    {
        private readonly List<Object> _made = new List<Object>();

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
        private GameObject Make(string path, Vector3 at, Quaternion facing)
        {
            GameObject made = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path), at, facing);
            Assert.IsNotNull(made, $"no {path} -- rebuild the massing scene");
            _made.Add(made);
            return made;
        }

        private GameObject Player(Vector3 at)
        {
            GameObject player = Make("Assets/CityX/Character/Player.prefab", at, Quaternion.identity);
            if (player.GetComponent<Inventory>() == null) player.AddComponent<Inventory>();   // (the scene builder gives the player its bag)
            return player.GetComponent<NpcTalker>() != null ? player : player.AddComponent<NpcTalker>().gameObject;
        }
#endif

        [UnityTest]
        public IEnumerator HeGreetsTellsEveryoneTheSameStoryAndAlwaysTakesATrade()
        {
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(100.0f, 1.0f, 100.0f);
            _made.Add(ground);
            GameObject hobo = Make("Assets/CityX/Character/Hobos/Hobo_1_Bottle.prefab", new Vector3(0.0f, 0.05f, 2.5f), Quaternion.LookRotation(Vector3.back));
            hobo.GetComponent<SwordsmanBrain>().enabled = false;
            hobo.GetComponent<NpcPersona>().Settle(4242);
            GameObject one = Player(new Vector3(0.0f, 0.05f, 0.0f));
            GameObject two = Player(new Vector3(1.0f, 0.05f, 0.0f));
            one.GetComponent<PlayerInputReader>().enabled = false;
            two.GetComponent<PlayerInputReader>().enabled = false;
            yield return null;
            yield return null;

            var npc = hobo.GetComponent<NpcTalk>();
            NpcTalker first = one.GetComponent<NpcTalker>(), second = two.GetComponent<NpcTalker>();
            Assert.AreSame(npc, first.InReach(out _), "the hobo right in front of the player cannot be talked to");
            first.Talk(npc);
            Assert.AreEqual(NpcTalker.Page.Talking, first.Showing);
            Assert.Contains(first.Said, HoboLines.Greetings, "he did not greet the player with one of the owner's greetings");
            first.AskAboutHim();
            Assert.AreEqual(HoboLines.StoryOf(4242), first.Said);
            second.Talk(npc);
            second.AskAboutHim();
            Assert.AreEqual(first.Said, second.Said, "he told the second player a different story");
            first.AskAboutHim();
            Assert.AreEqual(second.Said, first.Said, "asked again, he told another story");
            second.Close();

            var bag = one.GetComponent<Inventory>();
            Assert.IsTrue(bag.AddItem(ThrowingStoneKinds.Brick, 1));
            var carried = hobo.GetComponent<CarriedLoot>();
            int bottles = carried.Count(GlassBottleKinds.Classic);
            Assert.Greater(bottles, 0, "setup: he carries no bottle");
            first.StartTrade();
            Assert.AreEqual(NpcTalker.Page.Trading, first.Showing);
            Assert.IsTrue(first.PutMine(first.Mine.IndexOf(ThrowingStoneKinds.Brick)));
            Assert.IsTrue(first.PutHis(new List<string>(first.His).IndexOf(GlassBottleKinds.Classic)));
            first.MakeOffer();
            Assert.IsFalse(first.Waiting, "offline, the trade should be made at once");
            Assert.AreEqual("Trade accepted", first.Outcome);
            Assert.IsTrue(bag.HasItem(GlassBottleKinds.Classic), "the bottle did not go into the bag");
            Assert.IsFalse(bag.HasItem(ThrowingStoneKinds.Brick), "the brick stayed in the bag");
            Assert.AreEqual(1, carried.Count(ThrowingStoneKinds.Brick), "he does not carry the brick");
            Assert.AreEqual(bottles - 1, carried.Count(GlassBottleKinds.Classic));
            first.Close();
            Assert.AreEqual(NpcTalker.Page.Closed, first.Showing);

            hobo.GetComponent<PlayerVitals>().TakeDamage(10000.0f);
            yield return null;
            CollectionAssert.Contains(hobo.GetComponent<CorpseLoot>().Container.Items, ThrowingStoneKinds.Brick, "the brick he was given is not on his body");
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }
    }
}
