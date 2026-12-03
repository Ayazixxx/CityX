using FishNet.Connection;
using FishNet.Object;
using FishNet.Transporting;
using UnityEngine;

namespace CityX.Character
{
    // WHO IS TOLD HOW OFTEN (docs/MULTIPLAYER_MOVEMENT.md, "Far bodies"): the server passes the continuous state and a gun's aim on to the players
    // near the body every time and to those further off less often (RelayPace). One-shots, and a state that changes a flag, go to everyone.
    public sealed partial class NetworkedAnimatorSync
    {
        private double _relayedStateTime, _relayedAimTime;
        private int _relayedFlags;

        private void RelayState(double time, float speed, float moveX, float moveZ, int flags)
        {
            double before = _relayedStateTime;
            bool changed = flags != _relayedFlags;
            if (!IsNewer(time, ref _relayedStateTime))
            {
                return;   // overtaken on the way here: every copy would drop it
            }
            _relayedFlags = flags;
            if (changed || Passes(RelayPace.Fewest(this), before, time))
            {
                BroadcastState(time, speed, moveX, moveZ, flags);
                return;
            }
            foreach (NetworkConnection listener in Observers)
            {
                if (listener != Owner && Passes(RelayPace.OneIn(this, listener), before, time))
                {
                    TellState(listener, time, speed, moveX, moveZ, flags);
                }
            }
        }

        [TargetRpc]
        private void TellState(NetworkConnection listener, double time, float speed, float moveX, float moveZ, int flags, Channel channel = Channel.Unreliable)
        {
            HearState(time, speed, moveX, moveZ, flags);
        }

        private void RelayGunAim(double time, Vector3 cameraPosition, Vector3 cameraForward, Vector3 aimPoint, bool hasAimPoint)
        {
            double before = _relayedAimTime;
            if (!IsNewer(time, ref _relayedAimTime))
            {
                return;
            }
            if (Passes(RelayPace.Fewest(this), before, time))
            {
                BroadcastGunAim(time, cameraPosition, cameraForward, aimPoint, hasAimPoint);
                return;
            }
            foreach (NetworkConnection listener in Observers)
            {
                if (listener != Owner && Passes(RelayPace.OneIn(this, listener), before, time))
                {
                    TellGunAim(listener, time, cameraPosition, cameraForward, aimPoint, hasAimPoint);
                }
            }
        }

        [TargetRpc]
        private void TellGunAim(NetworkConnection listener, double time, Vector3 cameraPosition, Vector3 cameraForward, Vector3 aimPoint, bool hasAimPoint,
            Channel channel = Channel.Unreliable)
        {
            HearGunAim(time, cameraPosition, cameraForward, aimPoint, hasAimPoint);
        }

        private bool Passes(int oneIn, double before, double time) => RelayPace.Passes(oneIn, before, time, 1.0f / SendIntervalSeconds);
    }
}
