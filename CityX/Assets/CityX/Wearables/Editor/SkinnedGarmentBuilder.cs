using System.Collections.Generic;
using CityX.Character;
using CityX.CharacterEditor;
using CityX.Wearables;
using UnityEditor;
using UnityEngine;

namespace CityX.WearablesEditor
{
    /// <summary>What every skinned garment's builder shares: its prefab round a baked mesh, and the skeleton it is bound to.</summary>
    public static class SkinnedGarmentBuilder
    {
        /// <summary>A garment's prefab: the component with its mesh and material, how it lies on the ground, and the sphere it is picked up from.</summary>
        internal static GameObject BuildPrefabFromMesh<T>(Mesh bakedMesh, Material material,
            string prefabPath, string rootName,
            float groundScale, float groundPitchDegrees, float groundLift,
            System.Action<T> configure = null, Mesh groundMesh = null, Material groundMaterial = null) where T : SkinnedGarment
        {
            var root = new GameObject(rootName);
            try
            {
                var garment = root.AddComponent<T>();
                garment.GarmentMesh = bakedMesh;
                garment.GarmentMaterial = material;
                configure?.Invoke(garment);

                // A non-skinned preview, shown lying on the ground pre-pickup
                // and hidden by SkinnedGarment.OnEquip -- its raw, unposed
                // mesh sitting where the live skin also renders would
                // otherwise z-fight with it. A garment with a ground model of
                // its own (a folded shirt, in the garment's texture layout)
                // shows that instead, as it is.
                var preview = new GameObject("Preview");
                preview.transform.SetParent(root.transform, false);
                preview.transform.localScale = Vector3.one * groundScale;
                preview.transform.localEulerAngles = new Vector3(groundPitchDegrees, 0.0f, 0.0f);
                preview.transform.localPosition = new Vector3(0.0f, groundLift, 0.0f);
                var filter = preview.AddComponent<MeshFilter>();
                filter.sharedMesh = groundMesh != null ? groundMesh : bakedMesh;
                var previewRenderer = preview.AddComponent<MeshRenderer>();
                previewRenderer.sharedMaterial = groundMaterial != null ? groundMaterial : material;   // (a see-through shirt lies folded as solid cloth)
                garment.GroundPreview = preview;

                var pickupTrigger = root.AddComponent<SphereCollider>();
                pickupTrigger.isTrigger = true;
                pickupTrigger.radius = SkinnedGarment.InteractRange;

                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// The bind skeleton's arms hung as the garments are made (arms down), each shoulder turned by the 78 degrees the live rig turns its own by to
        /// get there: it rests in a T-pose, and a garment bound to a shoulder that had not turned had that turn added to every pose (its sleeves tore at
        /// the seam). The elbow and hand stay at RestBones' places with no turn of their own.
        /// </summary>
        internal static void PoseBindSkeletonArmsDown(Dictionary<string, Transform> named)
        {
            const float shoulderDegrees = 78.0f;
            if (named.TryGetValue("arm_l", out Transform armL))
            {
                armL.localRotation = Quaternion.Euler(0.0f, 0.0f, shoulderDegrees);
            }
            if (named.TryGetValue("arm_r", out Transform armR))
            {
                armR.localRotation = Quaternion.Euler(0.0f, 0.0f, -shoulderDegrees);
            }

            // Rotating the shoulder carried its children (already positioned
            // at RestBones()'s own arms-down targets) away with it -- snap
            // them back to those exact world positions rather than leaving
            // them wherever the rotation happened to swing them.
            foreach (BodyRig.Bone bone in BodyRig.RestBones())
            {
                if ((bone.Name == "forearm_l" || bone.Name == "hand_l" ||
                     bone.Name == "forearm_r" || bone.Name == "hand_r") &&
                    named.TryGetValue(bone.Name, out Transform joint))
                {
                    joint.position = bone.Position;
                }
            }
        }
    }
}
