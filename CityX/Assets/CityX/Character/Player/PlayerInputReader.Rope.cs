using UnityEngine;
using UnityEngine.InputSystem;

namespace CityX.Character
{
    /// <summary>
    /// THE ROPE'S CONTROLS WHILE THE BODY IS DOWN (GrappleSwing.Rope.cs, docs/GRAPPLE_RAGDOLL.md), read from the limp branch of Update,
    /// which otherwise reads only Space. Hanging limp from the rope, the same keys as on its feet with it: WASD pushes, Shift reels in,
    /// Ctrl pays out, Space lets go with a hop, left-click catches a new spot (or lets go, at nothing). Let go of and flipping back up,
    /// left-click fires the next hook without waiting for the flip.
    /// </summary>
    public sealed partial class PlayerInputReader
    {
        private void TickRopedSwing(GameControls controls, float deltaTime)
        {
            Vector2 move = Vector2.zero;
            move += controls.Move;
            Transform yawSource = YawSource != null ? YawSource : (Camera.main != null ? Camera.main.transform : null);
            float yaw = yawSource != null ? yawSource.eulerAngles.y : 0.0f;
            _grappleSwing.Tick(move, yaw, controls.Jump.Pressed, controls.Attack.Pressed, controls.Sprint.Held, controls.Crouch.Held, deltaTime,
                GrappleAim());
        }

        /// <summary>A body that is down but in the air off a rope (let go of the last one, flipping back up) fires the next hook.</summary>
        private void TickHookWhileDown(GameControls controls)
        {
            if (_grappleSwing == null || _grappleSwing.EquippedHook == null || !controls.Attack.Pressed)
            {
                return;
            }
            Ray? aim = GrappleAim();
            if (aim != null)
            {
                _grappleSwing.TryFire(aim.Value.origin, aim.Value.direction);
            }
        }

        /// <summary>Where a hook fired now would fly: from the camera, the way it looks. Null with no camera.</summary>
        private static Ray? GrappleAim()
        {
            Camera view = Camera.main;
            return view != null ? new Ray(view.transform.position, view.transform.forward) : (Ray?)null;
        }
    }
}
