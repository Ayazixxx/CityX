using System.Collections;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>Text chat (docs/CHAT.md): over the head of whoever typed it, on the screens of those near enough.</summary>
    public sealed partial class NetworkedPlayerStateSyncPlayTests
    {
        [UnityTest]
        public IEnumerator WhatOnePlayerTypesStandsOverTheirHeadOnTheOthersScreenOnlyNearBy()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            var chat = _aOnA.GetComponent<NetworkedChat>();
            Assert.IsNotNull(chat, "a networked player has no chat");
            chat.Say("meet me <size=900>upstairs");
            for (float until = Time.realtimeSinceStartup + 5.0f; Time.realtimeSinceStartup < until && OnB() == string.Empty;)
            {
                yield return null;
            }
            Assert.AreEqual("meet me <size=900>upstairs", OnB(), "what A typed is not over A's head on B's screen");
            Assert.AreEqual(string.Empty, WordsOver(_bOnA.gameObject), "A's words stand over B");

            // Out of hearing: A a street away.
            var body = _aOnA.GetComponent<CharacterController>();
            body.enabled = false;
            _aOnA.transform.position += Vector3.forward * (VoiceHearing.RangeMetres + 25.0f);
            yield return new WaitForSecondsRealtime(1.0f);
            chat.Say("nobody hears this");
            yield return new WaitForSecondsRealtime(1.0f);
            Assert.AreNotEqual("nobody hears this", OnB(), "words carry further than a voice");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }

        private string OnB() => WordsOver(_aOnB.gameObject);

        private static string WordsOver(GameObject body)
        {
            var bubble = body.GetComponentInChildren<SpeechBubble>(true);
            return bubble != null ? bubble.Words : string.Empty;
        }
    }
}
