using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE LIZARD'S CAMOUFLAGE (docs/SPECIES.md; owner, 2026-12-16: "some type of camouflage invisible mode type thing"): its own ability, which comes by
    /// level (SpeciesSkills). The body, with what it wears and holds, can hardly be seen (<see cref="CamouflageLook"/>), on every screen, and who is hidden
    /// so nobody finds from further than a few steps: enemies lose them, and they can be neither locked onto nor read a name over
    /// (PlayerVitals.IsHiddenFrom). A cyclops's glowing eye sees them all the same. Over early once they land a blow or are hurt. The numbers are mine.
    /// </summary>
    public sealed class CamouflageAbility : TimedAbility
    {
        public const float DurationSeconds = 12.0f, CooldownSeconds = 45.0f;

        public override string Id => SpeciesSkills.Camouflage;

        protected override float Lasts => DurationSeconds;

        protected override float Waits => CooldownSeconds;

        private CamouflageLook _look;

        protected override void OnStarted()
        {
            if (_look == null)
            {
                _look = gameObject.AddComponent<CamouflageLook>();
            }
            _look.Show(true, IsShownOnly);
            if (Vitals != null)
            {
                Vitals.IsHidden = true;
                Vitals.Damaged += Hurt;
            }
            DamageDealt.Landed += Struck;
        }

        protected override void OnEnded()
        {
            DamageDealt.Landed -= Struck;
            if (Vitals != null)
            {
                Vitals.IsHidden = false;
                Vitals.Damaged -= Hurt;
            }
            if (_look != null)
            {
                _look.Show(false, IsShownOnly);
            }
        }

        /// <summary>Hurt, or killed: on another player's copy too, whose body has its own look back before anything is cut off it.</summary>
        private void Hurt(float amount) => End();

        private void Struck(DamageDealt blow)
        {
            if (blow.Striker != null && blow.Striker.transform.IsChildOf(transform))
            {
                End();
            }
        }
    }
}
