using System.Collections.Generic;
using CityX.Character;
using CityX.CharacterEditor;
using CityX.Wearables;
using UnityEditor;
using UnityEngine;

namespace CityX.WearablesEditor
{
    /// <summary>
    /// A garment made and skinned in Blender (SourceArt/&lt;Garment&gt;/*_build.py) and written as JSON in this game's frame, turned into a skinned
    /// mesh bound to the arms-down skeleton every garment is bound to, plus its one textured material.
    /// </summary>
    public static class BlenderGarmentMesh
    {
        /// <summary>
        /// The bones the Blender scripts weight to, in SkinnedGarment.Bones' order (their indices are into this), then GarmentHelperBones.Helpers'.
        /// </summary>
        private static readonly string[] TargetBoneNames =
        {
            "hips", "spine", "neck", "head",
            "arm_l", "forearm_l", "hand_l",
            "arm_r", "forearm_r", "hand_r",
            "thigh_l", "shin_l",
            "thigh_r", "shin_r",
        };

        /// <summary>The Blender script's output, flat arrays in this game's frame.</summary>
        [System.Serializable]
        private sealed class Source
        {
            public float[] positions;
            public float[] normals;
            public float[] uvs;
            public int[] triangles;
            public int[] boneIndices;
            public float[] boneWeights;

            /// <summary>A robe's skirt points (RobeSkirt), each a bone after all the others; none for other garments.</summary>
            public float[] robeBones;
        }

        /// <summary>The garment's mesh saved at <paramref name="meshPath"/> (into the asset already there, so prefabs keep it); null when the JSON is missing.</summary>
        public static Mesh Bake(string jsonPath, string meshName, string meshPath)
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(jsonPath);
            if (json == null)
            {
                Debug.LogError($"CityX: {jsonPath} missing -- run its SourceArt build script; no {meshName} built.");
                return null;
            }
            Source source = JsonUtility.FromJson<Source>(json.text);
            int count = source.positions.Length / 3;
            var positions = new Vector3[count];
            var normals = new Vector3[count];
            var uvs = new Vector2[count];
            var weights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
            {
                positions[i] = new Vector3(source.positions[i * 3], source.positions[i * 3 + 1], source.positions[i * 3 + 2]);
                normals[i] = new Vector3(source.normals[i * 3], source.normals[i * 3 + 1], source.normals[i * 3 + 2]).normalized;
                uvs[i] = new Vector2(source.uvs[i * 2], source.uvs[i * 2 + 1]);
                weights[i] = new BoneWeight
                {
                    boneIndex0 = source.boneIndices[i * 4], weight0 = source.boneWeights[i * 4],
                    boneIndex1 = source.boneIndices[i * 4 + 1], weight1 = source.boneWeights[i * 4 + 1],
                    boneIndex2 = source.boneIndices[i * 4 + 2], weight2 = source.boneWeights[i * 4 + 2],
                    boneIndex3 = source.boneIndices[i * 4 + 3], weight3 = source.boneWeights[i * 4 + 3],
                };
            }

            GameObject skeletonRoot = BodyRigBuilder.BuildSkeleton(meshName + "BindSkeleton", out Dictionary<string, Transform> named, BodyRig.RestBones());
            try
            {
                SkinnedGarmentBuilder.PoseBindSkeletonArmsDown(named);
                int robeFrom = TargetBoneNames.Length + GarmentHelperBones.Helpers.Length;
                var bindPoses = new Matrix4x4[robeFrom + (source.robeBones != null ? source.robeBones.Length / 3 : 0)];
                for (int i = robeFrom; i < bindPoses.Length; i++)
                {
                    int at = (i - robeFrom) * 3;
                    bindPoses[i] = Matrix4x4.Translate(-new Vector3(source.robeBones[at], source.robeBones[at + 1], source.robeBones[at + 2]));
                }
                for (int i = 0; i < TargetBoneNames.Length; i++)
                {
                    bindPoses[i] = named[TargetBoneNames[i]].worldToLocalMatrix * skeletonRoot.transform.localToWorldMatrix;
                }
                // Each helper bound on its joint with its parent's orientation, as GarmentHelperBones holds it at rest.
                for (int i = 0; i < GarmentHelperBones.Helpers.Length; i++)
                {
                    Transform parent = named[TargetBoneNames[System.Array.IndexOf(SkinnedGarment.Bones, GarmentHelperBones.Helpers[i].parent)]];
                    Transform child = named[TargetBoneNames[System.Array.IndexOf(SkinnedGarment.Bones, GarmentHelperBones.Helpers[i].child)]];
                    var helper = new GameObject(GarmentHelperBones.Helpers[i].name).transform;
                    helper.SetParent(parent, false);
                    helper.SetPositionAndRotation(child.position, parent.rotation);
                    bindPoses[TargetBoneNames.Length + i] = helper.worldToLocalMatrix * skeletonRoot.transform.localToWorldMatrix;
                }
                var baked = new Mesh
                {
                    name = meshName,
                    indexFormat = count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16,
                    vertices = positions,
                    normals = normals,
                    uv = uvs,
                    boneWeights = weights,
                    bindposes = bindPoses,
                    triangles = source.triangles,
                };
                baked.RecalculateBounds();
                Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (existing != null)
                {
                    EditorUtility.CopySerialized(baked, existing);
                    return existing;
                }
                AssetDatabase.CreateAsset(baked, meshPath);
                return baked;
            }
            finally
            {
                Object.DestroyImmediate(skeletonRoot);
            }
        }

        /// <summary>The garment's own textured URP material, both faces drawn (an open front and the cuffs show the inside).</summary>
        public static Material TexturedMaterial(string materialPath, string texturePath, float smoothness)
        {
            return Fabric(materialPath, AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath), Color.white, smoothness);
        }

        /// <summary>
        /// The garment's own URP material, its grey texture tinted <paramref name="colour"/>, both faces drawn: one detail texture (folds,
        /// ribbing, seams) for every colour of it (the hoodie's).
        /// </summary>
        public static Material TintedMaterial(string materialPath, string texturePath, Color colour, float smoothness)
        {
            return Fabric(materialPath, AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath), colour, smoothness);
        }

        /// <summary>Cloth is there where a see-through garment's texture is at least this solid (<see cref="CutoutMaterial"/>).</summary>
        public const float CutoutThreshold = 0.5f;

        /// <summary>
        /// A see-through garment's material (the Mesh Shirt's netting): the cloth is drawn only where its texture is solid, so the body shows
        /// between the threads. Cut out, not blended: it is lit, shadowed and outlined as any cloth. Its outer face only: with both drawn, the
        /// far side's threads showed through the near side's wherever the shirt hangs off the body, a dark tangle down each flank.
        /// </summary>
        public static Material CutoutMaterial(string materialPath, string texturePath, float smoothness)
        {
            Material material = Fabric(materialPath, AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath), Color.white, smoothness);
            material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Back);
            material.SetFloat("_AlphaClip", 1.0f);
            material.SetFloat("_Cutoff", CutoutThreshold);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// A sheer cloth's material (between the Mesh Shirt's threads): <paramref name="colour"/> blended over what is behind it by its alpha,
        /// lit as cloth, its outer face only. It writes no depth and casts no shadow: it is a tint over the body, drawn after the solid world.
        /// </summary>
        public static Material SheerMaterial(string materialPath, Color colour, float smoothness)
        {
            Material material = Fabric(materialPath, null, colour, smoothness);
            material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Back);
            material.SetFloat("_Surface", 1.0f);
            material.SetFloat("_Blend", 0.0f);
            material.SetFloat("_ZWrite", 0.0f);
            material.SetFloat("_AlphaClip", 0.0f);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.SetShaderPassEnabled("ShadowCaster", false);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The garment's own URP material in one colour and no texture (a design's texture goes in its base map), both faces drawn.</summary>
        public static Material PlainMaterial(string materialPath, Color colour, float smoothness)
        {
            return Fabric(materialPath, null, colour, smoothness);
        }

        private static Material Fabric(string materialPath, Texture2D map, Color colour, float smoothness)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(CityX.Core.LitShader.Find());
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", map);
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0.0f);
            material.SetFloat("_Cull", 0.0f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
