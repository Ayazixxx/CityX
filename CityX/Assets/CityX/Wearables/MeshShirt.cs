using CityX.Items;

namespace CityX.Wearables
{
    /// <summary>
    /// A short-sleeved shirt of netting, worn as a top (owner, 2026-12-07: "like mesh armor/fishnet shirts"; docs/MESH_SHIRT.md): the T-Shirt's
    /// own cut with a see-through texture, a diamond grid of solid threads and solid bands at the collar, the cuffs and the hem, and between
    /// the threads a sheer dark cloth the body shows through (owner: "make it less transparent it is completely clear make it like 70%"), a
    /// second layer over the first (<see cref="Sheer"/>). The body is drawn under it. Nothing is pressed on it at the heat press: there is no
    /// cloth to print on.
    /// </summary>
    public sealed class MeshShirt : SkinnedGarment
    {
        [UnityEngine.Tooltip("The sheer cloth between the threads, blended over the body (set by the builder).")]
        public UnityEngine.Material Sheer;

        public override string ItemId => ItemRegistry.MeshShirt;

        protected override UnityEngine.Material OverlayMaterial => Sheer;
    }
}
