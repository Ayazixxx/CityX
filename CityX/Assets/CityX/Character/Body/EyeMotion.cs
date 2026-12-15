using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// How far shut a pair of eyes is from moment to moment, 0 open to 1 shut: a blink every few seconds, never at a steady beat, now and then two
    /// together (owner, 2026-12-15: "make the eyes animated ... with just a blink for now"). Each machine blinks every body by itself, so nothing is
    /// sent. The dead shut theirs, and they stay shut.
    /// </summary>
    public sealed class EyeMotion
    {
        /// <summary>The lids come down faster than they go up, and wait a moment between, seconds.</summary>
        public const float Shutting = 0.07f, Held = 0.04f, Opening = 0.13f;

        /// <summary>The shortest and the longest wait from one blink to the next, seconds (owner, 2026-12-15: "every 4 to 12 seconds").</summary>
        public const float SoonestAgain = 4.0f, LatestAgain = 12.0f;

        /// <summary>The wait between two that come together, seconds, and how many blinks are followed by such a second one.</summary>
        private const float PairWait = 0.09f, PairShare = 0.15f;

        /// <summary>How long the dead take to shut their eyes, seconds.</summary>
        private const float Dying = 0.5f;

        private readonly System.Random _chance;
        private float _wait, _since;
        private bool _blinking, _again;

        public float Shut { get; private set; }

        public EyeMotion(int seed)
        {
            _chance = new System.Random(seed);
            _wait = UntilNext();
        }

        private float UntilNext() => Mathf.Lerp(SoonestAgain, LatestAgain, (float)_chance.NextDouble());

        /// <summary>Blinks now.</summary>
        public void Blink()
        {
            _blinking = true;
            _since = 0.0f;
        }

        public void Tick(float seconds, bool dead)
        {
            if (dead)
            {
                _blinking = false;
                Shut = Mathf.MoveTowards(Shut, 1.0f, seconds / Dying);
                return;
            }
            if (!_blinking)
            {
                Shut = Mathf.MoveTowards(Shut, 0.0f, seconds / Opening);   // (already open, but for somebody back from the dead)
                _wait -= seconds;
                if (_wait <= 0.0f)
                {
                    Blink();
                }
                return;
            }
            _since += seconds;
            Shut = _since < Shutting ? _since / Shutting : 1.0f - Mathf.Clamp01((_since - Shutting - Held) / Opening);
            if (_since >= Shutting + Held + Opening)
            {
                _blinking = false;
                _again = !_again && _chance.NextDouble() < PairShare;
                _wait = _again ? PairWait : UntilNext();
            }
        }
    }
}
