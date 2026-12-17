using FishNet.Connection;
using FishNet.Object;
using FishNet.Transporting;
using UnityEngine;

namespace CityX.Character
{
    // WHO IS TOLD HOW OFTEN (docs/MULTIPLAYER_MOVEMENT.md, "Far bodies"): the server passes every moment on to the players near the body and
    // fewer to those further off (RelayPace).
    public sealed partial class NetworkedBodyMotion
    {
        private BodyMoment _heard;

        /// <summary>How many moments the server has passed on to some of the players only (for tests).</summary>
        public int MomentsThinned { get; private set; }

        /// <summary>Passes a moment on to everyone who sees the body, or to those near enough to want every one of them.</summary>
        private void RelayMoment(in BodyMoment moment)
        {
            BodyMoment before = _heard;
            if (moment.Time > before.Time)
            {
                _heard = moment;
            }
            // Where it stands is said to everyone, so that every copy comes to rest where its owner did.
            if (moment.StoodAs(before) || RelayPace.Passes(RelayPace.Fewest(this), before.Time, moment.Time, SendsPerSecond))
            {
                BroadcastMoment(WordOf(moment));
                return;
            }
            MomentsThinned++;
            BodyWord word = WordOf(moment);
            foreach (NetworkConnection listener in Observers)
            {
                if (listener != Owner && RelayPace.Passes(RelayPace.OneIn(this, listener), before.Time, moment.Time, SendsPerSecond))
                {
                    TellMoment(listener, word);
                }
            }
        }

        [TargetRpc(ExcludeServer = true)]
        private void TellMoment(NetworkConnection listener, BodyWord word, Channel channel = Channel.Unreliable)
        {
            if (TryRead(word, out BodyMoment moment))
            {
                _playback.Add(moment);
            }
        }
    }
}
