using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using CityX.View;
using CityX.World;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// THE LIFT'S PANEL (docs/BUILDING_TYPES.md "Elevators"): the building's storeys as a board of buttons, the street at the bottom left
    /// as on a real one, the storey the cabin is at marked. A click sends the cabin there; so does E or Enter (a controller's bottom
    /// button) on the picked one, which the arrows (W, A, S, D; a controller's D-pad) move about. Escape closes it.
    ///
    /// Made when a panel is first pressed (LiftInteractor.PanelOpened), not part of the scene: built in code, like the other windows.
    /// </summary>
    public sealed class LiftPanelView : MonoBehaviour
    {
        /// <summary>The most storeys a row of the board has, and the most buttons it shows at once (a taller building scrolls).</summary>
        public const int MostColumns = 8, MostRows = 9;

        private const float Cell = 52.0f, Gap = 6.0f;

        private static readonly Color Back = new Color(0.06f, 0.06f, 0.08f, 0.94f), Title = new Color(0.95f, 0.88f, 0.70f), Face = new Color(1.0f, 1.0f, 1.0f, 0.08f),
            Picked = new Color(1.0f, 0.82f, 0.35f, 0.40f), Here = new Color(0.45f, 0.80f, 0.55f, 0.35f), Ink = new Color(0.90f, 0.91f, 0.94f),
            Hint = new Color(0.60f, 0.62f, 0.68f);

        private static LiftPanelView _instance;

        private readonly WindowHold _hold = new WindowHold();
        private readonly List<Image> _faces = new List<Image>();
        private readonly List<Text> _names = new List<Text>();
        private RectTransform _canvas, _panel;
        private Text _title;
        private LiftPlan _lift;
        private Transform _body;
        private int _here, _picked, _columns, _rows, _first;

        /// <summary>The key that opened the panel has been let go: until then its release is not a choice.</summary>
        private bool _armed;

        public bool Showing => _panel != null && _panel.gameObject.activeSelf;

        /// <summary>The storey picked on the board now (for tests).</summary>
        public int PickedFloor => _picked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Listen()
        {
            _instance = null;
            LiftInteractor.PanelOpened -= Open;
            LiftInteractor.PanelOpened += Open;
        }

        private static void Open(LiftPlan lift, int floor)
        {
            if (_instance == null)
            {
                _instance = new GameObject("LiftPanel").AddComponent<LiftPanelView>();
            }
            _instance.Show(lift, floor);
        }

        /// <summary>How many storeys a row of the board has, for a building of so many.</summary>
        public static int ColumnsFor(int floors) => floors <= 12 ? 4 : floors <= 30 ? 6 : MostColumns;

        /// <summary>A storey's name on its button: the street's is G.</summary>
        public static string NameOf(int floor) => floor == 0 ? "G" : floor.ToString();

        private void Awake()
        {
            _canvas = UiKit.OverlayCanvas(transform, "LiftPanel", 45);
            Image panel = UiKit.MakeImage("Panel", _canvas, Back);
            panel.raycastTarget = true;
            _panel = panel.rectTransform;
            _title = UiKit.MakeLabel("Title", _panel, "Lift", 18, TextAnchor.MiddleCenter, Title);
            Text hint = UiKit.MakeLabel("Hint", _panel, "[E] go there     [Esc] close", 12, TextAnchor.MiddleCenter, Hint);
            hint.name = "Hint";
            for (int i = 0; i < MostColumns * MostRows; i++)
            {
                int index = i;
                Button button = UiKit.MakeButton(_panel, string.Empty, Vector2.zero, new Vector2(Cell, Cell), Face, Ink, () => Clicked(index));
                _faces.Add((Image)button.targetGraphic);
                Text label = button.GetComponentInChildren<Text>();
                label.fontSize = 18;
                _names.Add(label);
            }
            _panel.gameObject.SetActive(false);
        }

        private void Show(LiftPlan lift, int floor)
        {
            GameObject body = LocalPlayerBody.Find();
            if (body == null || lift == null)
            {
                return;
            }
            _lift = lift;
            _body = body.transform;
            _here = _picked = floor;
            _armed = false;
            _columns = ColumnsFor(lift.Floors);
            _rows = Mathf.Min(MostRows, (lift.Floors + _columns - 1) / _columns);
            float width = _columns * (Cell + Gap) - Gap, height = _rows * (Cell + Gap) - Gap;
            UiKit.Place(_panel, Vector2.zero, new Vector2(width + 60.0f, height + 110.0f));
            UiKit.Place(_title.rectTransform, new Vector2(0.0f, height * 0.5f + 30.0f), new Vector2(width, 26.0f));
            UiKit.Place((RectTransform)_panel.Find("Hint"), new Vector2(0.0f, -(height * 0.5f + 32.0f)), new Vector2(width + 40.0f, 20.0f));
            for (int i = 0; i < _faces.Count; i++)
            {
                bool shown = i < _columns * _rows;
                _faces[i].gameObject.SetActive(shown);
                if (shown)
                {
                    // The lowest row of the board at the bottom, as the storeys are.
                    int column = i % _columns, row = i / _columns;
                    UiKit.Place(_faces[i].rectTransform,
                        new Vector2(-width * 0.5f + Cell * 0.5f + column * (Cell + Gap), -height * 0.5f + Cell * 0.5f + row * (Cell + Gap)), new Vector2(Cell, Cell));
                }
            }
            _panel.gameObject.SetActive(true);
            _hold.Take(_body, this);
            Fill();
        }

        private void Close()
        {
            if (Showing)
            {
                _panel.gameObject.SetActive(false);
                _hold.Give();
            }
            _lift = null;
        }

        private void OnDisable()
        {
            Close();
        }

        private void Clicked(int button)
        {
            int floor = _first + button;
            if (_lift != null && floor < _lift.Floors)
            {
                Go(floor);
            }
        }

        private void Go(int floor)
        {
            LiftPlan lift = _lift;
            Close();
            LiftInteractor.Choose(lift, floor);
        }

        private void Update()
        {
            if (!Showing)
            {
                return;
            }
            // Gone from under the hand: the body is no longer in the cabin, or the cabin has left.
            if (_body == null || !LiftView.IsRiding(_lift.Site, _lift, _here, _body.position) || Lifts.Shared.FloorOf(_lift) != _here)
            {
                Close();
                return;
            }
            GameControls controls = GameControls.Now;
            if (controls.Cancel.Pressed)
            {
                Close();
                return;
            }
            int step = 0;
            if (controls.Forward.Pressed || controls.NavUp.Pressed) step += _columns;
            if (controls.Back.Pressed || controls.NavDown.Pressed) step -= _columns;
            if (controls.Right.Pressed || controls.NavRight.Pressed) step += 1;
            if (controls.Left.Pressed || controls.NavLeft.Pressed) step -= 1;
            if (step != 0)
            {
                _picked = Mathf.Clamp(_picked + step, 0, _lift.Floors - 1);
                Fill();
            }
            bool tapped = InteractKey.Tapped;
            if (!_armed)
            {
                _armed = !controls.Interact.Held && !tapped;
            }
            else if (tapped || controls.Confirm.Pressed)
            {
                Go(_picked);
            }
        }

        /// <summary>Shows the rows of the board the picked storey is in, and marks it and the storey the cabin is at.</summary>
        private void Fill()
        {
            int row = _picked / _columns;
            int firstRow = Mathf.Clamp(_first / _columns, row - _rows + 1, row);
            _first = Mathf.Max(0, Mathf.Min(firstRow, (_lift.Floors - 1) / _columns - _rows + 1)) * _columns;
            _title.text = $"Lift     {NameOf(_here)} of {NameOf(_lift.Floors - 1)}";
            for (int i = 0; i < _columns * _rows; i++)
            {
                int floor = _first + i;
                bool there = floor < _lift.Floors;
                _faces[i].enabled = there;
                _names[i].text = there ? NameOf(floor) : string.Empty;
                _faces[i].color = floor == _picked ? Picked : floor == _here ? Here : Face;
            }
        }
    }
}
