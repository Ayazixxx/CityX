using System.Collections.Generic;
using CityX.Core;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A poured liquid on the screen: <see cref="PourStream"/>'s tube as a mesh of its own under whatever it is poured from, solid and of one colour, so
    /// the cel look draws it flat with its black line, like a liquid in a cartoon. The jerry can's gasoline, and a drink on its way into a mouth.
    /// </summary>
    public sealed class PourTube
    {
        private const float Gloss = 0.7f;

        private static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();

        private readonly PourStream _stream = new PourStream();
        private readonly MeshRenderer _renderer;

        public Mesh Mesh { get; }

        public Transform Transform { get; }

        public bool Shown => _renderer != null && _renderer.enabled;

        /// <summary>Under <paramref name="parent"/>, hidden until something pours.</summary>
        public PourTube(Transform parent, Color colour)
        {
            var go = new GameObject("Stream") { layer = parent.gameObject.layer };
            Transform = go.transform;
            Transform.SetParent(parent, false);
            Mesh = new Mesh { name = "PourStream" };
            Mesh.MarkDynamic();
            Mesh.vertices = _stream.Vertices;
            Mesh.normals = _stream.Normals;
            Mesh.uv = _stream.Uvs;
            Mesh.triangles = _stream.Triangles;
            go.AddComponent<MeshFilter>().sharedMesh = Mesh;
            _renderer = go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = MaterialOf(colour);
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.enabled = false;
        }

        private static Material MaterialOf(Color colour)
        {
            if (!Materials.TryGetValue(colour, out Material material) || material == null)
            {
                material = new Material(LitShader.Find()) { name = "PouredLiquid", color = colour, hideFlags = HideFlags.DontSave };
                material.SetFloat("_Smoothness", Gloss);
                Materials[colour] = material;
            }
            return material;
        }

        /// <summary>
        /// Pouring from <paramref name="from"/> to <paramref name="landing"/> (the world's), <paramref name="seconds"/> in the air, as it is this moment:
        /// there is liquid from <paramref name="first"/> to <paramref name="last"/> of the way along its fall, 0 to 1.
        /// </summary>
        public void Show(Vector3 from, Vector3 landing, float seconds, float first = 0.0f, float last = 1.0f)
        {
            if (_renderer == null)
            {
                return;
            }
            _stream.Fill(from, landing, seconds, Time.time, first, last);
            for (int i = 0; i < PourStream.VertexCount; i++)
            {
                _stream.Vertices[i] = Transform.InverseTransformPoint(_stream.Vertices[i]);
                _stream.Normals[i] = Transform.InverseTransformDirection(_stream.Normals[i]);
            }
            Mesh.vertices = _stream.Vertices;
            Mesh.normals = _stream.Normals;
            Mesh.RecalculateBounds();
            _renderer.enabled = true;
        }

        public void Hide()
        {
            if (_renderer != null)
            {
                _renderer.enabled = false;
            }
        }

        /// <summary>Gone with what it is poured from.</summary>
        public void Destroy() => Object.Destroy(Mesh);
    }
}
