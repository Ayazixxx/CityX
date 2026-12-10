using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CityX.View
{
    /// <summary>
    /// DRAWS THE REFLECTION IN THE MIRROR THE PLAYER IS AT (docs/BATHROOMS.md): one of these in the scene. A second camera, the player's
    /// own turned over in the glass (its place and its view reflected in the mirror's plane, its near plane laid on the glass so nothing
    /// behind the mirror is in the way), draws the room into a picture three quarters of the screen's size (at half, the cel look's black
    /// lines were coarse in the glass beside the room's own), and the mirror's material shows that
    /// picture at each pixel's own place on the screen. For ONE mirror at a time: the nearest that faces the camera within
    /// <see cref="WithinMetres"/> and is in its view; with none, the second camera is off and costs nothing. Every other mirror is
    /// plain glass. A mirrored view has its faces wound the other way, so culling is turned over while that camera draws.
    /// </summary>
    public sealed class MirrorView : MonoBehaviour
    {
        /// <summary>A mirror further from the camera than this is plain glass, metres.</summary>
        public const float WithinMetres = 9.0f;

        /// <summary>How far the reflection sees, metres (a room, and what is out of its window), and its size as a share of the screen's.</summary>
        public const float SeesMetres = 60.0f, PictureShare = 0.75f;

        /// <summary>The near plane lies this far in front of the glass, metres: on it exactly, the glass's own frame flickers in and out of the picture.</summary>
        private const float OffTheGlass = 0.01f;

        private static readonly int Picture = Shader.PropertyToID("_CityXMirrorTex");
        private static readonly Plane[] Frustum = new Plane[6];
        private static MirrorView _instance;
        private static Material _material;

        [Tooltip("The mirrors' material (CityX/Mirror).")]
        public Material MirrorMaterial;

        /// <summary>What mirrors are drawn with: the scene's, or one given by a capture or a test; null where nothing shows mirrors.</summary>
        public static Material Material
        {
            get => _instance != null && _instance.MirrorMaterial != null ? _instance.MirrorMaterial : _material;
            set => _material = value;
        }

        /// <summary>The mirror the reflection is drawn for now; null with none.</summary>
        public MirrorSurface Showing { get; private set; }

        private Camera _camera;
        private RenderTexture _picture;

        private void OnEnable()
        {
            _instance = this;
            RenderPipelineManager.beginCameraRendering += OnBegin;
            RenderPipelineManager.endCameraRendering += OnEnd;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBegin;
            RenderPipelineManager.endCameraRendering -= OnEnd;
            Show(null);
            if (_camera != null)
            {
                Destroy(_camera.gameObject);
            }
            if (_picture != null)
            {
                _picture.Release();
                Destroy(_picture);
            }
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void LateUpdate()
        {
            Look(Camera.main);
        }

        /// <summary>Picks the mirror <paramref name="eye"/> is at and makes ready to draw its reflection. Public so a capture can ask for another camera's.</summary>
        public void Look(Camera eye)
        {
            MirrorSurface nearest = null;
            if (eye != null && eye != _camera)
            {
                GeometryUtility.CalculateFrustumPlanes(eye, Frustum);
                Vector3 from = eye.transform.position;
                float best = WithinMetres * WithinMetres;
                foreach (MirrorSurface mirror in MirrorSurface.All)
                {
                    Vector3 to = from - mirror.Centre;
                    // Before the glass, near it, and the glass in view.
                    if (to.sqrMagnitude < best && Vector3.Dot(to, mirror.Normal) > 0.05f && GeometryUtility.TestPlanesAABB(Frustum, mirror.Bounds))
                    {
                        best = to.sqrMagnitude;
                        nearest = mirror;
                    }
                }
            }
            Show(nearest);
            if (nearest != null)
            {
                Ready(eye);
                Place(eye, nearest);
            }
        }

        private void Show(MirrorSurface mirror)
        {
            if (Showing != mirror)
            {
                if (Showing != null) Showing.Show(false);
                Showing = mirror;
                if (mirror != null) mirror.Show(true);
            }
            if (_camera != null)
            {
                _camera.enabled = mirror != null && _picture != null;
            }
        }

        /// <summary>Whether this machine draws anything at all.</summary>
        public static bool CanDraw => SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;

        /// <summary>The second camera and its picture, made when first wanted and again when the screen changes size.</summary>
        private void Ready(Camera eye)
        {
            int width = Mathf.Max(64, Mathf.RoundToInt(eye.pixelWidth * PictureShare)), height = Mathf.Max(64, Mathf.RoundToInt(eye.pixelHeight * PictureShare));
            // (A machine with no graphics, a server or a test run, draws nothing: the camera is placed all the same, and stays off.)
            if (CanDraw && (_picture == null || _picture.width != width || _picture.height != height))
            {
                if (_picture != null)
                {
                    _picture.Release();
                    Destroy(_picture);
                }
                _picture = new RenderTexture(width, height, 24, UnityEngine.Experimental.Rendering.DefaultFormat.HDR) { name = "MirrorPicture", hideFlags = HideFlags.DontSave };
                Shader.SetGlobalTexture(Picture, _picture);
                if (_camera != null) _camera.targetTexture = _picture;
            }
            if (_camera == null)
            {
                var host = new GameObject("MirrorCamera") { hideFlags = HideFlags.DontSave };
                host.transform.SetParent(transform, false);
                _camera = host.AddComponent<Camera>();
                _camera.targetTexture = _picture;
                UniversalAdditionalCameraData data = _camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = false;   // the picture is graded with the rest of the frame it is shown in
                data.renderShadows = false;
                data.antialiasing = AntialiasingMode.None;
            }
            _camera.enabled = _picture != null;
            _camera.depth = eye.depth - 10.0f;   // drawn before the frame that shows it
            _camera.cullingMask = eye.cullingMask;
            _camera.clearFlags = eye.clearFlags;
            _camera.backgroundColor = eye.backgroundColor;
            _camera.fieldOfView = eye.fieldOfView;
            _camera.aspect = eye.aspect;
            _camera.nearClipPlane = eye.nearClipPlane;
            _camera.farClipPlane = Mathf.Min(eye.farClipPlane, SeesMetres);
        }

        /// <summary>Turns <paramref name="eye"/> over in the mirror's plane: where the second camera stands, how it looks, and its near plane laid on the glass.</summary>
        private void Place(Camera eye, MirrorSurface mirror)
        {
            Vector3 normal = mirror.Normal, on = mirror.Centre;
            Matrix4x4 turnedOver = Reflection(normal, on);
            _camera.transform.SetPositionAndRotation(turnedOver.MultiplyPoint(eye.transform.position),
                Quaternion.LookRotation(turnedOver.MultiplyVector(eye.transform.forward), turnedOver.MultiplyVector(eye.transform.up)));
            _camera.worldToCameraMatrix = eye.worldToCameraMatrix * turnedOver;
            Matrix4x4 view = _camera.worldToCameraMatrix;
            Vector3 glass = view.MultiplyPoint(on + normal * OffTheGlass), faces = view.MultiplyVector(normal).normalized;
            _camera.ResetProjectionMatrix();
            _camera.projectionMatrix = _camera.CalculateObliqueMatrix(new Vector4(faces.x, faces.y, faces.z, -Vector3.Dot(glass, faces)));
        }

        /// <summary>The matrix that turns the world over in the plane through <paramref name="on"/> facing <paramref name="normal"/>.</summary>
        public static Matrix4x4 Reflection(Vector3 normal, Vector3 on)
        {
            float d = -Vector3.Dot(normal, on);
            Matrix4x4 m = Matrix4x4.identity;
            m.m00 = 1.0f - 2.0f * normal.x * normal.x;
            m.m01 = -2.0f * normal.x * normal.y;
            m.m02 = -2.0f * normal.x * normal.z;
            m.m03 = -2.0f * d * normal.x;
            m.m10 = -2.0f * normal.y * normal.x;
            m.m11 = 1.0f - 2.0f * normal.y * normal.y;
            m.m12 = -2.0f * normal.y * normal.z;
            m.m13 = -2.0f * d * normal.y;
            m.m20 = -2.0f * normal.z * normal.x;
            m.m21 = -2.0f * normal.z * normal.y;
            m.m22 = 1.0f - 2.0f * normal.z * normal.z;
            m.m23 = -2.0f * d * normal.z;
            return m;
        }

        // The eye may have moved since LateUpdate (its own LateUpdate may run after this one): the second camera is placed again as it
        // is about to draw, when every camera is where the frame will show it.
        private void OnBegin(ScriptableRenderContext context, Camera drawing)
        {
            if (drawing != _camera || Showing == null)
            {
                return;
            }
            Camera eye = Camera.main;
            if (eye != null)
            {
                Place(eye, Showing);
            }
            GL.invertCulling = true;
        }

        private void OnEnd(ScriptableRenderContext context, Camera drawing)
        {
            if (drawing == _camera)
            {
                GL.invertCulling = false;
            }
        }
    }
}
