using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>
    /// PLASTIC CUTLERY (docs/PLASTIC_CUTLERY.md; owner, 2026-12-09, with a picture of a white plastic spoon, fork and knife: "can you make
    /// basic plastic cutlery as usable weapons that snap and break after 3 hits"): a fork, a spoon and a knife drawn in code, each a flat
    /// white moulding, and what is left of each when it has snapped (its handle and a jagged stub). In the one-handed sword's frame, as the
    /// butter knife is (KitchenKnifeBuilder): the root where the head meets the handle, the head up +Y, the handle down -Y through the fist.
    /// Fought as a dull knife that is plastic and brittle (SwordWeapon.Brittle.cs).
    ///
    /// Every piece is a slab: a flat outline with a thickness. A fork's tines and a knife's teeth are slabs of their own, so each outline
    /// stays convex and is filled as a fan.
    /// </summary>
    public static class PlasticCutleryBuilder
    {
        private const string Folder = "Assets/CityX/Weapons/PlasticCutlery";

        public static string PrefabPath(string itemId) => "Assets/CityX/Weapons/" + PrefabName(itemId) + ".prefab";

        /// <summary>"plastic_fork" as "PlasticFork".</summary>
        public static string PrefabName(string itemId)
        {
            var name = new System.Text.StringBuilder();
            foreach (string word in itemId.Split('_'))
            {
                name.Append(char.ToUpperInvariant(word[0])).Append(word, 1, word.Length - 1);
            }
            return name.ToString();
        }

        /// <summary>The prefab of one of them, whole or snapped, as last built.</summary>
        public static GameObject Prefab(string itemId) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(itemId));

        public static readonly Color PlasticColour = new Color(0.95f, 0.95f, 0.93f);

        /// <summary>
        /// How much bigger than drawn they are made, about where the head meets the handle. Drawn at a real one's size for this body they
        /// were hard to make out in the hand from where the camera stands (the kitchen knife is at 2.11 for the same reason).
        /// </summary>
        public const float ModelScale = 1.5f;

        /// <summary>Half the moulding's thickness, the handle's length, and each head's.</summary>
        private const float Half = 0.0018f, HandleLength = 0.152f;
        public const float ForkHead = 0.085f, SpoonHead = 0.082f, KnifeHead = 0.115f;

        /// <summary>How far the spoon's bowl is dished.</summary>
        private const float BowlDepth = 0.007f;

        [MenuItem("CityX/Rebuild Plastic Cutlery")]
        public static GameObject[] BuildAll()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/CityX/Weapons", "PlasticCutlery");
            }
            Material plastic = HeldModelBaker.LitMaterial($"{Folder}/WhitePlastic.mat", PlasticColour, 0.0f, 0.62f);
            Mesh handle = Mould("PlasticHandle", Handle());
            var built = new List<GameObject>();
            foreach (string itemId in ItemRegistry.PlasticCutlery)
            {
                string name = PrefabName(itemId);
                built.Add(Whole(itemId, handle, Mould(name + "Head", HeadOf(itemId)), HeadLength(itemId), plastic));
                built.Add(Snapped(ItemRegistry.BrokenOf(itemId), handle, Mould(name + "Stub", StubOf(itemId)), plastic));
            }
            AssetDatabase.SaveAssets();
            return built.ToArray();
        }

        public static float HeadLength(string itemId) =>
            itemId == ItemRegistry.PlasticFork ? ForkHead : itemId == ItemRegistry.PlasticSpoon ? SpoonHead : KnifeHead;

        private static GameObject Whole(string itemId, Mesh handle, Mesh head, float headLength, Material plastic)
        {
            var root = new GameObject(PrefabName(itemId));
            try
            {
                Transform model = Model(root, handle, plastic);
                Transform headPart = HeldModelBaker.Part(model, "Head", head, plastic);

                var pickupTrigger = root.AddComponent<SphereCollider>();
                pickupTrigger.isTrigger = true;
                pickupTrigger.radius = SwordWeapon.InteractRange;

                SwordWeapon weapon = root.AddComponent<SwordWeapon>();
                weapon.ItemId = itemId;
                weapon.OneHanded = true;
                weapon.Knife = true;
                weapon.Dull = true;
                weapon.Plastic = true;
                weapon.BlowsToSnap = KnifeRules.PlasticBlows;
                weapon.BrokenItemId = ItemRegistry.BrokenOf(itemId);
                weapon.SnapsOff = headPart;
                weapon.BladeLength = headLength * ModelScale;
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(itemId));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>What is left of one: a model and nothing else. It is only carried; dropped, it lies as any dropped thing does (DroppedItem).</summary>
        private static GameObject Snapped(string itemId, Mesh handle, Mesh stub, Material plastic)
        {
            var root = new GameObject(PrefabName(itemId));
            try
            {
                HeldModelBaker.Part(Model(root, handle, plastic), "Stub", stub, plastic);
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(itemId));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Transform Model(GameObject root, Mesh handle, Material plastic)
        {
            var model = new GameObject("Model").transform;
            model.SetParent(root.transform, false);
            model.localScale = Vector3.one * ModelScale;
            HeldModelBaker.Part(model, "Handle", handle, plastic);
            return model;
        }

        // ---------------------------------------------------------------- the drawings (x across, y along, the head up)

        /// <summary>A slab: its outline (convex, either way round) and how far its middle is pushed back from flat (a spoon's bowl).</summary>
        private readonly struct Slab
        {
            public readonly Vector2[] Outline;
            public readonly float Dish;

            public Slab(float dish, params Vector2[] outline)
            {
                Outline = outline;
                Dish = dish;
            }

            public Slab(params Vector2[] outline) : this(0.0f, outline)
            {
            }
        }

        private static Vector2 P(float x, float y) => new Vector2(x, y);

        /// <summary>The handle all three share: narrow where the head begins, widening down to a rounded end.</summary>
        private static List<Slab> Handle() => new List<Slab>
        {
            new Slab(P(0.0055f, 0.0f), P(-0.0055f, 0.0f), P(-0.0115f, -0.105f), P(-0.0115f, -0.136f), P(-0.008f, -0.148f), P(0.0f, -HandleLength),
                P(0.008f, -0.148f), P(0.0115f, -0.136f), P(0.0115f, -0.105f)),
        };

        private static List<Slab> HeadOf(string itemId) =>
            itemId == ItemRegistry.PlasticFork ? Fork() : itemId == ItemRegistry.PlasticSpoon ? Spoon() : Knife();

        private static List<Slab> StubOf(string itemId) =>
            itemId == ItemRegistry.PlasticFork ? ForkStub() : itemId == ItemRegistry.PlasticSpoon ? SpoonStub() : KnifeStub();

        /// <summary>A fork: the shoulders widening from the handle, and four tines tapering to their points.</summary>
        private static List<Slab> Fork()
        {
            const float shoulder = 0.013f, tinesFrom = 0.045f, tine = 0.0044f, gap = 0.0028f;
            var fork = new List<Slab> { new Slab(P(0.0055f, 0.0f), P(shoulder, 0.03f), P(shoulder, tinesFrom), P(-shoulder, tinesFrom), P(-shoulder, 0.03f), P(-0.0055f, 0.0f)) };
            for (int i = 0; i < 4; i++)
            {
                float left = -shoulder + i * (tine + gap), right = left + tine, middle = (left + right) * 0.5f;
                fork.Add(new Slab(P(left, tinesFrom), P(right, tinesFrom), P(right - 0.0008f, ForkHead - 0.006f), P(middle, ForkHead), P(left + 0.0008f, ForkHead - 0.006f)));
            }
            return fork;
        }

        /// <summary>A spoon: a short neck and an oval bowl, dished.</summary>
        private static List<Slab> Spoon()
        {
            const float neck = 0.02f, across = 0.017f, along = (SpoonHead - neck + 0.004f) * 0.5f;
            var bowl = new Vector2[18];
            for (int i = 0; i < bowl.Length; i++)
            {
                float angle = 2.0f * Mathf.PI * i / bowl.Length;
                bowl[i] = P(Mathf.Cos(angle) * across, SpoonHead - along + Mathf.Sin(angle) * along);
            }
            return new List<Slab>
            {
                new Slab(P(0.0055f, 0.0f), P(0.0048f, neck), P(-0.0048f, neck), P(-0.0055f, 0.0f)),
                new Slab(BowlDepth, bowl),
            };
        }

        /// <summary>A knife: a blade with a straight back and a rounded point, and a row of teeth down its edge (the edge is on -X).</summary>
        private static List<Slab> Knife()
        {
            var knife = new List<Slab>
            {
                new Slab(P(0.0055f, 0.0f), P(0.0075f, 0.02f), P(0.0075f, 0.09f), P(0.004f, 0.108f), P(-0.002f, KnifeHead), P(-0.008f, 0.105f),
                    P(-0.0095f, 0.02f), P(-0.0055f, 0.0f)),
            };
            const int teeth = 9;
            const float from = 0.03f, to = 0.098f, pitch = (to - from) / teeth;
            for (int i = 0; i < teeth; i++)
            {
                float y = from + i * pitch;
                // (The edge leans from -0.0095 at 0.02 to -0.008 at 0.105.)
                float Edge(float at) => Mathf.Lerp(-0.0095f, -0.008f, Mathf.InverseLerp(0.02f, 0.105f, at)) + 0.0003f;
                knife.Add(new Slab(P(Edge(y), y), P(Edge(y + pitch), y + pitch), P(Edge(y + pitch * 0.5f) - 0.0019f, y + pitch * 0.5f)));
            }
            return knife;
        }

        /// <summary>A snapped fork: its shoulders, and two shards where the tines broke away.</summary>
        private static List<Slab> ForkStub() => new List<Slab>
        {
            new Slab(P(0.0055f, 0.0f), P(0.011f, 0.022f), P(-0.011f, 0.022f), P(-0.0055f, 0.0f)),
            new Slab(P(0.011f, 0.022f), P(0.006f, 0.035f), P(0.001f, 0.022f)),
            new Slab(P(0.001f, 0.022f), P(-0.005f, 0.031f), P(-0.011f, 0.022f)),
        };

        private static List<Slab> SpoonStub() => new List<Slab>
        {
            new Slab(P(0.0055f, 0.0f), P(0.0049f, 0.016f), P(-0.0049f, 0.016f), P(-0.0055f, 0.0f)),
            new Slab(P(0.0049f, 0.016f), P(0.002f, 0.03f), P(-0.0008f, 0.016f)),
            new Slab(P(-0.0008f, 0.016f), P(-0.0036f, 0.024f), P(-0.0049f, 0.016f)),
        };

        private static List<Slab> KnifeStub() => new List<Slab>
        {
            new Slab(P(0.0055f, 0.0f), P(0.0075f, 0.02f), P(0.0075f, 0.034f), P(-0.0093f, 0.034f), P(-0.0095f, 0.02f), P(-0.0055f, 0.0f)),
            new Slab(P(0.0075f, 0.034f), P(0.004f, 0.052f), P(-0.0005f, 0.034f)),
            new Slab(P(-0.0005f, 0.034f), P(-0.0055f, 0.044f), P(-0.0093f, 0.034f)),
        };

        // ---------------------------------------------------------------- the mesh

        /// <summary>
        /// The slabs as one mesh: each a face on either side of its outline, filled as a fan from its middle (pushed back by the slab's
        /// dish), and a band round its rim. Every face has its own corners, so the moulding's edges stay crisp.
        /// </summary>
        private static Mesh Mould(string name, List<Slab> slabs)
        {
            var positions = new List<Vector3>();
            var triangles = new List<int>();
            foreach (Slab slab in slabs)
            {
                Vector2[] outline = slab.Outline;
                int n = outline.Length;
                float area = 0.0f;
                Vector2 middle = Vector2.zero;
                for (int i = 0; i < n; i++)
                {
                    Vector2 a = outline[i], b = outline[(i + 1) % n];
                    area += a.x * b.y - b.x * a.y;
                    middle += a;
                }
                middle /= n;
                bool anticlockwise = area > 0.0f;
                for (int i = 0; i < n; i++)
                {
                    // Round the outline anticlockwise seen from +Z, whichever way it was drawn.
                    Vector2 a = outline[anticlockwise ? i : n - 1 - i], b = outline[anticlockwise ? (i + 1) % n : (2 * n - 2 - i) % n];
                    var front = new Vector3(middle.x, middle.y, Half - slab.Dish);
                    var back = new Vector3(middle.x, middle.y, -Half - slab.Dish);
                    Add(positions, triangles, front, new Vector3(a.x, a.y, Half), new Vector3(b.x, b.y, Half));
                    Add(positions, triangles, back, new Vector3(b.x, b.y, -Half), new Vector3(a.x, a.y, -Half));
                    Add(positions, triangles, new Vector3(a.x, a.y, Half), new Vector3(a.x, a.y, -Half), new Vector3(b.x, b.y, -Half));
                    Add(positions, triangles, new Vector3(a.x, a.y, Half), new Vector3(b.x, b.y, -Half), new Vector3(b.x, b.y, Half));
                }
            }
            var scratch = new Mesh { vertices = positions.ToArray(), triangles = triangles.ToArray() };
            scratch.RecalculateNormals();
            Mesh saved = HeldModelBaker.Save($"{Folder}/{name}.asset", name, scratch.vertices, scratch.normals, scratch.triangles);
            Object.DestroyImmediate(scratch);
            return saved;
        }

        private static void Add(List<Vector3> positions, List<int> triangles, Vector3 a, Vector3 b, Vector3 c)
        {
            int first = positions.Count;
            positions.Add(a);
            positions.Add(b);
            positions.Add(c);
            triangles.Add(first);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
        }
    }
}
