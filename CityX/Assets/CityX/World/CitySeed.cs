namespace CityX.World
{
    /// <summary>
    /// The seed of the game's own city: the one number the scenes, the editor tools and the tests all build from. A change to how the city
    /// is generated rerolls it here (CLAUDE.md), and the scenes are rebuilt to take it; or, where the city is one worth keeping, raises
    /// <see cref="PlanRevision"/>.
    /// </summary>
    public static class CitySeed
    {
        public const int Default = 33294469;

        /// <summary>
        /// Which laying-out of its cities this version of the game has. A change to how the city is generated moves buildings and
        /// renumbers them in EVERY seed's city, so whatever is saved by seed and building (a claimed room: Character/Homes/HomeBook)
        /// would be found in another building. Raised by one with such a change, where the seed itself is kept: what was saved under
        /// the laying-out before is set aside, exactly as another seed's is.
        /// 1 (2026-12-05): the monorail on a strip of its own, the lots along it cut back (docs/LAYERED_CITY_PLAN.md).
        /// 3 (2026-12-10): two more shapes of building, terraced and framed, in place of some stepped and staggered ones (docs/BUILDING_SHAPES.md).
        /// 4 (2026-12-10): the open blocks on slopes are cut level into them, in terraces (World.Plan.OpenTerraces): the ground there changed.
        /// 5 (2026-12-14): bigger lift shafts, in the buildings and at the stations.
        /// </summary>
        public const int PlanRevision = 5;

        /// <summary>
        /// The number a thing saved in a seed's city is kept under: the seed itself for the first laying-out (what was saved before
        /// there were revisions), another number for each later one.
        /// </summary>
        public static int SavedKey(int seed) => SavedKey(seed, PlanRevision);

        public static int SavedKey(int seed, int revision) => revision == 0 ? seed : unchecked(seed ^ (revision * 0x45D9F3B + 0x2C1B3C6D));
    }
}
