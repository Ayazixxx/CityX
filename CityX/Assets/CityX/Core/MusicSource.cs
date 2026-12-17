using UnityEngine;

namespace CityX.Core
{
    /// <summary>Music played straight through (the opening's): as loud as the music volume says from one frame to the next, whatever the effects' is.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class MusicSource : MonoBehaviour
    {
        private AudioSource _source;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            GameVolumes.Apart(_source);
            Update();
        }

        private void Update()
        {
            _source.volume = GameVolumes.Music;
        }
    }
}
