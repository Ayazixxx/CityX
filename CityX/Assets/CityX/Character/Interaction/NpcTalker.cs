using System.Collections.Generic;
using CityX.Items;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// TALKING TO AN NPC AND TRADING WITH HIM (docs/HOBO_TALK.md; owner, 2026-11-27): a tap of E on one (<see cref="NpcTalk"/>) opens the talk:
    /// his greeting, and the player's answers (<see cref="Answers"/>: "Let's trade", "Tell me about yourself", "Bye"), the orange one moved with the
    /// up and down arrows and taken with Enter. The talk takes nothing from the player (owner, 2026-12-01, <see cref="Conversation"/>): they walk,
    /// dash and fight through it, and Escape, E (the key that opened it) or walking away ends it. The trade is Steam's trade window in our items
    /// (UI's TradeWindowView): the player's bag and his things, each a click to put on the table or take back, then "Make offer"; he always
    /// accepts for now. While the trade is open the controls are its window's (<see cref="WindowHold"/>).
    /// It acts only for the body this machine's player drives.
    /// </summary>
    public sealed class NpcTalker : MonoBehaviour
    {
        /// <summary>How near, from the feet, and how directly looked at.</summary>
        public const float ReachMetres = 4.0f;
        public const float LookDot = 0.75f;

        public enum Page
        {
            Closed,
            Talking,
            Trading,
        }

        public Page Showing { get; private set; } = Page.Closed;

        /// <summary>The player's answers in the talk, top to bottom.</summary>
        public static readonly string[] Answers = { HoboLines.LetsTrade, HoboLines.TellMeAboutYourself, "Bye" };

        public const int TradeAnswer = 0, AskAnswer = 1, ByeAnswer = 2;

        /// <summary>
        /// The answers to a question he asks (owner, 2026-12-11, of the Plastivores' lines: "If the dialogue is a question then make it so
        /// you can answer yes or no and if you say yes then it opens up the trade"). No ends the talk.
        /// </summary>
        public static readonly string[] YesOrNo = { "Yes", "No" };

        public const int YesAnswer = 0, NoAnswer = 1;

        /// <summary>He has asked the player a question: the answers are yes and no.</summary>
        public bool Asked => Showing == Page.Talking && Current != null && Current.Asks(Said);

        /// <summary>The player's answers to what he said last, top to bottom.</summary>
        public string[] AnswersNow => Asked ? YesOrNo : Answers;

        /// <summary>The answer the orange marks.</summary>
        public int Chosen { get; private set; }

        public NpcTalk Current { get; private set; }

        /// <summary>What he said last: his greeting, or his story once asked.</summary>
        public string Said { get; private set; }

        /// <summary>
        /// He has just threatened the player (<see cref="HoboLines.Threat"/>): no answers, only going on (Enter, the triangle), and however the
        /// talk then ends, he turns on them (owner, 2026-12-01: "when you press next he turns hostile ... and the dialogue window goes away").
        /// </summary>
        public bool Threatening => Showing == Page.Talking && Current != null && HoboLines.TurnsHostile(Said);

        public readonly TradeOffer Offer = new TradeOffer();

        /// <summary>A trade asked of the server and not answered yet.</summary>
        public bool Waiting { get; private set; }

        /// <summary>How the last trade went, for the window ("Trade accepted").</summary>
        public string Outcome { get; private set; }

        private PlayerInputReader _reader;
        private Inventory _inventory;

        /// <summary>The body's bag, looked up when first needed (it may be given after this is added).</summary>
        private Inventory Bag => _inventory != null ? _inventory : (_inventory = GetComponent<Inventory>());
        private readonly WindowHold _hold = new WindowHold();

        private void Awake()
        {
            _reader = GetComponent<PlayerInputReader>();
        }

        private void OnDisable()
        {
            Close();
        }

        private void Update()
        {
            if (Showing != Page.Closed)
            {
                TickOpen();
                return;
            }
            if (_reader == null || !_reader.TakesNewPresses || !InteractKey.Tapped || Conversation.HasTheKeys || IsDead)
            {
                return;
            }
            NpcTalk npc = InReach(out _);
            if (npc != null)
            {
                Talk(npc);
            }
        }

        /// <summary>A dead player neither talks nor trades.</summary>
        private bool IsDead => TryGetComponent(out PlayerVitals vitals) && vitals.IsDead;

        /// <summary>The NPC the player would talk to now (the one looked at most directly in reach), or null, with how directly.</summary>
        public NpcTalk InReach(out float bestDot)
        {
            NpcTalk best = null;
            bestDot = float.MinValue;
            foreach (NpcTalk npc in FindObjectsByType<NpcTalk>(FindObjectsSortMode.None))
            {
                if (npc != null && npc.CanTalk && npc.transform != transform
                    && InteractionReach.CanReach(npc.Centre, transform, ReachMetres, LookDot, out float dot) && dot > bestDot)
                {
                    best = npc;
                    bestDot = dot;
                }
            }
            return best;
        }

        /// <summary>
        /// Opens the talk with <paramref name="npc"/>: he greets the player (with <paramref name="greeting"/>, where a test picks which of
        /// his lines). Public so a test can start one.
        /// </summary>
        public void Talk(NpcTalk npc, string greeting = null)
        {
            Current = npc;
            npc.Introduced = true;   // his name is known to this player from now on (over his head too)
            Said = greeting ?? npc.Greeting();
            Outcome = null;
            Offer.Clear();
            Showing = Page.Talking;
            Chosen = 0;
            Conversation.Began(this);
            npc.TellTalking(gameObject, true);   // he stops and faces the player
        }

        /// <summary>"Tell me about yourself": his story.</summary>
        public void AskAboutHim()
        {
            if (Current != null)
            {
                Said = Current.Story;
                Showing = Page.Talking;
                Current.ToldHisStory = true;
            }
        }

        /// <summary>Answer <paramref name="index"/> has been taken with him before: shown greyed out, still there to take again.</summary>
        public bool Spent(int index) => !Asked && index == AskAnswer && Current != null && Current.ToldHisStory;

        /// <summary>"Let's trade": the trade window.</summary>
        public void StartTrade()
        {
            if (Current != null)
            {
                Offer.Clear();
                Outcome = null;
                Showing = Page.Trading;
                _hold.Take(transform, this);   // the trade window is clicked through
            }
        }

        /// <summary>Out of the trade, back to the talk (Tab in the trade window, as Steam's closes to the chat).</summary>
        public void BackToTalk()
        {
            if (Current != null && !Waiting)
            {
                Showing = Page.Talking;
                _hold.Give();
            }
        }

        public void Close()
        {
            if (Showing == Page.Closed)
            {
                return;
            }
            bool threatened = Threatening;
            Showing = Page.Closed;
            if (Current != null)
            {
                Current.TellTalking(gameObject, false);   // he goes back to his wandering...
                if (threatened && Current.CanTalk)
                {
                    Current.Provoke(gameObject);   // ...or, having threatened them, turns on them
                }
            }
            Current = null;
            Offer.Clear();
            _hold.Give();
            Conversation.Ended(this);
        }

        /// <summary>Moves the orange <paramref name="step"/> answers on, rolling round past either end.</summary>
        public void MoveChoice(int step)
        {
            Chosen = Conversation.Step(Chosen, step, AnswersNow.Length);
        }

        /// <summary>Takes answer <paramref name="index"/>, as Enter takes the orange one.</summary>
        public void Answer(int index)
        {
            if (Asked)
            {
                Chosen = 0;
                if (index == YesAnswer) StartTrade();
                else Close();
                return;
            }
            Chosen = index;
            switch (index)
            {
                case TradeAnswer: StartTrade(); break;
                case AskAnswer: AskAboutHim(); break;
                case ByeAnswer: Close(); break;
            }
        }

        /// <summary>
        /// What the player has to trade: their bag, one entry an item, each as an ItemToken. Of a stack no more than one trade holds and one over, so
        /// that a stack offered from still shows there is more of it (<see cref="LeftInBag"/> says how much).
        /// </summary>
        public List<string> Mine
        {
            get
            {
                var mine = new List<string>();
                if (Bag == null)
                {
                    return mine;
                }
                foreach (Inventory.StorageSlot slot in _inventory.Storage)
                {
                    for (int i = 0; !slot.IsEmpty && i < Mathf.Clamp(slot.Count, 1, TradeOffer.MostASide + 1); i++)
                    {
                        mine.Add(ItemToken.Write(slot.ItemId, slot.InstanceData));
                    }
                }
                return mine;
            }
        }

        /// <summary>How many of <paramref name="token"/> are in the player's bag and not in the offer.</summary>
        public int LeftInBag(string token)
        {
            int left = 0;
            if (Bag != null)
            {
                foreach (Inventory.StorageSlot slot in _inventory.Storage)
                {
                    if (!slot.IsEmpty && ItemToken.Write(slot.ItemId, slot.InstanceData) == token) left += Mathf.Max(1, slot.Count);
                }
            }
            foreach (string offered in Offer.Yours)
            {
                if (offered == token) left--;
            }
            return left;
        }

        /// <summary>What he has to trade.</summary>
        public IList<string> His => Current != null ? Current.Stock : new List<string>();

        public bool PutMine(int index) => Put(Mine, index, true);

        public bool PutHis(int index) => Put(His, index, false);

        private bool Put(IList<string> have, int index, bool yours)
        {
            if (Waiting)
            {
                return false;
            }
            bool put = Offer.Put(have, index, yours);
            Outcome = put ? null : "The offer is full";   // (what was said of the offer before is not said of this one)
            return put;
        }

        public bool TakeBack(int index, bool yours)
        {
            if (Waiting || !Offer.TakeBack(index, yours))
            {
                return false;
            }
            Outcome = null;
            return true;
        }

        /// <summary>
        /// "Make offer": what the player gives comes out of their bag now, and the trade is put to him; when he accepts (always, for now) what
        /// they asked for goes into their bag. Refused (he no longer has it), what they gave comes back.
        /// </summary>
        public void MakeOffer()
        {
            if (Current == null || Waiting || Offer.IsEmpty || Bag == null)
            {
                return;
            }
            Offer.KeepTo(Mine, His);
            if (Offer.IsEmpty)
            {
                return;
            }
            if (FreeSlotsAfterGiving(Offer.Yours.Count) < Offer.Theirs.Count)
            {
                Outcome = "Not enough room in your bag";
                return;
            }
            string[] give = Offer.Yours.ToArray();
            string[] take = Offer.Theirs.ToArray();
            if (give.Length > take.Length && His.Count - take.Length + give.Length > CarriedLoot.Most)
            {
                Outcome = "He can't carry that much";
                return;
            }
            string unwilling = Current.WhyNot(give, take);
            if (unwilling != null)
            {
                Outcome = unwilling;
                return;
            }
            foreach (string token in give)
            {
                _inventory.TakeFromStorage(token, out _);
            }
            Waiting = true;
            Outcome = "Waiting...";
            Current.Trade(give, take, accepted =>
            {
                Waiting = false;
                if (_inventory == null)
                {
                    return;   // (the session ended first, and the body with it)
                }
                foreach (string token in accepted ? take : give)
                {
                    _inventory.AddOrSetDown(ItemToken.IdOf(token), ItemToken.DataOf(token));   // (one of a stack given frees no slot for what is taken)
                }
                Outcome = accepted ? "Trade accepted" : "Trade fell through";
                Offer.Clear();
            });
        }

        /// <summary>Empty bag slots once <paramref name="giving"/> items have left it (a rough count: a stack given whole frees its slot).</summary>
        private int FreeSlotsAfterGiving(int giving)
        {
            int free = 0;
            foreach (Inventory.StorageSlot slot in _inventory.Storage)
            {
                if (slot.IsEmpty) free++;
            }
            return free + giving;
        }

        private void TickOpen()
        {
            if (Current == null || IsDead || !Current.CanTalk || (Current.transform.position - transform.position).sqrMagnitude > ReachMetres * ReachMetres * 4.0f)
            {
                Close();
                return;
            }
            GameControls controls = GameControls.Now;
            // Escape (a controller's Start), or E, the key that opened it; not a controller's B, which is a dash, and in the talk the body moves on
            if ((Showing == Page.Trading ? controls.Cancel.Pressed : controls.Pause.Pressed) || InteractKey.Tapped)
            {
                if (Showing == Page.Trading)
                {
                    BackToTalk();
                    return;
                }
                Close();
                return;
            }
            if (Showing == Page.Talking)
            {
                if (Threatening)
                {
                    if (controls.Confirm.Pressed) Close();   // going on from his threat: the window goes, and he comes at them
                    return;
                }
                if (controls.ChoiceUp.Pressed) MoveChoice(-1);
                if (controls.ChoiceDown.Pressed) MoveChoice(1);
                if (controls.Confirm.Pressed) Answer(Chosen);
            }
            else
            {
                Offer.KeepTo(Mine, His);
            }
        }
    }
}
