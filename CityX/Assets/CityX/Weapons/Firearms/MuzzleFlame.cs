using CityX.Character;
using UnityEngine;
using UnityEngine.Rendering;

namespace CityX.Weapons
{
    /// <summary>
    /// The flame at a gun's muzzle: a spiky star facing the eye and a tongue of fire down the barrel's line, flat-coloured in white, yellow and
    /// orange as the game's cel look is, for the few frames the muzzle's light is on. Each shot's is turned and sized a little differently,
    /// so an automatic's flickers. It hangs on the gun's own flash object, so it goes out with that. (Until 2026-12-14 a shot lit the gun
    /// and threw a few sparks, with no flame to see.)
    /// </summary>
    public sealed class MuzzleFlame : MonoBehaviour
    {
        /// <summary>How long the flame takes to go from full to <see cref="ShrinksTo"/> of its size: it is out before it looks like a shape.</summary>
        public const float ShrinkSeconds = 0.06f;

        public const float ShrinksTo = 0.45f;

        /// <summary>The tongue's length and width, in stars across.</summary>
        private const float TongueLength = 1.5f, TongueWidth = 0.5f;

        private const int Spikes = 7;

        /// <summary>Brighter than white, so the bloom takes its middle.</summary>
        private const float Glow = 1.5f;

        private static Material _star;
        private static Material _tongue;

        private Transform _starQuad;
        private Transform _tongueQuad;
        private MeshRenderer _starRenderer;
        private MeshRenderer _tongueRenderer;
        private MaterialPropertyBlock _tint;
        private float _size;
        private float _roll;
        private float _age;

        /// <summary>Shows a shot's flame, <paramref name="metres"/> across, on a gun's flash object; <paramref name="tint"/> over its painted colours.</summary>
        public static void Show(GameObject flash, float metres, Color tint)
        {
            if (flash == null || metres <= 0.0f)
            {
                return;
            }
            MuzzleFlame flame = flash.GetComponentInChildren<MuzzleFlame>(true);
            if (flame == null)
            {
                var go = new GameObject("Flame") { layer = flash.layer };
                go.transform.SetParent(flash.transform, false);
                flame = go.AddComponent<MuzzleFlame>();
                flame.Build();
            }
            flame._size = metres * Random.Range(0.8f, 1.2f);
            flame._roll = Random.Range(0.0f, 360.0f);
            flame._age = 0.0f;
            flame._tint.SetColor("_BaseColor", new Color(tint.r * Glow, tint.g * Glow, tint.b * Glow, 1.0f));
            flame._starRenderer.SetPropertyBlock(flame._tint);
            flame._tongueRenderer.SetPropertyBlock(flame._tint);
            flame.Place();
        }

        /// <summary>Makes the two pictures now (a gun being drawn), so the first shot does not pay for them.</summary>
        public static void Warm()
        {
            if (_star == null)
            {
                _star = GlowShapes.Painted("MuzzleStar", Color.white, false, Paint("MuzzleStar", StarEdge));
                _tongue = GlowShapes.Painted("MuzzleTongue", Color.white, false, Paint("MuzzleTongue", TongueEdge));
            }
        }

        private void Build()
        {
            Warm();
            _tint = new MaterialPropertyBlock();
            _starRenderer = Quad("Star", _star, out _starQuad);
            _tongueRenderer = Quad("Tongue", _tongue, out _tongueQuad);
        }

        private MeshRenderer Quad(string name, Material material, out Transform quad)
        {
            var go = new GameObject(name) { layer = gameObject.layer };
            quad = go.transform;
            quad.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = GlowShapes.FlatQuad;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private void LateUpdate()
        {
            _age += Time.deltaTime;
            Place();
        }

        /// <summary>Turns both quads to the eye: the star square to it, the tongue about the barrel's line.</summary>
        private void Place()
        {
            Transform muzzle = transform.parent;
            Camera eye = Camera.main;
            Vector3 barrel = muzzle.forward;
            Vector3 toEye = eye != null ? (eye.transform.position - muzzle.position).normalized : -barrel;
            float size = _size * Mathf.Lerp(1.0f, ShrinksTo, Mathf.Clamp01(_age / ShrinkSeconds));
            float own = Mathf.Max(1e-4f, muzzle.lossyScale.x);

            Vector3 up = Mathf.Abs(toEye.y) < 0.95f ? Vector3.up : Vector3.forward;
            _starQuad.SetPositionAndRotation(muzzle.position + toEye * 0.02f,
                Quaternion.AngleAxis(_roll, toEye) * Quaternion.LookRotation(Vector3.ProjectOnPlane(up, toEye), toEye));
            _starQuad.localScale = Vector3.one * (size / own);

            Vector3 facing = Vector3.ProjectOnPlane(toEye, barrel);
            bool seen = facing.sqrMagnitude > 0.01f;   // down the barrel's own line there is only the star
            _tongueRenderer.enabled = seen;
            if (seen)
            {
                _tongueQuad.SetPositionAndRotation(muzzle.position + barrel * (size * TongueLength * 0.45f), Quaternion.LookRotation(barrel, facing));
                _tongueQuad.localScale = new Vector3(size * TongueWidth, size, size * TongueLength) / own;
            }
        }

        /// <summary>How far out of the picture's middle the flame's edge is at a point of it, and how far out that point is.</summary>
        private delegate float Edge(float u, float v, out float out01);

        /// <summary>The star's: long and short spikes round it.</summary>
        private static float StarEdge(float u, float v, out float out01)
        {
            float x = u * 2.0f - 1.0f, y = v * 2.0f - 1.0f;
            out01 = Mathf.Sqrt(x * x + y * y);
            float round = Mathf.Atan2(y, x) / (2.0f * Mathf.PI) * Spikes;
            int spike = Mathf.RoundToInt(round);
            float off = Mathf.Abs(round - spike) * 2.0f;   // 0 at a spike's point, 1 between two
            float point = (spike + Spikes) % Spikes % 2 == 0 ? 0.95f : 0.66f;
            return Mathf.Lerp(point, 0.3f, Mathf.Pow(off, 0.55f));
        }

        /// <summary>The tongue's: fat a little way out, drawn to a point at the far end (v along the barrel).</summary>
        private static float TongueEdge(float u, float v, out float out01)
        {
            out01 = Mathf.Abs(u * 2.0f - 1.0f);
            float wide = v < 0.25f ? Mathf.Lerp(0.35f, 0.9f, v / 0.25f) : Mathf.Lerp(0.9f, 0.0f, (v - 0.25f) / 0.75f);
            return Mathf.Max(0.001f, wide * (0.88f + 0.12f * Mathf.Sin(v * 24.0f)));
        }

        /// <summary>A flame's picture from its outline: white inside, then yellow, then orange, flat, with a hard edge.</summary>
        private static Texture2D Paint(string name, Edge edge)
        {
            const int size = 128;
            var white = new Color(1.0f, 0.98f, 0.9f);
            var yellow = new Color(1.0f, 0.84f, 0.3f);
            var orange = new Color(1.0f, 0.5f, 0.1f);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = name, hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float rim = edge((x + 0.5f) / size, (y + 0.5f) / size, out float out01);
                    float share = out01 / rim;
                    Color colour = Color.Lerp(white, yellow, Mathf.Clamp01((share - 0.48f) * 12.0f));
                    colour = Color.Lerp(colour, orange, Mathf.Clamp01((share - 0.76f) * 12.0f));
                    colour.a = Mathf.Clamp01((rim - out01) * size * 0.25f);
                    pixels[y * size + x] = colour;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}
