using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE MOVES ONLY SOME STYLES HAVE (DuelistStyle), done with the player's own body: a chain's leap (docs/CHAIN.md) is the player's jump, and the
    /// blow pressed off the ground is the player's, so it is the one brought down out of the air; a knife's dash past somebody (docs/KNIFE.md) is the
    /// player's dash. Other players see them as they see a player's: the Jump and Dash triggers, the blow by its name, the body where it goes.
    /// </summary>
    public sealed partial class SwordsmanBrain
    {
        /// <summary>He leaps once he faces whom he leaps at this nearly, degrees: hurt from behind, he turns round first.</summary>
        public const float LeapWithinDegrees = 20.0f;

        private DuelistStyle _givenStyle;
        private bool _dashingPast;

        /// <summary>How many of his dashes went past somebody, to their back (for the tests).</summary>
        public int DashesPast { get; private set; }

        /// <summary>How he fights, by the weapon he has or as he was told to.</summary>
        public DuelistStyle FightsBy => StyleNow;

        /// <summary>He fights by <paramref name="style"/> from here whatever he holds (a test, the tournament); by his weapon again when null.</summary>
        public void FightBy(DuelistStyle style)
        {
            _givenStyle = style;
            _mind = null;
        }

        /// <summary>He asks for his turn this near: a chain is fought with from further off than <see cref="AskTurnWithinMetres"/>, and leaps from further yet.</summary>
        private float AsksTurnWithin => Mathf.Max(AskTurnWithinMetres, Mind.Style.EngageMetres + 1.5f);

        private bool CanLeap =>
            _locomotion.IsGrounded && Mathf.Abs(Mathf.DeltaAngle(SteeredYaw, YawTo(_target.transform.position))) <= LeapWithinDegrees;

        private bool TargetIsBusy => _target.IsStunned || (_targetCombat != null && _targetCombat.IsEquipped && _targetCombat.IsCommitted)
                                     || (_targetMelee != null && _targetMelee.IsSwinging);

        /// <summary>
        /// A dash past somebody ends by their back. Any dash leaves the body the speed of its last frame, up to 24 m/s, to brake from
        /// (PlayerLocomotion.Tick): by luck of the frame rate that carried him metres on, out of reach of the back it was for.
        /// </summary>
        private void EndDashPast(DuelistMind.Intent intent)
        {
            if (intent.DashPast && _locomotion.IsDashing)
            {
                _dashingPast = true;
                DashesPast++;
            }
            else if (_dashingPast && !_locomotion.IsDashing)
            {
                _dashingPast = false;
                _locomotion.TakeUpPace(Vector3.zero);
            }
        }
    }
}
