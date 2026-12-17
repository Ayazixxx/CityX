using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// AN OPEN WOUND (docs/SPECIES.md): a lizard's claws leave one (DamageContext.Bleed), and the body goes on losing a little health after the blow. Another
    /// blow keeps it open, it does not bleed twice as fast. No armour stops it, nobody flinches from it, and it never takes the last of the health, so it
    /// finishes nobody in place of whoever is fighting them. Worked out on the machine that decides the body's hits, which tells the others that it bleeds
    /// (NetworkedDamage, with its health); all of them show the drops.
    /// </summary>
    public sealed class Bleeding : MonoBehaviour
    {
        /// <summary>How long a wound stays open after the last blow that opened it. Mine, as how fast it bleeds is (SpeciesTraits.LizardClawBleed).</summary>
        public const float Seconds = 4.0f;

        public const float TickSeconds = 0.5f;

        /// <summary>Where on the body it drips from, as a share of its height, and how hard (BloodBurst's strength: its least).</summary>
        private const float WoundHeight = 0.55f, WoundRadius = 0.2f, DripStrength = 0.3f;

        private IHasBlood _body;
        private float _perSecond, _left, _towardTick;
        private bool _shown;

        /// <summary>Whether <paramref name="body"/> is bleeding, as the machine that decides its hits has it.</summary>
        public static bool IsOn(GameObject body) => body.TryGetComponent(out Bleeding wound) && wound._left > 0.0f;

        /// <summary>A blow has opened a wound on <paramref name="body"/> that loses <paramref name="perSecond"/> health a second; nothing to one that has no blood.</summary>
        public static void Open(IHasBlood body, float perSecond)
        {
            if (perSecond <= 0.0f || float.IsNaN(perSecond) || !body.IsAlive || !body.Bleeds)
            {
                return;
            }
            Bleeding wound = For(body);
            wound._perSecond = wound._left > 0.0f ? Mathf.Max(wound._perSecond, perSecond) : perSecond;
            wound._left = Seconds;
            wound.enabled = true;
        }

        /// <summary>Another machine's word on whether <paramref name="body"/>, a copy here, bleeds: only the drops are shown.</summary>
        public static void Show(IHasBlood body, bool bleeding)
        {
            if (bleeding || ((Component)body).TryGetComponent(out Bleeding _))
            {
                Bleeding wound = For(body);
                wound._shown = bleeding;
                wound.enabled = bleeding;
            }
        }

        private static Bleeding For(IHasBlood body)
        {
            var on = (Component)body;
            if (!on.TryGetComponent(out Bleeding wound))
            {
                wound = on.gameObject.AddComponent<Bleeding>();
                wound._body = body;
            }
            return wound;
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Advances the wound by <paramref name="deltaTime"/> seconds. Public so a test can step it.</summary>
        public void Tick(float deltaTime)
        {
            if (!_body.IsAlive || (_left <= 0.0f && !_shown))
            {
                (_left, _towardTick, _shown) = (0.0f, 0.0f, false);
                enabled = false;
                return;
            }
            float open = _shown ? deltaTime : Mathf.Min(deltaTime, _left);
            _left -= _shown ? 0.0f : open;
            _towardTick += open;
            while (_towardTick >= TickSeconds - 1e-4f)
            {
                _towardTick -= TickSeconds;
                Drip();
                if (!_shown)
                {
                    _body.LoseBlood(_perSecond * TickSeconds);
                }
            }
        }

        private void Drip()
        {
            float height = TryGetComponent(out PlayerLocomotion locomotion) ? locomotion.WorldHeight : BodyRig.StandingHeight;
            Vector2 round = Random.insideUnitCircle.normalized * WoundRadius;
            BloodBurst.Spawn(transform.position + new Vector3(round.x, height * WoundHeight, round.y), Vector3.down, DripStrength);
        }
    }
}
