using System;
using UnityEngine;

namespace CityX.Character
{
    // WHAT THE OWNER DOES, SHOWN WHEN THE COPY GETS THERE (docs/MULTIPLAYER_MOVEMENT.md, "In step"). A copy is shown a little in the past, so a
    // swing shown the moment it was heard of started before the body had got to where it was swung from. Every one-shot (a swing, a guard, a
    // shot, a spell, a thing drawn or put away) and the animation state are told with the time on the owner's clock, as the body's places are,
    // and wait until the copy is shown at that time. It is only what is SHOWN: who hits whom is decided on the attacker's and the victim's
    // machines, which tell each other at once as before.
    public sealed partial class NetworkedBodyMotion
    {
        /// <summary>
        /// The longest a thing waits, seconds, however far behind a bad line has put the body: a blow counts when it is heard of, so this is how
        /// much later than that its blade may be seen to land, and half a parry's instant (0.2 s) has to be left for parrying by eye.
        /// </summary>
        public const float MostWaitSeconds = 0.1f;

        private readonly HeldUntilShown<Action> _held = new HeldUntilShown<Action>();

        /// <summary>How far behind the newest word from its owner this copy is shown now, seconds.</summary>
        public float ShownBehindSeconds => _playback.Delay;

        /// <summary>Whether things wait here: on a copy that is being moved. Anywhere else there is nothing to be in step with.</summary>
        private bool Holds => isActiveAndEnabled && IsLiveCopy && _playback.HasAny;

        // A body standing still is told of only now and then, so it is not shown at the time a thing was done until long after: the wait is all there is.
        private float LongestWait => _playback.IsMoving ? MostWaitSeconds : Mathf.Min(_playback.Delay, MostWaitSeconds);

        /// <summary>
        /// Shows what the owner of <paramref name="body"/> did at <paramref name="time"/> (its clock) when the copy here is shown at that time,
        /// or at once if it is <paramref name="urgent"/> (after everything done before it). A body that is not moved this way shows it at once.
        /// </summary>
        public static void ShowInStep(NetworkedBodyMotion body, double time, Action show, bool urgent = false)
        {
            if (body == null || !body.Holds || double.IsNaN(time))
            {
                show();
                return;
            }
            body._held.Hold(time, Time.timeAsDouble, show);
            if (urgent)
            {
                body.ShowUntil(time);
            }
        }

        /// <summary>Whether the next of <paramref name="held"/> is to be shown on <paramref name="body"/> now (always, on one not moved this way), and what it is.</summary>
        public static bool TakeDue<T>(NetworkedBodyMotion body, HeldUntilShown<T> held, out T what)
        {
            bool holds = body != null && body.Holds;
            return held.TakeDue(holds ? body._playback.ShownTime : double.PositiveInfinity, Time.timeAsDouble, holds ? body.LongestWait : 0.0f, out what);
        }

        /// <summary>Shows everything still waiting, in order: the copy is about to fall dead, and what it did before that must not come after.</summary>
        public void ShowRest() => ShowUntil(double.PositiveInfinity);

        private void ShowUntil(double time)
        {
            while (_held.TakeDue(time, Time.timeAsDouble, LongestWait, out Action show))
            {
                show();
            }
        }
    }
}
