using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CityX.Items;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CityX.Tests
{
    /// <summary>
    /// FIVE MINUTES OF RANDOM KEYS in the real city (docs/PLAYTEST_BOT.md), with a console command every four seconds: enemies, every item, weather,
    /// water, places. It looks for errors nobody thought to test for, and found four on its first day (2026-12-17). CITYX_SOAK_SEED picks the run; the
    /// same seed presses the same keys.
    /// </summary>
    [Explicit("a search for errors, minutes long")]
    public sealed class RandomKeysSoak : InputTestFixture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";
        private const int Frames = 18000, FramesPerCommand = 240, MostHeld = 4;

        private static readonly string[] Commands =
        {
            "/spawn civilian", "/spawn crimsonclaw", "/spawn shoota", "/spawn swordsman", "/spawn crazyguy", "/spawn squirrelboy", "/spawn hobopole", "/spawn hobobottle",
            "/spawn phantom", "/spawn giant", "/spawn radio", "/spawn mustang", "/spawn ammo", "/unequip hand_r", "/unequip top", "/unequip back", "/weather rain heavy",
            "/weather snow", "/weather clear", "/water 2", "/water dry", "/time night", "/time noon", "/infinitehealth", "/level 30", "/skills points 20", "/goto slope",
            "/goto highway", "/goto monorail", "/goto manhole", "/goto mouth", "/fly", "/mobs on",
        };

        private static readonly Key[] Moving = { Key.W, Key.W, Key.W, Key.A, Key.D, Key.Space, Key.Space, Key.LeftShift, Key.LeftCtrl, Key.E };

        private static readonly Key[] Anything =
        {
            Key.S, Key.Q, Key.F, Key.R, Key.G, Key.X, Key.Z, Key.V, Key.T, Key.H, Key.B, Key.N, Key.Tab, Key.C, Key.M, Key.I, Key.K, Key.J, Key.L, Key.Escape, Key.Enter,
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0, Key.LeftAlt, Key.UpArrow, Key.DownArrow,
        };

        private readonly HashSet<Key> _held = new HashSet<Key>();
        private Keyboard _keyboard;
        private Mouse _mouse;
        private System.Random _random;

        public static int Seed => int.TryParse(Environment.GetEnvironmentVariable("CITYX_SOAK_SEED"), out int seed) ? seed : 1;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator NothingThrowsWhateverIsPressed()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            _random = new System.Random(Seed);
            string[] items = ItemRegistry.Ids.OrderBy(id => id, StringComparer.Ordinal).ToArray();
            var console = Object.FindFirstObjectByType<DevConsoleView>(FindObjectsInactive.Include);
            using (var errors = new ErrorsHeard())
            {
                for (int frame = 0; frame < Frames; frame++)
                {
                    if (frame % FramesPerCommand == 0)
                    {
                        errors.Doing = _random.Next(2) == 0 ? Commands[_random.Next(Commands.Length)] : "/equip " + items[_random.Next(items.Length)];
                        console.Submit(errors.Doing);
                        console.Close();
                    }
                    PressSomething();
                    yield return null;
                }
                Assert.AreEqual(0, errors.Count, $"seed {Seed}:\n" + string.Join("\n", errors.Told));
            }
#else
            yield break;
#endif
        }

        private void PressSomething()
        {
            int what = _random.Next(12);
            if (what < 4)
            {
                Key key = _random.Next(3) > 0 ? Moving[_random.Next(Moving.Length)] : Anything[_random.Next(Anything.Length)];
                if (_held.Add(key))
                {
                    Press(_keyboard[key]);
                }
                else
                {
                    LetGo(key);
                }
            }
            else if (what == 4)
            {
                Toggle(_mouse.leftButton);
            }
            else if (what == 5 && _random.Next(3) == 0)
            {
                Toggle(_mouse.rightButton);
            }
            else if (what == 6)
            {
                Set(_mouse.delta, new Vector2(_random.Next(-60, 61), _random.Next(-25, 26)));
            }
            else if (what == 8 && _held.Count > MostHeld)
            {
                LetGo(_held.First());
            }
        }

        private void LetGo(Key key)
        {
            _held.Remove(key);
            Release(_keyboard[key]);
        }

        private void Toggle(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            if (button.isPressed)
            {
                Release(button);
            }
            else
            {
                Press(button);
            }
        }
    }
}
