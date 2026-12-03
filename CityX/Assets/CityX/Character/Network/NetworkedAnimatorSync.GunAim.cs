using FishNet.Object;
using FishNet.Transporting;
using UnityEngine;

namespace CityX.Character
{
    // A GUN'S AIM AND SHOTS ON EVERY SCREEN (docs/MULTIPLAYER_STATE.md). A shot is traced from the shooter's camera along the crosshair, spread
    // and all: a copy told only that a shot happened would draw it down its own barrel, which points elsewhere, and its arm, never told where the
    // crosshair is, would hold the gun level along the body. So each shot goes with its path (reliably), and while a gun is out the owner's aim
    // goes with the rest of the state (unreliably: the next one makes good a lost one). Both are shown in step with the body, as its swings are.
    public sealed partial class NetworkedAnimatorSync
    {
        private struct GunAim
        {
            public Vector3 CameraPosition, CameraForward, Point;
            public bool HasPoint;
        }

        private readonly HeldUntilShown<GunAim> _heldAims = new HeldUntilShown<GunAim>();
        private double _aimTime = double.NegativeInfinity;

        private void OnShotAnnounced(GunShotPath path)
        {
            if (!IsLiveOwner || !path.Known)
            {
                return;
            }
            SendShotToServer(Time.timeAsDouble, path.LeftHand, path.From, path.Direction, path.Aiming, path.Lengths);
        }

        [ServerRpc(RequireOwnership = true)]
        private void SendShotToServer(double time, bool leftHand, Vector3 from, Vector3 direction, bool aiming, float[] lengths)
        {
            if (!GunShotPath.Sane(from, direction, transform.position))
            {
                return;   // a garbled or far-fetched path is drawn nowhere
            }
            BroadcastShot(time, leftHand, from, direction.normalized, aiming, GunShotPath.SaneLengths(lengths));
        }

        [ObserversRpc(ExcludeOwner = true)]
        private void BroadcastShot(double time, bool leftHand, Vector3 from, Vector3 direction, bool aiming, float[] lengths)
        {
            if (_animationDriver != null)
            {
                GunShotPath path = GunShotPath.Along(leftHand, from, direction, aiming, GunShotPath.SaneLengths(lengths));
                InStep(time, () => _animationDriver.PlayRemoteShot(path));
            }
        }

        /// <summary>The owner's gun aim (the camera's ray and what the crosshair is on), sent with the rest of the state while a gun is out.</summary>
        private void SendGunAimIfNeeded()
        {
            if (_locomotion == null || !_animator.GetBool(GunEquippedParameter)
                || !_locomotion.TryGetGunAim(out Vector3 cameraPosition, out Vector3 cameraForward, out Vector3 aimPoint, out bool hasAimPoint))
            {
                return;
            }
            SendGunAimToServer(Time.timeAsDouble, cameraPosition, cameraForward, aimPoint, hasAimPoint);
        }

        [ServerRpc(RequireOwnership = true)]
        private void SendGunAimToServer(double time, Vector3 cameraPosition, Vector3 cameraForward, Vector3 aimPoint, bool hasAimPoint,
            Channel channel = Channel.Unreliable)
        {
            if (!GunShotPath.Sane(cameraPosition, cameraForward, transform.position) || !WireChecks.Finite(aimPoint))
            {
                return;
            }
            RelayGunAim(time, cameraPosition, cameraForward.normalized, aimPoint, hasAimPoint);
        }

        [ObserversRpc(ExcludeOwner = true)]
        private void BroadcastGunAim(double time, Vector3 cameraPosition, Vector3 cameraForward, Vector3 aimPoint, bool hasAimPoint,
            Channel channel = Channel.Unreliable)
        {
            HearGunAim(time, cameraPosition, cameraForward, aimPoint, hasAimPoint);
        }

        private void HearGunAim(double time, Vector3 cameraPosition, Vector3 cameraForward, Vector3 aimPoint, bool hasAimPoint)
        {
            if (IsNewer(time, ref _aimTime))
            {
                _heldAims.Hold(time, Time.timeAsDouble,
                    new GunAim { CameraPosition = cameraPosition, CameraForward = cameraForward, Point = aimPoint, HasPoint = hasAimPoint });
            }
        }

        private void ShowHeldGunAims()
        {
            while (NetworkedBodyMotion.TakeDue(_motion, _heldAims, out GunAim aim))
            {
                ApplyRemoteGunAim(aim.CameraPosition, aim.CameraForward, aim.Point, aim.HasPoint);
            }
        }

        /// <summary>Puts the owner's gun aim on THIS copy. Public so a test can drive it without a network.</summary>
        public void ApplyRemoteGunAim(Vector3 cameraPosition, Vector3 cameraForward, Vector3 aimPoint, bool hasAimPoint)
        {
            if (_locomotion != null)
            {
                _locomotion.SetRemoteGunAim(cameraPosition, cameraForward, aimPoint, hasAimPoint);
            }
        }
    }
}
