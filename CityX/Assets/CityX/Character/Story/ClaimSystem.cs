using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// SAYS THAT A ROOM IS THE PLAYER'S NOW (docs/HOMES.md): the banner and its sound. It replaced the prototype ported from Godot, where /claim took
    /// the whole building at once (owner, 2026-10-18: "instead of claiming a building i think first you have to claim a room"); /claim now says how.
    /// Reports through an event: CityX.UI depends on CityX.Character, not the other way round (PlayerChat gives it to the ClaimBanner).
    /// </summary>
    public sealed class ClaimSystem : MonoBehaviour
    {
        public const string ClaimedText = "THIS ROOM IS YOURS";
        public const string HowText = "PUT A BED IN A CORNER ROOM TO CLAIM IT";

        public AudioSource AcquiredSoundSource;

        /// <summary>The text a banner should show.</summary>
        public event System.Action<string> BannerMessage;

        private void OnEnable()
        {
            Homes.RoomClaimed += OnClaimed;
        }

        private void OnDisable()
        {
            Homes.RoomClaimed -= OnClaimed;
        }

        private void OnClaimed()
        {
            BannerMessage?.Invoke(ClaimedText);
            if (AcquiredSoundSource != null)
            {
                AcquiredSoundSource.Play();
            }
        }

        /// <summary>What /claim does.</summary>
        public void SayHow()
        {
            BannerMessage?.Invoke(HowText);
        }
    }
}
