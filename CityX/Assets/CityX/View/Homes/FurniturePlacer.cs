using CityX.Character;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// The ghost of the furniture being put down (FurniturePlacing, docs/HOMES.md): green where it can stand, red where it cannot, with the reason under
    /// the crosshair (<see cref="Words"/>, read by the prompt). E puts it down, R turns it, Escape stops.
    /// </summary>
    public sealed class FurniturePlacer : MonoBehaviour
    {
        private static readonly Color Good = new Color(0.35f, 1.0f, 0.45f), Bad = new Color(1.0f, 0.30f, 0.25f);

        /// <summary>The furniture held, and what to say of it; empty while none is.</summary>
        public static string Name { get; private set; } = string.Empty;

        public static string Words { get; private set; } = string.Empty;

        private GameObject _ghost;
        private HomeFurniture _of;
        private Material _tint;

        private void OnDisable()
        {
            FurniturePlacing.End();
            Drop();
        }

        private void OnDestroy()
        {
            if (_tint != null) Destroy(_tint);
        }

        private void Drop()
        {
            if (_ghost != null) Destroy(_ghost);
            _ghost = null;
            _of = null;
            Name = Words = string.Empty;
        }

        private void LateUpdate()
        {
            Transform body = FurniturePlacing.Active ? FurniturePlacing.Bag.transform : null;
            var vitals = body != null ? body.GetComponent<PlayerVitals>() : null;
            if (body == null || !FurniturePlacing.StillThere || (vitals != null && vitals.IsDead))
            {
                FurniturePlacing.End();
                if (_ghost != null) Drop();
                return;
            }
            var reader = body.GetComponent<PlayerInputReader>();
            bool keys = reader == null || reader.TakesNewPresses;
            if (keys && GameControls.Now.Cancel.Pressed)
            {
                FurniturePlacing.End();
                Drop();
                return;
            }
            if (keys && GameControls.Now.Reload.Pressed) FurniturePlacing.Turn();
            Tick(body, keys && !InteractKey.Typing && GameControls.Now.Interact.Pressed);
        }

        /// <summary>Holds the ghost where the player points and, on <paramref name="putDown"/>, puts the furniture there. Public for tests.</summary>
        public void Tick(Transform body, bool putDown)
        {
            HomeFurniture what = FurniturePlacing.What;
            if (_of != what)
            {
                Drop();
                _of = what;
                _ghost = FurnitureModel.Build(transform, what, Tint(), false);
            }
            Name = Items.FurnitureItems.NameOf(what.ItemId);
            CityWorld world = CurrentWorld.Instance;
            Transform eye = InteractionReach.LookSource(body);
            Vector3 aim = FurniturePlacing.Aim(body.position, eye.position, eye.forward);
            HomeRoom room = HomeRoom.At(world, body.position);
            string why;
            if (room == null)
            {
                why = "Go into a corner room of a building.";
                _ghost.transform.SetPositionAndRotation(aim, Quaternion.Euler(0.0f, body.eulerAngles.y + 180.0f + FurniturePlacing.Yaw, 0.0f));
            }
            else
            {
                // Facing the player, in the building's quarter turns, till they turn it.
                float facing = Mathf.Round((body.eulerAngles.y + 180.0f - room.WorldYaw) / 90.0f) * 90.0f;
                PlacedFurniture piece = room.Settle(what, room.ToLocal(aim), facing + FurniturePlacing.Yaw, FurniturePlacing.Turned);
                why = HomeBook.Shared.WhyNotPlace(world, room, piece, Homes.Me);
                _ghost.transform.SetPositionAndRotation(room.ToWorld(piece.At), Quaternion.Euler(0.0f, room.WorldYaw + piece.Yaw, 0.0f));
                if (why == null && putDown)
                {
                    Inventory bag = FurniturePlacing.Bag;
                    int slot = FurniturePlacing.Slot;
                    FurniturePlacing.End();
                    Drop();
                    Homes.Place(bag, slot, room, piece);
                    return;
                }
            }
            Words = (why != null ? why + "\n" : "[E] Put down     ") + "[R] Turn     [Esc] Stop";
            Tint().SetColor("_BaseColor", why == null ? Good : Bad);
        }

        private Material Tint()
        {
            if (_tint == null)
            {
                _tint = new Material(Core.LitShader.Find()) { name = "FurnitureGhost" };
            }
            return _tint;
        }
    }
}
