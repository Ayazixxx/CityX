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
    /// Every menu closes with Escape and with the key that opened it, with the real keyboard (owner, 2026-11-28: "it should all be esc and the
    /// button that opens them"): the bag (I), the big map (M), a talk (E), a C-menu page (C); Tab no longer closes a talk; and the press that
    /// closed one opens nothing else in that frame (the C menu, the talk again).
    /// </summary>
    public sealed class MenuClosingKeysPlayTests : InputTestFixture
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

        private GameObject Made(GameObject go)
        {
            _made.Add(go);
            return go;
        }

        private PlayerInputReader BareBody(out ThirdPersonCamera camera)
        {
            GameObject body = Made(new GameObject("Player"));
            body.AddComponent<CharacterController>();
            body.AddComponent<PlayerLocomotion>();
            var reader = body.AddComponent<PlayerInputReader>();
            camera = Made(new GameObject("Camera")).AddComponent<ThirdPersonCamera>();
            camera.Target = body.transform;
            return reader;
        }

        private static GameObject HiddenRoot(GameObject under)
        {
            var root = new GameObject("Root");
            root.transform.SetParent(under.transform, false);
            root.SetActive(false);
            return root;
        }

        private InventoryPanelView Bag(PlayerInputReader reader, ThirdPersonCamera camera)
        {
            var inventory = reader.gameObject.AddComponent<Inventory>();
            inventory.Storage = new Inventory.StorageSlot[Inventory.StorageSlotCount];
            GameObject panelObject = Made(new GameObject("InventoryPanel"));
            panelObject.SetActive(false);
            var panel = panelObject.AddComponent<InventoryPanelView>();
            panel.Root = HiddenRoot(panelObject);
            panel.InputReader = reader;
            panel.OrbitCamera = camera;
            panel.Inventory = inventory;
            panel.Player = reader.gameObject;
            panelObject.SetActive(true);
            return panel;
        }

        private PlaceholderPanelView Page(PlayerInputReader reader, ThirdPersonCamera camera)
        {
            GameObject pageObject = Made(new GameObject("Page"));
            var page = pageObject.AddComponent<PlaceholderPanelView>();
            page.Root = HiddenRoot(pageObject);
            page.InputReader = reader;
            page.OrbitCamera = camera;
            return page;
        }

        [UnityTest]
        public IEnumerator TheBagClosesWithEscapeAsWellAsI()
        {
            PlayerInputReader reader = BareBody(out ThirdPersonCamera camera);
            InventoryPanelView panel = Bag(reader, camera);
            yield return null;

            yield return Tap(_keyboard.iKey);
            Assert.IsTrue(panel.IsOpen, "setup: I did not open the bag");
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(panel.IsOpen, "Escape did not close the bag");
            yield return Tap(_keyboard.iKey);
            Assert.IsTrue(panel.IsOpen, "I no longer opens the bag");
            yield return Tap(_keyboard.iKey);
            Assert.IsFalse(panel.IsOpen, "I no longer closes the bag");
        }

        /// <summary>I pressed on another page (the stats) opened the bag over it, and the pointer was captured when the first of the two closed.</summary>
        [UnityTest]
        public IEnumerator IDoesNotOpenTheBagOverAnotherPage()
        {
            PlayerInputReader reader = BareBody(out ThirdPersonCamera camera);
            InventoryPanelView bag = Bag(reader, camera);
            PlaceholderPanelView page = Page(reader, camera);
            yield return null;

            page.Show("Quests", "Nothing here yet.");
            yield return Tap(_keyboard.iKey);
            Assert.IsFalse(bag.IsOpen, "I opened the bag over the page");
            Assert.IsTrue(page.IsOpen);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(page.IsOpen, "setup: the page did not close");
            yield return Tap(_keyboard.iKey);
            Assert.IsTrue(bag.IsOpen, "with the page closed, I does not open the bag");
        }

        /// <summary>The chat and the map opened over a page (the loot window, the skill menu), which then read what was typed as its own keys.</summary>
        [UnityTest]
        public IEnumerator EnterAndMOpenNothingOverAnotherPage()
        {
            PlayerInputReader reader = BareBody(out ThirdPersonCamera camera);
            PlaceholderPanelView page = Page(reader, camera);
            PlayerChat chat = Chat(reader, camera);
            GameObject mapObject = Made(new GameObject("MapPanel"));
            var map = mapObject.AddComponent<MapPanelView>();
            map.Root = HiddenRoot(mapObject);
            map.InputReader = reader;
            yield return null;

            page.Show("Quests", "Nothing here yet.");
            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(chat.IsOpen, "Enter opened the chat over the page");
            yield return Tap(_keyboard.mKey);
            Assert.IsFalse(map.IsOpen, "M opened the map over the page");
            page.Close();
            yield return null;
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(chat.IsOpen, "with the page closed, Enter does not open the chat");
            chat.Close();
        }

        /// <summary>The Enter that finishes a page (a graffiti's Done) gives the keys back in that frame, and is not the chat's.</summary>
        [UnityTest]
        public IEnumerator TheEnterThatFinishesAPageDoesNotOpenTheChat()
        {
            PlayerInputReader reader = BareBody(out ThirdPersonCamera camera);
            PlayerChat chat = Chat(reader, camera);
            var page = Made(new GameObject("Drawing")).AddComponent<DoneOnEnter>();
            page.Reader = reader;
            reader.Hold(page);
            yield return null;

            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(reader.IsHeld, "setup: Enter did not finish the page");
            Assert.IsFalse(chat.IsOpen, "the Enter that finished the page opened the chat");
        }

        /// <summary>A page finished with Enter, which reads the press before the chat does.</summary>
        [DefaultExecutionOrder(-50)]
        private sealed class DoneOnEnter : MonoBehaviour
        {
            public PlayerInputReader Reader;

            private void Update()
            {
                if (GameControls.Now.Confirm.Pressed) Reader.Release(this);
            }
        }

        private PlayerChat Chat(PlayerInputReader reader, ThirdPersonCamera camera)
        {
            GameObject chatObject = Made(new GameObject("Chat"));
            var chat = chatObject.AddComponent<PlayerChat>();
            chat.Panel = HiddenRoot(chatObject);
            chat.InputReader = reader;
            chat.OrbitCamera = camera;
            return chat;
        }

        [UnityTest]
        public IEnumerator TheBigMapClosesWithEscapeAsWellAsM()
        {
            PlayerInputReader reader = BareBody(out ThirdPersonCamera camera);
            GameObject panelObject = Made(new GameObject("MapPanel"));
            var panel = panelObject.AddComponent<MapPanelView>();
            panel.Root = HiddenRoot(panelObject);
            panel.InputReader = reader;
            panel.OrbitCamera = camera;
            yield return null;

            yield return Tap(_keyboard.mKey);
            Assert.IsTrue(panel.IsOpen, "setup: M did not open the map");
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(panel.IsOpen, "Escape did not close the map");
            Assert.IsTrue(reader.TakesKeys, "the map closed on Escape kept the keys");
            Assert.AreEqual(MapPanelView.Mode.Mini, panel.Current, "Escape should leave the minimap up, as M does");
        }

        [UnityTest]
        public IEnumerator APageOfTheCMenuClosesWithCAndTheCMenuDoesNotOpen()
        {
            PlayerInputReader reader = BareBody(out ThirdPersonCamera camera);
            PlaceholderPanelView page = Page(reader, camera);
            GameObject menuObject = Made(new GameObject("CMenu"));
            var menu = menuObject.AddComponent<PlayerMenuView>();
            menu.Root = HiddenRoot(menuObject);
            menu.InputReader = reader;
            menu.OrbitCamera = camera;
            yield return null;

            page.Show("Quests", "Nothing here yet.");
            Assert.IsTrue(page.IsOpen, "setup: the page did not open");
            yield return Tap(_keyboard.cKey);
            Assert.IsFalse(page.IsOpen, "C did not close the page");
            Assert.IsFalse(menu.IsOpen, "the C that closed the page also opened the C menu");
            yield return Tap(_keyboard.cKey);
            Assert.IsTrue(menu.IsOpen, "with nothing open, C no longer opens the C menu");
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(menu.IsOpen, "Escape did not close the C menu");
        }

        [UnityTest]
        public IEnumerator ATalkClosesWithEscapeAndWithENotTab()
        {
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            GameObject ground = Made(GameObject.CreatePrimitive(PrimitiveType.Cube));
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(100.0f, 1.0f, 100.0f);
            GameObject hobo = Made(Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Hobos/Hobo_1_Bottle.prefab"),
                new Vector3(0.0f, 0.05f, 2.5f), Quaternion.LookRotation(Vector3.back)));
            hobo.GetComponent<SwordsmanBrain>().enabled = false;
            GameObject player = Made(Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity));
            if (player.GetComponent<Inventory>() == null) player.AddComponent<Inventory>();
            NpcTalker talker = player.GetComponent<NpcTalker>();
            if (talker == null) talker = player.AddComponent<NpcTalker>();
            for (int i = 0; i < 10; i++) yield return null;
            var npc = hobo.GetComponent<NpcTalk>();
            Assert.AreSame(npc, talker.InReach(out _), "setup: the hobo in front cannot be talked to");

            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(NpcTalker.Page.Talking, talker.Showing, "setup: E did not start a talk");
            yield return Tap(_keyboard.tabKey);
            Assert.AreEqual(NpcTalker.Page.Talking, talker.Showing, "Tab still ends a talk");
            yield return Tap(_keyboard.escapeKey);
            Assert.AreEqual(NpcTalker.Page.Closed, talker.Showing, "Escape did not end the talk");

            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(NpcTalker.Page.Talking, talker.Showing, "E no longer starts a talk");
            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(NpcTalker.Page.Closed, talker.Showing, "E, the key that opened it, did not end the talk (or the same E opened it again)");
            Assert.IsTrue(player.GetComponent<PlayerInputReader>().TakesKeys, "the talk ended and kept the keys");
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }
    }
}
