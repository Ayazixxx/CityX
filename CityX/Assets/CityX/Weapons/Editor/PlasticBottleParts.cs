using CityX.Weapons;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>
    /// What every plastic bottle's builder does alike (docs/PHIZZ_CAN.md): its wall, showing the drink in it below a level (_CITYX_LIQUID, BottledDrink),
    /// what is round the wall (a band, a label), and a screw cap, saved as the drink; as the cap that falls from it; and as the bottle emptied (the wall and
    /// what is round it, no cap). Every asset is named after the drink, and the empty one's after the empty bottle.
    /// </summary>
    public sealed class PlasticBottleParts
    {
        public const string Folder = PhizzCanBuilder.Folder;

        private const float PlasticSmoothness = 0.8f, CapSmoothness = 0.55f, CapMass = 0.01f;

        public string Name, EmptyName;

        /// <summary>The bottle's own size, a real one's metres, and how much bigger than real it is made.</summary>
        public float Radius, Height, NeckRadius, Scale;
        public float Mass;
        public Color CapColour;
        public Mesh Wall, Cap;
        public (string Part, Mesh Mesh, Material Material)[] Round;

        public GameObject Build<T>(out GameObject empty) where T : BottledDrink
        {
            Material wall = HeldModelBaker.LitMaterial($"{Folder}/{Name}_wall.mat", PhizzPlasticBottle.Plastic, 0.0f, PlasticSmoothness);
            wall.EnableKeyword("_CITYX_LIQUID");
            EditorUtility.SetDirty(wall);
            Material emptyWall = HeldModelBaker.LitMaterial($"{Folder}/{EmptyName}_wall.mat", PhizzPlasticBottle.Plastic, 0.0f, PlasticSmoothness);
            Material cap = HeldModelBaker.LitMaterial($"{Folder}/{Name}_cap.mat", CapColour, 0.0f, CapSmoothness);
            GameObject fallingCap = SaveFallingCap(cap);
            empty = SaveEmpty(emptyWall);

            var root = new GameObject(Name);
            try
            {
                Renderer wallRenderer = PutTogether(root.transform, wall);
                Transform capPart = HeldModelBaker.Part(root.transform, "Cap", Cap, cap);

                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.radius = Radius * Scale;
                capsule.height = Height * Scale;
                capsule.center = new Vector3(0.0f, capsule.height * 0.5f, 0.0f);
                root.AddComponent<Rigidbody>().mass = Mass;
                var pickup = root.AddComponent<SphereCollider>();
                pickup.isTrigger = true;
                pickup.radius = HeldDrink.InteractRange;

                var bottle = root.AddComponent<T>();
                bottle.Glass = new[] { wallRenderer };
                bottle.Cap = capPart.gameObject;
                bottle.CapPrefab = fallingCap;
                bottle.OpenSound = AssetDatabase.LoadAssetAtPath<AudioClip>(FullBottleBuilder.OpenSoundPath);   // the glass bottle's, for now (owner)

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{Name}.prefab");
                AssetDatabase.SaveAssets();
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private Renderer PutTogether(Transform root, Material wall)
        {
            var renderer = HeldModelBaker.Part(root, "Wall", Wall, wall).GetComponent<Renderer>();
            foreach ((string part, Mesh mesh, Material material) in Round)
            {
                HeldModelBaker.Part(root, part, mesh, material);
            }
            return renderer;
        }

        /// <summary>The bottle emptied: a model and nothing else, as any thing only carried is (it lies dropped as a DroppedItem does).</summary>
        private GameObject SaveEmpty(Material wall)
        {
            var root = new GameObject(EmptyName);
            try
            {
                PutTogether(root.transform, wall);
                return PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{EmptyName}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>The cap unscrewed: a small body that falls, lies about and goes.</summary>
        private GameObject SaveFallingCap(Material material)
        {
            var root = new GameObject(Name + "_cap");
            try
            {
                HeldModelBaker.Part(root.transform, "Cap", Cap, material);
                var collider = root.AddComponent<SphereCollider>();
                collider.radius = NeckRadius * 1.3f * Scale;
                collider.center = new Vector3(0.0f, Height * Scale, 0.0f);
                root.AddComponent<Rigidbody>().mass = CapMass;
                root.AddComponent<DroppedCan>();
                return PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{Name}_cap.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>A turned part at the bottle's size, saved as its own mesh: <paramref name="asset"/>.asset.</summary>
        public static Mesh Save(string asset, BottleMesh.Model model, float scale)
        {
            var vertices = new Vector3[model.Vertices.Count];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = model.Vertices[i] * scale;
            }
            return HeldModelBaker.Save($"{Folder}/{asset}.asset", asset, vertices, model.Normals.ToArray(), model.Triangles.ToArray(),
                model.HasUvs ? model.Uvs.ToArray() : null);
        }
    }
}
