using UnityEngine;

namespace CityX.Character
{
    /// <summary>A gun that makes the trigger wait between its shots.</summary>
    public interface IFiresAtARate
    {
        /// <summary>Seconds before the next shot can go.</summary>
        float FireCooldownRemaining { get; }
    }

    /// <summary>
    /// The finger on a gun's trigger. An automatic fires for as long as the button is held (the gun gates its rate); anything else once a press,
    /// and A PRESS A MOMENT TOO EARLY IS KEPT: one that comes while the gun is still between shots, within <see cref="MemorySeconds"/> of the next,
    /// fires it as soon as it can. Clicking as fast as a pistol fires lost every click that landed a few hundredths of a second early, which is
    /// felt as a gun that does not listen (what shooters call an input buffer). It never fires faster, nor twice for one press.
    /// </summary>
    public struct GunTrigger
    {
        public const float MemorySeconds = 0.12f;

        private bool _kept;

        /// <summary>Whether to pull <paramref name="gun"/>'s trigger this frame.</summary>
        public bool Pulls(IEquippableGun gun, ControlState button)
        {
            if (gun.IsAutomatic)
            {
                _kept = false;
                return button.Held;
            }
            float wait = gun is IFiresAtARate rated ? rated.FireCooldownRemaining : 0.0f;
            if (button.Pressed && wait > 0.0f && wait <= MemorySeconds)
            {
                _kept = true;
                return false;
            }
            if (button.Pressed || (_kept && wait <= 0.0f))
            {
                _kept = false;
                return true;
            }
            _kept &= wait > 0.0f && wait <= MemorySeconds;
            return false;
        }
    }
}
