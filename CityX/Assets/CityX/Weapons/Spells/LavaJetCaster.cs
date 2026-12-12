using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE LAVA STAFF'S POUR (owner, 2026-12-10; docs/STAFFS.md): the water staff's hose with lava in it (<see cref="LavaJetRules"/>), thrown
    /// in an arc where the water's goes straight. Whoever it comes down on takes its tick and is set alight, burning on after it leaves
    /// them; nobody is shoved or thrown. Where it lands, gasoline
    /// catches. Drawn in code (<see cref="LavaJet"/>); the holding, the ticking and what other players see are every sprayed liquid's
    /// (<see cref="LiquidJetCaster"/>).
    ///
    /// On another player's screen the bodies in the pour burn to look at; the burning itself is dealt by the machine of whoever pours.
    /// </summary>
    public sealed class LavaJetCaster : LiquidJetCaster
    {
        public const string Id = "lava-jet";

        private static readonly Stream Pour = Stream.Lobbed(LavaJetRules.Speed, LavaJetRules.GravityShare, LavaJetRules.FlightSeconds, LavaJetRules.Bunch,
            LavaJetRules.StreamRadius, LavaJetRules.DamagePerTick, LavaJetRules.TickSeconds, LavaJetRules.ManaPerSecond);

        private float _igniteIn;

        public override string AbilityId => Id;

        protected override Stream Rules => Pour;

        protected override LiquidJet MakeJet(Transform tip) => LavaJet.Make(tip);

        /// <summary>Lava lights the gasoline it lands in (docs/FIRE.md); bare ground it only glows on (LavaJet).</summary>
        protected override void OnLanding(Vector3 point, float deltaTime)
        {
            _igniteIn -= deltaTime;
            if (_igniteIn > 0.0f)
            {
                return;
            }
            _igniteIn = LavaJetRules.IgniteSeconds;
            FireScene.Ignite(point, LavaJetRules.IgniteRadius, true, gameObject);
        }

        protected override void OnBody(IDamageable target, Component body, Vector3 direction)
        {
            FireScene.SetAlight(target, gameObject, LavaJetRules.BurnSeconds);
        }

        protected override bool ShowsOnBodies => true;

        protected override void ShownOnBody(IDamageable target)
        {
            FireScene.SetAlight(target, null, LavaJetRules.BurnSeconds, true);
        }
    }
}
