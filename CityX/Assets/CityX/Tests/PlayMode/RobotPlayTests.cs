using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.Weapons;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// What a robot is good and bad at (docs/SPECIES.md; the owner's, 2026-12-14), on the real body, each beside a human: poison and fire do not
    /// take hold of it, water and electricity hurt it more, and it is healed by oil and not by soda.
    /// </summary>
    public sealed class RobotPlayTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();
        private string _said;

        [SetUp]
        public void SetUp()
        {
            _said = null;
            Homes.Said += Heard;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(100.0f, 1.0f, 100.0f);
            _made.Add(ground);
        }

        [TearDown]
        public void TearDown()
        {
            Homes.Said -= Heard;
            FireScene.Clear();
            if (FireScene.Instance != null) Object.Destroy(FireScene.Instance.gameObject);
            foreach (GameObject go in _made)
            {
                if (go != null) Object.Destroy(go);
            }
            _made.Clear();
            foreach (DroppedCan dropped in Object.FindObjectsByType<DroppedCan>(FindObjectsSortMode.None)) Object.Destroy(dropped.gameObject);
        }

        private void Heard(string text) => _said = text;

#if UNITY_EDITOR
        private static GameObject Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);

        private PlayerVitals Body(string species, Vector3 at)
        {
            GameObject body = Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), at, Quaternion.identity);
            _made.Add(body);
            body.GetComponent<PlayerInputReader>().enabled = false;
            SpeciesBody.Wear(body, species);
            return body.GetComponent<PlayerVitals>();
        }

        private static float Struck(PlayerVitals body, BlowElement element)
        {
            float before = body.Health;
            using (DamageContext.MadeOf(element))
            {
                DamageContext.Strike(body, 10.0f, body.transform.position + Vector3.forward, 0.0f, DamageKind.Magic, 0.0f);
            }
            return before - body.Health;
        }

        [UnityTest]
        public IEnumerator WaterAndElectricityHurtARobotMoreAndNothingElseDoes()
        {
            PlayerVitals robot = Body(Species.Robot, Vector3.zero), human = Body(Species.Human, Vector3.right * 4.0f);
            yield return null;
            foreach (BlowElement element in new[] { BlowElement.None, BlowElement.Water, BlowElement.Electricity })
            {
                float more = element == BlowElement.None ? 1.0f : SpeciesTraits.RobotElementTimes;
                Assert.AreEqual(10.0f, Struck(human, element), 0.01f, $"{element} on a human");
                Assert.AreEqual(10.0f * more, Struck(robot, element), 0.01f, $"{element} on a robot");
            }
        }

        [UnityTest]
        public IEnumerator PoisonDoesNotTakeHoldOfARobot()
        {
            PlayerVitals robot = Body(Species.Robot, Vector3.zero), human = Body(Species.Human, Vector3.right * 4.0f);
            yield return null;
            Assert.IsNotNull(PoisonEffect.Apply(human.gameObject, 3.0f, 10.0f));
            Assert.IsNull(PoisonEffect.Apply(robot.gameObject, 3.0f, 10.0f));
            Assert.IsNull(robot.GetComponent<PoisonEffect>());
        }

        [UnityTest]
        public IEnumerator ARobotNeitherCatchesFireNorBurnsStandingInIt()
        {
            PlayerVitals robot = Body(Species.Robot, Vector3.zero), human = Body(Species.Human, Vector3.right * 8.0f);
            yield return null;
            FireScene.SetAlight(robot, null, 3.0f);
            Assert.IsFalse(FireScene.IsBurning(robot), "a burning blow set a robot alight");
            foreach (PlayerVitals body in new[] { robot, human })
            {
                FireScene.Pour(body.transform.position, 1.0f);
                Assert.Greater(FireScene.Ignite(body.transform.position, 0.3f, true, null), 0, "the puddle did not light");
            }
            float whole = robot.Health;
            for (int i = 0; i < 90; i++) yield return null;
            Assert.IsTrue(FireScene.IsBurning(human), "the human in the fire does not burn, so this proves nothing");
            Assert.Less(human.Health, whole);
            Assert.IsFalse(FireScene.IsBurning(robot), "the robot caught fire standing in it");
            Assert.AreEqual(whole, robot.Health, 0.001f, "the fire hurt the robot");
        }

        [UnityTest]
        public IEnumerator OilHealsARobotAndNobodyElseAndSodaDoesNothingForIt()
        {
            foreach ((string species, string drink, bool heals) in new[]
            {
                (Species.Robot, "oil_can", true), (Species.Robot, "phizz_can", false), (Species.Human, "oil_can", false),
            })
            {
                _said = null;
                PlayerVitals body = Body(species, Vector3.zero);
                if (body.GetComponent<Drinker>() == null) body.gameObject.AddComponent<Drinker>();
                var can = Object.Instantiate(Load($"Assets/CityX/Weapons/Cans/{drink}.prefab")).GetComponent<HeldDrink>();
                _made.Add(can.gameObject);
                can.OnEquip(body.gameObject, ItemInstanceData.None);
                yield return null;
                Assert.IsTrue(can.Drink(), $"a {species} cannot drink {drink}");
                var drinker = body.GetComponent<Drinker>();
                for (int i = 0; i < 400 && drinker.Elapsed < Drinker.HealFromSeconds + 0.1f; i++) yield return null;
                Assert.AreEqual(heals ? PhizzCan.Heal : 0.0f, body.HealingToCome, 0.01f, $"{drink} on a {species}");
                Assert.AreEqual(heals, _said == null, $"{drink} on a {species}: told '{_said}'");
                Object.Destroy(body.gameObject);
                yield return null;
            }
        }
#endif
    }
}
