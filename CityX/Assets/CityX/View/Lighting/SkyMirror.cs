using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// The sky as polished metal mirrors it (the paint's metal finish, Shaders/CityXFinish.hlsl; owner, 2026-12-08: "can it actually bounce
    /// off light ingame or reflect it somehow"): the dome's own colours at its horizon and overhead, as bright as it is drawn, so metal is
    /// pale blue by day, orange at sunset and nearly dark at night. Two shader globals, set by DayNightCycle with the sky; with none set
    /// (a scene with no sky cycle, the creator's cameras) the shader mirrors a plain day sky of its own.
    /// </summary>
    public static class SkyMirror
    {
        private static readonly int HorizonId = Shader.PropertyToID("_CityXMirrorHorizon");
        private static readonly int TopId = Shader.PropertyToID("_CityXMirrorTop");

        /// <summary>The sky to mirror: each colour as the dome draws it, its alpha 1 (the mark that a sky is set).</summary>
        public readonly struct Sky
        {
            public readonly Vector4 Horizon;
            public readonly Vector4 Top;

            public Sky(Vector4 horizon, Vector4 top)
            {
                Horizon = horizon;
                Top = top;
            }
        }

        /// <summary>
        /// The dome's sky half at its brightness (<paramref name="energy"/>), with <paramref name="underSky"/> of it reaching the eye (none
        /// under the ground).
        /// </summary>
        public static Sky Of(Color horizon, Color top, float energy, float underSky)
        {
            float share = Mathf.Max(0.0f, energy) * Mathf.Clamp01(underSky);
            return new Sky(
                new Vector4(horizon.r * share, horizon.g * share, horizon.b * share, 1.0f),
                new Vector4(top.r * share, top.g * share, top.b * share, 1.0f));
        }

        /// <summary>The sky the shaders mirror now: put by, cleared and put back round a camera with a sky of its own (ClearAirCamera).</summary>
        public static Sky Drawn
        {
            get => new Sky(Shader.GetGlobalVector(HorizonId), Shader.GetGlobalVector(TopId));
            set
            {
                Shader.SetGlobalVector(HorizonId, value.Horizon);
                Shader.SetGlobalVector(TopId, value.Top);
            }
        }

        /// <summary>No sky set: metal mirrors the shader's own plain day sky.</summary>
        public static void Clear()
        {
            Drawn = default;
        }
    }
}
