using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.Wearables;
using UnityEditor;
using UnityEngine;

namespace CityX.WearablesEditor
{
    /// <summary>
    /// Builds the hoodies (docs/HOODIE.md; owner, 2026-11-30: "make a basic hoodie item using this model that we can put images on using the heat
    /// press and make a bunch of color variations easily"): Meshy's hoodie cut off its mannequin, fitted, reduced, laid out for prints and
    /// skinned by SourceArt/Hoodie/hoodie_build.py into Models/Hoodie.json, with its folds baked into a grey detail texture. One prefab a
    /// colourway (HoodieColourways), each the same mesh in that texture tinted its colour. It lies on the ground laid flat on its back.
    /// </summary>
    public static class HoodieBuilder
    {
        public const string Folder = "Assets/CityX/Wearables/Hoodies";
        private const string SourcePath = "Assets/CityX/Wearables/Models/Hoodie.json";
        public const string MeshPath = Folder + "/HoodieMesh.asset";
        private const string FlatMeshPath = Folder + "/HoodieFlatMesh.asset";
        public const string DetailPath = Folder + "/HoodieDetail.png";

        /// <summary>Cotton fleece: matte.</summary>
        private const float FabricSmoothness = 0.1f;

        /// <summary>
        /// On the ground: laid on its back, its front up, pressed this flat (how deep it is worn, front to back), and this big, as the jeans
        /// lie half size.
        /// </summary>
        private const float FlatDepth = 0.35f;
        private const float GroundScale = 0.6f;

        /// <summary>
        /// The body never drawn under the hoodie: the torso and the arms, but for the wrists past the cuffs and the neck inside the collar
        /// (Shown). Hidden only where covered, an arm swung out brought its skin through the sleeve.
        /// </summary>
        private static readonly HumanBodyBones[] AlwaysHidden =
        {
            HumanBodyBones.Spine, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm,
        };

        /// <summary>The body hidden only where the hoodie covers it: the hips, down to the waistband.</summary>
        private static readonly HumanBodyBones[] HiddenWhereCovered = { HumanBodyBones.Hips };

        /// <summary>Bind pose: a cuff is the opening further out than this (the trunk is within 0.27, the cuffs at 0.54).</summary>
        private const float ArmFromX = 0.31f;
        private const int Cuffs = 2;

        /// <summary>
        /// How far up inside a cuff the arm is drawn, behind its lip: the cuff opens wide round the wrist, and with the T-Shirt's 1.5 cm the
        /// sleeve's inside showed past the arm's cut edge from below.
        /// </summary>
        private const float CuffTuck = 0.04f;

        /// <summary>
        /// The hips' skin is always drawn up to this far over the waistband's highest point: hidden only where covered, its cut edge showed
        /// under the waistband as a row of light teeth (the hoodie's inside seen through it), as the jeans' did above theirs.
        /// </summary>
        private const float WaistbandShown = 0.04f;

        /// <summary>
        /// The skin drawn inside the collar: within its rim (the hoodie's highest opening, seen from above) brought this much in toward its
        /// middle, and above <see cref="NeckFloor"/>. Hidden there, the hoodie's inside showed past the neck.
        /// </summary>
        private const float CollarBand = 0.02f;
        private const float NeckFloor = 1.75f;

        [MenuItem("CityX/Rebuild Hoodies")]
        public static void BuildAllFromMenu() => BuildAll();

        public static Inventory.ItemPrefabEntry[] BuildAll()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/CityX/Wearables", "Hoodies");
            }
            Mesh mesh = BlenderGarmentMesh.Bake(SourcePath, "HoodieMesh", MeshPath);
            if (mesh == null)
            {
                return new Inventory.ItemPrefabEntry[0];
            }
            Mesh flat = SaveMesh(FlatMesh(mesh), FlatMeshPath);
            List<SleeveCuff> cuffs = SleeveCuff.Of(mesh, ArmFromX);
            if (cuffs.Count != Cuffs)
            {
                Debug.LogError($"CityX: the hoodie has {cuffs.Count} cuffs, not {Cuffs}; its arms stay hidden down to the hands.");
            }
            List<Vector2> collar = CollarOutline(mesh);
            float waistband = WaistbandTop(mesh) + WaistbandShown;
            byte[] hidden = BodyUnderGarment.HiddenTriangles(mesh, AlwaysHidden, new HumanBodyBones[0], new Bounds(), HiddenWhereCovered,
                new Bounds(), out int bodyTriangles, centre => centre.y < waistband || Shown(centre, cuffs, collar));
            ShirtPrintBaker.FitSide(mesh, true, out Vector2 frontMiddle, out float frontScale);
            ShirtPrintBaker.FitSide(mesh, false, out Vector2 backMiddle, out float backScale);
            var entries = new List<Inventory.ItemPrefabEntry>();
            foreach (ItemColourway colourway in HoodieColourways.All)
            {
                Material material = BlenderGarmentMesh.TintedMaterial($"{Folder}/{colourway.ItemId}.mat", DetailPath, colourway.Colour, FabricSmoothness);
                GameObject prefab = SkinnedGarmentBuilder.BuildPrefabFromMesh<Hoodie>(mesh, material, HoodieColourways.PrefabPath(colourway.ItemId),
                    colourway.ItemId, GroundScale, 0.0f, 0.0f,
                    hoodie =>
                    {
                        hoodie.SetItemId(colourway.ItemId);
                        hoodie.HiddenBodyTriangles = hidden;
                        hoodie.HiddenFromBodyTriangles = bodyTriangles;
                        // Where a design pressed at the heat press goes on its texture (docs/HEAT_PRESS.md).
                        hoodie.FrontMiddleUv = frontMiddle;
                        hoodie.BackMiddleUv = backMiddle;
                        hoodie.UvPerMetre = 0.5f * (frontScale + backScale);
                    },
                    flat);
                if (prefab != null)
                {
                    entries.Add(new Inventory.ItemPrefabEntry { ItemId = colourway.ItemId, Prefab = prefab });
                    Debug.Log($"CityX: {colourway.DisplayName} written to {HoodieColourways.PrefabPath(colourway.ItemId)} -- {mesh.triangles.Length / 3} triangles");
                }
            }
            AssetDatabase.SaveAssets();
            return entries.ToArray();
        }

        /// <summary>The skin the hoodie leaves bare, by a body triangle's bind-pose centre: the wrists past the cuffs, the neck inside the collar.</summary>
        private static bool Shown(Vector3 centre, List<SleeveCuff> cuffs, List<Vector2> collar)
        {
            if (Mathf.Abs(centre.x) > ArmFromX && cuffs.Exists(cuff => cuff.IsPast(centre, CuffTuck)))
            {
                return true;
            }
            return centre.y > NeckFloor && Inside(collar, new Vector2(centre.x, centre.z));
        }

        /// <summary>The highest point of the waistband's rim (the hoodie's lowest opening), bind pose.</summary>
        private static float WaistbandTop(Mesh hoodie)
        {
            List<Vector3> lowest = null;
            float lowestMiddle = float.MaxValue;
            foreach ((List<Vector3> rim, Vector3 _) in MeshOpenings.Of(hoodie).Rims)
            {
                float middle = 0.0f;
                foreach (Vector3 p in rim) middle += p.y / rim.Count;
                if (middle < lowestMiddle)
                {
                    lowestMiddle = middle;
                    lowest = rim;
                }
            }
            float top = float.MinValue;
            foreach (Vector3 p in lowest) top = Mathf.Max(top, p.y);
            return top;
        }

        /// <summary>The collar's rim seen from above (x, z), each point brought <see cref="CollarBand"/> in toward the rim's middle.</summary>
        public static List<Vector2> CollarOutline(Mesh hoodie)
        {
            List<Vector3> rim = ShirtPrintBaker.NeckRim(hoodie);
            var middle = Vector2.zero;
            foreach (Vector3 p in rim)
            {
                middle += new Vector2(p.x, p.z) / rim.Count;
            }
            var outline = new List<Vector2>();
            foreach (Vector3 p in rim)
            {
                var flat = new Vector2(p.x, p.z);
                outline.Add(flat + (middle - flat).normalized * CollarBand);
            }
            // Round the middle, in turn: the rim's points come in edge order, which need not go one way round.
            outline.Sort((a, b) => Mathf.Atan2(a.y - middle.y, a.x - middle.x).CompareTo(Mathf.Atan2(b.y - middle.y, b.x - middle.x)));
            return outline;
        }

        /// <summary>Whether <paramref name="point"/> lies inside the closed <paramref name="outline"/> (crossings counted along +x).</summary>
        private static bool Inside(List<Vector2> outline, Vector2 point)
        {
            bool inside = false;
            for (int i = 0, j = outline.Count - 1; i < outline.Count; j = i++)
            {
                Vector2 a = outline[i], b = outline[j];
                if ((a.y > point.y) != (b.y > point.y) && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        /// <summary>
        /// The hoodie laid on its back, its front up, pressed to <see cref="FlatDepth"/> of its depth, its middle over the ground point: the same
        /// texture layout, so a print shows on it as worn.
        /// </summary>
        public static Mesh FlatMesh(Mesh worn)
        {
            Vector3[] vertices = worn.vertices;
            Bounds bounds = worn.bounds;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = vertices[i] - bounds.center;
                vertices[i] = new Vector3(p.x, (p.z + bounds.extents.z) * FlatDepth, -p.y);   // its back on the ground, its hem toward +z
            }
            var flat = new Mesh
            {
                name = "HoodieFlatMesh",
                vertices = vertices,
                uv = worn.uv,
                triangles = worn.triangles,
            };
            flat.RecalculateNormals();
            flat.RecalculateBounds();
            flat.RecalculateTangents();
            return flat;
        }

        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
