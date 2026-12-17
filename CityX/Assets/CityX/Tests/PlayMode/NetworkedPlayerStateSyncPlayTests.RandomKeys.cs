using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CityX.Character;
using CityX.Items;
using FishNet.Object;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// TWO PLAYERS JOINED TOGETHER, RANDOM KEYS (docs/PLAYTEST_BOT.md): they run, fly, fight, die and change what they hold and wear for three minutes.
    /// Nothing may throw, and every twenty seconds, let go of, each is the same on the other's screen: place, things, health, limp or not, and pose.
    /// </summary>
    public sealed partial class NetworkedPlayerStateSyncPlayTests
    {
        private const int SoakFrames = 10800, SoakPause = 1200, SoakSettles = 240, SoakDead = 200;

        private static readonly Key[] SoakKeys =
        {
            Key.W, Key.W, Key.A, Key.S, Key.D, Key.Space, Key.Space, Key.LeftCtrl, Key.LeftShift, Key.E, Key.Q, Key.F, Key.R, Key.G, Key.X, Key.Z, Key.V, Key.T, Key.H,
            Key.B, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9,
        };

        [UnityTest, Explicit("a search for errors, minutes long"), Timeout(1800000)]
        public IEnumerator RandomKeysThrowNothingAndBothScreensAgree()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            var random = new System.Random(RandomKeysSoak.Seed);
            InputSettings settings = InputSystem.settings;
            InputSettings.BackgroundBehavior background = settings.backgroundBehavior;
            InputSettings.EditorInputBehaviorInPlayMode inEditor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;   // (no window has the focus in a headless run)
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            string[] items = ItemRegistry.Ids.OrderBy(id => id, System.StringComparer.Ordinal).ToArray();
            var bodies = new[] { _aOnA.gameObject, _bOnB.gameObject };
            var deadFor = new int[bodies.Length];
            var held = new List<Key>();
            var differences = new List<string>();
            using (var errors = new ErrorsHeard())
            {
                for (int frame = 1; frame <= SoakFrames; frame++)
                {
                    // Kept together: past the view radius the server takes each off the other's screen.
                    if (Vector3.Distance(bodies[0].transform.position, bodies[1].transform.position) > NetworkedPlayerIdentity.ViewRadius * 0.5f)
                    {
                        bodies[1].transform.position = bodies[0].transform.position + Vector3.right * 2.0f;
                        Physics.SyncTransforms();
                    }
                    for (int i = 0; i < bodies.Length; i++)
                    {
                        var vitals = bodies[i].GetComponent<PlayerVitals>();
                        deadFor[i] = vitals.IsDead ? deadFor[i] + 1 : 0;
                        if (deadFor[i] > SoakDead)
                        {
                            vitals.Revive();
                        }
                        if (frame % 150 == 0)
                        {
                            errors.Doing = "equipping " + items[random.Next(items.Length)];
                            bodies[i].GetComponent<Inventory>().EquipItemId(errors.Doing.Substring("equipping ".Length), bodies[i]);
                        }
                    }
                    if (random.Next(3) == 0)
                    {
                        Key key = SoakKeys[random.Next(SoakKeys.Length)];
                        if (!held.Remove(key)) held.Add(key);
                        if (held.Count > 5) held.RemoveAt(0);
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState(held.ToArray()));
                    }
                    if (random.Next(6) == 0)
                    {
                        InputSystem.QueueStateEvent(mouse, new MouseState
                        {
                            delta = new Vector2(random.Next(-30, 31), random.Next(-8, 9)), buttons = (ushort)random.Next(4),   // neither, left, right or both
                        });
                    }
                    yield return null;

                    if (frame % SoakPause == 0)
                    {
                        held.Clear();
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                        InputSystem.QueueStateEvent(mouse, new MouseState());
                        for (int i = 0; i < SoakSettles; i++)
                        {
                            yield return null;
                        }
                        differences.AddRange(Differences(_aOnA, _aOnB).Select(what => $"frame {frame}, A {what}"));
                        differences.AddRange(Differences(_bOnB, _bOnA).Select(what => $"frame {frame}, B {what}"));
                    }
                }
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = inEditor;
                Assert.AreEqual(0, errors.Count + differences.Count, $"seed {RandomKeysSoak.Seed}:\n" + string.Join("\n", errors.Told.Concat(differences)));
            }
#else
            yield break;
#endif
        }

        /// <summary>What a player standing still is, and another screen does not show.</summary>
        private static IEnumerable<string> Differences(NetworkObject own, NetworkObject copy)
        {
            bool limp = own.GetComponent<Ragdoll>().IsLimp;
            bool still = limp ? own.GetComponent<Ragdoll>().IsRestingOnGround : own.GetComponent<PlayerLocomotion>().IsGrounded;
            float apart = Vector3.Distance(own.transform.position, copy.transform.position);
            if (still && apart > 0.5f)   // (one still falling is shown a moment behind, as everybody is)
            {
                yield return $"stands {apart:0.0} m from where they are shown";
            }
            string things = string.Join(",", own.GetComponent<Inventory>().VisibleItemIds().OrderBy(id => id));
            string shown = string.Join(",", copy.GetComponent<NetworkedEquipmentSync>().ShownItemIds.OrderBy(id => id));
            if (things != shown)
            {
                yield return $"has {things} and is shown with {shown}";
            }
            float health = own.GetComponent<PlayerVitals>().Health, told = copy.GetComponent<PlayerVitals>().Health;
            if (Mathf.Abs(health - told) > 10.0f)   // (one getting better is shown a moment behind)
            {
                yield return $"has {health:0} health and is shown with {told:0}";
            }
            if (limp != copy.GetComponent<RagdollMirror>().IsMirroring)
            {
                yield return limp ? "lies limp and is shown on their feet" : "is on their feet and is shown limp";
            }
            AnimatorStateInfo playing = own.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0);
            if (!limp && copy.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).shortNameHash != playing.shortNameHash)
            {
                yield return "is shown in another pose";
            }
        }
    }
}
