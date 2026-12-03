using System.Collections;
using CityX.Character;
using CityX.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The first hobo of a session is dressed out of sight as the city loads (MobSpawner.WarmAHobo): the one who then comes near does not stall the
    /// game while his code runs and his clothes are fitted for the first time. Nothing of the warm one is left behind.
    /// </summary>
    public sealed class WarmHoboPlayTests
    {
        private GameObject _spawner;

        [TearDown]
        public void TearDown()
        {
            if (_spawner != null) Object.Destroy(_spawner);
        }

        [UnityTest]
        public IEnumerator AHoboIsDressedAsTheSpawnerStartsAndNoneIsLeftBehind()
        {
#if UNITY_EDITOR
            _spawner = new GameObject("Spawner");
            _spawner.SetActive(false);
            var spawner = _spawner.AddComponent<MobSpawner>();
            spawner.HoboPrefabs = new[] { UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Hobos/Hobo_1_Bottle.prefab") };
            spawner.Spawning = false;
            _spawner.SetActive(true);
            yield return null;
            yield return null;
            Assert.IsTrue(MobSpawner.HoboWarmed, "the spawner did not warm a hobo");
            Assert.IsNull(Object.FindFirstObjectByType<NpcPersona>(), "the warm hobo was left in the scene");
            Assert.IsNull(Object.FindFirstObjectByType<RandomOutfit>(), "the warm hobo's outfit was left in the scene");
#else
            yield break;
#endif
        }

        [Test]
        public void TheWarmHoboIsGivenTheSeedThatDressesHimTheMost()
        {
            var slots = new[]
            {
                new RandomOutfit.Slot { Key = "Top", Options = new[] { "", "a" } },
                new RandomOutfit.Slot { Key = "Legs", Options = new[] { "", "b" } },
                new RandomOutfit.Slot { Key = "Hands", Options = new[] { "", "c" } },
            };
            int seed = MobSpawner.MostDressedSeed(slots);
            Assert.AreEqual(3, RandomOutfit.Choose(slots, seed).Length, $"seed {seed} leaves something off");
        }
    }
}
