using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.Weapons;
using CityX.Wearables;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The twin rocket pack on the real body (docs/JETPACK_MODEL.md): its straps drawn on the shoulders, outside every top the game has (owner,
    /// 2026-11-30: "i also want them to fit over all the clothing tops and not clip into them"), the bracket's gate turned away from the back, and
    /// another player's copy wearing the straps too.
    /// </summary>
    public sealed class JetpackStrapsPlayTests
    {
        private const string ItemListPath = "Assets/CityX/Character/NetworkedPlayer.prefab";

        /// <summary>Frames for the straps to find the body (they look every half second) and the clothes to settle.</summary>
        private const int SettleFrames = 45;

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            foreach (Object made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
        }

        private static GameObject Asset(string path)
        {
#if UNITY_EDITOR
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(asset, $"{path} is missing -- rebuild the scene");
            return asset;
#else
            return null;
#endif
        }

        /// <summary>A body that dresses itself from the game's whole item list.</summary>
        private (GameObject body, Inventory inventory) Body()
        {
            Time.captureFramerate = 60;
            GameObject body = Object.Instantiate(Asset("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            _made.Add(body);
            body.GetComponent<PlayerInputReader>().enabled = false;
            var inventory = body.GetComponent<Inventory>();
            if (inventory == null) inventory = body.AddComponent<Inventory>();
            inventory.ItemPrefabs = Asset(ItemListPath).GetComponentInChildren<Inventory>(true).ItemPrefabs;
            inventory.Storage = new Inventory.StorageSlot[Inventory.StorageSlotCount];
            return (body, inventory);
        }

        private static IEnumerator Settle()
        {
            for (int f = 0; f < SettleFrames; f++) yield return null;
        }

        private static Vector3[] Baked(SkinnedMeshRenderer renderer, out Vector3[] facing)
        {
            var baked = new Mesh();
            renderer.BakeMesh(baked, true);
            Matrix4x4 toWorld = Matrix4x4.TRS(renderer.transform.position, renderer.transform.rotation, Vector3.one);
            Vector3[] points = baked.vertices;
            facing = baked.normals;
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = toWorld.MultiplyPoint3x4(points[i]);
                facing[i] = toWorld.MultiplyVector(facing[i]).normalized;
            }
            Object.Destroy(baked);
            return points;
        }

        [UnityTest]
        public IEnumerator WornItsStrapsAreDrawnOverTheShouldersAndTheGateFacesAway()
        {
            (GameObject body, Inventory inventory) = Body();
            yield return Settle();
            Assert.IsTrue(inventory.EquipItemId(ItemRegistry.Jetpack, body), "the jetpack could not be put on");
            yield return Settle();

            var straps = body.GetComponentInChildren<BackStraps>();
            Assert.IsNotNull(straps, "the jetpack has no straps");
            Assert.IsNotNull(straps.Look, "the straps are not drawn on the body");
            Vector3[] drawn = Baked(straps.Look, out _);
            float shoulders = body.transform.position.y + BodyRig.ShoulderY;
            int front = 0, overShoulder = 0;
            foreach (Vector3 p in drawn)
            {
                Vector3 local = body.transform.InverseTransformPoint(p);
                if (local.z > 0.15f) front++;
                if (p.y > shoulders && Mathf.Abs(local.z) < 0.1f) overShoulder++;
            }
            Assert.Greater(front, 0, "the straps do not come down the chest");
            Assert.Greater(overShoulder, 0, "the straps do not go over the shoulders");

            // The bracket between the tanks (the middle of the silver shell) lies further back than the tanks: the gate faces away from the wearer.
            Transform shell = straps.Pack.Find("Shell");
            Vector3[] shellPoints = shell.GetComponent<MeshFilter>().sharedMesh.vertices;
            float bracketBack = 0.0f, tanksBack = 0.0f;
            int bracket = 0, tanks = 0;
            foreach (Vector3 v in shellPoints)
            {
                float behind = -body.transform.InverseTransformPoint(shell.TransformPoint(v)).z;
                if (Mathf.Abs(v.x) < 0.05f) { bracketBack += behind; bracket++; }
                else if (Mathf.Abs(v.x) > 0.12f) { tanksBack += behind; tanks++; }
            }
            Assert.Greater(bracket, 0, "no bracket found between the tanks");
            Assert.Greater(bracketBack / bracket, tanksBack / tanks, "the bracket's gate faces the wearer's back");
        }

        /// <summary>
        /// Every top the game has, worn under the jetpack (put on before it, as a player dresses, and changed while it is worn): nothing of the top
        /// comes out through the straps, and the pack's front stays clear of it.
        /// </summary>
        [UnityTest]
        public IEnumerator OverEveryTopNothingComesThroughTheStraps()
        {
            (GameObject body, Inventory inventory) = Body();
            yield return Settle();
            Assert.IsTrue(inventory.EquipItemId(ItemRegistry.Jetpack, body), "the jetpack could not be put on");
            yield return Settle();
            var straps = body.GetComponentInChildren<BackStraps>();

            var tops = new List<string>();
            foreach (Inventory.ItemPrefabEntry entry in inventory.ItemPrefabs)
            {
                if (entry.Prefab != null && ItemRegistry.TryGet(entry.ItemId, out ItemDefinition item) && item.EquipSlot == EquipSlots.Torso) tops.Add(entry.ItemId);
            }
            Assert.Greater(tops.Count, 3, "setup: the game has hardly any tops");

            Animator animator = body.GetComponentInChildren<Animator>();
            var failures = new List<string>();
            foreach (string top in tops)
            {
                Assert.IsTrue(inventory.EquipItemId(top, body), $"setup: {top} could not be put on");
                yield return Settle();
                SkinnedMeshRenderer worn = WornClothes(body);
                Vector3[] cloth = Baked(worn, out _);
                int[] triangles = worn.sharedMesh.triangles;
                bool[] under = UnderStraps(worn, animator, body.transform, cloth);
                var faces = BodyPoints.TrianglesIn(cloth, triangles, under, new Bounds(body.transform.position + Vector3.up * 1.6f, Vector3.one * 2.0f));
                Vector3[] drawn = Baked(straps.Look, out Vector3[] drawnFacing);
                Vector3[] skin = Baked(TransformSearch.FindDeep(body.transform, BodySurface.SkinName).GetComponent<SkinnedMeshRenderer>(), out _);
                int through = 0;
                string where = "";
                // Each strap's inside face (the first of its four: BackStrapShape.AddFaces), looked out of: cloth just over it is cloth it went under.
                int perStrap = 4 * 2 * BackStrapShape.Points;
                for (int s = 0; s * perStrap < drawn.Length; s++)
                {
                    for (int v = s * perStrap; v < s * perStrap + 2 * BackStrapShape.Points; v++)
                    {
                        Vector3 p = drawn[v], outward = -drawnFacing[v];
                        foreach (int t in faces)
                        {
                            if (!BodyPoints.RayCrosses(p, outward, cloth[triangles[t]], cloth[triangles[t + 1]], cloth[triangles[t + 2]], out float d)) continue;
                            // Cloth within the strap's own thickness is hidden in it; it shows only where it comes out through the strap's top. Cloth
                            // standing further off the body than CoverHeight (a loose drape, an open coat's front) hangs over the strap.
                            if (d <= BackStrapShape.Thickness || d > Covering || OffTheBody(p + outward * d, skin) > BackStrapShape.CoverHeight) continue;
                            through++;
                            if (where.Length < 160) where += $"{(v - s * perStrap) / 2}:{d * 100.0f:F1} ";
                            break;
                        }
                    }
                }
                if (through > 0) failures.Add($"{top}: {through} points of the straps under it (strap point:cm {where})");
                inventory.UnequipToSlot(EquipSlots.Torso, body);
                yield return null;
            }
            Assert.IsEmpty(failures, string.Join("; ", failures));
        }

        /// <summary>The renderer drawing the body's combined clothes (not the first one under the body: the straps' own is there too).</summary>
        private static SkinnedMeshRenderer WornClothes(GameObject body)
        {
            var combiner = body.GetComponent<SkinnedGarmentCombiner>();
            foreach (SkinnedMeshRenderer renderer in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (renderer.sharedMesh != null && renderer.sharedMesh == combiner.CombinedMesh) return renderer;
            }
            Assert.Fail("setup: the body draws no combined clothes");
            return null;
        }

        /// <summary>Cloth this close over a strap's inside is cloth the strap went under (a coat's surface), metres.</summary>
        private const float Covering = 0.03f;

        /// <summary>
        /// The worn cloth the straps lie on, as BackStraps decides it: not what moves with the neck, the head or a garment's own helper bones (a collar
        /// or a hood lies over them), nor an arm's below the shoulder (a sleeve).
        /// </summary>
        private static bool[] UnderStraps(SkinnedMeshRenderer worn, Animator animator, Transform body, Vector3[] baked)
        {
            Transform neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            Transform left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            var human = new HashSet<Transform>();
            foreach (HumanBodyBones bone in SkinnedGarment.Bones) human.Add(animator.GetBoneTransform(bone));
            Transform[] bones = worn.bones;
            BoneWeight[] weights = worn.sharedMesh.boneWeights;
            var used = new bool[weights.Length];
            for (int i = 0; i < weights.Length; i++)
            {
                float over = 0.0f, arm = 0.0f;
                void Add(int b, float w)
                {
                    Transform bone = b < bones.Length ? bones[b] : null;
                    if (bone == null || !human.Contains(bone) || bone.IsChildOf(neck)) over += w;
                    else if (bone.IsChildOf(left) || bone.IsChildOf(right)) arm += w;
                }
                Add(weights[i].boneIndex0, weights[i].weight0);
                Add(weights[i].boneIndex1, weights[i].weight1);
                Add(weights[i].boneIndex2, weights[i].weight2);
                Add(weights[i].boneIndex3, weights[i].weight3);
                float height = body.InverseTransformPoint(baked[i]).y;
                used[i] = over < 0.5f && (arm < 0.5f || height >= BackStrapShape.ShoulderCap);
            }
            return used;
        }

        private static float OffTheBody(Vector3 p, Vector3[] skin)
        {
            float best = float.MaxValue;
            foreach (Vector3 s in skin) best = Mathf.Min(best, (s - p).sqrMagnitude);
            return Mathf.Sqrt(best);
        }

        [UnityTest]
        public IEnumerator AnotherPlayersCopyWearsTheStraps()
        {
            LogAssert.ignoreFailingMessages = true;   // a networked body made outside a session says so
            Time.captureFramerate = 60;
            GameObject copy = Object.Instantiate(Asset(ItemListPath), Vector3.zero, Quaternion.identity);
            _made.Add(copy);
            yield return null;
            copy.GetComponent<NetworkedEquipmentSync>().Show(new[] { ItemRegistry.Jetpack });
            yield return Settle();
            var straps = copy.GetComponentInChildren<BackStraps>();
            Assert.IsNotNull(straps, "the copy's jetpack has no straps");
            Assert.IsTrue(straps.enabled, "the copy's straps were switched off with its other scripts");
            Assert.IsNotNull(straps.Look, "the copy's straps are not drawn on it");
        }
    }
}
