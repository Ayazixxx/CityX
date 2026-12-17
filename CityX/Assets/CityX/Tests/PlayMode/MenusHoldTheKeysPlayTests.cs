using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.UI;
using CityX.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A menu opened in mid-air does not hang the body there, with the real keyboard on the real body. Each menu switched the reader off,
    /// and the reader is the only thing that ticks the body: it hung in the air until the menu closed.
    /// </summary>
    public sealed class MenusHoldTheKeysPlayTests : InputTestFixture
    {
        private readonly List<GameObject> _made = new List<GameObject>();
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
            Time.timeScale = 1.0f;
            foreach (GameObject go in _made)
            {
                if (go != null) Object.Destroy(go);
            }
            _made.Clear();
        }

        private PlayerChat Chat(PlayerInputReader reader)
        {
            var chat = Screen<PlayerChat>(out GameObject panel);
            chat.Panel = panel;
            chat.InputReader = reader;
            return chat;
        }

        private T Screen<T>(out GameObject panel) where T : Component
        {
            var screen = new GameObject(typeof(T).Name);
            _made.Add(screen);
            panel = new GameObject("Panel");
            panel.transform.SetParent(screen.transform, false);
            panel.SetActive(false);
            return screen.AddComponent<T>();
        }

        private IEnumerator TapE()
        {
            Press(_keyboard.eKey);
            yield return null;
            Release(_keyboard.eKey);
            yield return null;
        }

        /// <summary>
        /// An E pressed in the pause menu, the console or the chat moves nothing in the world (owner, 2026-12-17: "make it so E doesnt open doors or
        /// interact with objects when typing in console or chat or paused"): a thing looked at, as a door is, and a radio, which reads the key itself.
        /// </summary>
        [UnityTest]
        public IEnumerator EUnderThePauseMenuTheConsoleOrTheChatUsesNothingInTheWorld()
        {
#if UNITY_EDITOR
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(100.0f, 1.0f, 100.0f);
            _made.Add(ground);
            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            _made.Add(player);
            var reader = player.GetComponent<PlayerInputReader>();
            if (player.GetComponent<DroppedItemPicker>() == null) player.AddComponent<DroppedItemPicker>();
            if (player.GetComponent<ItemInspector>() == null) player.AddComponent<ItemInspector>();
            var radioObject = new GameObject("Radio");
            radioObject.transform.position = new Vector3(0.0f, 1.0f, 1.2f);
            _made.Add(radioObject);
            var radio = radioObject.AddComponent<Radio>();
            var lever = new GameObject("Lever").AddComponent<LeverForTheTest>();
            lever.transform.position = new Vector3(0.0f, 0.5f, 2.2f);
            _made.Add(lever.gameObject);

            var pause = Screen<PauseMenuView>(out GameObject dim);
            pause.Dim = dim;
            var console = Screen<DevConsoleView>(out GameObject consolePanel);
            console.Panel = consolePanel;
            console.InputReader = reader;
            PlayerChat chat = Chat(reader);
            for (int i = 0; i < 20; i++)
            {
                yield return null;
            }

            foreach ((string name, System.Action open, System.Action close) in new (string, System.Action, System.Action)[]
            {
                ("the pause menu", pause.Open, pause.Close), ("the console", console.Open, console.Close), ("the chat", chat.Open, chat.Close),
            })
            {
                open();
                yield return null;
                yield return TapE();
                Assert.IsFalse(radio.IsPoweredOn, $"E under {name} turned the radio on");
                Assert.AreEqual(0, lever.Used, $"E under {name} used what stands before the player, as it would open a door");
                close();
                yield return null;
                yield return null;
            }

            yield return TapE();
            Assert.IsTrue(radio.IsPoweredOn, "with nothing open, E does not work the radio");
            Assert.AreEqual(1, lever.Used, "with nothing open, E does not use what is looked at");
#else
            yield break;
#endif
        }

        private sealed class LeverForTheTest : HoverTarget
        {
            public int Used;

            public override Vector3 Centre => transform.position;
            public override string Label => "Lever";
            public override string Keys => "[E]";
            public override void Use(GameObject player) => Used++;
        }

        [UnityTest]
        public IEnumerator ABodyFallsWithTheChatOpen()
        {
#if UNITY_EDITOR
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(100.0f, 1.0f, 100.0f);
            _made.Add(ground);
            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 12.0f, 0.0f), Quaternion.identity);
            _made.Add(player);
            var reader = player.GetComponent<PlayerInputReader>();
            Assert.IsTrue(reader.enabled, "setup: the player's reader is off");
            yield return null;
            float before = player.transform.position.y;

            PlayerChat chat = Chat(reader);
            chat.Open();
            Assert.IsTrue(chat.IsOpen, "setup: the chat did not open");
            for (int i = 0; i < 90; i++)
            {
                yield return null;
            }
            Assert.Less(player.transform.position.y, before - 4.0f, "the body hung in the air while the chat was open");
            Assert.IsTrue(PlayerBodies.IsPlayer(player), "with the chat open the body counts as nobody's: enemies stop coming for it");
            chat.Close();
#else
            yield break;
#endif
        }
    }
}
