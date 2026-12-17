using CityX.Character;
using CityX.Items;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A HOBO THROWS HIS SPARE BOTTLES (docs/HOBO.md; owner, 2026-11-24: "make it so they throw a bottle at you if you are distanced from them and
    /// they have a bottle in hand. if they spawn with the broken bottle make it so they have 3 not broken but empty glass bottles in their
    /// inventory they can throw and are lootable upon death"). With a bottle in his hand and whole ones carried (CarriedLoot), whoever he fights
    /// standing off at a distance gets one thrown at them: he stops, the arm goes back with a whole bottle in the hand (the broken one he keeps
    /// to fight with is out of sight meanwhile) and it is lobbed to land on them. Close in, he fights with the broken one. Other players see the
    /// throw, the whole bottle in the hand and the bottle flying (BottleThrower), and their copy of him carries one fewer.
    /// </summary>
    public sealed partial class SwordsmanBrain
    {
        /// <summary>He throws at someone at least this far off, metres (nearer, he comes in with the bottle in his hand).</summary>
        public const float ThrowFromMetres = 6.0f;

        /// <summary>...and no further than this, metres.</summary>
        public const float ThrowToMetres = 24.0f;

        /// <summary>The least time between two throws, seconds.</summary>
        public const float SecondsBetweenThrows = 2.5f;

        /// <summary>He throws only once he faces them this nearly, degrees.</summary>
        public const float ThrowFacingDegrees = 20.0f;

        /// <summary>A throw the arm never finished (he was knocked down) is given up after this, seconds.</summary>
        public const float ThrowGivenUpSeconds = 2.0f;

        /// <summary>How many bottles he has thrown (for the tests).</summary>
        public int BottlesThrown { get; private set; }

        private BottleThrower _thrower;
        private bool _lookedForBottles;
        private bool _throwing;
        private string _spare;
        private float _throwStartedAt;
        private float _nextThrow;

        /// <summary>Whether he is throwing this frame: a throw going on, or one he begins now.</summary>
        private bool ThrowsABottle(DuelistMind.Senses senses)
        {
            if (_throwing)
            {
                if (Time.time - _throwStartedAt > ThrowGivenUpSeconds)
                {
                    StopThrowing();
                    return false;
                }
                return true;
            }
            if (!_lookedForBottles)
            {
                _lookedForBottles = true;
                _thrower = GetComponent<BottleThrower>();
            }
            if (_thrower == null || _carried == null || !senses.HasTarget || senses.Stunned || senses.Committed || Time.time < _nextThrow
                || senses.Distance < ThrowFromMetres || senses.Distance > ThrowToMetres || _locomotion.IsDashing)
            {
                return false;
            }
            string spare = SpareBottle();
            if (spare == null)
            {
                return false;
            }
            Vector3 apart = TargetPlace - transform.position;
            apart.y = 0.0f;
            Vector3 facing = transform.forward;
            facing.y = 0.0f;
            if (Vector3.Angle(facing, apart) > ThrowFacingDegrees || !InSight(_target.transform))
            {
                return false;
            }
            _throwing = true;
            _spare = spare;
            _throwStartedAt = Time.time;
            _thrower.ShowSpareInHand(true, spare);   // with a bottle in hand, a whole one shown for it; with anything else, a bottle in its place
            _thrower.Driver.Released += LetTheSpareGo;
            if (!_thrower.BeginThrow(spare: true))
            {
                StopThrowing();
                return false;
            }
            return true;
        }

        /// <summary>A whole glass bottle he carries besides the one he fights with, or null.</summary>
        private string SpareBottle()
        {
            int weapon = NpcGear.WeaponOf(_carried.Items);
            for (int i = 0; i < _carried.Items.Count; i++)
            {
                string token = _carried.Items[i];   // (a broken one's token is not its id alone)
                if (i != weapon && GlassBottleKinds.IsBottle(token) && System.Array.IndexOf(BottleThrower.Throwables, token) >= 0)
                {
                    return token;
                }
            }
            return null;
        }

        /// <summary>Nothing solid between his eyes and their chest.</summary>
        private bool InSight(Transform someone)
        {
            float height = BodyRig.StandingHeight;
            return !Sight.SolidBetween(transform.position + Vector3.up * (height * 0.92f), someone.position + Vector3.up * (height * 0.62f), transform, someone);
        }

        /// <summary>The arm's release: the spare leaves the hand, lobbed to come down on whoever he fights, and he carries one fewer.</summary>
        private void LetTheSpareGo()
        {
            string spare = _spare;
            bool going = _throwing;
            Vector3 from = _thrower.SpareInHandAt;
            Quaternion turned = _thrower.SpareInHandTurn;
            StopThrowing(cutShort: false);   // it leaves now: the Thrown event tells other screens
            _nextThrow = Time.time + SecondsBetweenThrows;
            if (!going || !_carried.Spend(spare))
            {
                return;
            }
            int index = System.Array.IndexOf(BottleThrower.Throwables, spare);
            GameObject prefab = index >= 0 && index < _thrower.ThrownPrefabs.Length ? _thrower.ThrownPrefabs[index] : null;
            Vector3 at = !Opponents.Alive(_target) ? from + transform.forward * ThrowFromMetres
                : Ragdoll.TryLimpTorso(_target.transform, out Vector3 torso) ? torso
                : _target.transform.position + Vector3.up * (BodyRig.StandingHeight * 0.6f);
            Vector3 velocity = BottleLob.Velocity(from, at, BottleWeapon.ThrowSpeedConst, -Physics.gravity.y);
            _thrower.Throw(prefab, spare, BottleWeapon.DurabilityState.Intact, from, turned, velocity, BottleWeapon.IntactThrowDamage);
            BottlesThrown++;
        }

        /// <summary>A throw going on is over (thrown, or <paramref name="cutShort"/>: stopped before it left): the hand shows its own bottle again.</summary>
        private void StopThrowing(bool cutShort = true)
        {
            if (_thrower != null)
            {
                _thrower.Driver.Released -= LetTheSpareGo;
            }
            if (_throwing && _thrower != null)
            {
                if (cutShort && _thrower.ShowsSpareInHand)
                {
                    _thrower.TellThrowCutShort();   // the spare never left: other screens' copies show what he holds again too
                }
                _thrower.ShowSpareInHand(false);
            }
            _throwing = false;
        }

        /// <summary>
        /// The machine that runs him, once: how many of the bottles his make carries he really has, from one to all of them (owner,
        /// 2026-11-26: "make it so each hobo carries 1-3 empty bottles in inventory. make it random how many they carry but 3 max"). Other
        /// screens and the server are told (NetworkedCorpseLoot), so his body lists the same on all.
        /// </summary>
        private void RollTheBottles()
        {
            CarriedLoot carried = GetComponent<CarriedLoot>();
            if (!RollsHowManyBottles || carried == null)
            {
                return;
            }
            int bottles = carried.Items.FindAll(GlassBottleKinds.IsBottle).Count;
            for (int keep = Random.Range(1, bottles + 1); bottles > keep; bottles--)
            {
                carried.Spend(carried.Items.Find(GlassBottleKinds.IsBottle));
            }
        }
    }
}
