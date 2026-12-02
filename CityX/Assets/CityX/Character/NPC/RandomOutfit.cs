using System.Collections.Generic;
using CityX.Items;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A HOBO DRESSED AT RANDOM (docs/HOBO_TALK.md; owner, 2026-11-27: "make their outfits randomized with the skins i drew staying the same under
    /// but make the outfits randomized from a selection of all the different clothing items the various hobos have equipped now, but make it so
    /// only the bald guy can have the hood on version of the browncoat or blackcoat"). His painted skin, hair and beard are his look's; for each
    /// slot (gloves, shirt, coat, trousers, shoes) one of what any hobo wears there is put on, picked by his persona, so every machine dresses him
    /// the same. A slot some hobo goes without (hobo4 wears no shirt) may come up empty. Put on as the swordsman's clothes are
    /// (SwordsmanBrain.PutOnClothes): worn under his body, lootable from it when he falls.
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

        [Tooltip("The hairstyles he may have, one picked by his persona; empty for his look's own alone.")]
        public string[] HairStyles = new string[0];

        /// <summary>The coats whose hood goes up (IHooded).</summary>
        public static readonly string[] HoodedCoats = { ItemRegistry.BrownCoat, ItemRegistry.BlackCoat };

        /// <summary>What he has on, once dressed.</summary>
        public string[] Worn { get; private set; } = new string[0];

        public bool HoodIsUp { get; private set; }

        private NpcPersona _persona;

        private void Awake()
        {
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
            if (chosen.Exists(IsHoodie))
            {
                chosen.RemoveAll(ItemRegistry.IsCoat);
            }
            return chosen.ToArray();
        }

        private static bool IsHoodie(string itemId) => System.Array.Exists(HoodieColourways.All, hoodie => hoodie.ItemId == itemId);

        /// <summary>Whether he wears the hood up: only a look that may, in a coat that has one, half the time.</summary>
        public static bool HoodUpFor(int seed, bool mayHoodUp, string[] worn)
        {
            if (!mayHoodUp)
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

        /// <summary>The hairstyle for <paramref name="seed"/>, each as likely; null to keep his look's own.</summary>
        public static string HairFor(string[] styles, int seed) =>
            styles == null || styles.Length == 0 ? null : styles[NpcPersona.Pick(seed, NpcPersona.HairSalt, styles.Length)];

        private void Dress(NpcPersona persona)
        {
            persona.SettledNow -= Dress;
            string hair = HairFor(HairStyles, persona.Seed);
            if (hair != null)
            {
                GetComponentInChildren<CharacterHair>()?.SetStyle(hair);
            }
            Worn = Choose(Slots, persona.Seed);
            HoodIsUp = HoodUpFor(persona.Seed, MayHoodUp, Worn);
            foreach (string id in Worn)
            {
                int at = System.Array.IndexOf(ItemIds, id);
                GameObject prefab = at >= 0 && at < Prefabs.Length ? Prefabs[at] : null;
                if (prefab == null)
                {
                    continue;
                }
                GameObject worn = Instantiate(prefab, transform, false);
                worn.name = prefab.name;
                worn.GetComponent<IEquippableItem>()?.OnEquip(gameObject, ItemInstanceData.None);
                if (HoodIsUp)
                {
                    worn.GetComponent<IHooded>()?.SetHood(true);
                }
            }
        }
    }
}
