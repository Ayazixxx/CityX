using CityX.Weapons;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>
    /// Builds the two-litre PHIZZ (docs/PHIZZ_CAN.md "The two-litre PHIZZ"; owner, 2026-12-10: "make a phizz 2 liter plastic bottle
    /// version, make it drinkable with moving liquid and turn into an empty plastic bottle after"): TwoLitreBottleShape turned at the
    /// small bottles' size, its wall showing the drink in it below a level (BottledDrink), a violet band round its upper body with
    /// PHIZZ's label printed on it front and back, a white screw cap; the cap as it falls; and the bottle emptied (its wall, band and
    /// label, no cap), the thing kept to trade.
    /// </summary>
    public static class PhizzTwoLitreBuilder
    {
        public const string Folder = PhizzCanBuilder.Folder;
        public const string PrefabPath = Folder + "/phizz_two_litre.prefab";
        public const string EmptyPrefabPath = Folder + "/two_litre_bottle.prefab";
        public const string CapPrefabPath = Folder + "/phizz_two_litre_cap.prefab";

        private const int Sides = 30;   // (six to each of the foot's five feet)
        private const float RingEvery = 0.014f;
        private const int PrintColumns = 14;
        private const int PrintRows = 8;

        /// <summary>The band stands this far off the wall, and the print this far (over the band).</summary>
        private const float BandProud = 0.0004f, PrintProud = 0.0009f;

        private const float PlasticSmoothness = 0.8f;
        private const float BandSmoothness = 0.35f;
        private const float CapSmoothness = 0.55f;
        private const float CapMass = 0.01f;

        [MenuItem("CityX/Rebuild PHIZZ Two Litre")]
        public static void BuildFromMenu() => Build(out _);

        public static GameObject Build(out GameObject empty)
        {
            float scale = TwoLitreBottleShape.Scale;
            Material wall = HeldModelBaker.LitMaterial($"{Folder}/phizz_two_litre_wall.mat", PhizzPlasticBottle.Plastic, 0.0f, PlasticSmoothness);
            wall.EnableKeyword("_CITYX_LIQUID");
            EditorUtility.SetDirty(wall);
            Material emptyWall = HeldModelBaker.LitMaterial($"{Folder}/two_litre_bottle_wall.mat", PhizzPlasticBottle.Plastic, 0.0f, PlasticSmoothness);
            Material band = HeldModelBaker.LitMaterial($"{Folder}/phizz_two_litre_band.mat", PhizzTwoLitre.BandColour, 0.0f, BandSmoothness);
            Material print = BottleBuilder.PrintMaterial($"{Folder}/phizz_two_litre_print.mat", BottleShape.PhizzLabelPath);
            Material cap = HeldModelBaker.LitMaterial($"{Folder}/phizz_two_litre_cap.mat", PhizzTwoLitre.CapColour, 0.0f, CapSmoothness);

            Mesh wallMesh = Save("wall", Footed(BottleMesh.Turned(TwoLitreBottleShape.Profile, Sides, RingEvery)), scale);
            // The band: the wall's own surface between the label's heights, all the way round, a hair off it.
            Mesh bandMesh = Save("band", BottleMesh.Turned(new[]
            {
                new Vector2(TwoLitreBottleShape.LabelRadius + BandProud, TwoLitreBottleShape.LabelFrom),
                new Vector2(TwoLitreBottleShape.LabelRadius + BandProud, TwoLitreBottleShape.LabelTo),
            }, Sides, RingEvery), scale);
            float arc = TwoLitreBottleShape.LabelArcDegrees;
            Mesh printMesh = Save("print", BottleMesh.Joined(
                BottleMesh.Printed(TwoLitreBottleShape.Profile, TwoLitreBottleShape.PrintFrom, TwoLitreBottleShape.PrintTo, 90.0f, arc, PrintProud, PrintColumns, PrintRows, RingEvery * 0.5f),
                BottleMesh.Printed(TwoLitreBottleShape.Profile, TwoLitreBottleShape.PrintFrom, TwoLitreBottleShape.PrintTo, 270.0f, arc, PrintProud, PrintColumns, PrintRows, RingEvery * 0.5f)), scale);
            Mesh capMesh = Save("cap", BottleMesh.Turned(TwoLitreBottleShape.Cap, Sides, RingEvery), scale);

            GameObject fallingCap = SaveCap(capMesh, cap, scale);
            empty = SaveEmpty(wallMesh, bandMesh, printMesh, emptyWall, band, print);
            var root = new GameObject("phizz_two_litre");
            try
            {
                Renderer wallRenderer = HeldModelBaker.Part(root.transform, "Wall", wallMesh, wall).GetComponent<Renderer>();
                HeldModelBaker.Part(root.transform, "Band", bandMesh, band);
                HeldModelBaker.Part(root.transform, "Print", printMesh, print);
                Transform capPart = HeldModelBaker.Part(root.transform, "Cap", capMesh, cap);

                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.radius = TwoLitreBottleShape.BodyRadius * scale;
                capsule.height = TwoLitreBottleShape.Height * scale;
                capsule.center = new Vector3(0.0f, capsule.height * 0.5f, 0.0f);
                root.AddComponent<Rigidbody>().mass = PhizzTwoLitre.BottleMass;
                var pickup = root.AddComponent<SphereCollider>();
                pickup.isTrigger = true;
                pickup.radius = HeldDrink.InteractRange;

                var bottle = root.AddComponent<PhizzTwoLitre>();
                bottle.Glass = new[] { wallRenderer };
                bottle.Cap = capPart.gameObject;
                bottle.CapPrefab = fallingCap;
                bottle.OpenSound = AssetDatabase.LoadAssetAtPath<AudioClip>(FullBottleBuilder.OpenSoundPath);   // the bottles' own, for now

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"CityX: two-litre PHIZZ written to {PrefabPath} -- {(wallMesh.triangles.Length + bandMesh.triangles.Length + printMesh.triangles.Length + capMesh.triangles.Length) / 3} triangles");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>The bottle emptied: a model and nothing else, as any thing only carried is.</summary>
        private static GameObject SaveEmpty(Mesh wall, Mesh band, Mesh print, Material wallMaterial, Material bandMaterial, Material printMaterial)
        {
            var root = new GameObject("two_litre_bottle");
            try
            {
                HeldModelBaker.Part(root.transform, "Wall", wall, wallMaterial);
                HeldModelBaker.Part(root.transform, "Band", band, bandMaterial);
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
            var root = new GameObject("phizz_two_litre_cap");
            try
            {
                HeldModelBaker.Part(root.transform, "Cap", capMesh, material);
                var collider = root.AddComponent<SphereCollider>();
                collider.radius = TwoLitreBottleShape.NeckRadius * 1.3f * scale;
                collider.center = new Vector3(0.0f, TwoLitreBottleShape.Height * scale, 0.0f);
                root.AddComponent<Rigidbody>().mass = CapMass;
                root.AddComponent<DroppedCan>();
                return PrefabUtility.SaveAsPrefabAsset(root, CapPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>The turned wall with its base pressed into feet: drawn up between them (TwoLitreBottleShape.CleftAt).</summary>
        private static BottleMesh.Model Footed(BottleMesh.Model model)
        {
            for (int i = 0; i < model.Vertices.Count; i++)
            {
                Vector3 v = model.Vertices[i];
                v.y += TwoLitreBottleShape.CleftAt(new Vector2(v.x, v.z).magnitude, v.y, Mathf.Atan2(v.z, v.x));
                model.Vertices[i] = v;
            }
            return model;
        }

        /// <summary>A turned part at the bottle's size, saved as its own mesh.</summary>
        private static Mesh Save(string part, BottleMesh.Model model, float scale)
        {
            var vertices = new Vector3[model.Vertices.Count];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = model.Vertices[i] * scale;
            }
            string asset = "phizz_two_litre_" + part;
            return HeldModelBaker.Save($"{Folder}/{asset}.asset", asset, vertices, model.Normals.ToArray(), model.Triangles.ToArray(),
                model.HasUvs ? model.Uvs.ToArray() : null);
        }
    }
}
