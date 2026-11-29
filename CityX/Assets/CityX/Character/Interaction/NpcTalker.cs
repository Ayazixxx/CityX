using System.Collections.Generic;
using CityX.Items;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// TALKING TO AN NPC AND TRADING WITH HIM (docs/HOBO_TALK.md; owner, 2026-11-27): a tap of E on one (<see cref="NpcTalk"/>) opens the talk:
    /// his greeting, and the player's answers "Let's trade" and "Tell me about yourself" (keys 1 and 2, or a click). The trade is Steam's trade
    /// window in our items (UI's TradeWindowView): the player's bag and his things, each a click to put on the table or take back, then "Make offer";
    /// he always accepts for now. While either is open the controls are the window's (<see cref="WindowHold"/>); Tab, Space or walking away closes.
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

        public NpcTalk Current { get; private set; }

        /// <summary>What he said last: his greeting, or his story once asked.</summary>
        public string Said { get; private set; }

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
            if (_reader == null || !_reader.TakesNewPresses || !InteractKey.Tapped)
            {
                return;
            }
            NpcTalk npc = InReach(out _);
            if (npc != null)
            {
                Talk(npc);
            }
        }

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

        /// <summary>Opens the talk with <paramref name="npc"/>: he greets the player. Public so a test can start one.</summary>
        public void Talk(NpcTalk npc)
        {
            Current = npc;
            Said = npc.Greeting();
            Outcome = null;
            Offer.Clear();
            Showing = Page.Talking;
            _hold.Take(transform, this);
            npc.TellTalking(gameObject, true);   // he stops and faces the player
        }

        /// <summary>"Tell me about yourself": his story.</summary>
        public void AskAboutHim()
        {
            if (Current != null)
            {
                Said = Current.Story;
                Showing = Page.Talking;
            }
        }

        /// <summary>"Let's trade": the trade window.</summary>
        public void StartTrade()
        {
            if (Current != null)
            {
                Offer.Clear();
                Outcome = null;
                Showing = Page.Trading;
            }
        }

        /// <summary>Out of the trade, back to the talk (Tab in the trade window, as Steam's closes to the chat).</summary>
        public void BackToTalk()
        {
            if (Current != null && !Waiting)
            {
                Showing = Page.Talking;
            }
        }

        public void Close()
        {
            if (Showing == Page.Closed)
            {
                return;
            }
            Showing = Page.Closed;
            if (Current != null)
            {
                Current.TellTalking(gameObject, false);   // he goes back to his wandering
            }
            Current = null;
            Offer.Clear();
            _hold.Give();
        }

        /// <summary>What the player has to trade: their bag, one entry an item.</summary>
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
                    for (int i = 0; !slot.IsEmpty && i < Mathf.Max(1, slot.Count); i++)
                    {
                        mine.Add(slot.ItemId);
                    }
                }
                return mine;
            }
        }

        /// <summary>What he has to trade.</summary>
        public IList<string> His => Current != null ? Current.Stock : new List<string>();

        public bool PutMine(int index) => !Waiting && Offer.Put(Mine, index, true);

        public bool PutHis(int index) => !Waiting && Offer.Put(His, index, false);

        public bool TakeBack(int index, bool yours) => !Waiting && Offer.TakeBack(index, yours);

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
            var gone = new List<(string, ItemInstanceData)>();
            foreach (string id in give)
            {
                if (_inventory.RemoveFromStorage(id, 1, out ItemInstanceData data))
                {
                    gone.Add((id, data));
                }
            }
            Waiting = true;
            Outcome = "Waiting...";
            Current.Trade(give, take, accepted =>
            {
                Waiting = false;
                if (accepted)
                {
                    foreach (string id in take)
                    {
                        _inventory.AddItem(id, 1);
                    }
                    Outcome = "Trade accepted";
                }
                else
                {
                    foreach ((string id, ItemInstanceData data) in gone)
                    {
                        _inventory.AddItem(id, 1, data);
                    }
                    Outcome = "Trade fell through";
                }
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
            if (Current == null || !Current.CanTalk || (Current.transform.position - transform.position).sqrMagnitude > ReachMetres * ReachMetres * 4.0f)
            {
                Close();
                return;
            }
            GameControls controls = GameControls.Now;
            if (controls.Cancel.Pressed || InteractKey.Tapped)   // Escape (a controller's B), or E, the key that opened it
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
                if (controls.Slot(0).Pressed) StartTrade();
                if (controls.Slot(1).Pressed) AskAboutHim();
            }
            else
            {
                Offer.KeepTo(Mine, His);
            }
        }
    }
}
