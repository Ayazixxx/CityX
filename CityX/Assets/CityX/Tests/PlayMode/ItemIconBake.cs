using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CityX.Character;
using CityX.Items;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: bakes every item's icon for the bag (ItemIcons, docs/ITEM_ICONS.md) into Assets/CityX/UI/Resources/ItemIcons, and a sheet of them
    /// all to Logs/CityShots/item-icons.png (names in item-icons.txt, row by row). Run in play mode because a garment is photographed put on the
    /// game's own body by the game's own equip, then the body hidden: what is left is the garment as it is worn. A held thing is a copy of its
    /// model's meshes, no scripts, laid along the diagonal. Explicit; run by name with -Graphics.
    /// </summary>
    [Explicit("bakes the item icons into the project; needs a graphics device")]
    public sealed class ItemIconBake
    {
        private const string PlayerPath = "Assets/CityX/Character/Player.prefab";
        private const string ItemListPath = "Assets/CityX/Character/NetworkedPlayer.prefab";
        private const string IconFolder = "Assets/CityX/UI/Resources/" + ItemIcons.Folder;

        /// <summary>A long lens, so the near end of a thing laid at an angle does not swell.</summary>
        private const float FieldOfView = 20.0f;

        /// <summary>The black lines one picture pixel wide, at the height the game's line width is given for (CityXOutline.shader).</summary>
        private const float OutlineReferenceHeight = 1080.0f;

        /// <summary>Frames a fresh body stands before it is dressed (the Animator into its idle), and after (the garment on).</summary>
        private const int SettleFrames = 10;
        private const int DressFrames = 3;

        private const int SheetColumns = 10;
        private static readonly Color SheetBackdrop = new Color(0.14f, 0.15f, 0.19f, 1.0f);

        private static readonly Color Ambient = new Color(0.45f, 0.47f, 0.52f);

        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made) if (go != null) Object.Destroy(go);
            _made.Clear();
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
        }

        [UnityTest]
        public IEnumerator BakeEveryItemsIcon()
        {
#if UNITY_EDITOR
            CaptureGuard.NeedsGraphics();
            Time.captureFramerate = 60;
            var list = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(ItemListPath).GetComponentInChildren<Inventory>(true);
            Assert.IsNotNull(list, $"{ItemListPath} has no inventory to read the items from -- rebuild it (NetworkedPlayerBuilder)");
            Inventory.ItemPrefabEntry[] entries = list.ItemPrefabs;

            Camera eye = Studio();
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Ambient;
            bool asyncShaders = UnityEditor.ShaderUtil.allowAsyncCompilation;
            bool celLook = View.CelShading.Enabled;
            float lineWidth = View.CelShading.OutlineWidth;
            var shot = new PixelShot(ItemIcons.Pixels);
            var pixels = new Texture2D(ItemIcons.Pixels, ItemIcons.Pixels, TextureFormat.RGBA32, false);
            var picture = new Texture2D(ItemIcons.Size, ItemIcons.Size, TextureFormat.RGBA32, false);
            int rows = (entries.Length + SheetColumns - 1) / SheetColumns;
            var sheet = new Texture2D(SheetColumns * ItemIcons.Size, rows * ItemIcons.Size, TextureFormat.RGBA32, false);
            var backdrop = new Color[sheet.width * sheet.height];
            for (int p = 0; p < backdrop.Length; p++) backdrop[p] = SheetBackdrop;
            sheet.SetPixels(backdrop);
            var names = new StringBuilder();
            var baked = new HashSet<string>();
            Directory.CreateDirectory(OnDisk(IconFolder));
            try
            {
                UnityEditor.ShaderUtil.allowAsyncCompilation = false;   // a shader still compiling draws as a cyan stand-in
                View.CelShading.SetOutlineWidth(OutlineReferenceHeight / ItemIcons.Pixels);
                View.CelShading.Set(true);
                for (int i = 0; i < entries.Length; i++)
                {
                    string id = entries[i].ItemId;
                    bool known = ItemRegistry.TryGet(id, out ItemDefinition definition);
                    bool worn = known && definition.IsWearable;
                    var parts = new List<Renderer>();
                    GameObject subject;
                    bool pair = false;
                    if (worn)
                    {
                        subject = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath), Vector3.zero, Quaternion.identity);
                        _made.Add(subject);
                        yield return Dress(subject, entries, id, parts);
                        ItemIconFraming.Side side = ItemIconFraming.WornFrom(PointsOf(parts));
                        pair = side == ItemIconFraming.Side.Right;
                        eye.transform.rotation = ItemIconFraming.WornView(side);
                    }
                    else
                    {
                        subject = PhotoCopy(entries[i].Prefab, parts);
                        _made.Add(subject);
                        subject.transform.rotation = ItemIconFraming.AlongTheDiagonal(SizeOf(parts, subject.transform));
                        eye.transform.rotation = Quaternion.identity;
                    }

                    List<Vector3> points = PointsOf(parts);
                    if (pair)
                    {
                        // Framed on the right one alone: the left one (a glove's other hand is one mesh with it) is left out of the frame.
                        points.RemoveAll(point => point.x < 0.0f);
                    }
                    string line = $"{i % SheetColumns + 1}. {(known ? definition.DisplayName : id)} ({id})";
                    if (points.Count == 0)
                    {
                        names.AppendLine(line + " -- NOTHING TO SEE: no icon");
                        Debug.LogWarning($"CityX: {id} shows nothing to photograph; no icon.");
                    }
                    else
                    {
                        eye.transform.position = ItemIconFraming.Stand(points, eye.transform.rotation, FieldOfView);
                        eye.backgroundColor = Color.black;
                        Color[] onBlack = shot.Shoot(eye);
                        eye.backgroundColor = Color.white;
                        Color[] onWhite = shot.Shoot(eye);
                        var cut = new Color[onBlack.Length];
                        for (int p = 0; p < cut.Length; p++) cut[p] = ItemIconFraming.CutOut(onBlack[p], onWhite[p]);
                        pixels.SetPixels(cut);
                        pixels.Apply();
                        PixelShot.Blocky(pixels, picture);
                        File.WriteAllBytes(OnDisk(IconFolder + "/" + id + ".png"), picture.EncodeToPNG());
                        baked.Add(id);
                        Tile(sheet, picture, i, rows);
                        names.AppendLine(line);
                    }
                    if (i % SheetColumns == SheetColumns - 1) names.AppendLine();
                    Object.Destroy(subject);
                    yield return null;
                }
            }
            finally
            {
                UnityEditor.ShaderUtil.allowAsyncCompilation = asyncShaders;
                View.CelShading.SetOutlineWidth(lineWidth);
                View.CelShading.Set(celLook);
                shot.Dispose();
                Object.Destroy(pixels);
                Object.Destroy(picture);
            }

            RemoveStale(baked);
            string folder = BuildingShapeCapture.ShotsFolder;
            File.WriteAllBytes(Path.Combine(folder, "item-icons.png"), sheet.EncodeToPNG());
            File.WriteAllText(Path.Combine(folder, "item-icons.txt"), names.ToString());
            Object.Destroy(sheet);
            UnityEditor.AssetDatabase.Refresh();   // imported as pixel art (ItemIconImport)
            Debug.Log($"CityX: {baked.Count} of {entries.Length} item icons baked into {IconFolder}; the sheet is {folder}/item-icons.png.");
#else
            yield break;
#endif
        }

        private Camera Studio()
        {
            var eye = new GameObject("IconEye").AddComponent<Camera>();
            _made.Add(eye.gameObject);
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.fieldOfView = FieldOfView;
            eye.nearClipPlane = 0.01f;
            eye.farClipPlane = 100.0f;
            eye.enabled = false;   // drawn only when photographing
            // Lights turned with the camera, so a garment seen from the front and a thing seen from the other side are lit alike: a key from above
            // and to the left of the camera, a cooler fill from the right, a warm light from behind the item.
            AddLight(eye.transform, "Key", new Vector3(35.0f, 30.0f, 0.0f), 1.3f, Color.white);
            AddLight(eye.transform, "Fill", new Vector3(10.0f, -40.0f, 0.0f), 0.6f, new Color(0.82f, 0.86f, 1.0f));
            AddLight(eye.transform, "Back", new Vector3(30.0f, 160.0f, 0.0f), 0.5f, new Color(1.0f, 0.95f, 0.85f));
            return eye;
        }

        private static void AddLight(Transform eye, string name, Vector3 euler, float intensity, Color colour)
        {
            var light = new GameObject(name + "Light").AddComponent<Light>();
            light.transform.SetParent(eye, false);
            light.transform.localRotation = Quaternion.Euler(euler);
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = colour;
            light.shadows = LightShadows.None;
        }

        /// <summary>The body dressed in <paramref name="itemId"/> by its own inventory, then everything it had before hidden: <paramref name="parts"/> are what the garment added.</summary>
        private static IEnumerator Dress(GameObject body, Inventory.ItemPrefabEntry[] entries, string itemId, List<Renderer> parts)
        {
            body.GetComponent<PlayerInputReader>().enabled = false;
            var inventory = body.GetComponent<Inventory>();
            if (inventory == null) inventory = body.AddComponent<Inventory>();
            inventory.ItemPrefabs = entries;
            inventory.Storage = new Inventory.StorageSlot[Inventory.StorageSlotCount];
            for (int f = 0; f < SettleFrames; f++) yield return null;
            var before = new HashSet<Renderer>(body.GetComponentsInChildren<Renderer>(true));
            Assert.IsTrue(inventory.EquipItemId(itemId, body), $"the body could not be dressed in {itemId}");
            for (int f = 0; f < DressFrames; f++) yield return null;
            foreach (Renderer renderer in body.GetComponentsInChildren<Renderer>(true))
            {
                if (before.Contains(renderer))
                {
                    renderer.enabled = false;
                }
                else if (Shows(renderer))
                {
                    parts.Add(renderer);
                }
            }
        }

        /// <summary>The meshes <paramref name="prefab"/> shows, copied under a new root as they stand in it, with none of its scripts to run.</summary>
        private static GameObject PhotoCopy(GameObject prefab, List<Renderer> parts)
        {
            var root = new GameObject("Icon " + prefab.name);
            Matrix4x4 toPrefab = prefab.transform.worldToLocalMatrix;
            foreach (Renderer source in prefab.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh = source is SkinnedMeshRenderer skinned ? skinned.sharedMesh
                    : source is MeshRenderer && source.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                if (mesh == null || !source.enabled || !ActiveInPrefab(source.transform, prefab.transform))
                {
                    continue;
                }
                Matrix4x4 place = toPrefab * source.transform.localToWorldMatrix;
                var part = new GameObject(source.name);
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = place.GetColumn(3);
                part.transform.localRotation = place.rotation;
                part.transform.localScale = place.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = source.sharedMaterials;
                parts.Add(renderer);
            }
            return root;
        }

        private static bool ActiveInPrefab(Transform part, Transform root)
        {
            for (Transform t = part; t != null; t = t.parent)
            {
                if (!t.gameObject.activeSelf) return false;
                if (t == root) break;
            }
            return true;
        }

        private static bool Shows(Renderer renderer) =>
            renderer.enabled && renderer.gameObject.activeInHierarchy && (renderer is MeshRenderer || renderer is SkinnedMeshRenderer);

        /// <summary>How big the copy is along its own axes.</summary>
        private static Vector3 SizeOf(List<Renderer> parts, Transform root)
        {
            var points = PointsOf(parts);
            if (points.Count == 0) return Vector3.one;
            var bounds = new Bounds(root.InverseTransformPoint(points[0]), Vector3.zero);
            foreach (Vector3 point in points) bounds.Encapsulate(root.InverseTransformPoint(point));
            return bounds.size;
        }

        /// <summary>Every vertex of <paramref name="parts"/> where it is drawn now, a skinned one as posed.</summary>
        private static List<Vector3> PointsOf(List<Renderer> parts)
        {
            var points = new List<Vector3>();
            var baked = new Mesh();
            var vertices = new List<Vector3>();
            foreach (Renderer renderer in parts)
            {
                Matrix4x4 toWorld;
                if (renderer is SkinnedMeshRenderer skinned)
                {
                    skinned.BakeMesh(baked, true);
                    baked.GetVertices(vertices);
                    toWorld = Matrix4x4.TRS(renderer.transform.position, renderer.transform.rotation, Vector3.one);
                }
                else
                {
                    renderer.GetComponent<MeshFilter>().sharedMesh.GetVertices(vertices);
                    toWorld = renderer.transform.localToWorldMatrix;
                }
                foreach (Vector3 vertex in vertices) points.Add(toWorld.MultiplyPoint3x4(vertex));
            }
            Object.Destroy(baked);
            return points;
        }

        /// <summary><paramref name="picture"/> as tile <paramref name="index"/> of the sheet, on the bag's slot colour, read left to right from the top.</summary>
        private static void Tile(Texture2D sheet, Texture2D picture, int index, int rows)
        {
            int left = index % SheetColumns * ItemIcons.Size;
            int bottom = (rows - 1 - index / SheetColumns) * ItemIcons.Size;
            Color[] colours = picture.GetPixels();
            for (int p = 0; p < colours.Length; p++)
            {
                colours[p] = colours[p].a > 0.0f ? colours[p] : SheetBackdrop;
            }
            sheet.SetPixels(left, bottom, ItemIcons.Size, ItemIcons.Size, colours);
        }

        /// <summary>Takes away the pictures of items there are no longer: a Resources folder goes whole into every build.</summary>
        private static void RemoveStale(HashSet<string> baked)
        {
#if UNITY_EDITOR
            foreach (string file in Directory.GetFiles(OnDisk(IconFolder), "*.png"))
            {
                string id = Path.GetFileNameWithoutExtension(file);
                if (!baked.Contains(id))
                {
                    UnityEditor.AssetDatabase.DeleteAsset(IconFolder + "/" + id + ".png");
                }
            }
#endif
        }

        private static string OnDisk(string assetPath) => Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
    }
}
