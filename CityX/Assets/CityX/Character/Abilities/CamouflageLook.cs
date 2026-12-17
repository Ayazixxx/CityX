using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A body that can hardly be seen (<see cref="CamouflageAbility"/>): everything solid of it, with what it wears and holds, drawn in what stands behind
    /// it, bent a little at its edges (View/Shaders/CityXCamouflage.shader). It shimmers as it goes, and then only just; a little more on this machine's own
    /// player, who has to see where they are. What is taken in hand meanwhile goes the same way. It throws no shadow and no black line.
    /// </summary>
    public sealed class CamouflageLook : MonoBehaviour
    {
        public const string MaterialName = "Camouflage", ShaderName = "CityX/Camouflage";

        /// <summary>How much it shimmers: as it goes, then to others, and to the one who is hidden; and how long the first takes to settle, seconds.</summary>
        private const float AsItGoes = 1.0f, ToOthers = 0.16f, ToItself = 0.5f, SettleSeconds = 0.7f;

        /// <summary>How often it looks for anything new in hand, seconds.</summary>
        private const float LooksEvery = 0.2f;

        private static readonly int Shimmer = Shader.PropertyToID("_Shimmer");

        private readonly struct Covered
        {
            public readonly Renderer Renderer;
            public readonly Material[] Was;

            public Covered(Renderer renderer, Material[] was)
            {
                Renderer = renderer;
                Was = was;
            }
        }

        private readonly List<Covered> _covered = new List<Covered>();
        private readonly List<Renderer> _found = new List<Renderer>();
        private Material _material;
        private float _settled, _untilLook;

        /// <summary>The body is drawn so just now.</summary>
        public bool IsShowing => _covered.Count > 0;

        /// <summary>Draws the body so, or as it was again. <paramref name="another"/>: it is another player's.</summary>
        public void Show(bool on, bool another)
        {
            enabled = on;
            if (on)
            {
                (_settled, _untilLook) = (another ? ToOthers : ToItself, LooksEvery);
                Material.SetFloat(Shimmer, AsItGoes);
                Cover();
            }
            else
            {
                Uncover();
            }
        }

        private Material Material
        {
            get
            {
                if (_material == null)
                {
                    _material = new Material(Resources.Load<Material>(MaterialName)) { name = MaterialName, hideFlags = HideFlags.DontSave };
                }
                return _material;
            }
        }

        private void Update()
        {
            Material.SetFloat(Shimmer, Mathf.MoveTowards(Material.GetFloat(Shimmer), _settled, Time.deltaTime / SettleSeconds));
            _untilLook -= Time.deltaTime;
            if (_untilLook <= 0.0f)
            {
                _untilLook = LooksEvery;
                Cover();
            }
        }

        /// <summary>Everything solid of the body that is not drawn so yet.</summary>
        private void Cover()
        {
            GetComponentsInChildren(true, _found);
            foreach (Renderer renderer in _found)
            {
                if ((renderer is SkinnedMeshRenderer || renderer is MeshRenderer) && renderer.sharedMaterial != null
                    && renderer.sharedMaterial.renderQueue < (int)UnityEngine.Rendering.RenderQueue.Transparent)   // (a glow stays one; and what is drawn so already is see-through)
                {
                    Material[] was = renderer.sharedMaterials;
                    var now = new Material[was.Length];
                    System.Array.Fill(now, _material);
                    renderer.sharedMaterials = now;
                    _covered.Add(new Covered(renderer, was));
                }
            }
            _found.Clear();
        }

        /// <summary>As it was; whatever has been given another look meanwhile keeps that.</summary>
        private void Uncover()
        {
            // Newest first: a piece given another look meanwhile was covered a second time, and the last of its looks is the one it has now.
            for (int i = _covered.Count - 1; i >= 0; i--)
            {
                Covered covered = _covered[i];
                if (covered.Renderer != null && covered.Renderer.sharedMaterial != null && covered.Renderer.sharedMaterial.shader == _material.shader)   // (or a copy of it, its colour set meanwhile)
                {
                    covered.Renderer.sharedMaterials = covered.Was;
                }
            }
            _covered.Clear();
        }

        private void OnDestroy()
        {
            Uncover();
            if (_material != null)
            {
                Destroy(_material);
            }
        }
    }
}
