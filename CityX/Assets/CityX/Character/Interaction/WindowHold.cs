using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A WINDOW THAT TAKES THE CONTROLS while it is open (the loot window, a talk, a trade): the body's keys held, the camera following this body
    /// stopped, the cursor freed to click; all given back as they were when it closes.
    /// </summary>
    public sealed class WindowHold
    {
        private PlayerInputReader _reader;
        private Object _holder;
        private ThirdPersonCamera _camera;
        private bool _cameraWasEnabled;
        private CursorLockMode _cursorWas;

        public bool Held => _holder != null;

        public void Take(Transform body, Object holder)
        {
            if (Held)
            {
                return;
            }
            _holder = holder;
            _reader = body.GetComponent<PlayerInputReader>();
            if (_reader != null) _reader.Hold(holder);
            _camera = null;
            foreach (ThirdPersonCamera camera in Object.FindObjectsByType<ThirdPersonCamera>(FindObjectsSortMode.None))
            {
                if (camera.Target == body) _camera = camera;
            }
            _cameraWasEnabled = _camera != null && _camera.enabled;
            if (_camera != null) _camera.enabled = false;
            _cursorWas = Cursor.lockState;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Give()
        {
            if (!Held)
            {
                return;
            }
            if (_reader != null) _reader.Release(_holder);
            if (_camera != null) _camera.enabled = _cameraWasEnabled;
            Cursor.lockState = _cursorWas;
            Cursor.visible = _cursorWas != CursorLockMode.Locked;
            _holder = null;
            _reader = null;
            _camera = null;
        }
    }
}
