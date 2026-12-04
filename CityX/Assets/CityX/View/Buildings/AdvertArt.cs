using CityX.Core;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// THE GAME'S ADVERTS AS PICTURES (owner, 2026-12-04: the PHIZZ "TASTE THE PHIZZ" advert, "make it one of the adverts on the monorail
    /// cars and billboards too"): the picture from the game's resources, the materials it is hung with (lit by what is round it; or
    /// glowing a little, for a floodlit board by night) and a flat panel to hang it on. The pictures are made by the scripts beside
    /// their source art (CityX/SourceArt/Phizz/phizz_taste_advert.ps1).
    /// </summary>
    public static class AdvertArt
    {
        /// <summary>The PHIZZ advert among the game's resources.</summary>
        public const string PhizzResource = "Adverts/PhizzTaste";

        /// <summary>How brightly a floodlit board's picture shows by night, of its daylight colours.</summary>
        private const float Glow = 0.75f;

        private static Texture2D _phizz;
        private static Material _lit, _glowing;
        private static Mesh _panel;

        /// <summary>The colour at a picture's edges: what the board or panel under it is painted, so a margin round it does not show.</summary>
        public static Color Ground(int poster) => new Color(1.0f, 0.74f, 0.06f);

        /// <summary>The picture (RoofBillboards.Phizz), or null where the game's resources have none.</summary>
        public static Texture2D Picture(int poster)
        {
            if (_phizz == null)
            {
                _phizz = Resources.Load<Texture2D>(PhizzResource);
            }
            return _phizz;
        }

        /// <summary>The material a picture is hung with: lit by the day, the lamps and the dark as everything is; or <paramref name="glowing"/> besides.</summary>
        public static Material Material(int poster, bool glowing)
        {
            ref Material kept = ref glowing ? ref _glowing : ref _lit;
            if (kept == null)
            {
                Shader shader = LitShader.Find();
                Texture2D picture = Picture(poster);
                if (shader == null || picture == null)
                {
                    return null;
                }
                kept = new Material(shader) { name = glowing ? "Advert (floodlit)" : "Advert", hideFlags = HideFlags.DontSave };
                kept.SetTexture("_BaseMap", picture);
                kept.mainTexture = picture;
                kept.SetColor("_BaseColor", Color.white);
                LitShader.MakeMatte(kept);
                if (glowing)
                {
                    kept.EnableKeyword("_EMISSION");
                    kept.SetTexture("_EmissionMap", picture);
                    kept.SetColor("_EmissionColor", Color.white * Glow);
                    kept.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
            }
            return kept;
        }

        /// <summary>
        /// A flat panel with a picture on it, under <paramref name="parent"/>: its middle at <paramref name="at"/>, seen from the side
        /// <paramref name="facing"/> points to (both in the parent's own frame), the picture upright. Null where the picture is missing.
        /// </summary>
        public static GameObject Hang(string name, Transform parent, Vector3 at, Vector3 facing, float width, float height, int poster, bool glowing = false)
        {
            Material material = Material(poster, glowing);
            if (material == null)
            {
                return null;
            }
            var panel = new GameObject(name);
            panel.layer = parent.gameObject.layer;
            panel.transform.SetParent(parent, false);
            panel.transform.localPosition = at;
            // The panel's own face looks back along its z: turned so that is the way it is seen from.
            panel.transform.localRotation = Quaternion.LookRotation(-facing, Vector3.up);
            panel.transform.localScale = new Vector3(width, height, 1.0f);
            panel.AddComponent<MeshFilter>().sharedMesh = Panel();
            var renderer = panel.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return panel;
        }

        /// <summary>A unit square in x and y facing back along z, the picture's left at the viewer's left.</summary>
        private static Mesh Panel()
        {
            if (_panel == null)
            {
                _panel = new Mesh { name = "Advert panel", hideFlags = HideFlags.DontSave };
                _panel.vertices = new[] { new Vector3(-0.5f, -0.5f, 0.0f), new Vector3(0.5f, -0.5f, 0.0f), new Vector3(0.5f, 0.5f, 0.0f), new Vector3(-0.5f, 0.5f, 0.0f) };
                _panel.uv = new[] { new Vector2(0.0f, 0.0f), new Vector2(1.0f, 0.0f), new Vector2(1.0f, 1.0f), new Vector2(0.0f, 1.0f) };
                _panel.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
                _panel.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                _panel.RecalculateBounds();
            }
            return _panel;
        }
    }
}
