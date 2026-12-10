using System.Collections.Generic;
using CityX.Character;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>A piece of home furniture as an object (docs/HOMES.md): the kit's carcass and its moving parts, drawn in the buildings' own material.</summary>
    public static class FurnitureModel
    {
        private static readonly Dictionary<string, Mesh> Carcasses = new Dictionary<string, Mesh>();
        private static readonly Dictionary<string, Mesh> Parts = new Dictionary<string, Mesh>();

        /// <summary>Its doors and drawers are put in <paramref name="parts"/>, closed to looters, when it is <paramref name="solid"/>; a ghost has neither them nor colliders.</summary>
        public static GameObject Build(Transform parent, HomeFurniture what, Material material, bool solid, List<LootContainer> parts = null)
        {
            var root = new GameObject(what.ItemId);
            root.transform.SetParent(parent, false);
            if (!Carcasses.TryGetValue(what.ItemId, out Mesh carcass) || carcass == null)
            {
                var buffer = new MeshBuffer();
                FurnitureKit.Add(buffer, new OldGuysHouse.Furniture(what.Kind, Vector3.zero, 0.0f, what.Tint));
                Carcasses[what.ItemId] = carcass = MeshOf(buffer, what.ItemId);
            }
            GameObject body = Show(root.transform, "Carcass", carcass, material, solid);
            if (solid && !what.Flat)
            {
                body.AddComponent<MeshCollider>().sharedMesh = carcass;
            }
            List<FurnitureKit.ContainerPart> openings = FurnitureKit.PartsOf(what.Kind, what.Tint);
            for (int i = 0; i < openings.Count; i++)
            {
                FurnitureKit.ContainerPart part = openings[i];
                string key = what.ItemId + i;
                if (!Parts.TryGetValue(key, out Mesh mesh) || mesh == null)
                {
                    var buffer = new MeshBuffer();
                    FurnitureKit.BuildPart(buffer, part);
                    Parts[key] = mesh = MeshOf(buffer, key);
                }
                var hinge = new GameObject(part.Label);
                hinge.transform.SetParent(root.transform, false);
                hinge.transform.localPosition = part.Pivot;
                GameObject moving = Show(hinge.transform, "Part", mesh, material, solid);
                if (!solid)
                {
                    continue;
                }
                if (FurnitureKit.MirrorOn(what.Kind, part, out Vector3 glass, out Vector2 glassSize))
                {
                    MirrorSurface.On(moving.transform, glass - part.Pivot, glassSize);
                }
                var box = moving.AddComponent<BoxCollider>();
                box.center = (part.Min + part.Max) * 0.5f - part.Pivot;
                box.size = part.Max - part.Min;
                var container = hinge.AddComponent<LootContainer>();   // once its hinge is in place: it takes the closed pose from where it wakes
                container.Searchable = false;
                container.Kind = part.Kind;
                container.Slide = part.Slide;
                container.Label = part.Label;
                parts?.Add(container);
            }
            return root;
        }

        private static GameObject Show(Transform parent, string name, Mesh mesh, Material material, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>The bounds of the whole piece as it is drawn closed (for the test that HomeFurniture says the floor it takes rightly).</summary>
        public static Bounds BoundsOf(HomeFurniture what)
        {
            var buffer = new MeshBuffer();
            FurnitureKit.Add(buffer, new OldGuysHouse.Furniture(what.Kind, Vector3.zero, 0.0f, what.Tint));
            Bounds bounds = MeshOf(buffer, what.ItemId).bounds;
            foreach (FurnitureKit.ContainerPart part in FurnitureKit.PartsOf(what.Kind, what.Tint))
            {
                bounds.Encapsulate(part.Min);
                bounds.Encapsulate(part.Max);
                bounds.Encapsulate(part.HandleMin);
                bounds.Encapsulate(part.HandleMax);
            }
            return bounds;
        }

        private static Mesh MeshOf(MeshBuffer buffer, string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(buffer.Vertices);
            mesh.SetNormals(buffer.Normals);
            mesh.SetUVs(0, buffer.Uvs);
            mesh.SetColors(buffer.Colors);
            mesh.SetTriangles(buffer.Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
