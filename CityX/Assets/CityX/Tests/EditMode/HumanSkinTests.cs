using System.IO;
using CityX.Character;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The picture a human's skin has under its paint (SourceArt/HumanSkin; owner, 2026-12-17: "slight ab and chest lines/imprints"): it only ever
    /// darkens, it is dry all over (a cyclops's slime is read off the same picture), it leaves the face alone, and it is read as numbers, not colours.
    /// </summary>
    public sealed class HumanSkinTests
    {
        private const string Path = "Assets/CityX/Character/Resources/Species/HumanSkin.png";

        // Where the skin's part of the picture is, and how many of its rows are the head's (CityXScales.hlsl, SourceArt/HumanSkin/skin.py).
        private const int BoxX = 16, BoxY = 16, BoxWide = 768, BoxHigh = 1792, HeadRows = 256;

        // "As the paint": half, which eight bits hold as 127 or 128.
        private const int Flat = 128, Rounding = 2;

        [Test]
        public void ThePictureOnlyDarkensIsDryAndLeavesTheFaceAlone()
        {
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            Assert.IsTrue(picture.LoadImage(File.ReadAllBytes(Path)));
            Color32[] texels = picture.GetPixels32();
            int wide = picture.width, darkest = 255;
            for (int i = 0; i < texels.Length; i++)
            {
                Color32 texel = texels[i];
                Assert.AreEqual(255, texel.a, "a human is not slimy anywhere");
                Assert.LessOrEqual(texel.b, Flat + Rounding, "the picture makes a human's skin lighter than its paint");
                darkest = Mathf.Min(darkest, texel.b);
                int x = i % wide, y = i / wide;
                if (x >= BoxX && x < BoxX + BoxWide && y >= BoxY && y < BoxY + HeadRows)
                {
                    Assert.IsTrue(Mathf.Abs(texel.r - Flat) <= Rounding && Mathf.Abs(texel.g - Flat) <= Rounding && texel.b >= Flat - Rounding,
                        $"something is drawn on the head, at {x}, {y}");
                }
            }
            Object.DestroyImmediate(picture);
            Assert.Less(darkest, Flat * 3 / 4, "no line is drawn");
            Assert.Greater(darkest, Flat / 2, "a line is darker than a cartoon's soft one: over half the paint's light gone");
            Assert.LessOrEqual(BoxY + BoxHigh, wide);
        }

        [Test]
        public void ThePictureIsReadAsNumbersAndIsInTheGame()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            Assert.IsFalse(importer.sRGBTexture, "its red and green are slopes and its blue a share of the light: read as colours they come out wrong");
            Assert.IsTrue(importer.mipmapEnabled);
            Assert.IsNotNull(Resources.Load<Texture2D>("Species/HumanSkin"));
            Assert.AreEqual(2048, Resources.Load<Texture2D>("Species/HumanSkin").width, $"the shader finds the skin at {SpeciesBody.ScalesProperty}'s 2048 texels");
        }
    }
}
