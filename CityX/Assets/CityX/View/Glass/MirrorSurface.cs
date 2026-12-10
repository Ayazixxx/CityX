using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CityX.View
{
    /// <summary>
    /// A mirror's glass (owner, 2026-12-10: "make the bathrooms also have a mirror that is functional"): a flat sheet facing its own +z,
    /// on whatever it hangs on (a basin's cabinet door, so it swings with the door). Plain pale glass until <see cref="MirrorView"/>
    /// draws the reflection for it.
    /// </summary>
    public sealed class MirrorSurface : MonoBehaviour
    {
        internal static readonly List<MirrorSurface> All = new List<MirrorSurface>();

        private static readonly int Live = Shader.PropertyToID("_Live");
        private static Mesh _sheet;
        private static MaterialPropertyBlock _block;

        private Renderer _renderer;

        /// <summary>The middle of the glass, and the way it faces (out into the room).</summary>
        public Vector3 Centre => transform.position;

        public Vector3 Normal => transform.forward;

        public Bounds Bounds => _renderer.bounds;

        /// <summary>Whether the reflection is being drawn for this one now.</summary>
        public bool Shown { get; private set; }

        /// <summary>
        /// Hangs a mirror on <paramref name="on"/>: its middle at <paramref name="centre"/> of that frame, <paramref name="size"/> across and
        /// up, facing that frame's +z. Null where there is no material to draw it with (nothing in the scene shows mirrors).
        /// </summary>
        public static MirrorSurface On(Transform on, Vector3 centre, Vector2 size)
        {
            Material material = MirrorView.Material;
            if (material == null)
            {
                return null;
            }
            var glass = new GameObject("Mirror");
            glass.transform.SetParent(on, false);
            glass.transform.localPosition = centre;
            glass.transform.localScale = new Vector3(size.x, size.y, 1.0f);
            glass.AddComponent<MeshFilter>().sharedMesh = _sheet != null ? _sheet : (_sheet = Sheet());
            var renderer = glass.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var mirror = glass.AddComponent<MirrorSurface>();
            mirror._renderer = renderer;
            return mirror;
        }

        private void OnEnable()
        {
            All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
            Shown = false;
        }

        internal void Show(bool live)
        {
            if (Shown == live || _renderer == null)
            {
                return;
            }
            Shown = live;
            _block = _block ?? new MaterialPropertyBlock();
            _block.SetFloat(Live, live ? 1.0f : 0.0f);
            _renderer.SetPropertyBlock(_block);
        }

        /// <summary>A sheet one metre square about its middle, facing +z.</summary>
        private static Mesh Sheet()
        {
            var mesh = new Mesh { name = "MirrorSheet", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(new[] { new Vector3(-0.5f, -0.5f, 0.0f), new Vector3(0.5f, -0.5f, 0.0f), new Vector3(0.5f, 0.5f, 0.0f), new Vector3(-0.5f, 0.5f, 0.0f) });
            mesh.SetNormals(new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
