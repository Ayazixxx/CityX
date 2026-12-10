using System.Collections.Generic;

namespace CityX.Items
{
    /// <summary>
    /// FURNITURE CARRIED IN THE BAG (docs/HOMES.md; owner, 2026-10-18: "furniture items you can pick up and bring back to decorate your house and
    /// room"): one item a kind, never worn or held, put down in a room of one's own. What it looks like and how much floor it takes is the World's
    /// (HomeFurniture, by the same id); here its name and how many things can be kept in it.
    /// </summary>
    public static class FurnitureItems
    {
        public const string Category = "furniture";

        public readonly struct Entry
        {
            public readonly string Id, Name;

            /// <summary>How many things (or stacks of one) it holds; 0 for a piece nothing is kept in.</summary>
            public readonly int Slots;

            public Entry(string id, string name, int slots = 0)
            {
                Id = id; Name = name; Slots = slots;
            }
        }

        public static readonly Entry[] All =
        {
            new Entry("furniture_bed", "Bed"),
            new Entry("furniture_doublebed", "Double Bed"),
            new Entry("furniture_nightstand", "Nightstand", 4),
            new Entry("furniture_dresser", "Dresser", 12),
            new Entry("furniture_wardrobe", "Wardrobe", 20),
            new Entry("furniture_desk", "Desk", 6),
            new Entry("furniture_sideboard", "Sideboard", 12),
            new Entry("furniture_fridge", "Fridge", 12),
            new Entry("furniture_counter", "Kitchen Counter", 8),
            new Entry("furniture_toychest", "Chest", 12),
            new Entry("furniture_crate", "Crate", 10),
            new Entry("furniture_locker", "Locker", 14),
            new Entry("furniture_filingcabinet", "Filing Cabinet", 10),
            new Entry("furniture_footlocker", "Footlocker", 14),
            new Entry("furniture_bookcase", "Bookcase"),
            new Entry("furniture_sofa", "Sofa"),
            new Entry("furniture_armchair", "Armchair"),
            new Entry("furniture_coffeetable", "Coffee Table"),
            new Entry("furniture_diningtable", "Dining Table"),
            new Entry("furniture_chair", "Chair"),
            new Entry("furniture_smalltable", "Side Table"),
            new Entry("furniture_television", "Television"),
            new Entry("furniture_plant", "Potted Plant"),
            new Entry("furniture_coatrack", "Coat Rack"),
            new Entry("furniture_rug", "Rug"),
            new Entry("furniture_toilet", "Toilet"),
            new Entry("furniture_basin", "Washbasin", 4),
            new Entry("furniture_bathtub", "Bathtub"),
            new Entry("furniture_shower", "Shower"),
            new Entry("furniture_sink", "Kitchen Sink", 8),
            new Entry("furniture_stove", "Stove", 4),
            new Entry("furniture_uppercabinet", "Wall Cupboard", 8),
            new Entry("furniture_shelves", "Shelves"),
            new Entry("furniture_radiator", "Radiator"),
            new Entry("furniture_workbench", "Workbench", 6),
            new Entry("furniture_mailbox", "Mailbox"),
            new Entry("furniture_mailboxbank", "Mailboxes"),
            new Entry("furniture_palletrack", "Pallet Rack"),
            new Entry("furniture_pallet", "Pallet"),
            new Entry("furniture_lathe", "Lathe"),
            new Entry("furniture_oildrum", "Oil Drum"),
        };

        private static readonly Dictionary<string, Entry> ById = Index();

        private static Dictionary<string, Entry> Index()
        {
            var byId = new Dictionary<string, Entry>();
            foreach (Entry entry in All) byId[entry.Id] = entry;
            return byId;
        }

        public static bool Is(string itemId) => itemId != null && ById.ContainsKey(itemId);

        /// <summary>How many things can be kept in <paramref name="itemId"/>; 0 for none, or no furniture.</summary>
        public static int SlotsOf(string itemId) => itemId != null && ById.TryGetValue(itemId, out Entry entry) ? entry.Slots : 0;

        public static string NameOf(string itemId) => itemId != null && ById.TryGetValue(itemId, out Entry entry) ? entry.Name : itemId;
    }
}
