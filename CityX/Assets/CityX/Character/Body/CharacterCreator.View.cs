using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// WHERE THE BODY IS SEEN FROM: zoomed toward what the mouse is over (<see cref="CreatorZoom"/>), and raised over it or sunk under it
    /// by a drag up or down beside it (<see cref="CreatorTilt"/>). The zoom's own limits and its way home are kept in the level camera's
    /// terms, the camera as it would stand untilted; the tilt turns that about the point of the body the view's middle is on.
    /// </summary>
    public sealed partial class CharacterCreator
    {
        private float _tilt;
        private Vector3? _cameraHome;
        private Quaternion _cameraHomeTurn;

        /// <summary>How far the camera is raised over the level view (sunk under it, below 0), degrees.</summary>
        public float Tilt => _tilt;

        /// <summary>Where the camera stands, in its parent's space, before it is zoomed: where the belt is seen from (the character list's view too).</summary>
        public Vector3 CameraHome
        {
            get
            {
                if (_cameraHome == null)
                {
                    _cameraHome = Camera.transform.localPosition;
                    _cameraHomeTurn = Camera.transform.localRotation;
                }
                return _cameraHome.Value;
            }
        }

        /// <summary>Which way the level camera looks, in its parent's space.</summary>
        private Vector3 LevelForward
        {
            get
            {
                _ = CameraHome;
                return _cameraHomeTurn * Vector3.forward;
            }
        }

        /// <summary>A point of the body's upright line, in the camera's parent's space.</summary>
        private Vector3 UprightLine
        {
            get
            {
                if (RotationPivot == null)
                {
                    return Vector3.zero;
                }
                Transform stage = Camera.transform.parent;
                return stage != null ? stage.InverseTransformPoint(RotationPivot.position) : RotationPivot.position;
            }
        }

        /// <summary>Where the camera would stand untilted, in its parent's space: what the zoom moves.</summary>
        private Vector3 LevelPlace
        {
            get
            {
                Vector3 place = Camera.transform.localPosition;
                return _tilt == 0.0f ? place : CreatorTilt.Level(place, _tilt, LevelForward, UprightLine);
            }
        }

        /// <summary>Stands the camera where <paramref name="level"/> and the tilt have it.</summary>
        private void PlaceView(Vector3 level)
        {
            Vector3 forward = LevelForward;
            Transform view = Camera.transform;
            view.localPosition = _tilt == 0.0f ? level : CreatorTilt.Tilted(level, _tilt, forward, UprightLine);
            view.localRotation = CreatorTilt.Turn(_tilt, forward) * _cameraHomeTurn;
        }

        /// <summary>
        /// Raises the camera over the body by <paramref name="degrees"/> (sinks it, below 0), about the point of the body the middle of the
        /// view is on, as far as <see cref="CreatorTilt.SteepestDegrees"/> lets it.
        /// </summary>
        public void TiltBy(float degrees)
        {
            if (Camera == null)
            {
                return;
            }
            Vector3 level = LevelPlace;
            _tilt = CreatorTilt.Kept(_tilt + degrees, CreatorTilt.LooksDownDegrees(LevelForward));
            PlaceView(level);
        }

        /// <summary>The camera <paramref name="share"/> of the way back to where it started, level.</summary>
        private void ViewToHome(float share)
        {
            if (Camera == null)
            {
                return;
            }
            Vector3 home = CameraHome;
            Vector3 level = LevelPlace;
            _tilt = Mathf.Lerp(_tilt, 0.0f, share);
            PlaceView(Vector3.Lerp(level, home, share));
        }

        /// <summary>Straight in or out (negative is in), with no mouse to zoom toward.</summary>
        public void Zoom(float step)
        {
            if (Camera == null)
            {
                return;
            }
            Vector3 home = CameraHome;
            Vector3 level = LevelPlace;
            level.z += level.z < 0.0f ? -step : step;
            PlaceView(CreatorZoom.Kept(level, home, MinimumCameraDistance, MaximumCameraDistance));
        }

        /// <summary>One notch in or out, keeping what is under <paramref name="screenPosition"/> under it (CreatorZoom).</summary>
        public void ZoomAt(Vector2 screenPosition, bool closer)
        {
            if (Camera == null)
            {
                return;
            }
            Vector3 home = CameraHome;
            Vector3 level = LevelPlace;
            Vector3 stepped = CreatorZoom.Step(level, CreatorZoom.UpAndDownOnly(FocusUnder(screenPosition, level), home), closer, home, MinimumCameraDistance, MaximumCameraDistance);
            if (_tilt != 0.0f)
            {
                // The point the tilt goes round moves with the zoom. The camera goes where this notch takes it about the point it has now, which
                // keeps what is under the mouse under it, and its level place is read back from there.
                Vector3 forward = LevelForward, line = UprightLine;
                Vector3 really = CreatorTilt.TiltedWith(stepped, level, _tilt, forward, line);
                stepped = CreatorZoom.Kept(CreatorTilt.Level(really, _tilt, forward, line), home, MinimumCameraDistance, MaximumCameraDistance);
            }
            PlaceView(stepped);
        }

        /// <summary>
        /// What a screen point is over, as the level camera at <paramref name="level"/> would see it: the body or head, or else the upright
        /// plane through the body's middle.
        /// </summary>
        private Vector3 FocusUnder(Vector2 screenPosition, Vector3 level)
        {
            Ray ray = Camera.ScreenPointToRay(screenPosition);
            Transform stage = Camera.transform.parent;
            float nearest = RayLength;
            bool found = false;
            Vector3 point = default;
            foreach (Collider part in new Collider[] { BodyCollider, HeadCollider })
            {
                if (part != null && part.Raycast(ray, out RaycastHit hit, nearest))
                {
                    nearest = hit.distance;
                    point = hit.point;
                    found = true;
                }
            }
            if (found)
            {
                Vector3 place = stage != null ? stage.InverseTransformPoint(point) : point;
                return _tilt == 0.0f ? place : CreatorTilt.Levelled(place, level, _tilt, LevelForward, UprightLine);
            }

            return OnTheBodysPlane(ray, level);
        }

        /// <summary>Where <paramref name="ray"/> crosses the upright plane through the body's middle, as the level camera at <paramref name="level"/> would see it.</summary>
        private Vector3 OnTheBodysPlane(Ray ray, Vector3 level)
        {
            Transform stage = Camera.transform.parent;
            Vector3 from = stage != null ? stage.InverseTransformPoint(ray.origin) : ray.origin;
            Vector3 way = stage != null ? stage.InverseTransformDirection(ray.direction) : ray.direction;
            if (_tilt != 0.0f)
            {
                Vector3 forward = LevelForward;
                from = CreatorTilt.Levelled(from, level, _tilt, forward, UprightLine);
                way = CreatorTilt.LevelledDirection(way, _tilt, forward);
            }
            float along = Mathf.Abs(way.z) > 1e-4f ? -from.z / way.z : -1.0f;
            return along > 0.0f ? from + way * along : from + way;
        }

        /// <summary>
        /// The view the body is painted from, as a share of the camera's distance from where it starts: close enough for detail, the whole body
        /// still in sight (owner, 2026-11-10: "make it zoom into this camera angle when as the editor tools fade in, at the current pov it is too
        /// far back for any detailed painting"; the screenshot had the body at 62% of the screen's height, against 43%).
        /// </summary>
        public const float PaintingViewShare = 0.69f;

        /// <summary>What the painting view closes in on: the point this far up the screen from where the camera starts (the body's middle).</summary>
        private const float PaintingViewFocusHeight = 0.44f;

        /// <summary>The camera <paramref name="share"/> of the way (eased) from where it starts to the painting view.</summary>
        public void EaseIntoPaintingView(float share)
        {
            if (Camera == null)
            {
                return;
            }
            Vector3 home = CameraHome;
            float tilt = _tilt;
            _tilt = 0.0f;
            PlaceView(home);   // the view's own measure is taken from where it starts, level
            Vector3 focus = CreatorZoom.UpAndDownOnly(
                OnTheBodysPlane(Camera.ViewportPointToRay(new Vector3(0.5f, PaintingViewFocusHeight, 0.0f)), home), home);
            Vector3 painting = CreatorZoom.Kept(focus + (home - focus) * PaintingViewShare, home, MinimumCameraDistance, MaximumCameraDistance);
            _tilt = tilt;
            PlaceView(Vector3.Lerp(home, painting, Mathf.SmoothStep(0.0f, 1.0f, share)));
        }
    }
}
