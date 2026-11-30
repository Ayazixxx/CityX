using CityX.Items;

namespace CityX.Wearables
{
    /// <summary>
    /// A pullover hoodie with its hood down and a front pocket, worn as a "top": Meshy's hoodie cut off its mannequin and fitted to this body in
    /// Blender (HoodieBuilder, docs/HOODIE.md). Every colour is this same hoodie, its grey detail tinted (HoodieColourways); a design pressed at
    /// the heat press prints on its front and back as on a T-Shirt (<see cref="PrintableTop"/>).
    /// </summary>
    public sealed class Hoodie : PrintableTop
    {
        protected override string DefaultItemId => HoodieColourways.All[0].ItemId;
    }
}
