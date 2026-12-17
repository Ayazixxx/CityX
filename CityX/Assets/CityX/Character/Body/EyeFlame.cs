using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CityX.Character
{
    /// <summary>
    /// The red flame round a cyclops's pupil while its eye glows (owner, 2026-12-16: "his pupil gets like a red flame aura"; GlowingEyeAbility): the game's
    /// own fire (CityX/Fire), small and red, licking up from a ring round the pupil, and a red glow in the pupil itself. It hangs on the eyeball, so it goes
    /// wherever the eye looks.
    /// </summary>
    public sealed class EyeFlame : MonoBehaviour
    {
        /// <summary>The fire's own colours are yellow and white at its heart; under this they are red all through.</summary>
        private static readonly Color FlameTint = new Color(1.5f, 0.16f, 0.07f), GlowColour = new Color(1.0f, 0.06f, 0.03f);

        /// <summary>The ring the flames stand on and how far off the ball it is, the glow's width, metres on a body of ordinary size.</summary>
        private const float RingRadius = 0.075f, RingOff = 0.03f, GlowWidth = 0.34f;

        private const float FlamesASecond = 46.0f, FlameSeconds = 0.42f, Smallest = 0.13f, Largest = 0.22f, RisesAt = 0.22f;

        /// <summary>How long the flame takes to catch and to go out, seconds.</summary>
        private const float FadeSeconds = 0.35f;

        /// <summary>The fire fades out where it meets something over much more than this: here what it meets is the eye it stands on.</summary>
        private const float SoftMetres = 0.03f, NearMetres = 0.2f;

        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");

        private static Material _flameMaterial, _glowMaterial;
        private static MaterialPropertyBlock _block;

        private ParticleSystem _flames;
        private MeshRenderer _glow;
        private float _strength, _owed;
        private bool _on;

        /// <summary>How high it burns, 0 to 1.</summary>
        public float Strength => _strength;

        /// <summary>A flame for <paramref name="ball"/>, not lit yet.</summary>
        public static EyeFlame On(EyeBall ball)
        {
            var go = new GameObject("EyeFlame") { layer = ball.gameObject.layer };
            go.transform.SetParent(ball.transform, false);
            go.transform.localPosition = Vector3.forward * (FusedBodyShape.HeadRadius + RingOff);
            EyeFlame flame = go.AddComponent<EyeFlame>();
            flame.Build();
            return flame;
        }

        public void Show(bool on)
        {
            _on = on;
            enabled |= on;
        }

        private void Build()
        {
            var glow = new GameObject("Glow") { layer = gameObject.layer };
            glow.transform.SetParent(transform, false);
            glow.transform.localRotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);   // the quad lies flat, facing up: here out of the eye
            glow.transform.localScale = Vector3.one * GlowWidth;
            glow.AddComponent<MeshFilter>().sharedMesh = GlowShapes.FlatQuad;
            _glow = glow.AddComponent<MeshRenderer>();
            _glow.sharedMaterial = _glowMaterial != null ? _glowMaterial : _glowMaterial = SoftGlow.Make("EyeGlow", GlowColour, true);
            (_glow.shadowCastingMode, _glow.receiveShadows) = (ShadowCastingMode.Off, false);

            _flames = gameObject.AddComponent<ParticleSystem>();
            _flames.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = _flames.main;
            (main.loop, main.playOnAwake, main.maxParticles) = (true, false, 64);
            (main.simulationSpace, main.scalingMode) = (ParticleSystemSimulationSpace.Local, ParticleSystemScalingMode.Hierarchy);
            ParticleSystem.EmissionModule emission = _flames.emission;
            emission.rateOverTime = 0.0f;   // fed by hand, for the ring
            ParticleSystem.ShapeModule shape = _flames.shape;
            shape.enabled = false;
            var renderer = GetComponent<ParticleSystemRenderer>();
            (renderer.renderMode, renderer.pivot) = (ParticleSystemRenderMode.Billboard, new Vector3(0.0f, 0.4f, 0.0f));   // they stand on their feet
            renderer.sharedMaterial = FlameMaterial();
            (renderer.shadowCastingMode, renderer.receiveShadows) = (ShadowCastingMode.Off, false);
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.StableRandomX,
                ParticleSystemVertexStream.AgePercent,
            });
            Light();
        }

        private static Material FlameMaterial()
        {
            if (_flameMaterial == null)
            {
                _flameMaterial = new Material(FireSprites.Flames()) { name = "EyeFlames", hideFlags = HideFlags.DontSave };
                _flameMaterial.SetFloat("_SoftFade", SoftMetres);
                _flameMaterial.SetFloat("_NearFade", NearMetres);
            }
            return _flameMaterial;
        }

        private void LateUpdate()
        {
            _strength = Mathf.MoveTowards(_strength, _on ? 1.0f : 0.0f, Time.deltaTime / FadeSeconds);
            Light();
            Vector3 up = transform.InverseTransformVector(Vector3.up).normalized;
            for (_owed += FlamesASecond * _strength * Time.deltaTime; _owed >= 1.0f; _owed -= 1.0f)
            {
                float round = Random.value * 2.0f * Mathf.PI;
                var outward = new Vector3(Mathf.Cos(round), Mathf.Sin(round), 0.0f);
                var flame = new ParticleSystem.EmitParams
                {
                    position = outward * RingRadius, velocity = (up + outward * 0.35f) * RisesAt, startColor = FlameTint,
                    startSize = Random.Range(Smallest, Largest), startLifetime = FlameSeconds * Random.Range(0.75f, 1.25f),
                };
                _flames.Emit(flame, 1);
            }
            if (!_on && _strength <= 0.0f && _flames.particleCount == 0)
            {
                enabled = false;
            }
        }

        private void Light()
        {
            _glow.enabled = _strength > 0.0f;
            _block ??= new MaterialPropertyBlock();
            _block.SetColor(BaseColour, GlowColour * (_strength * (1.6f + 0.35f * Mathf.Sin(Time.time * 17.0f) + 0.2f * Mathf.Sin(Time.time * 31.0f))));
            _glow.SetPropertyBlock(_block);
        }
    }
}
