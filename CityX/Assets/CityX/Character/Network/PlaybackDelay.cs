using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// How far behind the newest word from its owner a copy of a body is shown (docs/MULTIPLAYER_MOVEMENT.md): as little as the line allows.
    /// What is measured is how much older the newest moment is than it usually is while the body moves: however long the line takes and
    /// whatever the owner's clock says, only the unevenness counts, for that is what the playback needs room for. It grows quickly when moments
    /// come late and shrinks slowly once they come evenly (a line that was bad is soon bad again); the playback follows it by running a little
    /// slower or faster, so a body never jumps.
    /// </summary>
    public sealed class PlaybackDelay
    {
        /// <summary>The delay on a clean line, and the most a bad one is given, seconds.</summary>
        public const float ShortestSeconds = 0.05f;
        public const float LongestSeconds = 0.25f;

        /// <summary>How quickly it grows and shrinks, seconds a second.</summary>
        public const float GrowPerSecond = 1.0f;
        public const float ShrinkPerSecond = 0.01f;

        /// <summary>The room for the next late moment: this many times as late as this one is, and two frames more.</summary>
        public const float LateMargin = 1.5f;
        public const float ReserveSeconds = 0.035f;

        /// <summary>What is usual is averaged over this long, seconds.</summary>
        public const float UsualSeconds = 0.5f;

        private double _clock;
        private double _usualAge;
        private bool _hasUsual;

        /// <summary>The delay now, seconds.</summary>
        public float Seconds { get; private set; } = BodyMotionPlayback.DelaySeconds;

        public void Clear()
        {
            _clock = 0.0;
            _hasUsual = false;
            Seconds = BodyMotionPlayback.DelaySeconds;
        }

        /// <summary>
        /// A frame of <paramref name="deltaTime"/> seconds has gone by here, and the newest moment told is from <paramref name="newest"/> (the
        /// owner's clock). A body that stands teaches nothing: it is told of only now and then.
        /// </summary>
        public void Tick(double newest, bool moving, float deltaTime)
        {
            _clock += deltaTime;
            if (!moving)
            {
                return;
            }
            double age = _clock - newest;
            double late = _hasUsual ? age - _usualAge : 0.0;
            if (!_hasUsual || System.Math.Abs(late) > BodyMotionPlayback.JumpAheadSeconds)
            {
                // The first, or one of the two machines hung: its clock has jumped, which says nothing of the line.
                _hasUsual = true;
                _usualAge = age;
                late = 0.0;
            }
            _usualAge += late * Mathf.Min(1.0f, deltaTime / UsualSeconds);

            float needed = Mathf.Min((float)late * LateMargin + ReserveSeconds, LongestSeconds);
            Seconds = needed > Seconds
                ? Mathf.Min(needed, Seconds + GrowPerSecond * deltaTime)
                : Mathf.Max(ShortestSeconds, Seconds - ShrinkPerSecond * deltaTime);
        }
    }
}
