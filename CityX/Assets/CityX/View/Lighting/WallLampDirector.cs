using System.Collections.Generic;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>A wall lamp with power: where its lens is, and which way its wall faces (level, a unit).</summary>
    public readonly struct WallLampSite
    {
        public readonly Vector3 At;
        public readonly Vector3 Outward;

        public WallLampSite(Vector3 at, Vector3 outward)
        {
            At = at;
            Outward = outward;
        }
    }

    /// <summary>Where the wall lamps with power hang, chunk by chunk, as the chunks that build them say (CityMeshBuilder.WallFixtures.cs).</summary>
    public static class WallLampSites
    {
        private static readonly SitesByChunk<WallLampSite> Sites = new SitesByChunk<WallLampSite>(site => site.At);

        public static void Report(int chunkX, int chunkY, List<WallLampSite> lamps) => Sites.Report(chunkX, chunkY, lamps);

        public static void Near(Vector3 eye, float reach, List<WallLampSite> into) => Sites.Near(eye, reach, into);

        public static void Clear() => Sites.Clear();
    }

    /// <summary>
    /// LENDS REAL LIGHT TO THE NEAREST WALL LAMPS AT NIGHT (docs/OPEN_SPACE.md section 12), as StreetLampDirector does to the street lights:
    /// every powered lamp's lens glows by itself, in the lit glass; the light it throws down its wall and across its alley is a real spot
    /// light, and a few of those are made once and stood at the lamps nearest the eye, fading out toward the edge of their reach so that
    /// one changing hands is never seen. The light is a door lamp's (EntranceLighting): the same warm colour, soft-edged, no shadows.
    /// </summary>
    public sealed class WallLampDirector : MonoBehaviour
    {
        /// <summary>How many lamps cast real light at once: the nearest ones.</summary>
        public const int MaxLights = 8;

        /// <summary>A lamp this far from the eye casts none, and one nearer than <see cref="FullWithinMetres"/> casts all of its light, metres.</summary>
        public const float ReachMetres = 50.0f;

        public const float FullWithinMetres = 34.0f;

        /// <summary>How often the lights are stood again, seconds.</summary>
        public const float Interval = 0.25f;

        /// <summary>The light: a wide soft cone down the wall and out over the ground before it.</summary>
        public const float LightRange = 11.0f, ConeDegrees = EntranceLighting.OuterAngle, InnerConeDegrees = EntranceLighting.InnerAngle, Brightness = 7.0f;

        /// <summary>How far the cone leans out from straight down, as the door lamps' does.</summary>
        public const float LeanOut = 0.35f;

        private static WallLampDirector _instance;
        private static readonly List<WallLampSite> Lamps = new List<WallLampSite>();
        private static Vector3 _eye;
        private static readonly System.Comparison<WallLampSite> NearestFirst = (a, b) => (a.At - _eye).sqrMagnitude.CompareTo((b.At - _eye).sqrMagnitude);

        private readonly List<Light> _lights = new List<Light>();
        private float _wait;

        /// <summary>How many lamps cast real light now.</summary>
        public static int Lit { get; private set; }

        public static void Ensure()
        {
            if (_instance != null || !Application.isPlaying)
            {
                return;
            }
            var host = new GameObject("WallLampDirector") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<WallLampDirector>();
        }

        private void LateUpdate()
        {
            _wait -= Time.unscaledDeltaTime;
            if (_wait > 0.0f)
            {
                return;
            }
            _wait = Interval;
            Camera camera = Camera.main;
            Stand(camera != null ? camera.transform.position : (Vector3?)null);
        }

        /// <summary>Stands the lights for an eye at once. Public for tests and captures.</summary>
        public static void Direct(Vector3? eye)
        {
            Ensure();
            if (_instance != null)
            {
                _instance.Stand(eye);
            }
        }

        private void Stand(Vector3? eye)
        {
            Lamps.Clear();
            if (eye.HasValue && StreetLampDirector.IsNight)
            {
                _eye = eye.Value;
                WallLampSites.Near(_eye, ReachMetres, Lamps);
                Lamps.Sort(NearestFirst);
            }
            int count = Mathf.Min(Lamps.Count, MaxLights);
            while (_lights.Count < count)
            {
                _lights.Add(Make());
            }
            for (int i = 0; i < _lights.Count; i++)
            {
                Light light = _lights[i];
                if (i >= count)
                {
                    light.enabled = false;
                    continue;
                }
                WallLampSite lamp = Lamps[i];
                light.transform.SetPositionAndRotation(lamp.At, Quaternion.LookRotation((Vector3.down + lamp.Outward * LeanOut).normalized, lamp.Outward));
                light.intensity = Brightness * Mathf.InverseLerp(ReachMetres, FullWithinMetres, Vector3.Distance(lamp.At, _eye));
                light.enabled = light.intensity > 0.01f;
            }
            Lit = count;
        }

        private Light Make()
        {
            var host = new GameObject("WallLamp") { hideFlags = HideFlags.HideAndDontSave };
            host.transform.SetParent(transform, false);
            Light light = host.AddComponent<Light>();
            light.type = LightType.Spot;
            light.range = LightRange;
            light.spotAngle = ConeDegrees;
            light.innerSpotAngle = InnerConeDegrees;
            light.color = EntranceLighting.Colour;
            light.shadows = LightShadows.None;
            // It casts no shadows, so nothing but its mark keeps it off the rooms behind the wall it hangs on.
            CityLightLayers.MarkOutside(light);
            light.enabled = false;
            return light;
        }
    }
}
