using CityX.Character;
using CityX.Core;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// PLAYS THE LIFTS' MUSIC (World.LiftMusic) to this machine's own player: one song, looping, as loud as the loudest lift near them
    /// makes it (in a cabin, or before its open doors), silent everywhere else. Only a lift with power plays. One source for all the
    /// cabins, kept running in step with the shared clock from the moment a lift is built near by, silent until one is heard: a lift's
    /// music is the same bar for everyone, and opening its doors finds it already playing (owner, 2026-12-04: "when you open the door,
    /// the music should already be playing as if its playing on loop in the elevator 24/7").
    /// On the city's streamer, which makes it as it wakes.
    /// </summary>
    [RequireComponent(typeof(CityStreamer))]
    public sealed class LiftMusicPlayer : MonoBehaviour
    {
        /// <summary>The song, among the game's resources.</summary>
        public const string ClipName = "Lift/ElevatorMusic";

        /// <summary>How loud the song is at its loudest, in a cabin, of the player's music volume (owner, 2026-12-04: "make the music a tad quieter").</summary>
        public const float Level = 0.7f;

        /// <summary>
        /// How far the song may wander from the shared clock's place in it (a hitch, the game paused) before it is set back; it is set back
        /// only while no one hears it, so it never jumps under the player's ears.
        /// </summary>
        public const float MostDrift = 0.35f, Quiet = 0.01f;

        /// <summary>How long it takes to come up to full or die away (a doorway crossed is not a click); how often the settings and the song's place are looked at.</summary>
        private const float FadeSeconds = 0.25f, SettingsSeconds = 2.0f, StepSeconds = 1.0f;

        private LiftView _lifts;
        private AudioSource _source;
        private AudioClip _clip;
        private bool _looked;
        private float _settingsAt, _stepAt, _musicVolume = 1.0f;

        /// <summary>How loud the lifts' music is to this machine's player now, 0 to 1, before the level and the player's own music volume.</summary>
        public float Loudness { get; private set; }

        /// <summary>The song as loaded (null until a lift is near, or where it is missing).</summary>
        public AudioClip Clip => _clip;

        /// <summary>Whether the song is running (silent or not), and where in it (for tests).</summary>
        public bool Running => _source != null && _source.isPlaying;

        public float SongAt => _source != null ? _source.time : 0.0f;

        /// <summary>How loud it is coming out now, 0 to 1 (for tests).</summary>
        public float Volume => _source != null ? _source.volume : 0.0f;

        public static LiftMusicPlayer Of(CityStreamer city)
        {
            return city.TryGetComponent(out LiftMusicPlayer player) ? player : city.gameObject.AddComponent<LiftMusicPlayer>();
        }

        private void Update()
        {
            if (_lifts == null && !TryGetComponent(out _lifts))
            {
                return;
            }
            bool near = _lifts.CabinCount > 0;
            Loudness = near ? _lifts.MusicAt(Ear()) : 0.0f;
            if (!near)
            {
                // No lift built near by: nothing to keep in step with. (It starts again where the clock says when one is.)
                if (_source != null && _source.isPlaying)
                {
                    _source.Stop();
                    _source.volume = 0.0f;
                }
                return;
            }
            Play();
        }

        /// <summary>Where this machine's player hears from: their body (in a cabin the camera is not always), else the camera.</summary>
        private static Vector3 Ear()
        {
            GameObject body = LocalPlayerBody.Find();
            if (body != null)
            {
                return body.transform.position;
            }
            return Camera.main != null ? Camera.main.transform.position : Vector3.positiveInfinity;
        }

        private void Play()
        {
            if (!_looked)
            {
                _looked = true;
                _clip = Resources.Load<AudioClip>(ClipName);
                _source = gameObject.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.loop = true;
                _source.spatialBlend = 0.0f;   // how loud is worked out here, from where the player is: walls do not stop a positional sound
                _source.volume = 0.0f;
                _source.clip = _clip;
            }
            if (_clip == null)
            {
                return;
            }
            if (Time.unscaledTime >= _settingsAt)
            {
                _settingsAt = Time.unscaledTime + SettingsSeconds;
                _musicVolume = GameSettings.Load().MusicVolume;   // read fresh: the volume slider writes only GameSettings
            }
            float wanted = LiftMusic.SongTime(SignalClock.Seconds, _clip.length);
            if (!_source.isPlaying)
            {
                _source.Play();
                _source.time = wanted;
                _stepAt = Time.unscaledTime + StepSeconds;
            }
            else if (Time.unscaledTime >= _stepAt && _source.volume < Quiet)
            {
                _stepAt = Time.unscaledTime + StepSeconds;
                if (LiftMusic.Drift(_source.time, wanted, _clip.length) > MostDrift)
                {
                    _source.time = wanted;
                }
            }
            _source.volume = Mathf.MoveTowards(_source.volume, Loudness * Level * _musicVolume, Time.unscaledDeltaTime / FadeSeconds);
        }
    }
}
