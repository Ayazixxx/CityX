using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Wearables;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Hobos dressed alike draw the same clothes (GarmentSets, OutfitChange; docs/PERFORMANCE.md, 2026-12-03): the second costs no new mesh, and the first
    /// going takes nothing off him.
    /// </summary>
    public sealed class SharedClothesPlayTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
        }

        private GameObject Hobo(string name, Vector3 at, int persona)
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Character/Hobos/{name}.prefab");
            Assert.IsNotNull(prefab, $"{name}.prefab is missing -- rebuild the scene");
            GameObject hobo = Object.Instantiate(prefab, at, Quaternion.identity);
            _made.Add(hobo);
            hobo.GetComponent<NpcPersona>().Settle(persona);
            return hobo;
#else
            return null;
#endif
        }

        [UnityTest]
        public IEnumerator TwoDressedAlikeShareTheMeshOfTheirClothesAndKeepItWhenOneGoes()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(60.0f, 1.0f, 60.0f);
            _made.Add(ground);
            GameObject one = Hobo("Hobo_1_Pole", new Vector3(-3.0f, 0.05f, 0.0f), 7), other = Hobo("Hobo_1_Chain", new Vector3(3.0f, 0.05f, 0.0f), 7);
            var clothes = other.GetComponent<SkinnedGarmentCombiner>();
            Mesh drawn = clothes.CombinedMesh;
            Assert.IsNotNull(drawn, "he has no clothes on the moment he is settled");
            CollectionAssert.AreEqual(one.GetComponent<RandomOutfit>().Worn, other.GetComponent<RandomOutfit>().Worn, "setup: they are not dressed alike");
            Assert.AreSame(one.GetComponent<SkinnedGarmentCombiner>().CombinedMesh, drawn);
            int materials = clothes.CombinedMaterials.Length;
            Assert.AreEqual(materials, drawn.subMeshCount, "a piece of his clothes has no material of its own");

            Object.Destroy(one);
            yield return null;
            yield return null;
            Assert.IsTrue(drawn != null && clothes.CombinedMesh == drawn, "the other's clothes went with him");
        }
    }
}
