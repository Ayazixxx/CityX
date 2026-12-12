using UnityEngine;
using UnityEngine.Rendering;

namespace CityX.Wearables
{
    /// <summary>
    /// A THIN FILM YOU CAN PARTLY SEE THROUGH that still has the cel look's black lines round it (the Plastic Bag; owner, 2026-12-09: "make
    /// it 90% solid 10% transparent"). The lines are found in the frame's depth and normals after the solid world is drawn
    /// (CityXOutline.shader), so a thing drawn with the see-through things has none: the bag stood there with no outline. So the film is a
    /// solid thing's material that is BLENDED: drawn at the end of the solid world (after the head it covers), writing its depth, laid
    /// over what is behind it by its colour's alpha.
    ///
    /// Set on the renderer's own copy of its material as the thing wakes, not in the material's file: Unity's editor puts a material's
    /// draw order back to what its surface kind says every time the file is read, and a blended material goes back among the see-through.
    ///
    /// Behind it only the sky is missing: that is drawn after the solid world, so one part in ten of a bag against the sky is the cleared
    /// frame instead.
    /// </summary>
    public static class ThinFilm
    {
        private static readonly int Surface = Shader.PropertyToID("_Surface");
        private static readonly int SrcBlend = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlend = Shader.PropertyToID("_DstBlend");
        private static readonly int ZWrite = Shader.PropertyToID("_ZWrite");
        private static readonly int Cull = Shader.PropertyToID("_Cull");

        /// <summary>Where in the frame it is drawn: after every solid thing, before the black lines.</summary>
        public const int DrawnAt = (int)RenderQueue.AlphaTest;

        /// <summary>Makes a renderer's material a film, as solid as its colour's alpha says.</summary>
        public static void Wear(Renderer renderer)
        {
            if (renderer == null)
            {
                return;
            }
            Material film = renderer.material;
            film.SetFloat(Surface, 1.0f);   // (the shader hands on the colour's alpha only for this)
            film.SetFloat(SrcBlend, (float)BlendMode.SrcAlpha);
            film.SetFloat(DstBlend, (float)BlendMode.OneMinusSrcAlpha);
            film.SetFloat(ZWrite, 1.0f);
            // Its outer face only: with both, the far side shows through the near one in stripes where they lie close.
            film.SetFloat(Cull, (float)CullMode.Back);
            film.renderQueue = DrawnAt;
        }

        /// <summary>Whether a material is one (<see cref="Wear"/>).</summary>
        public static bool Is(Material material)
        {
            return material != null && material.renderQueue == DrawnAt && material.GetFloat(DstBlend) == (float)BlendMode.OneMinusSrcAlpha
                   && material.GetFloat(ZWrite) == 1.0f;
        }
    }
}
