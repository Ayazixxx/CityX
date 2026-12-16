using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// What makes a jump pressed a moment too late or too soon a jump all the same (owner, 2026-12-16: "make jumping more forgiving"): for a moment after
    /// the feet run off an edge the body can still jump, and a press just before it lands is kept until it has.
    ///
    /// Pure: the caller says each step whether the feet are down. A step it was not asked about (a climb, a ragdoll, a seat had the body) is one to
    /// <see cref="Forget"/> over.
    /// </summary>
    public sealed class JumpGrace
    {
        /// <summary>How long after the edge, and how long before the ground, seconds: at a sprint, most of a metre.</summary>
        public const float LateSeconds = 0.12f, EarlySeconds = 0.12f;

        private float _sinceFeet = LateSeconds;
        private float _kept;

        /// <summary>The feet have just gone off an edge, no jump having taken them: one can still be made.</summary>
        public bool IsJustOffAnEdge { get; private set; }

        /// <summary>The body is down, and jump was pressed just before it was.</summary>
        public bool HasAKeptPress { get; private set; }

        /// <param name="onFeet">Whether the body stands on something.</param>
        /// <param name="rising">Whether it is on its way up: the first step of a jump, whose feet are not off yet, or a body thrown.</param>
        /// <param name="pressed">Whether jump was pressed this step.</param>
        public void Tick(bool onFeet, bool rising, bool pressed, float deltaTime)
        {
            if (rising)
            {
                _sinceFeet = LateSeconds;
            }
            else
            {
                _sinceFeet = onFeet ? 0.0f : _sinceFeet + deltaTime;
            }
            IsJustOffAnEdge = !onFeet && _sinceFeet < LateSeconds;
            HasAKeptPress = onFeet && !rising && _kept > 0.0f;
            _kept = pressed && !onFeet ? EarlySeconds : Mathf.Max(0.0f, _kept - deltaTime);
        }

        /// <summary>The press has had its jump, or something else has had the body: nothing is owed.</summary>
        public void Forget()
        {
            _sinceFeet = LateSeconds;
            _kept = 0.0f;
            IsJustOffAnEdge = HasAKeptPress = false;
        }
    }
}
