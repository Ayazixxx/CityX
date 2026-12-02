using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CityX.UI
{
    /// <summary>
    /// A still picture of whoever the player is talking to, from the head down to the waist and cut out of the world (a clear background), for
    /// the conversation's left side (owner, 2026-12-01: "the dude you are talking to on the left side with like the robot"). Taken the way the
    /// HUD's own portrait is (PlayerHud.CaptureNow): his body moved onto the portrait layer for one render and put straight back, a skinned
    /// body as a still copy of its pose, whatever he wears and holds included.
    /// </summary>
    public static class SpeakerPortrait
    {
        /// <summary>The picture's size in pixels: three wide to four tall, as it stands on screen.</summary>
        public const int Width = 384, Height = 512;

        public const float FieldOfView = 30.0f;

        /// <summary>How much of him the picture shows, from the top of his head down: head, chest and belt, as the robot in the owner's picture.</summary>
        public const float BodyShown = 0.62f;

        /// <summary>Room above the hair, in head radii.</summary>
        public const float Headroom = 0.25f;

        /// <summary>The camera stands this far round to his right, so he turns a little toward the text beside him, as the HUD portrait does.</summary>
        public const float TurnDegrees = 22.0f;

        /// <summary>His key light, from the camera (right, up, forward, metres): up and to the left, a lit and a shaded side.</summary>
        public static readonly Vector3 LightOffset = new Vector3(-0.9f, 1.0f, 0.3f);

        public const float LightIntensity = 3.5f;

        /// <summary>A target the size of the picture.</summary>
        public static RenderTexture NewTarget()
        {
            return new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { name = "SpeakerPortrait", antiAliasing = 1 };
        }

        /// <summary>Photographs <paramref name="speaker"/> into <paramref name="target"/>. False when there is no head to frame, no portrait layer or nothing to draw with (a test run without graphics).</summary>
        public static bool Take(Transform speaker, RenderTexture target)
        {
            int layer = LayerMask.NameToLayer(PlayerHud.PortraitLayerName);
            Renderer head = speaker != null ? PlayerHud.FindHeadRenderer(speaker) : null;
            if (head == null || layer < 0 || target == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return false;
            }

            Bounds headBounds = head.bounds;
            float radius = Mathf.Max(headBounds.extents.x, Mathf.Max(headBounds.extents.y, headBounds.extents.z));
            float top = headBounds.max.y;
            var moved = new List<KeyValuePair<GameObject, int>>();
            var standIns = new List<GameObject>();
            var hidden = new List<Renderer>();
            var cameraObject = new GameObject("SpeakerPortraitCamera");
            try
            {
                // Others' bodies kept on the layer for good (the player's own, which PlayerHudBuilder put there) would stand in his picture
                // (owner, 2026-12-01: "i can see myself visible in the picture of the person im talking to"): hidden for the shot.
                foreach (Renderer other in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (other.gameObject.layer == layer && !other.forceRenderingOff && !other.transform.IsChildOf(speaker))
                    {
                        other.forceRenderingOff = true;
                        hidden.Add(other);
                    }
                }
                foreach (Renderer renderer in speaker.GetComponentsInChildren<Renderer>(false))
                {
                    if (!renderer.enabled || !(renderer is MeshRenderer || renderer is SkinnedMeshRenderer))
                    {
                        continue;
                    }
                    if (renderer is SkinnedMeshRenderer skinned)
                    {
                        standIns.Add(PlayerHud.StillCopy(skinned, layer));
                    }
                    else
                    {
                        moved.Add(new KeyValuePair<GameObject, int>(renderer.gameObject, renderer.gameObject.layer));
                        renderer.gameObject.layer = layer;
                    }
                    // A hat or the hair sets the top, nothing held up in a hand does.
                    if (renderer.bounds.center.y >= headBounds.center.y - headBounds.extents.y * 0.2f && renderer.bounds.max.y < headBounds.max.y + radius * 2.0f)
                    {
                        top = Mathf.Max(top, renderer.bounds.max.y);
                    }
                }

                Camera camera = cameraObject.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.cullingMask = 1 << layer;
                camera.fieldOfView = FieldOfView;
                camera.nearClipPlane = 0.05f;
                if (!target.IsCreated())
                {
                    target.Create();
                }
                camera.targetTexture = target;
                UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = false;
                data.renderShadows = false;
                Frame(camera, headBounds, top + radius * Headroom, Mathf.Lerp(top, speaker.position.y, BodyShown), radius, speaker.forward);

                var lightObject = new GameObject("SpeakerPortraitLight");
                lightObject.transform.SetParent(cameraObject.transform, false);
                lightObject.transform.localPosition = LightOffset;
                Light light = lightObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.intensity = LightIntensity;
                light.range = (camera.transform.position - headBounds.center).magnitude + 3.0f;
                light.cullingMask = 1 << layer;
                light.shadows = LightShadows.None;

                camera.Render();
            }
            finally
            {
                foreach (Renderer other in hidden)
                {
                    if (other != null) other.forceRenderingOff = false;
                }
                foreach (KeyValuePair<GameObject, int> entry in moved)
                {
                    if (entry.Key != null) entry.Key.layer = entry.Value;
                }
                foreach (GameObject standIn in standIns)
                {
                    Object.DestroyImmediate(standIn.GetComponent<MeshFilter>().sharedMesh);
                    Object.DestroyImmediate(standIn);
                }
                // Let go of the picture first: a camera removed while it still drew into it took the picture with it (it came out black).
                Camera shot = cameraObject.GetComponent<Camera>();
                if (shot != null) shot.targetTexture = null;
                Object.DestroyImmediate(cameraObject);
            }
            return true;
        }

        /// <summary>Puts the camera before him, a little round to his right, looking level, the picture running from <paramref name="top"/> down to <paramref name="bottom"/>.</summary>
        private static void Frame(Camera camera, Bounds head, float top, float bottom, float radius, Vector3 facing)
        {
            camera.aspect = Width / (float)Height;
            float halfHeight = (top - bottom) * 0.5f;
            float distance = halfHeight / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            facing.y = 0.0f;
            facing = facing.sqrMagnitude > 1e-6f ? facing.normalized : Vector3.forward;
            Vector3 view = Quaternion.AngleAxis(TurnDegrees, Vector3.up) * facing;
            var look = new Vector3(head.center.x, (top + bottom) * 0.5f, head.center.z);
            camera.transform.position = look + view * distance;
            camera.transform.rotation = Quaternion.LookRotation(-view, Vector3.up);
            camera.farClipPlane = distance + radius * 8.0f;
        }
    }
}
