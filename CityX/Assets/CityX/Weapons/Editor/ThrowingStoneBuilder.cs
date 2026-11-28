using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>
    /// Builds the brick and the rock (Items/ThrowingStoneKinds, docs/BRICK_AND_ROCK.md) from their shapes (StoneShape): for each, the one in the
    /// hand and on the ground, and the one in the air. Made in the held frame at the game's size, so nothing is scaled or turned in the prefabs.
    /// </summary>
    public static class ThrowingStoneBuilder
    {
        public const string Folder = "Assets/CityX/Weapons/Stones";

        [MenuItem("CityX/Rebuild Brick and Rock")]
        public static void BuildAllFromMenu() => BuildAll();

        /// <summary>Every kind's prefab, for an inventory's list.</summary>
        public static Inventory.ItemPrefabEntry[] BuildAll()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/CityX/Weapons", "Stones");
            }
            var entries = new List<Inventory.ItemPrefabEntry>();
            foreach ((string id, _) in ThrowingStoneKinds.All)
            {
                GameObject prefab = BuildOne(StoneShape.For(id));
                if (prefab != null)
                {
                    entries.Add(new Inventory.ItemPrefabEntry { ItemId = id, Prefab = prefab });
                }
            }
            AssetDatabase.SaveAssets();
            return entries.ToArray();
        }

        private static GameObject BuildOne(StoneShape shape)
        {
            string id = shape.ItemId;
            Material material = HeldModelBaker.LitMaterial($"{Folder}/{id}.mat", shape.Colour, 0.0f, shape.Smoothness);
            StoneShape.Model held = Model(shape);
            Mesh heldMesh = Save(id, id, held);
            Mesh flyingMesh = Save(id + "_thrown", id + "_thrown", held.Moved(-shape.Centre));
            GameObject thrown = BuildThrown(shape, flyingMesh, material);

            var root = new GameObject(id);
            try
            {
                HeldModelBaker.Part(root.transform, "Model", heldMesh, material);
                AddBody(root, shape, heldMesh.bounds);
                var pickupTrigger = root.AddComponent<SphereCollider>();
                pickupTrigger.isTrigger = true;
                pickupTrigger.radius = BottleWeapon.InteractRange;
                var stone = root.AddComponent<ThrowingStone>();
                stone.SetItemId(id);
                stone.ThrownPrefab = thrown;
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, ThrowingStoneKinds.PrefabPath(id));
                Debug.Log($"CityX: {id} written to {ThrowingStoneKinds.PrefabPath(id)} -- {held.Triangles.Count / 3} triangles");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>In the air: about its own middle, a body that hits as it is shaped, landing as the item (ThrownBottle.LandsAsItem).</summary>
        private static GameObject BuildThrown(StoneShape shape, Mesh mesh, Material material)
        {
            var root = new GameObject(shape.ItemId + "_thrown");
            try
            {
                Transform model = HeldModelBaker.Part(root.transform, "Model", mesh, material);
                AddBody(root, shape, mesh.bounds);
                var thrown = root.AddComponent<ThrownBottle>();
                thrown.StageVisuals = new[] { model.gameObject };
                thrown.LandsAsItem = shape.ItemId;
                return PrefabUtility.SaveAsPrefabAsset(root, ThrowingStoneKinds.ThrownPrefabPath(shape.ItemId));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>A body, and a collider round the model: a box for a brick, a ball for a rock.</summary>
        private static void AddBody(GameObject root, StoneShape shape, Bounds bounds)
        {
            if (shape.IsRock)
            {
                var ball = root.AddComponent<SphereCollider>();
                ball.center = bounds.center;
                ball.radius = Mathf.Min(bounds.extents.x, Mathf.Min(bounds.extents.y, bounds.extents.z)) * 0.5f
                    + Mathf.Max(bounds.extents.x, Mathf.Max(bounds.extents.y, bounds.extents.z)) * 0.5f;
            }
            else
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
            }
            root.AddComponent<Rigidbody>().mass = shape.Mass;
        }

        /// <summary>The owner's model fitted to its place, or the one the shape makes.</summary>
        public static StoneShape.Model Model(StoneShape shape)
        {
            if (shape.ModelPath != null && AssetDatabase.LoadAssetAtPath<GameObject>(shape.ModelPath) != null)
            {
                HeldModelBaker.Load(shape.ModelPath, out Vector3[] vertices, out Vector3[] normals, out int[] triangles);
                return shape.Fitted(vertices, normals, triangles);
            }
            return shape.Build();
        }

        private static Mesh Save(string file, string name, StoneShape.Model model)
        {
            return HeldModelBaker.Save($"{Folder}/{file}.asset", name, model.Vertices.ToArray(), model.Normals.ToArray(), model.Triangles.ToArray());
        }
    }
}
