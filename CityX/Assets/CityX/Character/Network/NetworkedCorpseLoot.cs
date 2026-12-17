using System.Collections.Generic;
using CityX.Items;
using FishNet.Connection;
using FishNet.Object;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A fallen enemy's gear in a session (docs/LOOTING.md, bodies): a player's take is asked of the server, which gives each piece to the first
    /// to ask and tells every machine it is gone, so it comes off every copy of the body and goes into the taker's inventory alone. Buffered
    /// (the whole list taken so far), so a player who arrives later finds the body as it is now.
    ///
    /// THE SERVER CHECKS: a known item, not taken yet, still on the server's own copy of the body, and the asker's body within
    /// <see cref="TakeReachMetres"/> of it. (Whether it fell is the asker's to see: a dedicated server's copy is never told.)
    /// </summary>
    [RequireComponent(typeof(CorpseLoot))]
    public sealed partial class NetworkedCorpseLoot : NetworkBehaviour, ICorpseLootRelay, INpcTradeRelay
    {
        /// <summary>How far from the body the asker's own body may be, metres (the ragdoll lies a little differently on each machine).</summary>
        public const float TakeReachMetres = 12.0f;

        private CorpseLoot _loot;
        private readonly List<string> _taken = new List<string>();

        /// <summary>How many of each item this machine has heard taken.</summary>
        private readonly Dictionary<string, int> _heard = new Dictionary<string, int>();

        /// <summary>The takes this machine has been told of (for tests).</summary>
        public int TakesHeard { get; private set; }

        private CarriedLoot _carried;
        private NpcPersona _persona;
        private int _carriedTold;

        private void Awake()
        {
            _loot = GetComponent<CorpseLoot>();
            _loot.Relay = this;
            _carried = GetComponent<CarriedLoot>();
            _persona = GetComponent<NpcPersona>();
            var talk = GetComponent<NpcTalk>();
            if (talk != null)
            {
                talk.Relay = this;   // his trades go through the server (NetworkedCorpseLoot.Trade)
            }
        }

        /// <summary>
        /// WHAT HE STILL CARRIES, KEPT THE SAME ON EVERY SCREEN, LATE ARRIVALS INCLUDED (bug sweep 2026-11-25). A copy of a hobo carries one
        /// bottle fewer as it is told each throw, but a player who joined after a throw was never told: their copy listed bottles already
        /// thrown on his body, which the server then would not give. The machine that runs him tells the server what he carries as it changes; the
        /// server keeps it (buffered) for everyone, late arrivals too. What he wears and fights with follows from it on each machine (NpcGear), so it is
        /// told from when he is dressed (his persona settled) on.
        /// </summary>
        private void Update()
        {
            if (_carried == null || NetworkObject == null || !IsSpawned || !IsOwner || _carried.Version == _carriedTold || (_persona != null && !_persona.Settled))
            {
                return;
            }
            _carriedTold = _carried.Version;
            SendCarriedToServer(_carried.Items.ToArray());
        }

        [ServerRpc(RequireOwnership = true)]
        private void SendCarriedToServer(string[] items)
        {
            if (_persona != null)
            {
                _persona.SettleIfShared();   // his outfit is among his things here too before they are compared
            }
            if (_carried == null || items == null || !CarriesNoMoreThan(items, _carried.Items) || !AllSane(items))
            {
                return;   // what he carries only ever goes down, or wears: nothing new appears on him this way
            }
            _carried.Replace(items);
            BroadcastCarried(items);
        }

        [ObserversRpc(BufferLast = true, ExcludeOwner = true)]
        private void BroadcastCarried(string[] items)
        {
            if (_carried != null && items != null)
            {
                _carried.Hear(items);
            }
        }

        /// <summary>
        /// Whether <paramref name="items"/> holds no more of anything than <paramref name="had"/> did, whatever state it is in by now: a snapped
        /// plastic knife is the whole one he no longer has.
        /// </summary>
        public static bool CarriesNoMoreThan(string[] items, List<string> had)
        {
            var left = new Dictionary<string, int>();
            foreach (string token in had)
            {
                string id = ItemToken.IdOf(token);
                left.TryGetValue(id, out int count);
                left[id] = count + 1;
            }
            var leftovers = new List<string>();
            foreach (string token in items)
            {
                string id = ItemToken.IdOf(token);
                if (!TakeOne(left, id))
                {
                    leftovers.Add(id);
                }
            }
            foreach (string id in leftovers)
            {
                if (!TakeOne(left, ItemRegistry.WholeOf(id)))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool TakeOne(Dictionary<string, int> left, string id)
        {
            if (id == null || !left.TryGetValue(id, out int count) || count == 0)
            {
                return false;
            }
            left[id] = count - 1;
            return true;
        }

        public bool IsShared => NetworkObject != null && IsSpawned;

        public void AskToTake(string token)
        {
            SendTakeToServer(token);
        }

        [ServerRpc(RequireOwnership = false)]
        private void SendTakeToServer(string token, NetworkConnection sender = null)
        {
            if (sender == null || !IsSane(token))
            {
                return;   // unknown
            }
            if (CountOf(_taken, token) >= _loot.Holds(token))   // (as many as there were: a hobo's three bottles)
            {
                return;   // not on the body, or all taken: someone was first
            }
            Vector3 body = _loot.Container != null ? _loot.Container.Centre : transform.position;
            if (!DroppedItemsNetwork.Near(sender, body, TakeReachMetres))
            {
                return;
            }
            _taken.Add(token);
            CityX.Core.LocalServer.HandTo(sender.ClientId, ItemToken.IdOf(token));   // theirs now: their next saves may carry it (docs/SERVER_SAVING.md, step 3b)
            BroadcastTaken(_taken.ToArray(), sender.ClientId);
        }

        private static int CountOf(List<string> list, string token)
        {
            int count = 0;
            foreach (string each in list)
            {
                if (each == token)
                {
                    count++;
                }
            }
            return count;
        }

        [ObserversRpc(BufferLast = true)]
        private void BroadcastTaken(string[] taken, int takerClientId)
        {
            TakesHeard++;
            bool mine = LocalConnection != null && LocalConnection.ClientId == takerClientId;
            // The whole list comes each time: only the takes not heard yet are new (the same item may be taken more than once, a carried one).
            var seen = new Dictionary<string, int>();
            for (int i = 0; i < taken.Length; i++)
            {
                string token = taken[i];
                seen.TryGetValue(token, out int count);
                seen[token] = ++count;
                _heard.TryGetValue(token, out int heard);
                if (count > heard)
                {
                    _heard[token] = count;
                    _loot.Taken(token, mine && i == taken.Length - 1);
                }
            }
        }
    }
}
