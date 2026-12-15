using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// How a lizard person's tail moves, in two springs as the cape does (CapeSwing): <see cref="Side"/> trails behind a turn or a step
    /// sideways, <see cref="Lift"/> raises it behind a run, up in a drop and down in a jump. Over both goes a slow wave from its root to its
    /// tip, wider while walking, so it is never a stick. Pure, so it is tested without a scene; TailSway puts it on the bones.
    /// </summary>
    public sealed class TailSwing
    {
        /// <summary>Degrees it trails for each degree a second of turning, and for each metre a second sideways; the most either way.</summary>
        public const float SidePerTurn = 0.16f;
        public const float SidePerSpeed = 7.0f;
        public const float MostSide = 65.0f;

        /// <summary>Degrees it lifts for each metre a second forward, and for each metre a second of falling; the least and the most.</summary>
        public const float LiftPerSpeed = 2.2f;
        public const float LiftPerFall = 4.0f;
        public const float LeastLift = -20.0f;
        public const float MostLift = 45.0f;

        /// <summary>The wave: how far it swings the tail standing still and in stride (degrees, all its bones together), and how fast (a second).</summary>
        public const float IdleWave = 16.0f;
        public const float StrideWave = 30.0f;
        public const float WaveRate = 0.35f;
        public const float StrideRate = 1.1f;

        /// <summary>How far behind the bone before it each bone is in the wave, radians.</summary>
        public const float WaveLag = 0.55f;

        /// <summary>The speed at which it is in full stride, metres a second.</summary>
        public const float StrideSpeed = 6.0f;

        public const float Frequency = 1.3f;
        public const float DampingRatio = 0.5f;

        /// <summary>The longest frame worked out at once (a long one does not throw the tail).</summary>
        public const float LongestFrame = 0.05f;

        public float Side { get; private set; }
        public float Lift { get; private set; }

        private float _sideRate;
        private float _liftRate;
        private float _phase;
        private float _wave = IdleWave;

        /// <summary>
        /// One frame: the body's movement in its own frame (<paramref name="velocity"/>: +x right, +y up, +z forward, metres a second) and how
        /// fast it turns (degrees a second, + to the right).
        /// </summary>
        public void Update(Vector3 velocity, float turnDegreesPerSecond, float dt)
        {
            dt = Mathf.Min(dt, LongestFrame);
            if (dt <= 0.0f)
            {
                return;
            }
            // Turning right leaves the end of it to the right, behind where the body faced; stepping right leaves it to the left.
            float side = Mathf.Clamp(velocity.x * SidePerSpeed - turnDegreesPerSecond * SidePerTurn, -MostSide, MostSide);
            float lift = Mathf.Clamp(Mathf.Max(0.0f, velocity.z) * LiftPerSpeed - velocity.y * LiftPerFall, LeastLift, MostLift);
            float sideNow = Side, liftNow = Lift;
            HangingChain.Spring(ref sideNow, ref _sideRate, side, Frequency, DampingRatio, dt);
            HangingChain.Spring(ref liftNow, ref _liftRate, lift, Frequency, DampingRatio, dt);
            Side = sideNow;
            Lift = liftNow;

            float stride = Mathf.Clamp01(new Vector2(velocity.x, velocity.z).magnitude / StrideSpeed);
            _wave = Mathf.MoveTowards(_wave, Mathf.Lerp(IdleWave, StrideWave, stride), StrideWave * dt);
            _phase = Mathf.Repeat(_phase + 2.0f * Mathf.PI * Mathf.Lerp(WaveRate, StrideRate, stride) * dt, 2.0f * Mathf.PI);
        }

        /// <summary>Bone <paramref name="k"/> of <paramref name="count"/>: degrees it turns sideways (+ to the body's left) and up, on the bone before it.</summary>
        public (float Side, float Up) Bend(int k, int count)
        {
            return ((Side + _wave * Mathf.Sin(_phase - k * WaveLag)) / count, Lift / count);
        }

        /// <summary>Hanging still (a body put somewhere new).</summary>
        public void Reset()
        {
            Side = Lift = _sideRate = _liftRate = 0.0f;
        }

        /// <summary>
        /// Which way a bone at <paramref name="from"/> must point to keep its end no lower than <paramref name="least"/>: the way it does
        /// (<paramref name="along"/>, its whole length), or turned up just enough.
        /// </summary>
        public static Vector3 KeptAbove(Vector3 from, Vector3 along, float least)
        {
            float length = along.magnitude;
            if (from.y + along.y >= least || length < 1e-5f)
            {
                return along;
            }
            float up = Mathf.Clamp((least - from.y) / length, -1.0f, 1.0f);
            var level = new Vector3(along.x, 0.0f, along.z);
            level = level.sqrMagnitude > 1e-8f ? level.normalized : Vector3.back;
            return (level * Mathf.Sqrt(1.0f - up * up) + Vector3.up * up) * length;
        }
    }
}
