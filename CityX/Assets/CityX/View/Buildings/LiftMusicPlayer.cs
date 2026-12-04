using CityX.Character;
using CityX.Core;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// PLAYS THE LIFTS' MUSIC (World.LiftMusic) to this machine's own player: one song, looping, as loud as the loudest lift near them
    /// makes it (in a cabin, or before its open doors), silent everywhere else. Only a lift with power plays. One source for all the
    /// cabins, begun at the shared clock's place in the song, so a lift's music is the same bar for everyone and is never heard starting.
    /// On the city's streamer, which makes it as it wakes.
    /// </summary>
    [RequireComponent(typeof(CityStreamer))]
    public sealed class LiftMusicPlayer : MonoBehaviour
    {
        /// <summary>The song, among the game's resources.</summary>
        public const string ClipName = "Lift/ElevatorMusic";

        /// <summary>How long it takes to come up to full or die away (a doorway crossed is not a click), and how long silent before the song is put away.</summary>
        private const float FadeSeconds = 0.25f, SilentSeconds = 1.5f, SettingsSeconds = 2.0f;

        private CityStreamer _city;
        private LiftView _lifts;
        private AudioSource _source;
        private AudioClip _clip;
        private bool _looked;
        private float _silentFor, _settingsAt, _musicVolume = 1.0f;

        /// <summary>How loud the lifts' music is to this machine's player now, 0 to 1, before the player's own music volume.</summary>
        public float Loudness { get; private set; }

        /// <summary>The song as loaded (null until first heard, or where it is missing).</summary>
        public AudioClip Clip => _clip;

        public static LiftMusicPlayer Of(CityStreamer city)
        {
            return city.TryGetComponent(out LiftMusicPlayer player) ? player : city.gameObject.AddComponent<LiftMusicPlayer>();
        }

        private void Awake()
        {
            _city = GetComponent<CityStreamer>();
        }

        private void Update()
        {
            if (_lifts == null && !TryGetComponent(out _lifts))
            {
                return;
            }
            Loudness = _lifts.CabinCount == 0 ? 0.0f : _lifts.MusicAt(Ear());
            if (Loudness <= 0.0f && (_source == null || !_source.isPlaying))
            {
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
            if (Loudness > 0.0f && !_source.isPlaying)
            {
                _source.time = LiftMusic.SongTime(SignalClock.Seconds, _clip.length);
                _source.Play();
            }
            _source.volume = Mathf.MoveTowards(_source.volume, Loudness * _musicVolume, Time.unscaledDeltaTime / FadeSeconds);
            _silentFor = _source.volume > 0.0f || Loudness > 0.0f ? 0.0f : _silentFor + Time.unscaledDeltaTime;
            if (_silentFor > SilentSeconds && _source.isPlaying)
            {
                _source.Stop();
            }
        }
    }
}
