using System.Collections.Generic;
using CityX.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CityX.Character
{
    /// <summary>
    /// A body's skills: which it has learnt (<see cref="SkillBook"/>) and what is on its bar (<see cref="Hotbar"/>), with the points spent from
    /// PlayerVitals. The input reader asks it whether a skill's key was pressed (<see cref="Pressed"/>) and whether a movement skill is known
    /// (<see cref="Knows"/>); the bar on the HUD and the skill menu read and change it.
    ///
    /// A BODY WITH NO CHARACTER KNOWS WHAT THE GAME HAD BEFORE THE TREE (every skill but Super Jump, SkillBook.AsBeforeTheTree), with the old
    /// number keys on the bar: pressing play on the city scene in the editor, and every test, plays as before the skill tree. A character from
    /// the menu gets what it saved (<see cref="Load"/>, called by CharacterIdentity).
    ///
    /// Added at runtime (PlayerInputReader.Awake, CharacterIdentity), like PlayerWetness: nothing in it is tuned in the editor, and no prefab has
    /// to be rebuilt for it. Learning skills is the owner's own business: nothing here is sent to other players (what the skills DO is, by the
    /// abilities themselves).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerSkills : MonoBehaviour
    {
        private static readonly Key[] SlotKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0,
        };

        private static PlayerSkills _local;

        private PlayerVitals _vitals;
        private MeleeAttacker _melee;

        /// <summary>What its character is: whose own skills come to it by themselves (SpeciesSkills).</summary>
        public string SpeciesKey { get; private set; } = Species.Human;

        public SkillBook Book { get; private set; } = SkillBook.AsBeforeTheTree();

        public Hotbar Bar { get; } = Hotbar.WithDefaults();

        /// <summary>Raised when anything changes: a skill learnt or forgotten, the bar, the points.</summary>
        public event System.Action Changed;

        /// <summary>
        /// The skills of the body this machine's player controls: the menu and the HUD's bar follow it. The first body to wake claims it; on a
        /// server the body this player owns takes it over (NetworkedPlayerIdentity), and a body owned by somebody else gives it up.
        /// </summary>
        public static PlayerSkills Local
        {
            get => _local != null ? _local : null;
            set => _local = value;
        }

        /// <summary>The body's skills, added the first time anything asks.</summary>
        public static PlayerSkills On(GameObject body)
        {
            if (body == null)
            {
                return null;
            }
            PlayerSkills skills = body.GetComponent<PlayerSkills>();
            return skills != null ? skills : body.AddComponent<PlayerSkills>();
        }

        private void Awake()
        {
            _melee = GetComponent<MeleeAttacker>();
            Bar.Changed += RaiseChanged;
            Bind();
            if (Local == null)
            {
                Local = this;
            }
        }

        /// <summary>Hears of the body's new levels. Public and idempotent, for tests where Awake never runs.</summary>
        public void Bind()
        {
            if (Vitals != null)
            {
                Vitals.Levelled -= TakeWhatTheLevelGives;
                Vitals.Levelled += TakeWhatTheLevelGives;
            }
        }

        private void OnDestroy()
        {
            if (Vitals != null)
            {
                Vitals.Levelled -= TakeWhatTheLevelGives;
            }
            if (_local == this)
            {
                _local = null;
            }
        }

        /// <summary>Unspent skill points (PlayerVitals keeps them with the level and the stat points).</summary>
        public int Points => Vitals != null ? Vitals.SkillPoints : 0;

        private PlayerVitals Vitals => _vitals != null ? _vitals : (_vitals = GetComponent<PlayerVitals>());

        /// <summary>Sets the unspent skill points (the console; never below zero).</summary>
        public void SetPoints(int points)
        {
            if (Vitals == null)
            {
                return;
            }
            Vitals.SkillPoints = Mathf.Max(0, points);
            RaiseChanged();
        }

        public bool Knows(string id) => Book.Knows(id);

        /// <summary>Why a star cannot be learnt now (None: it can).</summary>
        public SkillBook.Refusal WhyNot(string id) => Book.WhyNot(id, Points);

        /// <summary>Learns a skill, paying its point, and puts it in the first empty slot if it goes on the bar.</summary>
        public SkillBook.Refusal TryLearn(string id)
        {
            int points = Points;
            SkillBook.Refusal refusal = Book.TryLearn(id, ref points);
            if (refusal != SkillBook.Refusal.None)
            {
                return refusal;
            }
            if (Vitals != null)
            {
                Vitals.SkillPoints = points;
            }
            Bar.PlaceInFirstEmpty(id);
            RaiseChanged();
            return refusal;
        }

        /// <summary>A skill's rank: 0 not learnt, 1 once learnt, more for each rank bought.</summary>
        public int RankOf(string id) => Book.RankOf(id);

        /// <summary>Why a learnt skill cannot go up a rank now (None: it can).</summary>
        public SkillBook.Refusal WhyNotRankUp(string id) => Book.WhyNotRankUp(id, Points);

        /// <summary>Raises a learnt skill a rank, paying its point.</summary>
        public SkillBook.Refusal TryRankUp(string id)
        {
            int points = Points;
            SkillBook.Refusal refusal = Book.TryRankUp(id, ref points);
            if (refusal != SkillBook.Refusal.None)
            {
                return refusal;
            }
            if (Vitals != null)
            {
                Vitals.SkillPoints = points;
            }
            RaiseChanged();
            return refusal;
        }

        /// <summary>Forgets every skill but vaulting and its species' own, and gives the points back (a respec: free for now, GAME_DESIGN.md).</summary>
        public int ResetAll()
        {
            int refunded = Book.ResetAll();
            if (Vitals != null)
            {
                Vitals.SkillPoints += refunded;
            }
            ClearWhatIsNotKnown();
            RaiseChanged();
            return refunded;
        }

        /// <summary>Learns everything there is, free (the console's /skills all).</summary>
        public void LearnEverything()
        {
            var ids = new List<string>(Book.Learnt);
            foreach (SkillNode node in SkillCatalog.RealSkills())
            {
                ids.Add(node.Id);
            }
            Book.SetLearnt(ids);
            RaiseChanged();
        }

        /// <summary>Puts a learnt skill that goes on the bar, or an item that does (a drink, food), into a slot. False for anything else.</summary>
        public bool PutOnBar(int slot, string id)
        {
            if (!Book.Knows(id) && !Hotbar.IsBarItem(id))
            {
                return false;
            }
            return Bar.Put(slot, id);
        }

        public bool ClearSlot(int slot) => Bar.Clear(slot);

        // --- the keys ---

        /// <summary>The key a slot is on: 1 to 9, then 0.</summary>
        public static Key KeyFor(int slot) => SlotKeys[Mathf.Clamp(slot, 0, Hotbar.SlotCount - 1)];

        /// <summary>The button of the slot holding this skill (its number key, or a controller's shoulder and face button) was pressed this frame, and the skill is learnt.</summary>
        public bool Pressed(string id, GameControls controls)
        {
            int slot = SlotFor(id, controls);
            return slot >= 0 && controls.Slot(slot).Pressed;
        }

        /// <summary>The button of the slot holding this skill is down (the sword spin charges while it is held).</summary>
        public bool Held(string id, GameControls controls)
        {
            int slot = SlotFor(id, controls);
            return slot >= 0 && controls.Slot(slot).Held;
        }

        private int SlotFor(string id, GameControls controls)
        {
            if (controls == null || !Book.Knows(id))
            {
                return -1;
            }
            return Bar.SlotOf(id);
        }

        /// <summary>Learnt, and nothing stops it right now that the bar can show: the sword's techniques need a sword in hand.</summary>
        public bool CanUseNow(string id)
        {
            if (Hotbar.IsBarItem(id))
            {
                // A drink or a thing to eat: there is one in the bag or the hand.
                var inventory = GetComponent<Inventory>();
                return inventory != null && (inventory.CountInStorage(id) > 0 || inventory.EquippedItemId(inventory.ActiveWeaponSlot) == id);
            }
            SkillNode node = SkillCatalog.Find(id);
            if (node == null || !Book.Knows(id))
            {
                return false;
            }
            if (node.NeedsSword)
            {
                if (_melee == null)
                {
                    _melee = GetComponent<MeleeAttacker>();
                }
                return _melee != null && _melee.EquippedWeapon != null && _melee.EquippedWeapon.MovesetId == ComboChain.Sword;
            }
            return true;
        }

        // --- what comes with the level ---

        /// <summary>A species' own skills at the level there is now: a new one is said, and goes in the first empty slot of the bar if it is one to cast.</summary>
        private void TakeWhatTheLevelGives()
        {
            Book.SetGiven(SpeciesSkills.At(SpeciesKey, Vitals.Level));
            TellOfNewGifts();
            ClearWhatIsNotKnown();
            RaiseChanged();
        }

        /// <summary>The species' own skills this character has been told of.</summary>
        private readonly HashSet<string> _toldOf = new HashSet<string>();

        /// <summary>
        /// Every skill of the species' own it knows and has not been told of: said, and put on the bar. Not only at the level itself: a character
        /// may have been past it before there was such a skill.
        /// </summary>
        private void TellOfNewGifts()
        {
            foreach (SpeciesSkills.Gift gift in SpeciesSkills.Of(SpeciesKey))
            {
                if (gift.FromBirth || !Book.Knows(gift.Skill) || !_toldOf.Add(gift.Skill))
                {
                    continue;
                }
                int slot = Bar.SlotOf(gift.Skill) >= 0 ? Bar.SlotOf(gift.Skill) : Bar.PlaceInFirstEmpty(gift.Skill);
                string name = SkillCatalog.Find(gift.Skill).Name;
                Homes.Say(slot >= 0 ? $"Level {gift.Level}: you have learnt {name}. It is on key {Hotbar.KeyLabel(slot)}." : $"Level {gift.Level}: you have learnt {name}.");
            }
        }

        /// <summary>Takes skills that are not known off the bar (never a drink or food on it).</summary>
        private void ClearWhatIsNotKnown()
        {
            for (int slot = 0; slot < Hotbar.SlotCount; slot++)
            {
                if (Bar[slot] != null && !Book.Knows(Bar[slot]) && !Hotbar.IsBarItem(Bar[slot]))
                {
                    Bar.Clear(slot);
                }
            }
        }

        // --- the save ---

        /// <summary>
        /// A star the game took out of the trees (SkillCatalog.Retired), or one paid for that its species knows by itself, gives back the point it
        /// was learnt with; the next save no longer has it.
        /// </summary>
        private void RefundTheUnneeded(IEnumerable<string> learnt)
        {
            if (learnt == null || Vitals == null)
            {
                return;
            }
            foreach (string id in learnt)
            {
                if (System.Array.IndexOf(SkillCatalog.Retired, id) >= 0 || Book.IsGiven(id))
                {
                    Vitals.SkillPoints += SkillCatalog.LearnCost;
                }
            }
        }

        /// <summary>
        /// Takes a character's skills from its save. A save from before the skill tree (SkillsVersion 0) keeps everything it could already use
        /// and the old number keys; a newer one has what it learnt and its own bar.
        /// </summary>
        public void Load(CharacterSave save)
        {
            if (save == null)
            {
                return;
            }
            SpeciesKey = Species.OrHuman(save.Species);
            _toldOf.Clear();
            _toldOf.UnionWith(save.SpeciesSkillsToldOf);
            if (save.SkillsVersion < CharacterSave.CurrentSkillsVersion)
            {
                Book = SkillBook.AsBeforeTheTree();
                Bar.Load(SkillCatalog.DefaultBar);
            }
            else
            {
                var book = new SkillBook(SpeciesSkills.At(SpeciesKey, save.Level));
                book.SetLearnt(save.LearnedSkills);
                var ranks = new List<KeyValuePair<string, int>>();
                if (save.SkillRanks != null)
                {
                    foreach (SkillRankEntry entry in save.SkillRanks)
                    {
                        ranks.Add(new KeyValuePair<string, int>(entry.Id, entry.Rank));
                    }
                }
                book.SetRanks(ranks);
                Book = book;
                RefundTheUnneeded(save.LearnedSkills);
                Bar.Load(save.Hotbar);
                ClearWhatIsNotKnown();
                TellOfNewGifts();
            }
            RaiseChanged();
        }

        /// <summary>Writes what is learnt and the bar onto the save.</summary>
        public void Save(CharacterSave save)
        {
            if (save == null)
            {
                return;
            }
            save.SkillsVersion = CharacterSave.CurrentSkillsVersion;
            save.LearnedSkills = new List<string>(Book.Learnt);
            save.LearnedSkills.RemoveAll(Book.IsGiven);
            save.LearnedSkills.Sort(System.StringComparer.Ordinal);
            save.SkillRanks = new List<SkillRankEntry>();
            foreach (KeyValuePair<string, int> rank in Book.Ranks)
            {
                save.SkillRanks.Add(new SkillRankEntry(rank.Key, rank.Value));
            }
            save.SkillRanks.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            save.Hotbar = Bar.ToList();
            save.SpeciesSkillsToldOf = new List<string>(_toldOf);
            save.SpeciesSkillsToldOf.Sort(System.StringComparer.Ordinal);
        }

        private void RaiseChanged() => Changed?.Invoke();
    }
}
