using CityX.Character;
using CityX.Core;
using CityX.Items;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// THE STORAGE WINDOW (docs/HOMES.md): the bag on the left and what is kept in one's own furniture on the right, each thing its picture. A click
    /// moves it to the other side; so does E on the picked one, which the arrows (W, A, S, D; a controller's D-pad) move about. Escape closes it.
    /// Reads HomeStorage; built in code, hidden until something is opened.
    /// </summary>
    public sealed class StorageWindowView : MonoBehaviour
    {
        public const int Columns = 5;
        private const int MostSlots = Inventory.StorageSlotCount;
        private const float Cell = 62.0f, Gap = 6.0f, Side = Columns * (Cell + Gap) - Gap;

        private static readonly Color Back = new Color(0.06f, 0.06f, 0.08f, 0.94f), Title = new Color(0.95f, 0.88f, 0.70f), Slot = new Color(1.0f, 1.0f, 1.0f, 0.07f),
            Picked = new Color(1.0f, 0.82f, 0.35f, 0.35f), Ink = new Color(0.90f, 0.91f, 0.94f), Hint = new Color(0.60f, 0.62f, 0.68f);

        private sealed class Grid
        {
            public readonly Image[] Faces = new Image[MostSlots];
            public readonly RawImage[] Icons = new RawImage[MostSlots];
            public readonly Text[] Names = new Text[MostSlots];
            public readonly Text[] Counts = new Text[MostSlots];
            public Text Title;
        }

        private readonly Grid _bag = new Grid(), _kept = new Grid();
        private readonly WindowHold _hold = new WindowHold();
        private GameObject _panel;
        private Text _pickedName;

        public bool Showing => _panel != null && _panel.activeSelf;

        private void Awake()
        {
            RectTransform canvas = UiKit.OverlayCanvas(transform, "StorageWindow", 45);
            Image panel = UiKit.MakeImage("Panel", canvas, Back);
            panel.raycastTarget = true;
            UiKit.Place(panel.rectTransform, Vector2.zero, new Vector2(Side * 2.0f + 90.0f, 390.0f));
            _panel = panel.gameObject;
            Build(_bag, panel.rectTransform, -(Side * 0.5f + 15.0f), true);
            Build(_kept, panel.rectTransform, Side * 0.5f + 15.0f, false);
            _pickedName = UiKit.MakeLabel("Picked", panel.rectTransform, string.Empty, 16, TextAnchor.MiddleCenter, Ink);
            UiKit.Place(_pickedName.rectTransform, new Vector2(0.0f, -146.0f), new Vector2(Side * 2.0f, 24.0f));
            Text hint = UiKit.MakeLabel("Hint", panel.rectTransform, "Click or [E] moves it to the other side     [Esc] close", 12, TextAnchor.MiddleCenter, Hint);
            UiKit.Place(hint.rectTransform, new Vector2(0.0f, -174.0f), new Vector2(Side * 2.0f, 20.0f));
            _panel.SetActive(false);
        }

        private static void Build(Grid grid, RectTransform panel, float middle, bool bag)
        {
            grid.Title = UiKit.MakeLabel("Title", panel, string.Empty, 18, TextAnchor.MiddleLeft, Title);
            UiKit.Place(grid.Title.rectTransform, new Vector2(middle, 168.0f), new Vector2(Side, 26.0f));
            for (int i = 0; i < MostSlots; i++)
            {
                int index = i;
                var at = new Vector2(middle - Side * 0.5f + Cell * 0.5f + i % Columns * (Cell + Gap), 118.0f - i / Columns * (Cell + Gap));
                Button button = UiKit.MakeButton(panel, string.Empty, at, new Vector2(Cell, Cell), Slot, Ink, () => Clicked(bag, index));
                grid.Faces[i] = (Image)button.targetGraphic;
                grid.Names[i] = button.GetComponentInChildren<Text>();
                grid.Names[i].fontSize = 10;
                grid.Names[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                grid.Icons[i] = UiKit.MakeRaw("Icon", grid.Faces[i].rectTransform, null, Color.white);
                UiKit.Place(grid.Icons[i].rectTransform, Vector2.zero, new Vector2(Cell - 8.0f, Cell - 8.0f));
                grid.Counts[i] = UiKit.MakeLabel("Count", grid.Faces[i].rectTransform, string.Empty, 12, TextAnchor.LowerRight, Ink);
                UiKit.Stretch(grid.Counts[i].rectTransform);
                grid.Counts[i].rectTransform.offsetMax = new Vector2(-4.0f, 0.0f);
            }
        }

        private static void Clicked(bool bag, int index)
        {
            HomeStorage storage = HomeStorage.Current;
            if (storage != null)
            {
                storage.Pick(bag, index);
                storage.Move();
            }
        }

        private void OnDisable()
        {
            HomeStorage.Close();
            Show(null);
        }

        private void Update()
        {
            HomeStorage storage = HomeStorage.Current;
            if (storage != null && (storage.Thing == null || storage.Bag == null
                || (storage.Thing.position - storage.Bag.transform.position).sqrMagnitude > HomeStorage.ReachMetres * HomeStorage.ReachMetres || Dead(storage.Bag)))
            {
                HomeStorage.Close();
                storage = null;
            }
            if (storage != null && Showing)
            {
                Keys(storage);
                storage = HomeStorage.Current;
            }
            Show(storage);
        }

        private static bool Dead(Inventory bag)
        {
            var vitals = bag.GetComponent<PlayerVitals>();
            return vitals != null && vitals.IsDead;
        }

        private static void Keys(HomeStorage storage)
        {
            GameControls controls = GameControls.Now;
            if (controls.Cancel.Pressed)
            {
                HomeStorage.Close();
                return;
            }
            int column = storage.Picked % Columns;
            if (controls.Forward.Pressed || controls.NavUp.Pressed) storage.Step(-Columns);
            if (controls.Back.Pressed || controls.NavDown.Pressed) storage.Step(Columns);
            if (controls.Left.Pressed || controls.NavLeft.Pressed)
            {
                if (column == 0 && !storage.InBag) storage.Pick(true, storage.Picked + Columns - 1);
                else if (column > 0) storage.Step(-1);
            }
            if (controls.Right.Pressed || controls.NavRight.Pressed)
            {
                if (column == Columns - 1 && storage.InBag) storage.Pick(false, storage.Picked - Columns + 1);
                else if (column < Columns - 1) storage.Step(1);
            }
            if (InteractKey.Tapped) storage.Move();
        }

        private void Show(HomeStorage storage)
        {
            bool show = storage != null;
            if (_panel != null && _panel.activeSelf != show)
            {
                _panel.SetActive(show);
                if (show) _hold.Take(storage.Bag.transform, this);
                else _hold.Give();
            }
            if (!show)
            {
                return;
            }
            _bag.Title.text = "Your bag";
            _kept.Title.text = $"{storage.Name}   {storage.Stored.Count}/{storage.Slots}";
            for (int i = 0; i < MostSlots; i++)
            {
                Inventory.StorageSlot slot = storage.Bag.Storage[i];
                Fill(_bag, i, true, slot.ItemId, slot.Count, storage.InBag && storage.Picked == i);
                BagEntry entry = i < storage.Stored.Count ? storage.Stored[i] : null;
                Fill(_kept, i, i < storage.Slots, entry?.ItemId, entry?.Count ?? 0, !storage.InBag && storage.Picked == i);
            }
            string picked = storage.InBag ? storage.Bag.Storage[storage.Picked].ItemId : storage.Picked < storage.Stored.Count ? storage.Stored[storage.Picked].ItemId : null;
            _pickedName.text = NameOf(picked);
        }

        private static string NameOf(string itemId) =>
            string.IsNullOrEmpty(itemId) ? string.Empty : ItemRegistry.TryGet(itemId, out ItemDefinition definition) ? definition.DisplayName : itemId;

        private static void Fill(Grid grid, int i, bool there, string itemId, int count, bool picked)
        {
            if (grid.Faces[i].gameObject.activeSelf != there) grid.Faces[i].gameObject.SetActive(there);
            if (!there)
            {
                return;
            }
            Texture2D icon = ItemIcons.For(itemId);
            grid.Faces[i].color = picked ? Picked : Slot;
            grid.Icons[i].texture = icon;
            grid.Icons[i].enabled = icon != null;
            grid.Names[i].text = icon == null ? NameOf(itemId) : string.Empty;
            grid.Counts[i].text = count > 1 ? count.ToString() : string.Empty;
        }
    }
}
