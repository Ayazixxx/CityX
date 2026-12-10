using CityX.Weapons;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>
    /// Builds the plastic PHIZZ bottle (docs/PHIZZ_CAN.md "The plastic PHIZZ bottle"; owner, 2026-12-09: "make a plastic bottle version of
    /// phizz complete with drinking animation and moving liquid on the inside. reuse the same opening sound from the glass bottle for
    /// now"): PlasticBottleShape turned at the soda bottle's size, standing on its foot at the origin as a drink is held, its wall showing
    /// the drink in it below a level (_CITYX_LIQUID, BottledDrink), PHIZZ's label printed front and back on its panel, a yellow screw cap;
    /// the cap as it falls; and the bottle emptied (its wall and label, no cap), the thing kept to trade.
    /// </summary>
    public static class PhizzPlasticBottleBuilder
    {
        public const string Folder = PhizzCanBuilder.Folder;
        public const string PrefabPath = Folder + "/phizz_plastic_bottle.prefab";
        public const string EmptyPrefabPath = Folder + "/plastic_bottle.prefab";
        public const string CapPrefabPath = Folder + "/phizz_plastic_bottle_cap.prefab";

        private const int Sides = 20;
        private const float RingEvery = 0.012f;
        private const int PrintColumns = 14;
        private const int PrintRows = 8;
        private const float PrintProud = 0.0004f;
        private const float PlasticSmoothness = 0.8f;
        private const float CapSmoothness = 0.55f;
        private const float CapMass = 0.01f;

        [MenuItem("CityX/Rebuild PHIZZ Plastic Bottle")]
        public static void BuildFromMenu() => Build(out _);

        public static GameObject Build(out GameObject empty)
        {
            float scale = PlasticBottleShape.Scale;
            Material wall = HeldModelBaker.LitMaterial($"{Folder}/phizz_plastic_bottle_wall.mat", PhizzPlasticBottle.Plastic, 0.0f, PlasticSmoothness);
            wall.EnableKeyword("_CITYX_LIQUID");
            EditorUtility.SetDirty(wall);
            Material emptyWall = HeldModelBaker.LitMaterial($"{Folder}/plastic_bottle_wall.mat", PhizzPlasticBottle.Plastic, 0.0f, PlasticSmoothness);
            Material print = BottleBuilder.PrintMaterial($"{Folder}/phizz_plastic_bottle_print.mat", BottleShape.PhizzLabelPath);
            Material cap = HeldModelBaker.LitMaterial($"{Folder}/phizz_plastic_bottle_cap.mat", PhizzPlasticBottle.CapColour, 0.0f, CapSmoothness);

            Mesh wallMesh = Save("wall", BottleMesh.Turned(PlasticBottleShape.Profile, Sides, RingEvery), scale);
            float arc = PlasticBottleShape.LabelArcDegrees;
            Mesh printMesh = Save("print", BottleMesh.Joined(
                BottleMesh.Printed(PlasticBottleShape.Profile, PlasticBottleShape.LabelFrom, PlasticBottleShape.LabelTo, 90.0f, arc, PrintProud, PrintColumns, PrintRows, RingEvery * 0.5f),
                BottleMesh.Printed(PlasticBottleShape.Profile, PlasticBottleShape.LabelFrom, PlasticBottleShape.LabelTo, 270.0f, arc, PrintProud, PrintColumns, PrintRows, RingEvery * 0.5f)), scale);
            Mesh capMesh = Save("cap", BottleMesh.Turned(PlasticBottleShape.Cap, Sides, RingEvery), scale);

            GameObject fallingCap = SaveCap(capMesh, cap, scale);
            empty = SaveEmpty(wallMesh, printMesh, emptyWall, print);
            var root = new GameObject("phizz_plastic_bottle");
            try
            {
                Renderer wallRenderer = HeldModelBaker.Part(root.transform, "Wall", wallMesh, wall).GetComponent<Renderer>();
                HeldModelBaker.Part(root.transform, "Print", printMesh, print);
                Transform capPart = HeldModelBaker.Part(root.transform, "Cap", capMesh, cap);

                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.radius = PlasticBottleShape.LabelRadius * scale;
                capsule.height = PlasticBottleShape.Height * scale;
                capsule.center = new Vector3(0.0f, capsule.height * 0.5f, 0.0f);
                root.AddComponent<Rigidbody>().mass = PhizzPlasticBottle.BottleMass;
                var pickup = root.AddComponent<SphereCollider>();
                pickup.isTrigger = true;
                pickup.radius = HeldDrink.InteractRange;

                var bottle = root.AddComponent<PhizzPlasticBottle>();
                bottle.Glass = new[] { wallRenderer };
                bottle.Cap = capPart.gameObject;
                bottle.CapPrefab = fallingCap;
                bottle.OpenSound = AssetDatabase.LoadAssetAtPath<AudioClip>(FullBottleBuilder.OpenSoundPath);   // the glass bottle's, for now (owner)

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"CityX: plastic PHIZZ bottle written to {PrefabPath} -- {(wallMesh.triangles.Length + printMesh.triangles.Length + capMesh.triangles.Length) / 3} triangles");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>The bottle emptied: a model and nothing else, as any thing only carried is (it lies dropped as a DroppedItem does).</summary>
        private static GameObject SaveEmpty(Mesh wall, Mesh print, Material wallMaterial, Material printMaterial)
        {
            var root = new GameObject("plastic_bottle");
            try
            {
                HeldModelBaker.Part(root.transform, "Wall", wall, wallMaterial);
                HeldModelBaker.Part(root.transform, "Print", print, printMaterial);
                return PrefabUtility.SaveAsPrefabAsset(root, EmptyPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>The cap unscrewed: a small body that falls, lies about and goes.</summary>
        private static GameObject SaveCap(Mesh capMesh, Material material, float scale)
        {
            var root = new GameObject("phizz_plastic_bottle_cap");
            try
            {
                HeldModelBaker.Part(root.transform, "Cap", capMesh, material);
                var collider = root.AddComponent<SphereCollider>();
                collider.radius = PlasticBottleShape.NeckRadius * 1.3f * scale;
                collider.center = new Vector3(0.0f, PlasticBottleShape.Height * scale, 0.0f);
                root.AddComponent<Rigidbody>().mass = CapMass;
                root.AddComponent<DroppedCan>();
                return PrefabUtility.SaveAsPrefabAsset(root, CapPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>A turned part at the bottle's size, saved as its own mesh.</summary>
        private static Mesh Save(string part, BottleMesh.Model model, float scale)
        {
            var vertices = new Vector3[model.Vertices.Count];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = model.Vertices[i] * scale;
            }
            string asset = "phizz_plastic_bottle_" + part;
            return HeldModelBaker.Save($"{Folder}/{asset}.asset", asset, vertices, model.Normals.ToArray(), model.Triangles.ToArray(),
                model.HasUvs ? model.Uvs.ToArray() : null);
        }
    }
}
