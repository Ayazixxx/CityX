using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// What a bullet leaves in the air: a thin thread of smoke down its whole path, there a moment longer than the streak
    /// (<see cref="BulletTracer"/>), widening, rising and wavering as it thins to nothing. It is what lets the eye follow a shot after the
    /// streak has gone (owner, 2026-12-14: "make the bullet trails look better").
    /// </summary>
    public sealed class BulletWake : MonoBehaviour
    {
        public const float LifeSeconds = 0.5f;

        /// <summary>No more than this many hang in the air at once: an automatic's burst is a few threads, never a fog.</summary>
        public const int MostAtOnce = 18;

        /// <summary>How solid it is when it appears, and how wide it starts and ends, in the streak's own widths (BulletTracer.WorldWidthAt).</summary>
        public const float Opacity = 0.2f;

        public const float WidthAtFirst = 2.0f, WidthAtLast = 9.0f;

        /// <summary>It begins this far out of the muzzle: the flash is there.</summary>
        public const float FromMuzzleMetres = 0.4f;

        private const int Points = 9;
        private const float RiseMetresPerSecond = 0.14f;
        private const float WaverMetres = 0.05f;

        private static readonly Color Smoke = new Color(0.86f, 0.86f, 0.88f, 1.0f);
        private static Material _material;

        private LineRenderer _line;
        private Vector3 _start;
        private Vector3 _end;
        private Vector3 _across;
        private float _phase;
        private float _age;

        /// <summary>How many are in the air now.</summary>
        public static int Live { get; private set; }

        public static Material EnsureMaterial()
        {
            if (_material == null)
            {
                _material = GlowShapes.Painted("BulletWake", Color.white, false, SoftGlow.Stripe());
            }
            return _material;
        }

        public static void Leave(Vector3 start, Vector3 end)
        {
            Vector3 path = end - start;
            if (Live >= MostAtOnce || path.magnitude < FromMuzzleMetres * 3.0f)
            {
                return;
            }
            var wake = new GameObject("BulletWake").AddComponent<BulletWake>();
            Vector3 across = Vector3.Cross(path, Vector3.up);
            wake._start = start + path.normalized * FromMuzzleMetres;
            wake._end = end;
            wake._across = across.sqrMagnitude > 1e-6f ? across.normalized : Vector3.right;
            wake._phase = Random.value * 6.2831f;
            wake.Draw();
        }

        private void Awake()
        {
            Live++;
            _line = gameObject.AddComponent<LineRenderer>();
            _line.sharedMaterial = EnsureMaterial();
            _line.positionCount = Points;
            _line.useWorldSpace = true;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
        }

        private void OnDestroy() => Live--;

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= LifeSeconds)
            {
                Destroy(gameObject);
                return;
            }
            Draw();
        }

        private void Draw()
        {
            float life = _age / LifeSeconds;
            for (int i = 0; i < Points; i++)
            {
                float along = i / (Points - 1.0f);
                float waver = Mathf.Sin(_phase + along * 11.0f) * WaverMetres * life;
                _line.SetPosition(i, Vector3.Lerp(_start, _end, along) + _across * waver + Vector3.up * (RiseMetresPerSecond * _age + waver * 0.5f));
            }
            float width = Mathf.Lerp(WidthAtFirst, WidthAtLast, Mathf.Sqrt(life));
            _line.startWidth = BulletTracer.WorldWidthAt(_start) * width;
            _line.endWidth = BulletTracer.WorldWidthAt(_end) * width;
            Color colour = Smoke;
            colour.a = Opacity * (1.0f - life) * (1.0f - life);
            _line.endColor = colour;
            colour.a *= 0.6f;   // thinner by the gun, where the shooter looks through it
            _line.startColor = colour;
        }
    }
}
