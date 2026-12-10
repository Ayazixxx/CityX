using System.Collections.Generic;
using CityX.Character;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// STANDS THE SEATS NEAR THE PLAYER AS THINGS E WORKS ON (SeatSites, SeatTarget): one of these in the scene, on the city's streamer, with
    /// a handful of targets it moves to the nearest seats a few times a second. There are thousands of benches and chairs in the city and
    /// none is an object.
    /// </summary>
    public sealed class SeatTargets : MonoBehaviour
    {
        /// <summary>How far round the player seats are stood, metres, how many at most, and how often they are looked for, seconds.</summary>
        public const float WithinMetres = 6.0f;

        public const int Most = 12;

        public const float LookEvery = 0.25f;

        private static readonly List<SeatSite> Near = new List<SeatSite>();
        private static Vector3 _from;
        private static readonly System.Comparison<SeatSite> NearestFirst = (a, b) => (a.At - _from).sqrMagnitude.CompareTo((b.At - _from).sqrMagnitude);

        private readonly List<SeatTarget> _targets = new List<SeatTarget>();
        private float _wait;

        private void Update()
        {
            _wait -= Time.unscaledDeltaTime;
            if (_wait > 0.0f)
            {
                return;
            }
            _wait = LookEvery;
            GameObject player = LocalPlayerBody.Find();
            Stand(player != null ? player.transform.position : (Vector3?)null);
        }

        /// <summary>Stands the seats near <paramref name="feet"/> at once (none: no seats). Public for tests and captures.</summary>
        public void Stand(Vector3? feet)
        {
            Near.Clear();
            if (feet.HasValue)
            {
                _from = feet.Value;
                SeatSites.Near(_from, WithinMetres, Near);
                Near.Sort(NearestFirst);
            }
            int count = Mathf.Min(Near.Count, Most);
            for (int i = 0; i < count; i++)
            {
                if (i == _targets.Count)
                {
                    var made = new GameObject("Seat");
                    made.transform.SetParent(transform, false);
                    _targets.Add(made.AddComponent<SeatTarget>());
                }
                SeatSite site = Near[i];
                SeatTarget target = _targets[i];
                target.transform.SetPositionAndRotation(site.At, Quaternion.LookRotation(site.Facing, Vector3.up));
                target.Name = site.Name;
                target.gameObject.SetActive(true);
            }
            for (int i = count; i < _targets.Count; i++)
            {
                _targets[i].gameObject.SetActive(false);
            }
        }
    }
}
