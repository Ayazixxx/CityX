using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE VENOM STAFF'S POUR (owner, 2026-12-12; docs/STAFFS.md): the lava staff's pour with venom in it (<see cref="VenomJetRules"/>).
    /// Whoever it comes down on takes its tick and is poisoned, losing health on after it leaves them (the poison gas spell's poison:
    /// it does not stack, each touch starts its clock again); nobody is shoved or thrown. Drawn in code (<see cref="VenomJet"/>); the holding, the ticking and what
    /// other players see are every sprayed liquid's (<see cref="LiquidJetCaster"/>).
    /// </summary>
    public sealed class VenomJetCaster : LiquidJetCaster
    {
        public const string Id = "venom-jet";

        private static readonly Stream Spit = new Stream(VenomJetRules.Speed, VenomJetRules.GravityShare, VenomJetRules.FlightSeconds, VenomJetRules.Bunch,
            VenomJetRules.StreamRadius, VenomJetRules.DamagePerTick, VenomJetRules.TickSeconds, VenomJetRules.ManaPerSecond);

        public override string AbilityId => Id;

        protected override Stream Rules => Spit;

        protected override LiquidJet MakeJet(Transform tip) => VenomJet.Make(tip);

        /// <summary>Venom does nothing to the ground it lands on.</summary>
        protected override void OnLanding(Vector3 point, float deltaTime)
        {
        }

        /// <summary>A spell: the caster's Spell Power makes the poison stronger, as it does the tick.</summary>
        protected override void OnBody(IDamageable target, Component body, Vector3 direction)
        {
            float spellPower = PlayerVitals.SpellPowerOf(GetComponent<PlayerVitals>());
            PoisonEffect.Apply(body.gameObject, CombatTuning.DamageFor(VenomJetRules.PoisonPerSecond, spellPower), VenomJetRules.PoisonSeconds,
                caster: gameObject);
        }
    }
}
