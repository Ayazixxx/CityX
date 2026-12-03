using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// LESS OF HIM FAR OFF AND OUT OF SIGHT (NpcDetail; docs/CROWD_TEST.md): what his level of detail asks him, and the frames he sits out. Calm, off
    /// the screen and with no other player about, he thinks and steps in one frame of three, for all the time since the last, so he is where he would
    /// have been; the frames are shared out among them by who they are, so they do not all fall on the same one.
    /// </summary>
    public sealed partial class SwordsmanBrain : IDetailedMind
    {
        private NpcDetail _detail;
        private float _sinceThought;

        IOpponent IDetailedMind.Fighting => Opponents.Alive(_target) ? _target : null;

        bool IDetailedMind.Busy => Opponents.Alive(_target) || _vitals == null || _vitals.IsDead || _vitals.IsStunned || _throwing || Punching
            || (_combat != null && _combat.IsCommitted) || (_locomotion != null && _locomotion.IsDashing) || (_ragdoll != null && _ragdoll.IsLimp);

        /// <summary>False in a frame he sits out; else the time this one covers.</summary>
        private bool ThinksThisFrame(out float deltaTime)
        {
            _sinceThought += Time.deltaTime;
            deltaTime = Mathf.Min(_sinceThought, 0.1f);
            int every = _detail != null ? _detail.ThinksEvery : 1;
            if (every > 1 && Time.frameCount % every != NpcPersona.Pick(GetInstanceID(), 0, every))
            {
                return false;
            }
            _sinceThought = 0.0f;
            return true;
        }
    }
}
