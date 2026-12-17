using CityX.Items;
using CityX.Wearables;
using UnityEditor;
using UnityEngine;

namespace CityX.WearablesEditor
{
    /// <summary>
    /// Builds the brown Hooded Cloak (docs/BROWN_CLOAK.md; owner, 2026-12-17: "remake it in t pose position so the arms bend cleanly without
    /// stretching"): Models/HoodedCloak.json, made and skinned by SourceArt/BrownCloak/brown_cloak_build.py, in one plain brown.
    /// </summary>
    public static class HoodedCloakBuilder
    {
        private const string ModelPath = "Assets/CityX/Wearables/Models/HoodedCloak.json";
        private const string MeshPath = "Assets/CityX/Wearables/HoodedCloakMesh.asset";
        private const string MaterialPath = "Assets/CityX/Character/Materials/HoodedCloakFabric.mat";
        private const string PrefabPath = "Assets/CityX/Wearables/HoodedCloak.prefab";

        private static readonly Color Brown = new Color(0.30f, 0.26f, 0.22f);

        /// <summary>Plain woven cloth: matt.</summary>
        private const float FabricSmoothness = 0.05f;

        /// <summary>
        /// The body never drawn under it: all the robe and the upper sleeves close round, whatever the body does inside them. The legs are: the cloth keeps
        /// off them (RobeCloth), and a hem blown up shows them.
        /// </summary>
        private static readonly HumanBodyBones[] AlwaysHidden =
        {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm,
        };


        /// <summary>
        /// ... but for all the skin this near the neck's middle and above this, seen in the hood's opening. Whole, covered or not: with what the hood
        /// covers left out, its edge showed ragged inside the hood.
        /// </summary>
        private const float NeckReach = 0.32f, NeckFrom = 1.76f;

        /// <summary>In front of the arms (this far out and ahead) only from this height: lower, the cloth folds in there, and the skin came out through it.</summary>
        private static readonly Vector3 BesideTheArm = new Vector3(0.24f, 1.84f, 0.04f);

        private static bool OfTheNeck(Vector3 at)
        {
            bool besideTheArm = Mathf.Abs(at.x) > BesideTheArm.x && at.z > BesideTheArm.z;
            return new Vector2(at.x, at.z).magnitude < NeckReach && at.y > (besideTheArm ? BesideTheArm.y : NeckFrom);
        }

        [MenuItem("CityX/Rebuild Hooded Cloak")]
        public static GameObject Build()
        {
            Mesh mesh = BlenderGarmentMesh.Bake(ModelPath, "HoodedCloakMesh", MeshPath);
            if (mesh == null)
            {
                return null;
            }
            Material material = BlenderGarmentMesh.PlainMaterial(MaterialPath, Brown, FabricSmoothness);
            byte[] hidden = BodyUnderGarment.HiddenTriangles(mesh, AlwaysHidden, new HumanBodyBones[0], new Bounds(), new HumanBodyBones[0], new Bounds(), out int bodyTriangles,
                shown: OfTheNeck);
            GameObject saved = SkinnedGarmentBuilder.BuildPrefabFromMesh<HoodedCloak>(
                mesh, material, PrefabPath, "HoodedCloak", LongCoatBody.GroundScale, LongCoatBody.GroundPitchDegrees, LongCoatBody.GroundLift,
                cloak =>
                {
                    cloak.HiddenBodyTriangles = hidden;
                    cloak.HiddenFromBodyTriangles = bodyTriangles;
                });
            if (saved != null)
            {
                Debug.Log($"CityX: {ItemRegistry.HoodedCloak} written to {PrefabPath} -- {mesh.triangles.Length / 3} triangles");
            }
            return saved;
        }
    }
}
