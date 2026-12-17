using System.Text;
using CityX.Net;
using FishNet.Connection;
using FishNet.Object;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// WHAT A PLAYER TYPES, over their head for everybody near enough to hear them (docs/CHAT.md; owner, 2026-11-01: text chat is proximity too). The
    /// same reach as the voice's. Said as typed, with no filter (owner); the server only keeps it short, plain and not endless.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class NetworkedChat : NetworkBehaviour
    {
        public const int MostLetters = 120;

        /// <summary>How many messages the server passes on at once from one player, and how many a second after that.</summary>
        public const int MessagesAtOnce = 5;
        public const float MessagesPerSecond = 0.5f;

        private readonly RequestBudget _messages = new RequestBudget(MessagesAtOnce, MessagesPerSecond);
        private SpeechBubble _bubble;

        /// <summary>This player's own words: over their head here, and on every screen near by.</summary>
        public void Say(string text)
        {
            string words = Plain(text);
            if (words.Length == 0)
            {
                return;
            }
            Show(words);
            if (NetworkObject != null && IsSpawned && IsOwner)
            {
                SendWordsToServer(words);
            }
        }

        /// <summary>One line of at most <see cref="MostLetters"/>, with nothing in it but what can be read.</summary>
        public static string Plain(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            var plain = new StringBuilder(MostLetters);
            foreach (char letter in text)
            {
                if (plain.Length == MostLetters)
                {
                    break;
                }
                plain.Append(char.IsControl(letter) ? ' ' : letter);
            }
            return plain.ToString().Trim();
        }

        [ServerRpc(RequireOwnership = true)]
        private void SendWordsToServer(string text)
        {
            string words = Plain(text);
            if (words.Length == 0 || !_messages.Allow(0, Time.unscaledTime))
            {
                return;
            }
            float reach = VoiceHearing.RangeMetres + NetworkedVoice.RelayMarginMetres;
            foreach (NetworkConnection listener in Observers)
            {
                NetworkObject body = listener != Owner ? listener.FirstObject : null;
                if (body != null && (body.transform.position - transform.position).sqrMagnitude <= reach * reach)
                {
                    HearWords(listener, words);
                }
            }
        }

        [TargetRpc]
        private void HearWords(NetworkConnection listener, string text)
        {
            Show(Plain(text));
        }

        private void Show(string words)
        {
            if (_bubble == null)
            {
                _bubble = GetComponentInChildren<SpeechBubble>(true);
            }
            if (_bubble == null)
            {
                var made = new GameObject("SpeechBubble");   // (a joined player's body comes without one)
                made.transform.SetParent(transform, false);
                _bubble = made.AddComponent<SpeechBubble>();
                _bubble.Anchor = transform;
                _bubble.AnchorHeadHeight = BodyRig.StandingHeight;
            }
            _bubble.Show(words);
        }
    }
}
