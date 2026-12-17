using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE CYCLOPS'S GLOWING EYE (docs/SPECIES.md; owner, 2026-12-16: "his pupil gets like a red flame aura and people through walls and hidden individuals
    /// are visible with a red aura outline"): its own ability, which comes by level (SpeciesSkills). Everybody sees the eye burn (<see cref="EyeFlame"/>);
    /// only the cyclops's own player sees whoever is near, through anything (<see cref="SeenThroughWalls"/>). The numbers are mine.
    /// </summary>
    public sealed class GlowingEyeAbility : TimedAbility
    {
        public const float DurationSeconds = 8.0f, CooldownSeconds = 40.0f;

        /// <summary>How far off it sees somebody through walls, metres, and how often it looks round for who is there, seconds.</summary>
        public const float SeesWithin = 40.0f, LooksEvery = 0.3f;

        public override string Id => SpeciesSkills.GlowingEye;

        protected override float Lasts => DurationSeconds;

        protected override float Waits => CooldownSeconds;

        private EyeFlame _flame;
        private float _untilLook;

        protected override void OnStarted()
        {
            EyeBall ball = EyeBall.On(gameObject);
            if (_flame == null && ball != null)
            {
                _flame = EyeFlame.On(ball);
            }
            if (_flame != null)
            {
                _flame.Show(true);
            }
            _untilLook = 0.0f;
        }

        protected override void OnEnded()
        {
            if (_flame != null)
            {
                _flame.Show(false);
            }
            if (!IsShownOnly)
            {
                SeenThroughWalls.Show(false);
            }
        }

        protected override void WhileOn(float deltaTime)
        {
            _untilLook -= deltaTime;
            if (IsShownOnly || _untilLook > 0.0f)
            {
                return;
            }
            _untilLook = LooksEvery;
            SeenThroughWalls.LookFrom(transform, SeesWithin * Mathf.Max(0.01f, transform.lossyScale.y));
            SeenThroughWalls.Show(true);
        }
    }
}
