using System.Linq;
using CityX.Character;
using CityX.WeaponsEditor;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>The hair-under-the-cap export for trimming in Blender (owner, 2026-12-01: "do each of the hairstyles the hobos have") covers every hobo's style.</summary>
    public sealed class HairUnderCapExportTests
    {
        [Test]
        public void EveryHobosHairstyleIsExported()
        {
            var worn = HoboBuilder.LookPaths.Select(path => DuelistBuilder.Look(path).HairStyle).Where(style => style != CharacterHair.None).Distinct();
            CollectionAssert.AreEquivalent(worn, UIEditor.HairUnderCapExport.HoboStyles);
        }
    }
}
