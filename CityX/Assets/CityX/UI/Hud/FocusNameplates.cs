using System.Collections.Generic;
using CityX.Character;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// NAMES AND HEALTH BARS OVER HEADS IN FOCUS MODE (owner, 2026-11-27: "i want to add a white text of the player name/npc name that fades
    /// in above the head of them, as well as a health bar. when in focus mode you can see everyones name and health bar around you"). While
    /// this machine's player is locked on (Tab, ThirdPersonCamera.IsLockedOn), everyone within the lock's reach (a body with a health bar, and story characters, who have a name and no bar)
    /// (LockOn.Range) shows what they are called in white (BodyNames) and their health under it, fading in; leaving focus mode, or them
    /// leaving its reach or dying, fades theirs out. Only on this screen: nothing is sent (another player's health and name already reach
    /// their copy here).
    ///
    /// An enemy's plate shows its level at the left of its bar (owner, 2026-12-07: "make the level visible when you lock onto an enemy"), in a
    /// colour for how it stands to yours (<see cref="LevelColour"/>), or a skull when it is far above you (owner, 2026-12-06, as World of
    /// Warcraft does: EnemyLevels.ShowsSkull). Bodies with no level (people, players, /spawn's) show none.
    ///
    /// Its own overlay canvas under the HUD, scaled like it, as the damage numbers are (DamageNumbers).
    /// </summary>
    [DefaultExecutionOrder(1000)]   // after the follow camera's LateUpdate has put the camera where this frame is drawn from
    public sealed class FocusNameplates : MonoBehaviour
    {
        /// <summary>Under the damage numbers (30): a number flies over the plate it came from.</summary>
        public const int SortingOrder = 29;

        /// <summary>How long a plate takes to fade in, and out, seconds.</summary>
        public const float FadeSeconds = 0.25f;

        /// <summary>How far over the top of a body its plate is, metres (a 2.6 m body's own measure: a head's height again).</summary>
        public const float AboveTheHeadMetres = 0.45f;

        /// <summary>How often who is around is looked for, seconds; a plate follows its body every frame.</summary>
        public const float LookAroundSeconds = 0.1f;

        public const int NameSize = 15;
        public static readonly Vector2 BarSize = new Vector2(90.0f, 8.0f);
        private const float BarBelowName = 14.0f;
        public const int LevelSize = 17;
        private static readonly Vector2 SkullSize = new Vector2(22.0f, 24.0f);

        /// <summary>
        /// An enemy's level in a colour for how it stands to the player's (mine): white about the same, green well below, orange a few above,
        /// red many above (a skull past that, EnemyLevels.SkullLevelsAbove).
        /// </summary>
        public static Color LevelColour(int level, int playerLevel)
        {
            int above = level - playerLevel;
            return above >= 5 ? new Color(1.0f, 0.25f, 0.2f)
                : above >= 3 ? new Color(1.0f, 0.6f, 0.15f)
                : above <= -3 ? new Color(0.45f, 0.9f, 0.4f)
                : Color.white;
        }

        /// <summary>The bar's fill by health left: green full, through yellow, red low.</summary>
        public static Color BarColour(float share) =>
            share > 0.5f ? Color.Lerp(new Color(0.95f, 0.85f, 0.2f), new Color(0.35f, 0.85f, 0.35f), (share - 0.5f) * 2.0f)
                         : Color.Lerp(new Color(0.9f, 0.2f, 0.15f), new Color(0.95f, 0.85f, 0.2f), share * 2.0f);

        private static readonly Vector2 DesignResolution = new Vector2(1152.0f, 648.0f);
        private static Collider[] Around = new Collider[256];

        [Tooltip("The camera the plates are placed for. Empty: the main camera.")]
        public Camera View;

        private sealed class Plate
        {
            public Component Body;
            public IDamageable Hittable;
            public IHealthBar Health;
            public RectTransform Root;
            public CanvasGroup Group;
            public Text Name;
            public Image Bar;
            public Image Fill;
            public Text Level;
            public Image Skull;
            public int ShownLevel = -1;
            public int ShownAgainst = -1;
            public int LevelNow;
            public float Alpha;
            public float Share;
            public bool Wanted;
        }

        private readonly Dictionary<Component, Plate> _plates = new Dictionary<Component, Plate>();
        private readonly Stack<Plate> _spare = new Stack<Plate>();
        private readonly HashSet<Component> _seen = new HashSet<Component>();
        private readonly List<Component> _gone = new List<Component>();
        private RectTransform _root;
        private Canvas _canvas;
        private float _sinceLook = LookAroundSeconds;
        private int _playerLevel = 1;

        /// <summary>Whether focus mode is on for this screen's player now.</summary>
        public static bool Focused => ThirdPersonCamera.Local != null && ThirdPersonCamera.Local.IsLockedOn && ThirdPersonCamera.Local.Target != null;

        /// <summary>The plates up now (fading in or out too), with what they show. For tests and pictures.</summary>
        public IEnumerable<(Component body, string name, float healthShare, float alpha)> Shown
        {
            get
            {
                foreach (Plate plate in _plates.Values)
                {
                    yield return (plate.Body, plate.Name.text, plate.Share, plate.Alpha);
                }
            }
        }

        /// <summary>What an enemy's plate shows of its level: the number ("" with a skull), and whether it is a skull. False with no plate or no level. For tests and pictures.</summary>
        public bool TryLevelShown(Component body, out string level, out bool skull)
        {
            level = string.Empty;
            skull = false;
            if (body == null || !_plates.TryGetValue(body, out Plate plate) || plate.LevelNow <= 0)
            {
                return false;
            }
            skull = plate.Skull.gameObject.activeSelf;
            level = plate.Level.gameObject.activeSelf ? plate.Level.text : string.Empty;
            return true;
        }

        private void Awake()
        {
            _canvas = gameObject.GetComponent<Canvas>();
            if (_canvas == null)
            {
                _canvas = gameObject.AddComponent<Canvas>();
            }
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = SortingOrder;
            CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = gameObject.AddComponent<CanvasScaler>();
            }
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = DesignResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            _root = GetComponent<RectTransform>();
        }

        private void LateUpdate()
        {
            bool focused = Focused;
            _sinceLook += Time.deltaTime;
            if (_sinceLook >= LookAroundSeconds)
            {
                _sinceLook = 0.0f;
                LookAround(focused);
            }
            float step = Time.deltaTime / FadeSeconds;
            _gone.Clear();
            foreach (Plate plate in _plates.Values)
            {
                bool wanted = focused && plate.Wanted && plate.Body != null && plate.Hittable.IsAlive;
                plate.Alpha = Mathf.MoveTowards(plate.Alpha, wanted ? 1.0f : 0.0f, step);
                if (plate.Alpha <= 0.0f && !wanted)
                {
                    _gone.Add(plate.Body);
                    continue;
                }
                Place(plate);
            }
            foreach (Component body in _gone)
            {
                Retire(body);
            }
        }

        /// <summary>Who is within the lock's reach of this screen's player: a plate for each, theirs kept, the rest let fade.</summary>
        private void LookAround(bool focused)
        {
            foreach (Plate plate in _plates.Values)
            {
                plate.Wanted = false;
            }
            if (!focused)
            {
                return;
            }
            Transform player = ThirdPersonCamera.Local.Target;
            PlayerVitals own = player.GetComponentInParent<PlayerVitals>();
            _playerLevel = own != null ? own.Level : 1;
            _seen.Clear();
            int count = CityX.Core.Overlaps.Sphere(player.position, LockOn.Range, ref Around, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = Around[i];
                if (hit == null || hit.transform == player || hit.transform.IsChildOf(player))
                {
                    continue;
                }
                IDamageable hittable = hit.GetComponentInParent<IDamageable>();
                if (!(hittable is Component body) || !hittable.IsAlive || !_seen.Add(body) || !(hittable is IHealthBar || hittable is UniqueNpc)
                    || PlayerVitals.IsHiddenFrom(hittable, player.position))
                {
                    continue;   // someone to be seen: a body with a health bar, or a story character (a name and no bar)
                }
                IHealthBar health = hittable as IHealthBar;
                if (!_plates.TryGetValue(body, out Plate plate))
                {
                    plate = Take(body, hittable, health);
                    _plates[body] = plate;
                }
                plate.Wanted = true;
                plate.LevelNow = EnemyLevel.Of(body);   // (a copy is told its level a moment after it arrives)
            }
        }

        private Plate Take(Component body, IDamageable hittable, IHealthBar health)
        {
            Plate plate = _spare.Count > 0 ? _spare.Pop() : Make();
            plate.Body = body;
            plate.Hittable = hittable;
            plate.Health = health;
            plate.Alpha = 0.0f;
            plate.LevelNow = EnemyLevel.Of(body);
            plate.ShownLevel = -1;
            plate.Name.text = BodyNames.Of(body);
            plate.Bar.gameObject.SetActive(health != null);
            plate.Root.gameObject.SetActive(true);
            return plate;
        }

        private void Retire(Component body)
        {
            if (!_plates.TryGetValue(body, out Plate plate))
            {
                return;
            }
            _plates.Remove(body);
            plate.Root.gameObject.SetActive(false);
            plate.Body = null;
            _spare.Push(plate);
        }

        private Plate Make()
        {
            RectTransform root = UiKit.NewChild("Nameplate", _root);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(BarSize.x + 60.0f, 40.0f);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            Text name = UiKit.MakeText(root, "Name", string.Empty, NameSize, Color.white);
            name.fontStyle = FontStyle.Bold;
            name.alignment = TextAnchor.LowerCenter;
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            name.verticalOverflow = VerticalWrapMode.Overflow;
            name.raycastTarget = false;
            Outline outline = name.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.0f, 0.0f, 0.0f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            UiKit.Place(name.rectTransform, new Vector2(0.0f, BarBelowName * 0.5f + 2.0f), new Vector2(BarSize.x + 160.0f, 22.0f));

            Image back = UiKit.MakeImage("Bar", root, new Color(0.0f, 0.0f, 0.0f, 0.7f));
            back.raycastTarget = false;
            UiKit.Place(back.rectTransform, new Vector2(0.0f, -BarBelowName * 0.5f), BarSize + new Vector2(2.0f, 2.0f));
            Image fill = UiKit.MakeImage("Fill", back.rectTransform, Color.white);
            fill.raycastTarget = false;
            RectTransform fillRect = fill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(1.0f, 1.0f);
            fillRect.offsetMax = new Vector2(-1.0f, -1.0f);
            // The level at the bar's left end, as World of Warcraft's frames have it; the skull in its place.
            var levelAt = new Vector2(-BarSize.x * 0.5f - 14.0f, -BarBelowName * 0.5f);
            Text level = UiKit.MakeText(root, "Level", string.Empty, LevelSize, Color.white);
            level.fontStyle = FontStyle.Bold;
            level.alignment = TextAnchor.MiddleCenter;
            level.horizontalOverflow = HorizontalWrapMode.Overflow;
            level.verticalOverflow = VerticalWrapMode.Overflow;
            level.raycastTarget = false;
            Outline levelOutline = level.gameObject.AddComponent<Outline>();
            levelOutline.effectColor = new Color(0.0f, 0.0f, 0.0f, 0.85f);
            levelOutline.effectDistance = new Vector2(1.5f, -1.5f);
            UiKit.Place(level.rectTransform, levelAt, new Vector2(30.0f, 18.0f));
            Image skull = UiKit.MakeImage("Skull", root, Color.white);
            skull.sprite = HudArt.Skull;
            skull.raycastTarget = false;
            UiKit.Place(skull.rectTransform, levelAt, SkullSize);
            level.gameObject.SetActive(false);
            skull.gameObject.SetActive(false);
            return new Plate { Root = root, Group = group, Name = name, Bar = back, Fill = fill, Level = level, Skull = skull };
        }

        /// <summary>The camera the canvas is drawn by: none for the overlay the game uses; a render test draws it through its own camera.</summary>
        private Camera CanvasCamera => _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;

        private void Place(Plate plate)
        {
            Camera view = View != null ? View : Camera.main;
            Vector3 top = TopOf(plate.Body);
            Vector3 screen = view != null ? view.WorldToScreenPoint(top) : Vector3.back;
            if (screen.z <= 0.0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, CanvasCamera, out Vector2 local))
            {
                plate.Group.alpha = 0.0f;
                return;
            }
            plate.Root.anchoredPosition = local;
            // Further off, a little smaller, as the damage numbers shrink (never under three quarters: it must still read).
            plate.Root.localScale = Vector3.one * Mathf.Lerp(1.0f, 0.75f, Mathf.InverseLerp(5.0f, LockOn.Range, screen.z));
            plate.Group.alpha = plate.Alpha;
            ShowLevel(plate);
            if (plate.Health == null)
            {
                return;
            }
            float max = plate.Health.MaxHealth;
            float share = max > 0.0f ? Mathf.Clamp01(plate.Health.Health / max) : 0.0f;
            plate.Share = share;
            plate.Fill.rectTransform.anchorMax = new Vector2(share, 1.0f);   // the bar's length is the health left, as the HUD's own bars
            plate.Fill.color = BarColour(share);
        }

        /// <summary>The level's number or skull, redrawn when it or the player's level changes.</summary>
        private void ShowLevel(Plate plate)
        {
            if (plate.LevelNow == plate.ShownLevel && _playerLevel == plate.ShownAgainst)
            {
                return;
            }
            plate.ShownLevel = plate.LevelNow;
            plate.ShownAgainst = _playerLevel;
            bool levelled = plate.LevelNow > 0;
            bool skull = levelled && EnemyLevels.ShowsSkull(plate.LevelNow, _playerLevel);
            plate.Skull.gameObject.SetActive(skull);
            plate.Level.gameObject.SetActive(levelled && !skull);
            plate.Level.text = levelled ? plate.LevelNow.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
            plate.Level.color = LevelColour(plate.LevelNow, _playerLevel);
        }

        /// <summary>The top of a body (its controller's, or else its colliders'), and the plate's height over it, scaled with the body.</summary>
        private static Vector3 TopOf(Component body)
        {
            CharacterController controller = body.GetComponentInChildren<CharacterController>();
            if (controller != null && controller.enabled)
            {
                Bounds bounds = controller.bounds;
                return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z) + Vector3.up * (AboveTheHeadMetres * bounds.size.y / 2.6f);
            }
            Collider part = body.GetComponentInChildren<Collider>();
            if (part != null)
            {
                Bounds bounds = part.bounds;
                return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z) + Vector3.up * (AboveTheHeadMetres * 0.5f);
            }
            return body.transform.position + Vector3.up * (2.6f + AboveTheHeadMetres);
        }
    }
}
