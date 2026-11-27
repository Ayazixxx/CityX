namespace CityX.Character
{
    /// <summary>
    /// WHAT TAB DOES IN FOCUS MODE (the lock-on, LockOn; owner, 2026-11-27: "add an additional way of exiting focus mode by just holding tab").
    /// Out of focus mode a press locks on at once. In it, a tap steps to the next one around (the tap after the last lets go, as before) and a
    /// hold lets go at once wherever the cycle is. So that a hold is not first a step, in focus mode a tap acts when Tab comes up.
    /// Pure: PlayerInputReader feeds it the key every frame and does what it answers.
    /// </summary>
    public sealed class FocusKey
    {
        public enum Act
        {
            None,
            /// <summary>Lock on (out of focus mode).</summary>
            Acquire,
            /// <summary>The next target round, or let go after the last (ThirdPersonCamera.PressLockOn).</summary>
            Cycle,
            /// <summary>Let go now.</summary>
            Leave,
        }

        /// <summary>How long Tab is held in focus mode before it lets go, seconds: past a tap, short of a wait.</summary>
        public const float HoldToLeaveSeconds = 0.35f;

        private bool _timing;
        private float _held;

        /// <summary>This frame's answer to the key (<paramref name="pressed"/>, <paramref name="held"/>, <paramref name="released"/>) in focus mode or not.</summary>
        public Act Step(bool pressed, bool held, bool released, bool focused, float deltaTime)
        {
            if (pressed)
            {
                _held = 0.0f;
                _timing = focused;
                return focused ? Act.None : Act.Acquire;
            }
            if (!_timing)
            {
                return Act.None;
            }
            if (!focused)
            {
                _timing = false;   // focus mode ended some other way (the last target fell): this press is spent
                return Act.None;
            }
            if (held)
            {
                _held += deltaTime;
                if (_held >= HoldToLeaveSeconds)
                {
                    _timing = false;
                    return Act.Leave;
                }
                return Act.None;
            }
            _timing = false;
            return released ? Act.Cycle : Act.None;
        }

        /// <summary>Forgets a press under way (the key read elsewhere this frame: a menu took the keys).</summary>
        public void Reset()
        {
            _timing = false;
            _held = 0.0f;
        }
    }
}
