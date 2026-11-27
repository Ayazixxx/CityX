using System.Collections;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A gun's aim and shots on another player's copy, over real sockets (owner, 2026-11-26: "on my screen i was shooting in one direction and on
    /// my friends i was shooting in another"): while a gun is out the owner's aim (the camera's ray, what the crosshair is on) reaches the copy, and
    /// each shot reaches it with the way it went.
    /// </summary>
    public sealed partial class NetworkedPlayerStateSyncPlayTests
    {
        [UnityTest]
        public IEnumerator AGunsAimAndEachShotsPathReachAnotherPlayersCopy()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            _aOnA.GetComponent<PlayerInputReader>().enabled = false;   // driven by the test, not the (empty) keyboard
            var owner = _aOnA.GetComponent<PlayerLocomotion>();
            var copy = _aOnB.GetComponent<PlayerLocomotion>();
            Vector3 camera = _aOnA.transform.position + new Vector3(1.0f, 3.5f, -5.0f);
            Vector3 target = _aOnA.transform.position + new Vector3(-4.0f, 9.0f, 20.0f);
            Vector3 forward = (target - camera).normalized;
            var aim = new LocomotionInput
            {
                GunEquipped = true,
                Aiming = true,
                AimCameraPosition = camera,
                AimCameraForward = forward,
                GunAimPoint = target,
                HasGunAimPoint = true,
            };
            yield return WaitUntil(() =>
            {
                owner.Tick(aim, 1.0f / 60.0f);
                return copy.TryGetGunAim(out Vector3 from, out Vector3 along, out Vector3 point, out bool hasPoint)
                    && hasPoint && Vector3.Distance(from, camera) < 1e-3f && Vector3.Angle(along, forward) < 0.01f && Vector3.Distance(point, target) < 1e-3f;
            }, "the owner's aim to reach the copy");

            GunShotPath heard = default;
            int shotsHeard = 0;
            _aOnB.GetComponent<PlayerAnimationDriver>().RemoteGunShot += path =>
            {
                heard = path;
                shotsHeard++;
            };
            Vector3 spread = Quaternion.Euler(1.5f, -2.0f, 0.0f) * forward;
            _aOnA.GetComponent<PlayerAnimationDriver>().AnnounceShot(GunShotPath.Along(true, camera, spread, false));
            yield return WaitUntil(() => shotsHeard > 0, "the shot to reach the copy");
            Assert.AreEqual(1, shotsHeard, "one shot was heard more than once");
            Assert.IsTrue(heard.Known, "the copy heard the shot without its path");
            Assert.IsTrue(heard.LeftHand, "the left-hand gun's shot came as the right hand's");
            Assert.IsFalse(heard.Aiming, "a shot from the hip came as an aimed one");
            Assert.Less(Vector3.Distance(heard.From, camera), 1e-3f, "the shot starts somewhere else on the copy");
            Assert.Less(Vector3.Angle(heard.Direction, spread), 0.01f, "the shot goes another way on the copy");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }
    }
}
