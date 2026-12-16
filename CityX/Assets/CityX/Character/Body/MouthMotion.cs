using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// How far open a mouth is from moment to moment, 0 shut to 1 open: at rest as its shape rests, opening and closing with the player's voice
    /// while they talk, and for an instant away from its rest when the body strikes or is struck (a slit shouts; a grin, open already, bites
    /// shut). Held open for a drink poured into it, opened and shut on a thing eaten; slack on the dead.
    /// </summary>
    public sealed class MouthMotion
    {
        /// <summary>What has a mouth move other than talking: how far from its rest, how long it is held there, and how fast it goes, a second.</summary>
        public readonly struct Act
        {
            public readonly float Away, Seconds, PerSecond;

            public Act(float away, float seconds, float perSecond)
            {
                Away = away;
                Seconds = seconds;
                PerSecond = perSecond;
            }
        }

        public static readonly Act Strike = new Act(0.75f, 0.20f, 12.0f);
        public static readonly Act Struck = new Act(0.95f, 0.32f, 16.0f);

        /// <summary>Just chosen in the creator: once all the way and back, unhurried, so it is seen to move.</summary>
        public static readonly Act Shown = new Act(1.0f, 0.55f, 4.0f);

        /// <summary>How fast it follows a voice and goes back to its rest, a second.</summary>
        private const float TalkPerSecond = 14.0f, RestPerSecond = 6.0f;

        /// <summary>How fast a jaw goes that bites and chews, a second.</summary>
        private const float ChewPerSecond = 16.0f;

        /// <summary>
        /// A voice has stopped when nothing as loud as this has come for so long, seconds: shut between words, at rest again after them. An open
        /// microphone sends a quiet room too, which is no voice at all.
        /// </summary>
        private const float Audible = 0.05f, VoiceStopsAfter = 0.3f;

        /// <summary>How far a dead body's jaw hangs, where it rests shut.</summary>
        public const float Slack = 0.3f;

        private readonly float _rest;
        private Act _act;
        private float _actLeft, _voiceLeft, _loudness;

        public float Open { get; private set; }

        /// <summary>A drink is being poured into it: wide open, or left so, whatever else there is to do with it.</summary>
        public bool Drinks { get; set; }

        /// <summary>Something is being eaten: how far open the jaw is to be for it this moment, 0 shut to 1 wide; null when nothing is.</summary>
        public float? Chews { get; set; }

        public MouthMotion(bool restsOpen)
        {
            Open = _rest = restsOpen ? 1.0f : 0.0f;
        }

        public void Do(Act act)
        {
            _act = act;
            _actLeft = act.Seconds;
        }

        /// <summary>A moment of the player's voice, <paramref name="loudness"/> 0 silent to 1 loud (<see cref="LoudnessOf"/>).</summary>
        public void Hear(float loudness)
        {
            _loudness = Mathf.Clamp01(loudness);
            if (_loudness > Audible)
            {
                _voiceLeft = VoiceStopsAfter;
            }
        }

        public void Tick(float seconds, bool dead)
        {
            float target = _rest, perSecond = RestPerSecond;
            if (dead)
            {
                target = Mathf.Max(_rest, Slack);
            }
            else if (Drinks)
            {
                target = 1.0f;
            }
            else if (Chews.HasValue)
            {
                target = Chews.Value;
                perSecond = ChewPerSecond;
            }
            else if (_actLeft > 0.0f)
            {
                target = Mathf.Abs(_rest - _act.Away);
                perSecond = _act.PerSecond;
            }
            else if (_voiceLeft > 0.0f)
            {
                target = _loudness;
                perSecond = TalkPerSecond;
            }
            _actLeft -= seconds;
            _voiceLeft -= seconds;
            Open = Mathf.MoveTowards(Open, target, perSecond * seconds);
        }

        /// <summary>A quiet room and a raised voice, as the microphone hears them (the mean of the sound, of 1).</summary>
        private const float Quiet = 0.008f, Loud = 0.12f;

        /// <summary>How loud a moment of sound is to a mouth: nothing in a quiet room, wide open at a raised voice, most of the way there by plain speech.</summary>
        public static float LoudnessOf(float[] samples)
        {
            float sum = 0.0f;
            foreach (float sample in samples)
            {
                sum += sample * sample;
            }
            return Mathf.Sqrt(Mathf.InverseLerp(Quiet, Loud, Mathf.Sqrt(sum / Mathf.Max(1, samples.Length))));
        }
    }
}
