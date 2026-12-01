using System.Collections.Generic;
using CityX.Items;
using FishNet.Connection;
using FishNet.Object;

namespace CityX.Character
{
    // A TRADE WITH AN NPC IN A SESSION (docs/HOBO_TALK.md, docs/MULTIPLAYER_STATE.md). The trader's machine asks the server; the server, which
    // keeps what he carries (above), checks it and makes it: he still has everything asked for, the items are real ones, no more than a trade
    // holds, and the trader stands near him. Then every machine is told what he carries now (his owner included: what he throws and what is
    // found on his body come from it, and late arrivals are given it with the rest), and the trader is told it went through, so their bag
    // takes what they asked for. Two players asking for his last bottle at once: the first is given it, the second is told no.
    public sealed partial class NetworkedCorpseLoot
    {
        /// <summary>How far from him the trader's body may be, metres.</summary>
        public const float TradeReachMetres = 12.0f;

        private System.Action<bool> _tradeAnswered;

        public void AskTrade(string[] give, string[] take, System.Action<bool> answered)
        {
            _tradeAnswered = answered;
            SendTradeToServer(give ?? new string[0], take ?? new string[0]);
        }

        [ServerRpc(RequireOwnership = false)]
        private void SendTradeToServer(string[] give, string[] take, NetworkConnection sender = null)
        {
            if (sender == null)
            {
                return;
            }
            bool accepted = MakeTrade(give, take, sender);
            if (accepted)
            {
                foreach (string id in take)
                {
                    CityX.Core.LocalServer.HandTo(sender.ClientId, id);   // theirs now (docs/SERVER_SAVING.md)
                }
            }
            AnswerTrade(sender, accepted);
        }

        /// <summary>The server's side: checks the trade and, if it holds, makes it and tells every machine what he carries now.</summary>
        private bool MakeTrade(string[] give, string[] take, NetworkConnection sender)
        {
            if (give == null || take == null || give.Length + take.Length == 0 || give.Length > TradeOffer.MostASide || take.Length > TradeOffer.MostASide
                || !AllKnown(give) || !AllKnown(take) || !DroppedItemsNetwork.Near(sender, transform.position, TradeReachMetres))
            {
                return false;
            }
            if (_carried == null)
            {
                _carried = gameObject.AddComponent<CarriedLoot>();
            }
            List<string> after = TradeOffer.After(_carried.Items, take, give);
            if (after == null)
            {
                return false;   // he no longer has it: someone else was first, or he threw it
            }
            _carried.Items = after;
            string[] now = after.ToArray();
            BroadcastTraded(now);
            BroadcastCarried(now);   // (the buffered list late arrivals are given, kept to what he carries now)
            return true;
        }

        private static bool AllKnown(string[] items)
        {
            foreach (string id in items)
            {
                if (string.IsNullOrEmpty(id) || !ItemRegistry.TryGet(id, out _))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>What he carries after a trade, on every machine, his owner's too (whose own report of it may then only go down again).</summary>
        [ObserversRpc]
        private void BroadcastTraded(string[] items)
        {
            if (items == null)
            {
                return;
            }
            if (_carried == null)
            {
                _carried = gameObject.AddComponent<CarriedLoot>();
            }
            _carried.Items = new List<string>(items);
            _carriedTold = items.Length;
        }

        public void TellTalking(UnityEngine.GameObject talker, bool open)
        {
            int id = SessionBodies.IdOf(talker);
            if (id >= 0)
            {
                SendTalkingToServer(id, open);
            }
        }

        /// <summary>Passed on only for a body the sender drives, and, opening, one standing near him.</summary>
        [ServerRpc(RequireOwnership = false)]
        private void SendTalkingToServer(int talkerId, bool open, NetworkConnection sender = null)
        {
            if (sender == null || !ServerManager.Objects.Spawned.TryGetValue(talkerId, out NetworkObject talker) || talker == null || talker.Owner != sender
                || (open && UnityEngine.Vector3.Distance(talker.transform.position, transform.position) > TradeReachMetres))
            {
                return;
            }
            BroadcastTalking(talkerId, open);
        }

        /// <summary>Who talks to him, on every machine: his owner's, which turns him to face them (SwordsmanBrain), and the rest.</summary>
        [ObserversRpc]
        private void BroadcastTalking(int talkerId, bool open)
        {
            UnityEngine.GameObject talker = SessionBodies.Find(talkerId, gameObject);
            var talk = GetComponent<NpcTalk>();
            if (talker != null && talk != null)
            {
                talk.HearTalking(talker.transform, open);
            }
        }

        public void TellProvoked(UnityEngine.GameObject talker)
        {
            int id = SessionBodies.IdOf(talker);
            if (id >= 0)
            {
                SendProvokedToServer(id);
            }
        }

        /// <summary>Passed on only for a body the sender drives, standing near him (as a talk is).</summary>
        [ServerRpc(RequireOwnership = false)]
        private void SendProvokedToServer(int talkerId, NetworkConnection sender = null)
        {
            if (sender == null || !ServerManager.Objects.Spawned.TryGetValue(talkerId, out NetworkObject talker) || talker == null || talker.Owner != sender
                || UnityEngine.Vector3.Distance(talker.transform.position, transform.position) > TradeReachMetres)
            {
                return;
            }
            BroadcastProvoked(talkerId);
        }

        /// <summary>He turns on the talker, on every machine: his owner's brain fights them, and everyone sees it as they see him.</summary>
        [ObserversRpc]
        private void BroadcastProvoked(int talkerId)
        {
            UnityEngine.GameObject talker = SessionBodies.Find(talkerId, gameObject);
            var talk = GetComponent<NpcTalk>();
            if (talker != null && talk != null)
            {
                talk.HearProvoked(talker.transform);
            }
        }

        [TargetRpc]
        private void AnswerTrade(NetworkConnection target, bool accepted)
        {
            System.Action<bool> answered = _tradeAnswered;
            _tradeAnswered = null;
            answered?.Invoke(accepted);
        }
    }
}
