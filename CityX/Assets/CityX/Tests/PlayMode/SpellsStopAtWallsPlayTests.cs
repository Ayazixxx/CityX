using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Spells stop at walls: a staff whose head reaches through the wall its bearer stands at shoots from the bearer's side of it, and a charged
    /// fireball's burst burns nobody on the far side of what it landed on.
    /// </summary>
    public sealed class SpellsStopAtWallsPlayTests
    {
        private const float Step = 1.0f / 60.0f;

        /// <summary>The staff's head, held out this far ahead of the chest.</summary>
        private static readonly Vector3 Head = new Vector3(0.0f, 1.7f, 1.2f);

        private readonly List<GameObject> _made = new List<GameObject>();

        private sealed class Target : MonoBehaviour, IDamageable
        {
            public float Taken;

            public bool IsAlive => true;

            public HitResponse ApplyHit(float amount, Vector3 fromPosition, float hitstunSeconds)
            {
                Taken += amount;
                return HitResponse.Landed;
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made)
            {
                if (go != null) Object.Destroy(go);
            }
            _made.Clear();
            foreach (ArcaneOrbProjectile ball in Object.FindObjectsByType<ArcaneOrbProjectile>(FindObjectsSortMode.None)) Object.Destroy(ball.gameObject);
            foreach (MagicSpeck speck in Object.FindObjectsByType<MagicSpeck>(FindObjectsSortMode.None)) Object.Destroy(speck.gameObject);
        }

        private GameObject Wall(Vector3 centre, Vector3 size)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = centre;
            wall.transform.localScale = size;
            _made.Add(wall);
            Physics.SyncTransforms();
            return wall;
        }

        private Target TargetAt(Vector3 at)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.transform.position = at;
            _made.Add(go);
            Physics.SyncTransforms();
            return go.AddComponent<Target>();
        }

        /// <summary>A body that is only a place to stand, with a staff's head before it.</summary>
        private (GameObject bearer, Transform tip) Bearer()
        {
            var bearer = new GameObject("Bearer");
            _made.Add(bearer);
            var tip = new GameObject("Tip").transform;
            tip.SetParent(bearer.transform, false);
            tip.localPosition = Head;
            return (bearer, tip);
        }

        [Test]
        public void AShotStartsOnTheBearersSideOfAWallAndAtTheStaffsHeadInTheOpenOrPastACorner()
        {
            (GameObject bearer, Transform tip) = Bearer();
            Assert.AreEqual(Head, StaffItem.ShotFrom(bearer.transform, tip), "in the open it does not leave the staff's head");
            GameObject corner = Wall(new Vector3(1.1f, 2.0f, 0.8f), new Vector3(2.0f, 4.0f, 0.2f));
            Assert.AreEqual(Head, StaffItem.ShotFrom(bearer.transform, tip), "leaning past a corner it does not leave the staff's head");
            Object.DestroyImmediate(corner);
            Wall(new Vector3(0.0f, 2.0f, 0.8f), new Vector3(4.0f, 4.0f, 0.2f));
            Vector3 from = StaffItem.ShotFrom(bearer.transform, tip);
            Assert.That(from.z, Is.InRange(0.3f, 0.69f), "the shot starts in the wall, behind it, or inside its bearer");
        }

        [UnityTest]
        public IEnumerator EveryStaffAtAWallShootsFromThisSideOfIt()
        {
#if UNITY_EDITOR
            (GameObject bearer, Transform tip) = Bearer();
            Wall(new Vector3(0.0f, 2.0f, 0.8f), new Vector3(8.0f, 4.0f, 0.2f));
            Target behind = TargetAt(new Vector3(0.0f, 1.7f, 2.5f));
            var fire = bearer.AddComponent<FireballCaster>();
            fire.FireballPrefab = Load("FireballProjectile");
            var ice = bearer.AddComponent<IceShardCaster>();
            ice.ShardPrefab = Load("IceShard");
            var speck = bearer.AddComponent<MagicSpeckCaster>();
            var casters = new (IStaffCaster staff, IReplicatedAbility ability)[]
            {
                Both(fire), Both(ice), Both(bearer.AddComponent<ArcaneOrbCaster>()),
                Both(bearer.AddComponent<ArcaneBeamCaster>()), Both(bearer.AddComponent<WaterJetCaster>()), (speck.Staff, speck),
            };
            Vector3 eye = Head + Vector3.back * 5.0f;
            foreach ((IStaffCaster staff, IReplicatedAbility ability) in casters)
            {
                int shots = 0;
                ability.Fired += evt =>
                {
                    if (evt.Direction == Vector3.zero)
                    {
                        return;   // a charge starting, a stream stopping: no shot
                    }
                    shots++;
                    Assert.Less(evt.Origin.z, 0.7f, $"{ability.AbilityId}: the shot started past the wall's near face");
                };
                for (int i = 0; i < 60; i++)
                {
                    staff.TickStaff(i < 3, tip, eye, Vector3.forward, Step);
                    yield return null;
                }
                Assert.Greater(shots, 0, $"setup: {ability.AbilityId} shot nothing");
            }
            Assert.AreEqual(0.0f, behind.Taken, "somebody behind the wall was hurt");
#else
            yield break;
#endif
        }

        private static (IStaffCaster, IReplicatedAbility) Both<T>(T caster) where T : IStaffCaster, IReplicatedAbility => (caster, caster);

#if UNITY_EDITOR
        private static GameObject Load(string prefab) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Weapons/{prefab}.prefab");
#endif

        [UnityTest]
        public IEnumerator AChargedFireballsBurstStaysOnItsSideOfTheWall()
        {
#if UNITY_EDITOR
            Wall(new Vector3(0.0f, 2.0f, 8.0f), new Vector3(12.0f, 4.0f, 0.3f));
            Target open = TargetAt(new Vector3(2.0f, 1.0f, 7.0f));
            Target behind = TargetAt(new Vector3(0.0f, 1.0f, 9.2f));
            FireballProjectile ball = FireballProjectile.Spawn(Load("FireballProjectile"), new Vector3(0.0f, 1.0f, 0.0f), Vector3.forward * FireballCaster.FireballSpeed, 0, null,
                size: FireballCaster.StaffMostSize, blastRadius: FireballCaster.StaffMostBlastRadius);
            for (float t = 0.0f; t < 2.0f && ball != null; t += Time.deltaTime)
            {
                yield return null;
            }
            Assert.IsTrue(ball == null, "setup: it never landed");
            Assert.Greater(open.Taken, 0.0f, "setup: the burst burned nobody");
            Assert.AreEqual(0.0f, behind.Taken, "the burst went through the wall it landed on");
#else
            yield break;
#endif
        }
    }
}
