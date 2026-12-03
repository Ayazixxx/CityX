using System.Collections.Generic;
using CityX.Items;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A HOBO DRESSED AT RANDOM (docs/HOBO_TALK.md; owner, 2026-11-27: "make their outfits randomized with the skins i drew staying the same under
    /// but make the outfits randomized from a selection of all the different clothing items the various hobos have equipped now, but make it so
    /// only the bald guy can have the hood on version of the browncoat or blackcoat"). His painted skin, hair and beard are his look's; for each
    /// slot (gloves, shirt, coat, trousers, shoes) one of what any hobo wears there is put among his things (CarriedLoot), picked by his persona, so
    /// every machine dresses him the same. A slot some hobo goes without (hobo4 wears no shirt) may come up empty.
    ///
    /// HE WEARS WHAT HE HAS (owner, 2026-12-02: "same with clothes they will equip what they have so you can take their old ones and give them new
    /// ones"): what is on him follows from the list as it changes (NpcGear.Worn), till he falls. Each piece is worn as the player wears it, under his
    /// body, so it goes when he goes.
    /// </summary>
    [RequireComponent(typeof(NpcPersona))]
    public sealed class RandomOutfit : MonoBehaviour
    {
        /// <summary>One slot's choices: item ids, an empty one for going without.</summary>
        [System.Serializable]
        public struct Slot
        {
            public string Key;
            public string[] Options;
        }

        public Slot[] Slots = new Slot[0];

        [Tooltip("Each item a slot may pick, and its prefab (the inventory's), in the same order.")]
        public string[] ItemIds = new string[0];
        public GameObject[] Prefabs = new GameObject[0];

        [Tooltip("May wear a coat's hood up: the bald look alone, until the hair no longer clips through it (the owner).")]
        public bool MayHoodUp;

        /// <summary>The coats whose hood goes up (IHooded).</summary>
        public static readonly string[] HoodedCoats = { ItemRegistry.BrownCoat, ItemRegistry.BlackCoat };

        /// <summary>What he has on, once dressed.</summary>
        public string[] Worn { get; private set; } = new string[0];

        public bool HoodIsUp { get; private set; }

        private struct Piece
        {
            public string Token;
            public GameObject Model;
        }

        private readonly List<Piece> _on = new List<Piece>();
        private NpcPersona _persona;
        private CarriedLoot _carried;
        private PlayerVitals _vitals;
        private CorpseLoot _loot;
        private bool _dressed;

        private void Awake()
        {
            _vitals = GetComponent<PlayerVitals>();
            _loot = GetComponent<CorpseLoot>();
            _carried = GetComponent<CarriedLoot>();
            if (_carried == null)
            {
                _carried = gameObject.AddComponent<CarriedLoot>();
            }
            _carried.Changed += OnCarriedChanged;
            _persona = GetComponent<NpcPersona>();
            _persona.SettledNow += Dress;
            if (_persona.Settled)
            {
                Dress(_persona);
            }
        }

        private void OnDestroy()
        {
            if (_persona != null)
            {
                _persona.SettledNow -= Dress;
            }
            if (_carried != null)
            {
                _carried.Changed -= OnCarriedChanged;
            }
        }

        /// <summary>
        /// For <paramref name="seed"/>: one of each slot's options (empty ones left out). A hoodie is worn without a coat over it (owner, 2026-12-01:
        /// "make it so hobos wear either parka or hoodie not both").
        /// </summary>
        public static string[] Choose(Slot[] slots, int seed)
        {
            var chosen = new List<string>();
            for (int i = 0; i < slots.Length; i++)
            {
                string[] options = slots[i].Options;
                if (options == null || options.Length == 0)
                {
                    continue;
                }
                string pick = options[NpcPersona.Pick(seed, NpcPersona.OutfitSalt + i * 7919, options.Length)];
                if (!string.IsNullOrEmpty(pick))
                {
                    chosen.Add(pick);
                }
            }
            if (chosen.Exists(NpcGear.IsHoodie))
            {
                chosen.RemoveAll(ItemRegistry.IsCoat);
            }
            return chosen.ToArray();
        }

        /// <summary>Whether he wears the hood up: only a look that may, in a coat that has one and with nothing else on his head, half the time.</summary>
        public static bool HoodUpFor(int seed, bool mayHoodUp, string[] worn)
        {
            if (!mayHoodUp || System.Array.Exists(worn, id => ItemRegistry.TryGet(id, out ItemDefinition definition) && definition.EquipSlot == EquipSlots.Helmet))
            {
                return false;
            }
            foreach (string id in worn)
            {
                if (System.Array.IndexOf(HoodedCoats, id) >= 0)
                {
                    return NpcPersona.Pick(seed, NpcPersona.HoodSalt, 2) == 1;
                }
            }
            return false;
        }

        /// <summary>His persona is settled: his picks go among his things, after his weapon, unless the session has said what he carries already.</summary>
        private void Dress(NpcPersona persona)
        {
            persona.SettledNow -= Dress;
            _dressed = true;
            if (!_carried.Heard)
            {
                int after = _carried.Items.Count > 0 && MeleeRanking.IsWeapon(ItemToken.IdOf(_carried.Items[0])) ? 1 : 0;
                _carried.Insert(after, Choose(Slots, persona.Seed));
            }
            Wear();
        }

        private void OnCarriedChanged()
        {
            if (_dressed && (_vitals == null || !_vitals.IsDead))   // (a body is undressed by whoever searches it, and puts nothing else on)
            {
                Wear();
            }
        }

        /// <summary>Off with what he no longer has, on with what he has now.</summary>
        private void Wear()
        {
            List<string> wanted = NpcGear.Worn(_carried.Items).ConvertAll(index => _carried.Items[index]);
            if (_loot != null)
            {
                wanted.RemoveAll(_loot.IsTaken);   // (he fell and was searched before this machine had him)
            }
            string[] worn = wanted.ConvertAll(ItemToken.IdOf).ToArray();
            bool hoodUp = HoodUpFor(_persona.Seed, MayHoodUp, worn);
            OutfitChange.Begin();
            try
            {
                Change(wanted, hoodUp);
            }
            finally
            {
                OutfitChange.End();
            }
            Worn = worn;
            HoodIsUp = hoodUp;
        }

        private void Change(List<string> wanted, bool hoodUp)
        {
            for (int i = _on.Count - 1; i >= 0; i--)
            {
                if (!wanted.Remove(_on[i].Token))
                {
                    if (_on[i].Model != null)
                    {
                        _on[i].Model.GetComponent<IEquippableItem>()?.OnUnequip(gameObject);
                    }
                    _on.RemoveAt(i);
                }
            }
            foreach (string token in wanted)
            {
                string id = ItemToken.IdOf(token);
                int at = System.Array.IndexOf(ItemIds, id);
                GameObject prefab = at >= 0 && at < Prefabs.Length && Prefabs[at] != null ? Prefabs[at] : Inventory.FindPrefab(id);
                GameObject model = null;
                if (prefab != null)
                {
                    model = Instantiate(prefab, transform, false);
                    model.name = prefab.name;
                    model.GetComponent<IEquippableItem>()?.OnEquip(gameObject, ItemToken.DataOf(token));
                }
                _on.Add(new Piece { Token = token, Model = model });
            }
            foreach (Piece piece in _on)
            {
                IHooded hooded = piece.Model != null ? piece.Model.GetComponent<IHooded>() : null;
                hooded?.SetHood(hoodUp);
            }
        }
    }
}
