using CityX.Items;

namespace CityX.Wearables
{
    /// <summary>
    /// A short-sleeved tee, worn as a "top": Meshy's shirt cut off its mannequin and fitted to this body in Blender (TShirtBuilder), with a
    /// flat front and back so a design prints cleanly on it. Every printed shirt (the Blood Raven T-Shirt, ...) and the long-sleeved shirts are
    /// this same component with their own mesh, texture and item. A design pressed at the heat press shows on any of them
    /// (<see cref="PrintableTop"/>).
    /// </summary>
    public sealed class TShirt : PrintableTop
    {
        protected override string DefaultItemId => ItemRegistry.TShirt;
    }
}
