using System.Collections.Generic;
using CityX.Items;

namespace CityX.Character
{
    /// <summary>
    /// WHAT A HOBO WEARS AND FIGHTS WITH, OF WHAT HE CARRIES (docs/HOBO_TALK.md; owner, 2026-12-02: "they will use whatever is strongest as their
    /// primary. and same with clothes they will equip what they have so you can take their old ones and give them new ones if you want them to wear the
    /// new ones"). Decided from the list alone, so every machine with the same list dresses and arms him the same. Plain.
    /// </summary>
    public static class NpcGear
    {
        public const string Weapon = "weapon", Wearing = "wearing";

        private const string CoatPlace = "coat";

        /// <summary>
        /// Which of <paramref name="items"/> he has on: the first there is for each place, so he keeps what he wears until it is taken from him. A coat
        /// goes over a shirt; a hoodie and a coat are never worn together (owner, 2026-12-01), and the one he had first stays on.
        /// </summary>
        public static List<int> Worn(IList<string> items)
        {
            var worn = new List<int>();
            var taken = new HashSet<string>();
            bool hoodie = false;
            for (int i = 0; i < items.Count; i++)
            {
                string id = ItemToken.IdOf(items[i]);
                if (!ItemRegistry.TryGet(id, out ItemDefinition definition) || !definition.IsWearable)
                {
                    continue;
                }
                bool isHoodie = IsHoodie(id), isCoat = ItemRegistry.IsCoat(id);
                string place = isCoat ? CoatPlace : definition.EquipSlot;
                if (taken.Contains(place) || (isHoodie && taken.Contains(CoatPlace)) || (isCoat && hoodie))
                {
                    continue;
                }
                taken.Add(place);
                hoodie |= isHoodie;
                worn.Add(i);
            }
            return worn;
        }

        public static bool IsHoodie(string itemId) => System.Array.Exists(HoodieColourways.All, hoodie => hoodie.ItemId == itemId);

        /// <summary>The strongest melee weapon he carries (MeleeRanking), the first of its kind; -1 when he has none and fights with his fists.</summary>
        public static int WeaponOf(IList<string> items)
        {
            int best = -1, bestPlace = int.MaxValue;
            for (int i = 0; i < items.Count; i++)
            {
                int place = MeleeRanking.PlaceOf(ItemToken.IdOf(items[i]));
                if (place >= 0 && place < bestPlace)
                {
                    best = i;
                    bestPlace = place;
                }
            }
            return best;
        }

        /// <summary>What he uses each of them for (<see cref="Weapon"/>, <see cref="Wearing"/>), null for what is only carried: the trade window's small print.</summary>
        public static string[] UsesOf(IList<string> items)
        {
            var uses = new string[items.Count];
            foreach (int i in Worn(items))
            {
                uses[i] = Wearing;
            }
            int weapon = WeaponOf(items);
            if (weapon >= 0)
            {
                uses[weapon] = Weapon;
            }
            return uses;
        }
    }
}
