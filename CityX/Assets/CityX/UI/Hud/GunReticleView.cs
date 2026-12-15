using CityX.Character;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// The reticle's reactions to shooting, drawn over the existing crosshair
    /// (PlayerHud.Crosshair). Added by PlayerHud at runtime and built lazily
    /// the first time a gun is equipped -- no HUD prefab has to be rebuilt.
    ///
    /// FROM THE THIRD-PERSON-SHOOTER RESEARCH (docs/THIRD_PERSON_PISTOL.md):
    ///  * HIT MARKER. A hit must be CONFIRMED on the reticle itself, and a
    ///    kill must read differently from a hit (four diagonal ticks: white and
    ///    quick for a hit, gold for one in the head, red and longer for a
    ///    kill).
    ///  * OBSTACLE PROMPT. When scenery is between the barrel and the target,
    ///    the crosshair turns red, so a shot never quietly goes into the wall
    ///    while the reticle looks clear.
    ///  * PLAYER STATUS. The reticle dims while reloading.
    ///  * A tiny fire pulse -- feedback that you fired, NOT a spread indicator.
    ///    There is deliberately no bloom: bullets land exactly on the crosshair
    ///    (an explicit ask), and a reticle that swelled with movement or fire
    ///    would be claiming otherwise. The research's own warning: never give
    ///    feedback that misleads about where the bullet goes.
    ///  * A BOW'S DRAW (docs/ARCHERY.md; Hanzo's reticle): two brackets either
    ///    side of the dot close in on it as the string comes back and meet it
    ///    at full draw, where they brighten. How far the draw has come is read
    ///    off the crosshair, where the eye already is.
    /// </summary>
    public sealed class GunReticleView : MonoBehaviour
    {
        public const float HitMarkerSeconds = 0.16f;
        public const float KillMarkerSeconds = 0.32f;
        public const float HeadMarkerSeconds = 0.24f;
        public const float FirePulseSeconds = 0.10f;

        /// <summary>The crosshair's dot, white and see-through (owner, 2026-10-22: "change the crosshair to a white transparent dot"); fainter reloading.</summary>
        public static readonly Color NormalColour = new Color(1.0f, 1.0f, 1.0f, 0.55f);
        public static readonly Color ReloadingColour = new Color(1.0f, 1.0f, 1.0f, 0.2f);
        public static readonly Color BlockedColour = new Color(1.0f, 0.25f, 0.2f, 0.95f);
        public static readonly Color HitColour = new Color(1.0f, 1.0f, 1.0f, 1.0f);
        public static readonly Color HeadColour = new Color(1.0f, 0.8f, 0.2f, 1.0f);   // the gold of a critical hit's number (DamageNumberLook)
        public static readonly Color KillColour = new Color(1.0f, 0.15f, 0.12f, 1.0f);

        /// <summary>A bow's draw brackets: how far from the dot they start and end, pixels, and their colour drawing and at full draw.</summary>
        public const float DrawBracketFarPixels = 34.0f;
        public const float DrawBracketNearPixels = 9.0f;
        public static readonly Color DrawingColour = new Color(1.0f, 1.0f, 1.0f, 0.5f);
        public static readonly Color FullDrawColour = new Color(1.0f, 0.86f, 0.35f, 0.95f);

        private PlayerHud _hud;
        private GunFeel _feel;
        private RectTransform _crosshairRect;
        private Image[] _crosshairBars;
        private RectTransform _markerRoot;
        private Image[] _markerTicks;
        private RectTransform[] _drawBrackets;
        private Image[] _drawBracketImages;

        private float _markerRemaining;
        private float _markerDuration = HitMarkerSeconds;
        private Color _markerColour = HitColour;
        private float _pulseRemaining;

        /// <summary>How far out from the dot a bow's draw brackets are, pixels; negative with none showing (read by tests).</summary>
        public float DrawBracketPixels { get; private set; } = -1.0f;

        /// <summary>The hit/kill marker is showing (read by tests).</summary>
        public bool MarkerVisible => _markerRemaining > 0.0f;

        /// <summary>The colour the marker is currently drawn in.</summary>
        public Color MarkerColour => _markerColour;

        /// <summary>The colour the crosshair bars are currently drawn in.</summary>
        public Color CrosshairColour => _crosshairBars != null && _crosshairBars.Length > 0
            ? _crosshairBars[0].color
            : NormalColour;

        private void Awake()
        {
            _hud = GetComponent<PlayerHud>();
        }

        private void OnDestroy()
        {
            Unhook();
        }

        private void Unhook()
        {
            if (_feel != null)
            {
                _feel.Shot -= OnShot;
                _feel = null;
            }
        }

        private void Update()
        {
            if (_hud == null || _hud.Crosshair == null)
            {
                return;
            }

            if (_feel == null && _hud.Target != null)
            {
                _feel = _hud.Target.GetComponent<GunFeel>();
                if (_feel != null)
                {
                    _feel.Shot += OnShot;
                }
            }

            EnsureBuilt();
            if (_crosshairRect == null)
            {
                return;
            }

            AnimateMarker(Time.deltaTime);
            Colour crosshairState = Colour.Normal;
            if (_feel != null && _feel.HasGun)
            {
                crosshairState = _feel.BarrelBlocked ? Colour.Blocked
                    : _feel.IsReloading ? Colour.Reloading
                    : Colour.Normal;
            }
            ApplyCrosshair(crosshairState, Time.deltaTime);
            ApplyDraw(_feel != null && _feel.HasGun ? _feel.DrawShare : 0.0f);
        }

        /// <summary>The brackets either side of the dot: out wide as a draw starts, in on the dot and bright at full; gone with no draw.</summary>
        private void ApplyDraw(float draw)
        {
            bool showing = draw > 0.0f;
            DrawBracketPixels = showing ? Mathf.Lerp(DrawBracketFarPixels, DrawBracketNearPixels, draw) : -1.0f;
            if (_drawBrackets == null)
            {
                return;
            }
            Color colour = draw >= 1.0f ? FullDrawColour : DrawingColour;
            for (int i = 0; i < _drawBrackets.Length; i++)
            {
                if (_drawBracketImages[i].enabled != showing)
                {
                    _drawBracketImages[i].enabled = showing;
                }
                if (showing)
                {
                    _drawBrackets[i].anchoredPosition = new Vector2((i == 0 ? -1.0f : 1.0f) * DrawBracketPixels, 0.0f);
                    _drawBracketImages[i].color = colour;
                }
            }
        }

        private enum Colour { Normal, Reloading, Blocked }

        private void EnsureBuilt()
        {
            if (_crosshairRect != null)
            {
                return;
            }

            _crosshairRect = _hud.Crosshair.GetComponent<RectTransform>();
            if (_crosshairRect == null)
            {
                return;
            }
            _crosshairBars = _crosshairRect.GetComponentsInChildren<Image>(includeInactive: true);

            var root = new GameObject("HitMarker", typeof(RectTransform));
            _markerRoot = root.GetComponent<RectTransform>();
            _markerRoot.SetParent(_crosshairRect, false);
            _markerRoot.anchorMin = _markerRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _markerRoot.anchoredPosition = Vector2.zero;
            _markerRoot.sizeDelta = Vector2.zero;

            _markerTicks = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1.0f : 1.0f;
                float sy = (i & 2) == 0 ? -1.0f : 1.0f;
                var tick = new GameObject("Tick" + i, typeof(RectTransform));
                var rect = tick.GetComponent<RectTransform>();
                rect.SetParent(_markerRoot, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(2.5f, 9.0f);
                rect.anchoredPosition = new Vector2(sx, sy) * 13.0f;
                // Each tick points at the centre: a diagonal strip, so the four
                // together read as an X with the middle left open.
                rect.localRotation = Quaternion.Euler(0.0f, 0.0f, sx * sy > 0.0f ? -45.0f : 45.0f);
                Image image = tick.AddComponent<Image>();
                image.raycastTarget = false;
                image.color = new Color(1.0f, 1.0f, 1.0f, 0.0f);
                _markerTicks[i] = image;
            }

            // A bow's draw brackets: two upright strips either side of the dot, parented beside the crosshair so its fire pulse does not swell them.
            _drawBrackets = new RectTransform[2];
            _drawBracketImages = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                var bracket = new GameObject("DrawBracket" + i, typeof(RectTransform));
                var rect = bracket.GetComponent<RectTransform>();
                rect.SetParent(_crosshairRect.parent, false);
                rect.anchorMin = rect.anchorMax = _crosshairRect.anchorMin;
                rect.sizeDelta = new Vector2(2.5f, 14.0f);
                Image image = bracket.AddComponent<Image>();
                image.raycastTarget = false;
                image.enabled = false;
                _drawBrackets[i] = rect;
                _drawBracketImages[i] = image;
            }
        }

        private void OnShot(GunShot shot)
        {
            if (!shot.Fired && !shot.Arrived)
            {
                return;
            }

            if (shot.Fired)
            {
                _pulseRemaining = FirePulseSeconds;
            }

            if (shot.Killed)
            {
                ShowMarker(KillColour, KillMarkerSeconds);
            }
            else if (shot.Headshot)
            {
                ShowMarker(HeadColour, HeadMarkerSeconds);
            }
            else if (shot.HitDamageable)
            {
                ShowMarker(HitColour, HitMarkerSeconds);
            }
        }

        private void ShowMarker(Color colour, float seconds)
        {
            _markerColour = colour;
            _markerDuration = seconds;
            _markerRemaining = seconds;
        }

        private void AnimateMarker(float deltaTime)
        {
            if (_markerTicks == null)
            {
                return;
            }

            if (_markerRemaining > 0.0f)
            {
                _markerRemaining = Mathf.Max(0.0f, _markerRemaining - deltaTime);
            }

            float t = _markerDuration > 0.0f ? _markerRemaining / _markerDuration : 0.0f;   // 1 -> 0
            Color colour = _markerColour;
            colour.a = _markerRemaining > 0.0f ? Mathf.Clamp01(t * 1.6f) : 0.0f;
            foreach (Image tick in _markerTicks)
            {
                tick.color = colour;
            }

            // The ticks fly outward as they fade.
            float scale = 1.0f + (1.0f - t) * 0.5f;
            _markerRoot.localScale = new Vector3(scale, scale, 1.0f);
        }

        private void ApplyCrosshair(Colour state, float deltaTime)
        {
            Color colour = state == Colour.Blocked ? BlockedColour
                : state == Colour.Reloading ? ReloadingColour
                : NormalColour;
            foreach (Image bar in _crosshairBars)
            {
                // The marker ticks are children of the crosshair too; leave them to AnimateMarker.
                if (_markerTicks != null && System.Array.IndexOf(_markerTicks, bar) >= 0)
                {
                    continue;
                }
                bar.color = colour;
            }

            if (_pulseRemaining > 0.0f)
            {
                _pulseRemaining = Mathf.Max(0.0f, _pulseRemaining - deltaTime);
            }
            float pulse = _pulseRemaining / FirePulseSeconds;
            float size = 1.0f + 0.25f * pulse;
            _crosshairRect.localScale = new Vector3(size, size, 1.0f);
        }
    }
}
