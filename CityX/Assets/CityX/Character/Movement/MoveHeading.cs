using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// WHICH WAY THE KEYS WALK FROM (owner, 2026-11-28: "make it so the character turns and walks in the direction of the wasd key you are pressing
    /// ... you can still move your mouse around to look at different angles and it continues to do the same movement as long as the key is being
    /// held. but make it so when W is being held that it still moves dependent on where the camera is looking"; then "make it so W+A or W+D doesnt
    /// follow the camera Only W"). W and its pairs (W+A, W+D) walk the way the camera looks, steered by it (then: "make it so W+A and W+D does follow the
    /// camera"). Any other keys (A, S, D, S+A, S+D) walk the way they pointed from the camera when they were pressed, and keep to it while the camera looks round; pressing other keys reads the camera
    /// again. Pure: the player's input gives it the keys and the camera's yaw each frame.
    /// </summary>
    public sealed class MoveHeading
    {
        /// <summary>Keys or a stick within this of straight ahead have W in them, degrees: W alone, W and A, W and D (45 off); A or D alone are 90 off.</summary>
        public const float AheadDegrees = 67.5f;

        /// <summary>Keys (or a stick) turned further than this from those that were pressed are new ones, degrees.</summary>
        public const float NewKeysDegrees = 10.0f;

        private bool _held;
        private float _yaw;
        private Vector2 _keys;

        /// <summary>True while keys without W hold the way they were pressed.</summary>
        public bool Held => _held;

        /// <summary>The camera's yaw when the keys held were pressed (meaningful while <see cref="Held"/>).</summary>
        public float HeldYaw => _yaw;

        /// <summary>The yaw <paramref name="keys"/> are read from this frame, with the camera at <paramref name="cameraYaw"/>.</summary>
        public float From(Vector2 keys, float cameraYaw)
        {
            if (keys.sqrMagnitude < 1e-4f || Vector2.Angle(keys, Vector2.up) <= AheadDegrees)
            {
                _held = false;
                return cameraYaw;
            }
            if (!_held || Vector2.Angle(keys, _keys) > NewKeysDegrees)
            {
                _held = true;
                _yaw = cameraYaw;
                _keys = keys;
            }
            return _yaw;
        }

        /// <summary>Lets go of the way held (locked on, a swing, a guard: the keys are read from the camera there).</summary>
        public void Reset()
        {
            _held = false;
        }
    }
}
