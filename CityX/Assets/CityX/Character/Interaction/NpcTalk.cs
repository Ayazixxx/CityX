using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>The way an NPC's trades go through the server in a session (NetworkedCorpseLoot.Trade). Null offline.</summary>
    public interface INpcTradeRelay
    {
        bool IsShared { get; }

        /// <summary>Asks for the trade; <paramref name="answered"/> is told whether it went through.</summary>
        void AskTrade(string[] give, string[] take, System.Action<bool> answered);
    }

    /// <summary>
    /// AN NPC THAT CAN BE TALKED TO AND TRADED WITH (docs/HOBO_TALK.md; owner, 2026-11-27: "add interacting with npcs and trading starting with
    /// just the hobos"). A tap of E on him (the player's <see cref="NpcTalker"/>) and he greets them, a line at random; asked about himself he
    /// tells his one story (<see cref="HoboLines.StoryOf"/>, by his persona: every player hears the same); and he trades what he carries
    /// (<see cref="CarriedLoot"/>). For now he takes any trade ("make it so they always accept trades for now"). What he is given he then carries,
    /// and it is found on his body if he falls.
    /// </summary>
    public sealed class NpcTalk : MonoBehaviour
    {
        public string DisplayName = "Hobo";

        /// <summary>Set by NetworkedCorpseLoot in a session; null offline, where a trade is made here at once.</summary>
        public INpcTradeRelay Relay;

        private static readonly System.Random Chance = new System.Random();

        private PlayerVitals _vitals;
        private NpcPersona _persona;
        private CarriedLoot _carried;

        private void Awake()
        {
            _vitals = GetComponent<PlayerVitals>();
            _persona = GetComponent<NpcPersona>();
            _carried = GetComponent<CarriedLoot>();
        }

        public bool CanTalk => isActiveAndEnabled && (_vitals == null || _vitals.IsAlive);

        /// <summary>Where a player looks to talk to him: his chest.</summary>
        public Vector3 Centre
        {
            get
            {
                var locomotion = GetComponent<PlayerLocomotion>();
                return transform.position + Vector3.up * ((locomotion != null ? locomotion.StandingHeight : BodyRig.StandingHeight) * 0.65f);
            }
        }

        public string Greeting() => HoboLines.AnyGreeting(Chance);

        /// <summary>His story: the same every time, for every player.</summary>
        public string Story => HoboLines.StoryOf(_persona != null && _persona.Settled ? _persona.Seed : 0);

        private static readonly List<string> Nothing = new List<string>();

        /// <summary>What he has to trade.</summary>
        public IList<string> Stock => _carried != null ? _carried.Items : Nothing;

        /// <summary>
        /// He gives <paramref name="take"/> for <paramref name="give"/> (both already off the player's side by the caller): made here at once
        /// offline, asked of the server in a session (which tells every machine what he carries after). <paramref name="done"/> says whether it
        /// went through: it does not when he no longer has what was asked for.
        /// </summary>
        public void Trade(string[] give, string[] take, System.Action<bool> done)
        {
            if (Relay != null && Relay.IsShared)
            {
                Relay.AskTrade(give, take, done);
                return;
            }
            done(TakeTrade(give, take));
        }

        /// <summary>The trade on his side: what he carries after it. False (and nothing changed) if he lacks something asked for.</summary>
        public bool TakeTrade(string[] give, string[] take)
        {
            if (_carried == null)
            {
                _carried = gameObject.AddComponent<CarriedLoot>();
            }
            List<string> after = TradeOffer.After(_carried.Items, take, give);
            if (after == null)
            {
                return false;
            }
            _carried.Items = after;
            return true;
        }
    }
}
