using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A BODY FASTER THAN ITS CLIPS STEPS QUICKER. The walk and run cycles are made for the paces everyone starts with, and the animator's blend
    /// ends there: past it (Movement Speed, Bloodrage) the legs kept the old pace while the body went on faster, and the feet skated, at 4.5 m/s
    /// with 40 points in the stat. So the cycles play as many times quicker as the body is past them. Worked out from the pace the animator is
    /// shown, which other players' copies are sent, so a copy steps the same.
    /// </summary>
    public static class QuickSteps
    {
        /// <summary>Past this it is no run of anyone's (a run twice as fast with Bloodrage on is under it) but a dash or a throw, which are not stepped.</summary>
        public const float FastestRun = 19.0f;

        /// <summary>
        /// How many times quicker than made the cycles play for a body moving at <paramref name="shown"/> in its own frame (right, forward), in
        /// metres a second of an ordinary body's, when the clips go up to <paramref name="run"/> straight ahead and <paramref name="walk"/> every other way.
        /// </summary>
        public static float RateFor(Vector2 shown, float walk, float run)
        {
            float pace = shown.magnitude;
            if (pace <= walk || pace > FastestRun)
            {
                return 1.0f;
            }
            float ahead = Mathf.InverseLerp(OneSideOfAhead, 1.0f, shown.y / pace);
            return Mathf.Max(1.0f, pace / Mathf.Lerp(walk, run, ahead));
        }

        /// <summary>The cosine of the way where the walk's and the strafe's clips meet, half way round to the side: from there on there is no run in the blend.</summary>
        private const float OneSideOfAhead = 0.7071f;
    }
}
