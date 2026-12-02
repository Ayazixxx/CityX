using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.UI;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A conversation takes nothing from the player (owner, 2026-12-01: "you shouldnt be movement locked that would be bad for pvp ... but when
    /// you walk away the conversation goes away or when you press esc"), with the real keyboard: talking to a hobo or to Old Guy, the body
    /// still moves, the answers are chosen with the arrows and taken with Enter (the chosen one orange), and Escape or walking away ends it.
    /// </summary>
    public sealed class TalkingStaysFreePlayTests : InputTestFixture
    {
        private readonly List<Object> _made = new List<Object>();
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        [TearDown]
        public void TearDownScene()
        {
            foreach (Object made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
        }

        private IEnumerator Tap(KeyControl key)
        {
            Press(key);
            yield return null;
            yield return null;
            Release(key);
            yield return null;
            yield return null;
        }

        private T Made<T>(T thing) where T : Object
        {
            _made.Add(thing);
            return thing;
        }

        private GameObject Ground()
        {
            GameObject ground = Made(GameObject.CreatePrimitive(PrimitiveType.Cube));
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(100.0f, 1.0f, 100.0f);
            return ground;
        }

#if UNITY_EDITOR
        private static GameObject Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
#endif

        [UnityTest]
        public IEnumerator TalkingToAHoboTheBodyMovesOnAndTheAnswersAreChosenWithTheArrowsAndEnter()
        {
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            Ground();
            GameObject hobo = Made(Object.Instantiate(Load("Assets/CityX/Character/Hobos/Hobo_1_Bottle.prefab"), new Vector3(0.0f, 0.05f, 2.5f),
                Quaternion.LookRotation(Vector3.back)));
            hobo.GetComponent<SwordsmanBrain>().enabled = false;
            GameObject player = Made(Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity));
            if (player.GetComponent<Inventory>() == null) player.AddComponent<Inventory>();
            NpcTalker talker = player.GetComponent<NpcTalker>() ?? player.AddComponent<NpcTalker>();
            var view = Made(new GameObject("TalkWindow")).AddComponent<TalkWindowView>();
            var reader = player.GetComponent<PlayerInputReader>();
            for (int i = 0; i < 10; i++) yield return null;

            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(NpcTalker.Page.Talking, talker.Showing, "setup: E did not start a talk");
            Assert.IsTrue(Conversation.IsOpen, "the talk is not the conversation on screen");
            Assert.IsTrue(reader.TakesKeys, "the talk took the keys: the body cannot move while talking");
            Assert.IsTrue(view.Showing, "the talk is not drawn");
            Assert.AreEqual(NpcTalker.Answers.Length, view.Frame.AnswersShown, "the answers are not all shown");
            Assert.AreEqual(SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null, view.Frame.HasPortrait, "the hobo is not shown at the left");

            Vector3 before = player.transform.position;
            Press(_keyboard.sKey);
            for (int i = 0; i < 40; i++) yield return null;
            Release(_keyboard.sKey);
            yield return null;
            Assert.Greater(Vector3.Distance(before, player.transform.position), 0.5f, "the body did not walk while talking");
            Assert.AreEqual(NpcTalker.Page.Talking, talker.Showing, "a step back ended the talk");

            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual(NpcTalker.AskAnswer, talker.Chosen, "the down arrow did not move to the next answer");
            Assert.AreEqual(DialogueFrame.Orange, view.Frame.AnswerColour(NpcTalker.AskAnswer), "the chosen answer is not orange");
            Assert.AreEqual(DialogueFrame.Grey, view.Frame.AnswerColour(NpcTalker.TradeAnswer), "an answer not chosen is not grey");
            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.upArrowKey);
            Assert.AreEqual(NpcTalker.ByeAnswer, talker.Chosen, "up from the top did not roll round to the bottom");
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.downArrowKey);
            Assert.IsFalse(view.Frame.IsSpent(NpcTalker.AskAnswer), "\"Tell me about yourself\" greyed out before it was asked");
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(hobo.GetComponent<NpcTalk>().Story, talker.Said, "Enter did not take \"Tell me about yourself\"");
            Assert.AreEqual(NpcTalker.Page.Talking, talker.Showing);
            // Owner, 2026-12-01: once asked, "that dialogue option becomes greyed out ... it just visually shows you already did".
            yield return null;
            Assert.IsTrue(view.Frame.IsSpent(NpcTalker.AskAnswer), "asked, \"Tell me about yourself\" is not greyed out");
            Assert.AreEqual(DialogueFrame.SpentOrange, view.Frame.AnswerColour(NpcTalker.AskAnswer), "chosen and asked, it is not the paler orange");
            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual(DialogueFrame.SpentGrey, view.Frame.AnswerColour(NpcTalker.AskAnswer), "asked and not chosen, it is not the faded grey");
            Assert.AreEqual(DialogueFrame.Grey, view.Frame.AnswerColour(NpcTalker.TradeAnswer), "an answer not asked is greyed out too");
            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(hobo.GetComponent<NpcTalk>().Story, talker.Said, "greyed out, it can no longer be asked: it should only look spent");

            yield return Tap(_keyboard.escapeKey);
            Assert.AreEqual(NpcTalker.Page.Closed, talker.Showing, "Escape did not end the talk");
            Assert.IsFalse(Conversation.IsOpen);
            for (int i = 0; i < 600 && view.Frame.OnScreen; i++) yield return null;
            Assert.IsFalse(view.Frame.OnScreen, "the talk did not slide away");
            talker.Talk(hobo.GetComponent<NpcTalk>());   // a second talk with him (the body has walked off and turned: E would not reach)
            yield return null;
            Assert.IsTrue(view.Frame.IsSpent(NpcTalker.AskAnswer), "talked to again, he has forgotten he told his story");
            yield return Tap(_keyboard.escapeKey);
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }

        /// <summary>A persona whose story is the threat.</summary>
        private static int ThreateningSeed()
        {
            for (int seed = 1; seed < 100000; seed++)
            {
                if (HoboLines.StoryOf(seed) == HoboLines.Threat) return seed;
            }
            throw new System.InvalidOperationException("no persona tells the threat");
        }

        /// <summary>
        /// Owner, 2026-12-01: "make it so when a hobo says the line "Why do you even care. you fucking idiot loser. IM GONNA KILL YOU!!!!" he after
        /// that when you press next he turns hostile ... and the dialogue window goes away". Ended with Escape instead, he turns all the same.
        /// </summary>
        [UnityTest]
        public IEnumerator AfterHisThreatGoingOnClosesTheTalkAndTheHoboTurnsOnThePlayer([Values(false, true)] bool escape)
        {
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            Ground();
            GameObject hobo = Made(Object.Instantiate(Load("Assets/CityX/Character/Hobos/Hobo_1_Bottle.prefab"), new Vector3(0.0f, 0.05f, 2.5f),
                Quaternion.LookRotation(Vector3.back)));
            hobo.GetComponent<NpcPersona>().Settle(ThreateningSeed());
            var brain = hobo.GetComponent<SwordsmanBrain>();
            GameObject player = Made(Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity));
            if (player.GetComponent<Inventory>() == null) player.AddComponent<Inventory>();
            NpcTalker talker = player.GetComponent<NpcTalker>() ?? player.AddComponent<NpcTalker>();
            var view = Made(new GameObject("TalkWindow")).AddComponent<TalkWindowView>();
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(HoboLines.Threat, hobo.GetComponent<NpcTalk>().Story, "setup: his story is not the threat");

            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(NpcTalker.Page.Talking, talker.Showing, "setup: E did not start a talk");
            Assert.IsNull(brain.Target, "he was hostile before he was asked anything");
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(HoboLines.Threat, talker.Said, "\"Tell me about yourself\" did not get his threat");
            Assert.IsTrue(talker.Threatening);
            Assert.AreEqual(0, view.Frame.AnswersShown, "the answers are still offered after his threat: only going on is");
            Assert.IsNull(brain.Target, "he turned before the player went on");

            yield return Tap(escape ? _keyboard.escapeKey : _keyboard.enterKey);
            Assert.AreEqual(NpcTalker.Page.Closed, talker.Showing, "going on from his threat did not close the talk");
            for (int i = 0; i < 600 && view.Frame.OnScreen; i++) yield return null;
            Assert.IsFalse(view.Frame.OnScreen, "the talk window did not go away");
            Assert.AreSame(player.GetComponent<PlayerVitals>(), brain.Target, "he did not turn on the player he threatened");
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator OldGuysTalkLeavesTheBodyFreeAndEndsOnEscapeOrWhenThePlayerWalksAway()
        {
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            Ground();
            GameObject player = Made(Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity));
            GameObject npcBody = Made(Object.Instantiate(Load("Assets/CityX/Character/OldGuy.prefab"), new Vector3(0.0f, 0.05f, 2.0f),
                Quaternion.LookRotation(Vector3.back)));
            var oldGuy = npcBody.GetComponent<UniqueNpc>();
            var reader = player.GetComponent<PlayerInputReader>();
            for (int i = 0; i < 20 && !oldGuy.HasNearbyPlayer; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(oldGuy.HasNearbyPlayer, "setup: the player is not by him");
            yield return null;   // (a key pressed straight after a physics step has no keyboard state to go into)

            yield return Tap(_keyboard.eKey);
            Assert.IsTrue(oldGuy.IsTalking, "E did not start his talk");
            Assert.IsTrue(reader.enabled && reader.TakesKeys, "his talk took the keys: the body cannot move while talking");
            DialogueBox box = npcBody.GetComponentInChildren<DialogueBox>();
            Assert.IsNotNull(box.Frame, "his dialogue box has no frame to draw in");
            for (int i = 0; i < 600 && box.Frame.SpeakerPresence < 1.0f; i++) yield return null;
            Assert.AreEqual(1.0f, box.Frame.BoxPresence, 1e-3f, "the text box did not slide all the way in");
            Assert.AreEqual(1.0f, box.Frame.SpeakerPresence, 1e-3f, "he did not rise all the way in");
            Assert.AreEqual(SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null, box.Frame.HasPortrait, "he is not shown at the left");

            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(oldGuy.IsTalking, "Escape did not end his talk");

            yield return Tap(_keyboard.eKey);
            Assert.IsTrue(oldGuy.IsTalking, "E did not start his talk again");
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = new Vector3(0.0f, 0.05f, 2.0f - UniqueNpc.LeaveRange * 0.6f);
            controller.enabled = true;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsTrue(oldGuy.IsTalking, "a few steps away ended his talk: there is no room to move in it");
            controller.enabled = false;
            player.transform.position = new Vector3(0.0f, 0.05f, 2.0f - UniqueNpc.LeaveRange * 1.6f);
            controller.enabled = true;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsFalse(oldGuy.IsTalking, "walking away did not end his talk");
            Assert.IsFalse(Conversation.IsOpen);
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }
    }
}
