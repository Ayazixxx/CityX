using CityX.Core;
using CityX.Items;

namespace CityX.Character
{
    /// <summary>A thing that can be eaten: what it is to whoever swallows it, and how much good it does one it heals.</summary>
    public readonly struct Edible
    {
        public readonly string ItemId;
        public readonly Nourishment Nourishes;

        /// <summary>What it heals on a body with the health everyone starts with, the same share of a stronger one's (PlayerVitals.AddHealShareOverTime).</summary>
        public readonly float Heal;

        /// <summary>The thing whose model is seen eaten: a full bottle goes down as the bottle emptied, what was in it splashing out.</summary>
        public readonly string LooksLike;

        public Edible(string itemId, Nourishment nourishes, float heal, string looksLike = null)
        {
            (ItemId, Nourishes, Heal, LooksLike) = (itemId, nourishes, heal, looksLike ?? itemId);
        }
    }

    /// <summary>
    /// EVERYTHING THAT IS EATEN OUT OF THE HAND (Weapons/Food/Eater; docs/SPECIES.md "Eating"). Only plastic so far, which heals a Plastivore (the owner's);
    /// how much each piece heals is mine: the bigger, the more, a bite of snapped cutlery least.
    /// </summary>
    public static class Edibles
    {
        /// <summary>Over how long a thing eaten heals, seconds.</summary>
        public const float HealSeconds = 10.0f;

        private const float Scrap = 25.0f, Cutlery = 40.0f, Bag = 40.0f, SmallBottle = 60.0f, LitreBottle = 80.0f, TwoLitres = 120.0f;

        /// <summary>In an order that never changes within a build: other players are told which one by its place here.</summary>
        private static readonly Edible[] All =
        {
            Plastic(ItemRegistry.BrokenPlasticFork, Scrap),
            Plastic(ItemRegistry.BrokenPlasticSpoon, Scrap),
            Plastic(ItemRegistry.BrokenPlasticKnife, Scrap),
            Plastic(ItemRegistry.PlasticFork, Cutlery),
            Plastic(ItemRegistry.PlasticSpoon, Cutlery),
            Plastic(ItemRegistry.PlasticKnife, Cutlery),
            Plastic(ItemRegistry.PlasticBag, Bag),
            Plastic(ItemRegistry.PlasticBottle, SmallBottle),
            Plastic(ItemRegistry.PhizzPlasticBottle, SmallBottle, ItemRegistry.PlasticBottle),
            Plastic(ItemRegistry.EmptyWaterBottle, LitreBottle),
            Plastic(ItemRegistry.WaterBottle, LitreBottle, ItemRegistry.EmptyWaterBottle),
            Plastic(ItemRegistry.TwoLitreBottle, TwoLitres),
            Plastic(ItemRegistry.PhizzTwoLitre, TwoLitres, ItemRegistry.TwoLitreBottle),
        };

        public static int Count => All.Length;

        public static Edible At(int index) => All[index];

        /// <summary>Where <paramref name="itemId"/> is in the list, or -1 for a thing nobody eats.</summary>
        public static int IndexOf(string itemId) => System.Array.FindIndex(All, edible => edible.ItemId == itemId);

        public static bool TryGet(string itemId, out Edible edible)
        {
            int at = IndexOf(itemId);
            edible = at >= 0 ? All[at] : default;
            return at >= 0;
        }

        private static Edible Plastic(string itemId, float heal, string looksLike = null) => new Edible(itemId, Nourishment.Plastic, heal, looksLike);
    }
}
