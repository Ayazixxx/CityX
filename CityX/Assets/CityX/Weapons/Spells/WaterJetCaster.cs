using CityX.Character;
using CityX.Core;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE WATER STAFF'S JET (owner, 2026-10-28; docs/STAFFS.md): GTA V's fire truck hose. Held, a jet of water from the staff's head along the
    /// crosshair (<see cref="WaterJetRules"/>): whoever it is held on is shoved along it, thrown limp (a knockdown, up again after a moment),
    /// kept pushed along the ground while down, and ticks 3 damage every third of a second. It drinks mana while held and stops when the mana
    /// is gone. The jet is drawn in code (<see cref="WaterJet"/>), its hiss with it; the holding, the ticking and what other players see are
    /// every sprayed liquid's (<see cref="LiquidJetCaster"/>).
    ///
    /// A knockdown on another player's body goes to their machine as every knockdown does (NetworkedDamage), so they fall on their own
    /// screen too. Only this machine's jet hurts and pushes.
    /// </summary>
    public sealed class WaterJetCaster : LiquidJetCaster
    {
        public const string Id = "water-jet";

        private static readonly Stream Hose = new Stream(WaterJetRules.Speed, WaterJetRules.GravityShare, WaterJetRules.FlightSeconds, WaterJetRules.Bunch,
            WaterJetRules.StreamRadius, WaterJetRules.DamagePerTick, WaterJetRules.TickSeconds, WaterJetRules.ManaPerSecond);

        public override string AbilityId => Id;

        protected override Stream Rules => Hose;

        protected override BlowElement Element => BlowElement.Water;

        protected override LiquidJet MakeJet(Transform tip) => WaterJet.Make(tip);

        /// <summary>Water puts fire out where it lands (docs/FIRE.md).</summary>
        protected override void OnLanding(Vector3 point, float deltaTime)
        {
            FireScene.Douse(point, CityX.World.FireRules.DouseRadius);
        }

        /// <summary>
        /// The jet on a body puts it out, and: thrown limp along it if it is on its feet, pushed on along it while it is down, shoved if it
        /// cannot be thrown. Along it: the way the water is flowing where it meets them, which for a jet lobbed high is down as well as on.
        /// </summary>
        protected override void OnBody(IDamageable target, Component body, Vector3 direction)
        {
            FireScene.DouseBody(target);
            var ragdoll = body.GetComponent<Ragdoll>();
            if (ragdoll != null && ragdoll.IsLimp)
            {
                if (ragdoll.Torso != null)
                {
                    ragdoll.Torso.AddForce(direction * WaterJetRules.PushAcceleration, ForceMode.Acceleration);
                }
                return;
            }
            var vitals = body.GetComponent<PlayerVitals>();
            if (vitals != null && ragdoll != null && !vitals.IsInvulnerable)
            {
                vitals.TriggerLaunchKnockdown(WaterJetRules.KnockdownVelocity(direction));
                return;
            }
            var locomotion = body.GetComponent<PlayerLocomotion>();
            if (locomotion != null)
            {
                Vector3 flat = new Vector3(direction.x, 0.0f, direction.z);
                locomotion.SetResidualVelocity((flat.sqrMagnitude > 1e-6f ? flat.normalized : direction) * WaterJetRules.ShoveSpeed);
            }
        }

        protected override bool ShowsOnBodies => true;

        /// <summary>A burning body burns on the machine of whoever lit it, so another player's jet puts it out there too, and the flames everywhere else.</summary>
        protected override void ShownOnBody(IDamageable target)
        {
            FireScene.DouseBody(target);
        }
    }
}
