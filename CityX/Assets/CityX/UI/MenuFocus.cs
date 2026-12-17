using CityX.Character;
using UnityEngine;

namespace CityX.UI
{
    /// <summary>The mouse pointer, freed for a page that takes over the screen and captured again afterwards if it was captured before.</summary>
    public sealed class FreedCursor
    {
        private bool _wasCaptured;

        public void Free()
        {
            _wasCaptured = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>
        /// Free still, whoever has captured it since (a page opened over this one or before it, closing): it is then captured again at the end.
        /// </summary>
        public void StayFree()
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Free();
            }
        }

        public void Restore()
        {
            if (_wasCaptured)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }

    /// <summary>
    /// What a page that takes over the screen does to the game while it is up: the pointer is freed, the player's input is held and the
    /// orbit camera rests; closing gives each back.
    /// </summary>
    public sealed class MenuFocus
    {
        private readonly FreedCursor _cursor = new FreedCursor();

        /// <summary>
        /// The camera keeps following the player under the page, its look held still (the inventory: owner, 2026-12-07, "make it so the camera
        /// follow the player still when inventory is opened"); otherwise it rests where it is.
        /// </summary>
        private readonly bool _cameraFollows;

        public MenuFocus(bool cameraFollows = false)
        {
            _cameraFollows = cameraFollows;
        }

        public void Take(Object holder, PlayerInputReader input, ThirdPersonCamera orbit)
        {
            _cursor.Free();
            if (input != null) input.Hold(holder);
            if (orbit != null && _cameraFollows) orbit.HoldLook(holder);
            else if (orbit != null) orbit.enabled = false;
        }

        public void GiveBack(Object holder, PlayerInputReader input, ThirdPersonCamera orbit)
        {
            if (input != null) input.Release(holder);
            if (orbit != null && _cameraFollows) orbit.ReleaseLook(holder);
            else if (orbit != null) orbit.enabled = true;
            _cursor.Restore();
        }
    }
}
