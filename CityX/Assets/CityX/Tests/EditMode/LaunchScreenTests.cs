using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>The game opens on plain black, without Unity's logo (owner, 2026-12-17), until the title's own black and its LOADING are there.</summary>
    public sealed class LaunchScreenTests
    {
        [Test]
        public void TheGameOpensOnPlainBlackWithNobodysLogo()
        {
            Assert.IsFalse(PlayerSettings.SplashScreen.showUnityLogo, "'Made with Unity' is back at launch");
            Assert.IsEmpty(PlayerSettings.SplashScreen.logos, "a logo is shown at launch");
            // The opening screen itself stays on: with it off a game in a window is a white square until its first frame, a second and a half later.
            Assert.IsTrue(PlayerSettings.SplashScreen.show, "a game in a window opens on white");
            Assert.AreEqual(Color.black, PlayerSettings.SplashScreen.backgroundColor, "the opening screen is not the title's black");
        }

        /// <summary>The owner's own drawing on the game's file, its window and the taskbar, not Unity's (owner, 2026-12-17; SourceArt/GameIcon).</summary>
        [Test]
        public void TheGameHasItsOwnIcon()
        {
            Texture2D[] icons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            Assert.IsNotEmpty(icons, "the game has no icon set");
            Assert.IsNotNull(icons[0], "the icon's picture is missing");
            Assert.AreEqual(icons[0].width, icons[0].height, "the icon is not square, so Windows stretches it");
        }
    }
}
