using CityX.Items;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>Two states of a thing told apart without writing them out (ItemInstanceData.IsSameAs): a hobo's weapon is asked about every frame.</summary>
    public sealed class ItemInstanceDataTests
    {
        [Test]
        public void EveryPartOfAStateTellsItFromAnother()
        {
            var state = new ItemInstanceData
            {
                HasDurability = true, Durability = 3, HasAmmo = true, Magazine = 12, Reserve = 60, HasContents = true, Contents = 1.5f, DesignId = "a1",
            };
            ItemInstanceData same = state;
            Assert.IsTrue(state.IsSameAs(same));
            Assert.IsTrue(ItemInstanceData.None.IsSameAs(default));
            Assert.IsFalse(state.IsSameAs(ItemInstanceData.None));

            foreach (System.Func<ItemInstanceData, ItemInstanceData> change in new System.Func<ItemInstanceData, ItemInstanceData>[]
                     {
                         s => { s.HasDurability = false; return s; }, s => { s.Durability--; return s; }, s => { s.HasAmmo = false; return s; },
                         s => { s.Magazine--; return s; }, s => { s.Reserve--; return s; }, s => { s.HasContents = false; return s; },
                         s => { s.Contents -= 0.1f; return s; }, s => { s.DesignId = "a2"; return s; },
                     })
            {
                Assert.IsFalse(state.IsSameAs(change(state)));
            }
        }
    }
}
