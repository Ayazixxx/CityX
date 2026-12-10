using UnityEngine;
using Kind = CityX.World.OldGuysHouse.FurnitureKind;

namespace CityX.World
{
    /// <summary>A shower as its water runs, in its piece's own frame: where the rose's face is, how high the floor the water lands on, and how wide it has spread there.</summary>
    public readonly struct ShowerFitting
    {
        public readonly Vector3 Rose;
        public readonly float Floor;
        public readonly float Spread;

        public ShowerFitting(Vector3 rose, float floor, float spread)
        {
            Rose = rose;
            Floor = floor;
            Spread = spread;
        }
    }

    /// <summary>
    /// THE SHOWERS OF THE KIT (owner, 2026-12-10: "make both walk in shower types and bathtub with curtain shower types. both with running
    /// water you can press e to turn on"): the walk-in shower and the bath with a curtain each have a rose on a riser; FurnitureKit draws
    /// it where this says and the water falls from there (View.ShowerSpray). Both roses hang clear of a 2.6 m body standing under them: on
    /// the shower's tray, or perched in the bath, whose inside is narrower than the body's own metre-wide footing.
    /// </summary>
    public static class ShowerFittings
    {
        /// <summary>The walk-in shower: how wide and deep it stands, and how tall its tiled back is.</summary>
        public const float ShowerHalfWidth = 0.85f, ShowerDepth = 1.4f, ShowerHeight = 3.1f;

        /// <summary>The bath: its rim's height, and the height of the rail its curtain hangs from.</summary>
        public const float BathRim = 0.62f, BathRail = 3.5f;

        private static readonly ShowerFitting Shower = new ShowerFitting(new Vector3(0.25f, 3.0f, 0.7f), 0.11f, 0.42f);
        private static readonly ShowerFitting Bath = new ShowerFitting(new Vector3(0.5f, 3.36f, 0.48f), 0.1f, 0.3f);

        public static bool TryGet(Kind kind, out ShowerFitting fitting)
        {
            fitting = kind == Kind.Shower ? Shower : Bath;
            return kind == Kind.Shower || kind == Kind.Bathtub;
        }

        /// <summary>The fitting of the piece an item is (HomeFurniture.ItemId); false for what has no shower.</summary>
        public static bool TryGetItem(string itemId, out ShowerFitting fitting)
        {
            HomeFurniture what = HomeFurniture.Find(itemId);
            fitting = default;
            return what != null && TryGet(what.Kind, out fitting);
        }
    }
}
