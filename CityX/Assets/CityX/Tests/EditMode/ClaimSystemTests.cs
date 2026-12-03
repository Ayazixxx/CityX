using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>/claim says how a room is claimed (docs/HOMES.md); the claim itself is HomeBookTests'.</summary>
    public sealed class ClaimSystemTests
    {
        [Test]
        public void ClaimSaysHow()
        {
            var body = new GameObject("Player");
            try
            {
                var claim = body.AddComponent<ClaimSystem>();
                string message = null;
                claim.BannerMessage += m => message = m;
                claim.SayHow();
                Assert.AreEqual(ClaimSystem.HowText, message);
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }
    }
}
