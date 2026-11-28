using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// A swing aimed by the movement keys, as Saints Row's melee is (owner, 2026-11-28; SwingAim): from the camera, W ahead, D right, A left, S back,
    /// two keys between; nothing held, nothing aimed; and the walk kept its way when the body faces the swing.
    /// </summary>
    public sealed class SwingAimTests
    {
        private static float Aim(Vector2 move, float cameraYaw)
        {
            Assert.IsTrue(SwingAim.FromKeys(move, cameraYaw, out float yaw), $"{move} held aims nowhere");
            return yaw;
        }

        [Test]
        public void EachKeyAndEachPairPointsTheWayItWalks()
        {
            const float camera = 30.0f;
            Assert.AreEqual(30.0f, Aim(new Vector2(0.0f, 1.0f), camera), 0.01f, "W");
            Assert.AreEqual(120.0f, Aim(new Vector2(1.0f, 0.0f), camera), 0.01f, "D");
            Assert.AreEqual(300.0f, Aim(new Vector2(-1.0f, 0.0f), camera), 0.01f, "A");
            Assert.AreEqual(210.0f, Aim(new Vector2(0.0f, -1.0f), camera), 0.01f, "S");
            Vector2 diagonal = new Vector2(1.0f, 1.0f).normalized;
            Assert.AreEqual(75.0f, Aim(diagonal, camera), 0.01f, "W and D");
            Assert.AreEqual(345.0f, Aim(new Vector2(-diagonal.x, diagonal.y), camera), 0.01f, "W and A");
            Assert.AreEqual(165.0f, Aim(new Vector2(diagonal.x, -diagonal.y), camera), 0.01f, "S and D");
        }

        [Test]
        public void NothingHeldOrAStickBarelyPushedAimsNowhere()
        {
            Assert.IsFalse(SwingAim.FromKeys(Vector2.zero, 30.0f, out float yaw));
            Assert.AreEqual(30.0f, yaw, "with nothing held the swing goes where the camera looks");
            Assert.IsFalse(SwingAim.FromKeys(new Vector2(0.1f, 0.1f), 30.0f, out _), "a stick resting off centre aimed the swing");
        }

        [Test]
        public void ReframedTheWalkGoesTheSameWayOverTheGround()
        {
            var move = new Vector2(1.0f, 0.0f);   // D: right of a camera facing north is east
            Vector2 reframed = SwingAim.Reframe(move, 0.0f, 90.0f);
            Vector3 world = Quaternion.Euler(0.0f, 90.0f, 0.0f) * new Vector3(reframed.x, 0.0f, reframed.y);
            Assert.AreEqual(1.0f, world.x, 1e-4f);
            Assert.AreEqual(0.0f, world.z, 1e-4f);
            Assert.AreEqual(1.0f, reframed.y, 1e-4f, "facing east, walking east is straight ahead");
        }
    }
}
