using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A body that is thin (<see cref="GauntBody"/>): on waking, its skin is the shared body mesh pulled in toward the bones by these amounts.
    /// One thinned mesh is made for each set of amounts and shared by every body that has them. It is part of what the character IS (its
    /// prefab), so every machine that shows the character thins it the same way and nothing of it is sent.
    /// </summary>
    public sealed class GauntSkin : MonoBehaviour
    {
        /// <summary>How much of each part's thickness is kept.</summary>
        private readonly struct Amounts
        {
            public readonly float TrunkAcross, TrunkDeep, Neck, Arms, Legs;

            /// <summary>A Plastivore's.</summary>
            public static readonly Amounts Usual = new Amounts(0.82f, 0.6f, 0.68f, 0.58f, 0.6f);

            public Amounts(float trunkAcross, float trunkDeep, float neck, float arms, float legs)
            {
                TrunkAcross = trunkAcross;
                TrunkDeep = trunkDeep;
                Neck = neck;
                Arms = arms;
                Legs = legs;
            }
        }

        [Header("How much of the body's thickness is kept (1: the body as it is)")]
        [Range(0.3f, 1.0f)] public float TrunkAcross = Amounts.Usual.TrunkAcross;
        [Range(0.3f, 1.0f)] public float TrunkDeep = Amounts.Usual.TrunkDeep;
        [Range(0.3f, 1.0f)] public float Neck = Amounts.Usual.Neck;
        [Range(0.3f, 1.0f)] public float Arms = Amounts.Usual.Arms;
        [Range(0.3f, 1.0f)] public float Legs = Amounts.Usual.Legs;

        private static readonly Dictionary<(int Mesh, float, float, float, float, float), Mesh> s_thinned = new Dictionary<(int, float, float, float, float, float), Mesh>();

        private void Awake() => Wear();

        /// <summary>Puts the thinned mesh on the body's skin (again, after the amounts change).</summary>
        public void Wear()
        {
            var skin = BodySurface.Renderers(transform).Find(r => r.name == BodySurface.SkinName) as SkinnedMeshRenderer;
            if (skin == null || skin.sharedMesh == null)
            {
                return;
            }
            _whole ??= skin.sharedMesh;
            var key = (_whole.GetInstanceID(), TrunkAcross, TrunkDeep, Neck, Arms, Legs);
            if (!s_thinned.TryGetValue(key, out Mesh thinned) || thinned == null)
            {
                thinned = Made(_whole, skin.bones, new Amounts(TrunkAcross, TrunkDeep, Neck, Arms, Legs));
                s_thinned[key] = thinned;
            }
            skin.sharedMesh = thinned;
        }

        /// <summary>The body's mesh as it was made, which every thinning starts from.</summary>
        private Mesh _whole;

        /// <summary><paramref name="whole"/> thinned by the usual amounts, for a body that is one by species (SpeciesBody) and not by its prefab.</summary>
        public static Mesh Thinned(Mesh whole, Transform[] bones)
        {
            return Made(whole, bones, Amounts.Usual);
        }

        private static Mesh Made(Mesh whole, Transform[] bones, Amounts amounts)
        {
            Mesh thinned = Instantiate(whole);
            thinned.name = whole.name;
            Vector3[] vertices = whole.vertices, normals = whole.normals;
            GauntBody.Thin(vertices, normals, whole.boneWeights, Parts(bones, amounts));
            thinned.vertices = vertices;
            thinned.normals = normals;
            thinned.RecalculateBounds();
            return thinned;
        }

        /// <summary>
        /// Each skinned bone's line and amounts, where the mesh was shaped and bound (BodyRig.RestBones: arms down). The trunk's line is
        /// straight up through the middle of the body; a limb's runs from its joint to the next one down. Hands, fingers and feet are left
        /// as they are.
        /// </summary>
        private static GauntBody.Part[] Parts(Transform[] bones, Amounts amounts)
        {
            var parts = new GauntBody.Part[bones.Length];
            IReadOnlyList<BodyRig.Bone> rig = BodyRig.RestBones();
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = GauntBody.Part.Untouched;
                foreach (BodyRig.Bone bone in rig)
                {
                    if (bones[i] != null && bone.Name == bones[i].name)
                    {
                        parts[i] = PartOf(bone, rig, amounts);
                    }
                }
            }
            return parts;
        }

        private static GauntBody.Part PartOf(BodyRig.Bone bone, IReadOnlyList<BodyRig.Bone> rig, Amounts amounts)
        {
            switch (bone.Human)
            {
                case HumanBodyBones.Hips:
                case HumanBodyBones.Spine:
                    return new GauntBody.Part(new Vector3(0.0f, bone.Position.y, 0.0f), Vector3.up, amounts.TrunkAcross, amounts.TrunkDeep);
                case HumanBodyBones.Neck:
                    return new GauntBody.Part(bone.Position, Vector3.up, amounts.Neck, amounts.Neck);
                case HumanBodyBones.LeftUpperArm:
                case HumanBodyBones.RightUpperArm:
                case HumanBodyBones.LeftLowerArm:
                case HumanBodyBones.RightLowerArm:
                    return Limb(bone, rig, amounts.Arms);
                case HumanBodyBones.LeftUpperLeg:
                case HumanBodyBones.RightUpperLeg:
                case HumanBodyBones.LeftLowerLeg:
                case HumanBodyBones.RightLowerLeg:
                    return Limb(bone, rig, amounts.Legs);
                default:
                    return GauntBody.Part.Untouched;
            }
        }

        /// <summary>A limb bone's line: from its joint to the next joint down the limb (a shin's straight down: the rest rig has no foot).</summary>
        private static GauntBody.Part Limb(BodyRig.Bone bone, IReadOnlyList<BodyRig.Bone> rig, float kept)
        {
            foreach (BodyRig.Bone next in rig)
            {
                if (next.Parent == bone.Name)
                {
                    return new GauntBody.Part(bone.Position, next.Position - bone.Position, kept, kept);
                }
            }
            return new GauntBody.Part(bone.Position, Vector3.down, kept, kept);
        }
    }
}
