using CityX.Character;
using CityX.Items;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A BAT SENDS A THROWN BRICK OR ROCK BACK (owner, 2026-11-27: "make it so baseball bat deflects projectiles like bricks and rocks, not glass
    /// bottles those just shatter ... it deflects when swung and making contact with a thrown rock or brick. blocking just blocks it maybe bounces it
    /// back a little but swinging actually deflects it back like a baseball hit"). On the body holding a bat (SwordWeapon adds it), on the machine
    /// that plays that body: while a swing's blow is live, the bat is traced from where it was to where it is, and anything thrown it passes
    /// through is struck. A brick or a rock flies back the way the batter faces, a little up and faster than it came, as the batter's own throw
    /// (it hurts whoever it reaches, its thrower too, and lands to be picked up); glass and drinks burst on the bat. Every machine is told
    /// (<see cref="BottleThrower"/>: the new throw as any throw is, and the old one taken out of the air wherever it still flies, so its thrower's
    /// machine does not land it as well). A guard held up (not swung) stops a throw as it stops any blow, and it drops off with a little bounce
    /// (<see cref="ThrownBottle.KeptOffAHit"/>).
    /// </summary>
    public sealed class BatDeflector : MonoBehaviour
    {
        /// <summary>How near the bat a thrown thing's middle must pass, metres: the barrel's half-width and the thing's own.</summary>
        public const float StrikeReach = 0.35f;

        /// <summary>Sent back at least this fast, m/s, and this much faster than it came: a hit, not a nudge.</summary>
        public const float LeastSpeed = 18.0f, Harder = 1.25f;

        /// <summary>How far up from level it goes back, degrees: a line drive.</summary>
        public const float UpDegrees = 8.0f;

        public ISwordBlade Bat;

        private SoulsSwordCombat _souls;
        private BottleThrower _thrower;

        /// <summary>What throws it back and tells the others (looked up when needed: it may be added after this is).</summary>
        private BottleThrower Thrower => _thrower != null ? _thrower : (_thrower = GetComponent<BottleThrower>());
        private Vector3 _lastBase, _lastTip;
        private bool _traced;

        /// <summary>What it has sent back (for tests).</summary>
        public int Struck { get; private set; }

        private void Awake()
        {
            _souls = GetComponent<SoulsSwordCombat>();
        }

        private void LateUpdate()
        {
            if (Bat == null || _souls == null || _souls.Phase != SoulsPhase.Active)
            {
                _traced = false;
                return;
            }
            Vector3 nowBase = Bat.BladeBaseWorld, nowTip = Bat.BladeTipWorld;
            if (_traced)
            {
                for (int i = ThrownBottle.Flying.Count - 1; i >= 0; i--)
                {
                    ThrownBottle thrown = ThrownBottle.Flying[i];
                    if (thrown != null && thrown.Thrower != gameObject && SweptNear(thrown.transform.position, nowBase, nowTip))
                    {
                        Strike(thrown);
                    }
                }
            }
            _lastBase = nowBase;
            _lastTip = nowTip;
            _traced = true;
        }

        /// <summary>Whether <paramref name="point"/> is within reach of the bat as it went from last frame's line to this one's.</summary>
        private bool SweptNear(Vector3 point, Vector3 nowBase, Vector3 nowTip)
        {
            for (int s = 0; s <= 4; s++)
            {
                float t = s / 4.0f;
                Vector3 a = Vector3.Lerp(_lastBase, nowBase, t), b = Vector3.Lerp(_lastTip, nowTip, t);
                Vector3 ab = b - a;
                float along = Mathf.Clamp01(Vector3.Dot(point - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                if ((a + ab * along - point).sqrMagnitude <= StrikeReach * StrikeReach)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The bat meets <paramref name="thrown"/>: sent back if it is a brick or a rock, burst if it is glass. Public for a test.</summary>
        public void Strike(ThrownBottle thrown)
        {
            Struck++;
            Vector3 at = thrown.transform.position;
            GameObject thrower = thrown.Thrower;
            if (!thrown.IsSolid)
            {
                thrown.BurstHere(-thrown.Velocity.normalized);
                Thrower?.TellStruckOutOfTheAir(thrower, at, true);
                return;
            }
            string itemId = thrown.LandsAsItem;
            Vector3 way = Quaternion.AngleAxis(-UpDegrees, transform.right) * transform.forward;
            float speed = Mathf.Max(LeastSpeed, thrown.Velocity.magnitude * Harder);
            Quaternion turned = thrown.transform.rotation;
            thrown.Vanish();
            Thrower?.TellStruckOutOfTheAir(thrower, at, false);
            StoneShape shape = StoneShape.For(itemId);
            GameObject prefab = Thrower != null ? Thrower.ThrownPrefabFor(itemId) : null;
            if (prefab != null)
            {
                Thrower.Throw(prefab, itemId, BottleWeapon.DurabilityState.Intact, at, turned, way * speed, shape != null ? shape.ThrowDamage : 12.0f);
            }
        }
    }
}
