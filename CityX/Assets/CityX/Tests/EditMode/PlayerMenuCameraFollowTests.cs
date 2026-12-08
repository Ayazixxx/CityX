using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>The C menu's shot goes where the player goes, during its spin and after it (owner, 2026-12-07: "make the map and c menu follow too").</summary>
    public sealed class PlayerMenuCameraFollowTests
    {
        [Test]
        public void TheShotInFrontFollowsAPlayerCarriedAlong()
        {
            var player = new GameObject("player").transform;
            var eye = new GameObject("camera").transform;
            var go = new GameObject("menu camera");
            try
            {
                eye.position = new Vector3(0.0f, 2.0f, -4.5f);
                var menu = go.AddComponent<PlayerMenuCamera>();
                menu.Begin(eye, player);
                menu.Tick(PlayerMenuCamera.EaseSeconds);
                Vector3 shot = eye.position;
                Assert.AreEqual(PlayerMenuCameraMath.CameraPosition(Vector3.zero, Vector3.forward), shot);

                // A fall and a shove under the menu: the shot comes along, the same in front of the player.
                player.position = new Vector3(3.0f, -10.0f, 1.0f);
                menu.Tick(0.02f);
                Assert.AreEqual(shot + player.position, eye.position, "the shot stayed where the player was");

                // Closed, it lets the camera be.
                menu.Stop();
                player.position += Vector3.right * 5.0f;
                Vector3 left = eye.position;
                menu.Tick(0.02f);
                Assert.AreEqual(left, eye.position);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(eye.gameObject);
                Object.DestroyImmediate(player.gameObject);
            }
        }
    }
}
