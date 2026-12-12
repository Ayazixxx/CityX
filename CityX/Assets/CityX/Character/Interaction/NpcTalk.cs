using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>The way an NPC's trades, and who talks to him, go through the server in a session (NetworkedCorpseLoot.Trade). Null offline.</summary>
    public interface INpcTradeRelay
    {
        bool IsShared { get; }

        /// <summary>Asks for the trade; <paramref name="answered"/> is told whether it went through.</summary>
        void AskTrade(string[] give, string[] take, System.Action<bool> answered);

        /// <summary><paramref name="talker"/> opened (or closed) a talk with him: every machine is told, so he faces them on each.</summary>
        void TellTalking(GameObject talker, bool open);

        /// <summary>He has threatened <paramref name="talker"/> and turns on them: every machine is told, and the one that runs him fights.</summary>
        void TellProvoked(GameObject talker);
    }

    /// <summary>
    /// AN NPC THAT CAN BE TALKED TO AND TRADED WITH (docs/HOBO_TALK.md; owner, 2026-11-27: "add interacting with npcs and trading starting with
    /// just the hobos"). A tap of E on him (the player's <see cref="NpcTalker"/>) and he greets them, a line at random; asked about himself he
    /// tells his one story (<see cref="HoboLines.StoryOf"/>, by his persona: every player hears the same); and he trades what he carries
    /// (<see cref="CarriedLoot"/>): his weapon and what he wears too (owner, 2026-12-02: "make it so hobos outfits and weapons are in their items list
    /// when trading"). For now he takes any trade ("make it so they always accept trades for now"). What he is given he then carries, and wears or fights
    /// with if it is his best (NpcGear), and it is found on his body if he falls.
    /// </summary>
    public sealed class NpcTalk : MonoBehaviour, INamedBody
    {
        public string DisplayName = "Hobo";

        [Tooltip("The names he is called by, picked by his persona (HoboNames); None: DisplayName.")]
        public HoboNames.List Names = HoboNames.List.None;

        /// <summary>
        /// This machine's player has talked to him, so knows his name: until then he is only <see cref="DisplayName"/> over his head (owner,
        /// 2026-12-01: "if you fight a hobo it just says hobo above their name until you speak with them then it shows their name at the top of
        /// the dialogue box and replaces the name that appears above him if you press tab and target him").
        /// </summary>
        public bool Introduced { get; set; }

        /// <summary>
        /// This machine's player has asked him about himself: the answer is shown spent, greyed out, though it can still be taken (owner,
        /// 2026-12-01: "once you ask something then that dialogue option becomes greyed out not so you can press it anymore it just visually
        /// shows you already did").
        /// </summary>
        public bool ToldHisStory { get; set; }

        /// <summary>What is over his head (INamedBody, FocusNameplates): his name once this player has talked to him, else <see cref="DisplayName"/>.</summary>
        public string ShownName => Introduced ? Name : DisplayName;

        /// <summary>His own name (at the top of a talk with him): picked by his persona once it is settled, else <see cref="DisplayName"/>.</summary>
        public string Name
        {
            get
            {
                if (_name != null)
                {
                    return _name;
                }
                if (_persona == null) _persona = GetComponent<NpcPersona>();
                if (Names == HoboNames.List.None || _persona == null || !_persona.Settled)
                {
                    return DisplayName;
                }
                return _name = HoboNames.Of(_persona.Seed, Names);
            }
        }

        private string _name;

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

        /// <summary>Hostile, or running for his life: not to be talked to, and a talk going on is over (set by his brain, and on copies from the network).</summary>
        public bool Busy { get; set; }

        public bool CanTalk => isActiveAndEnabled && !Busy && (_vitals == null || _vitals.IsAlive);

        /// <summary>Where a player looks to talk to him: his chest.</summary>
        public Vector3 Centre
        {
            get
            {
                var locomotion = GetComponent<PlayerLocomotion>();
                return transform.position + Vector3.up * ((locomotion != null ? locomotion.StandingHeight : BodyRig.StandingHeight) * 0.65f);
            }
        }

        /// <summary>Further than this from him, metres, a talker is no longer listened to (one who left without the word reaching him).</summary>
        public const float ListenMetres = 12.0f;

        private Transform _listener;

        /// <summary>
        /// Who is talking to him now, or null: he stops and faces them (owner, 2026-11-28: "make it so hobos stop and face you"; SwordsmanBrain).
        /// The same on every machine, so every player sees him turn to the one talking.
        /// </summary>
        public Transform Listener =>
            _listener != null && _listener.gameObject.activeInHierarchy && (_listener.position - transform.position).sqrMagnitude <= ListenMetres * ListenMetres
                ? _listener : null;

        /// <summary>The talker's machine: <paramref name="talker"/> opened or closed a talk with him. Offline he hears it here; in a session every machine does, through the server.</summary>
        public void TellTalking(GameObject talker, bool open)
        {
            if (Relay != null && Relay.IsShared)
            {
                Relay.TellTalking(talker, open);
                return;
            }
            HearTalking(talker != null ? talker.transform : null, open);
        }

        /// <summary>A talk with <paramref name="talker"/> opened or closed. One closing does not end another player's talk begun since.</summary>
        public void HearTalking(Transform talker, bool open)
        {
            if (open)
            {
                _listener = talker;
            }
            else if (_listener == talker)
            {
                _listener = null;
            }
        }

        /// <summary>He has turned on the one he threatened (<see cref="HoboLines.Threat"/>), on this machine: his brain, where it runs him, fights them.</summary>
        public event System.Action<Transform> Provoked;

        /// <summary>The talker's machine: he turns on <paramref name="talker"/>. Offline here at once; in a session on every machine, through the server.</summary>
        public void Provoke(GameObject talker)
        {
            if (Relay != null && Relay.IsShared)
            {
                Relay.TellProvoked(talker);
                return;
            }
            HearProvoked(talker != null ? talker.transform : null);
        }

        public void HearProvoked(Transform talker)
        {
            Provoked?.Invoke(talker);
        }

        /// <summary>Whose lines he says and whose rule of trade he keeps: a hobo's (he takes any trade), or a Plastivore's (PlastivoreLines).</summary>
        public enum Folk
        {
            Hobo = 0,
            Plastivore = 1,
        }

        public Folk Kind = Folk.Hobo;

        public string Greeting() => Kind == Folk.Plastivore ? PlastivoreLines.Greeting((float)Chance.NextDouble()) : HoboLines.AnyGreeting(Chance);

        /// <summary>Whether what he said asks the player a yes or a no (a Plastivore asking for plastic).</summary>
        public bool Asks(string said) => Kind == Folk.Plastivore && PlastivoreLines.IsQuestion(said);

        private int Seed => _persona != null && _persona.Settled ? _persona.Seed : 0;

        /// <summary>His story: the same every time, for every player.</summary>
        public string Story => Kind == Folk.Plastivore ? PlastivoreLines.StoryOf(Seed) : HoboLines.StoryOf(Seed);

        /// <summary>Why he will not make a trade, as the trade window says it; null if he will.</summary>
        public string WhyNot(IList<string> give, IList<string> take) =>
            Kind == Folk.Plastivore && !PlastivoreLines.Takes(give, take) ? PlastivoreLines.WantsPlastic : null;

        private static readonly List<string> Nothing = new List<string>();

        /// <summary>What he has to trade, each as an ItemToken.</summary>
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
            if (WhyNot(give, take) != null)
            {
                return false;
            }
            List<string> after = TradeOffer.After(_carried.Items, take, give);
            if (after == null)
            {
                return false;
            }
            _carried.Replace(after);
            return true;
        }
    }
}
