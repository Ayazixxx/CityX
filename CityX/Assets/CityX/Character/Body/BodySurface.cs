using System.Collections.Generic;
using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The body's own surface: the skinned body (<see cref="SkinName"/>) and the skull hung off the head bone (<see cref="HeadName"/>, see
    /// HeadMesh). Skin colour and paint go on these and nothing else: painting every renderer under a body also painted what it wore and
    /// held, so a coat turned skin-tan after a redraw and, in multiplayer, the shirt wore the face paint (owner, 2026-10-22).
    /// </summary>
    public static class BodySurface
    {
        public const string SkinName = "Skin";

        /// <summary>The skull's object (the head BONE is "head", lower case).</summary>
        public const string HeadName = "Head";

        /// <summary>What of a nose stands out of the skull (FaceNose), painted with it.</summary>
        public const string NoseName = "NoseSkin";

        /// <summary>What a species has beyond the skin (SpeciesBody: a lizard person's tail, a robot's joints), painted with the rest of it.</summary>
        public const string PartsName = "SpeciesParts";

        /// <summary>What of a species' parts thins away to nothing, drawn apart from them with the see-through things (SpeciesBody: a Phantom's tail), painted with the rest of it.</summary>
        public const string ThinningName = "SpeciesPartsThinning";

        /// <summary>What a species has on its skull (HeadSpines: a Cactarian's spines there), painted with the rest of it.</summary>
        public const string HeadPartsName = "SpeciesHeadParts";

        /// <summary>The skinned body under <paramref name="root"/>; null on something that has none.</summary>
        public static SkinnedMeshRenderer Skin(Transform root)
        {
            Transform skin = TransformSearch.FindDeep(root, SkinName);
            return skin != null ? skin.GetComponent<SkinnedMeshRenderer>() : null;
        }

        /// <summary>The skull under <paramref name="root"/>; null on something that has none.</summary>
        public static MeshRenderer Head(Transform root)
        {
            Transform head = TransformSearch.FindDeep(root, HeadName);
            return head != null ? head.GetComponent<MeshRenderer>() : null;
        }

        /// <summary>A new piece on <paramref name="head"/>, empty yet, that goes with it and is drawn, lit and shadowed as it is.</summary>
        public static MeshRenderer AddToHead(MeshRenderer head, string name)
        {
            var piece = new GameObject(name) { layer = head.gameObject.layer };
            piece.transform.SetParent(head.transform, false);
            piece.AddComponent<MeshFilter>();
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = head.shadowCastingMode;
            renderer.renderingLayerMask = head.renderingLayerMask;
            return renderer;
        }

        /// <summary>Whether <paramref name="renderer"/> is the body's own surface.</summary>
        public static bool Is(Renderer renderer)
        {
            string name = renderer.gameObject.name;
            return name == SkinName || name == HeadName || name == NoseName || name == PartsName || name == ThinningName || name == HeadPartsName;
        }

        /// <summary>The body's own renderers under <paramref name="root"/>: never a garment, hair, a hat or a weapon.</summary>
        public static List<Renderer> Renderers(Transform root)
        {
            var found = new List<Renderer>();
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (Is(renderer))
                {
                    found.Add(renderer);
                }
            }
            return found;
        }
    }
}
