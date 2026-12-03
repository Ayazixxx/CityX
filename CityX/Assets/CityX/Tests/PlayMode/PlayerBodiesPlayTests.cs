using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The players an enemy can go for, kept in a list they join and leave rather than looked for in the whole scene (PlayerBodies; docs/PERFORMANCE.md,
    /// 2026-12-03): found as soon as they are there, not while switched off, and not once gone.
    /// </summary>
    public sealed class PlayerBodiesPlayTests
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

        [UnityTest]
        public IEnumerator APlayerIsFoundFromWhenHeIsThereTillHeIsGone()
        {
#if UNITY_EDITOR
            Vector3 far = new Vector3(5000.0f, 0.0f, 5000.0f);   // away from anything another test left
            Assert.IsNull(PlayerBodies.NearestAlive(far, 50.0f));
            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                far + Vector3.forward * 10.0f, Quaternion.identity);
            _made.Add(player);
            var vitals = player.GetComponent<PlayerVitals>();
            Assert.AreSame(vitals, PlayerBodies.NearestAlive(far, 50.0f), "a player just made is not found");
            Assert.IsTrue(PlayerBodies.AnyWithin(far, 11.0f));
            Assert.IsFalse(PlayerBodies.AnyWithin(far, 9.0f));
            Assert.IsFalse(PlayerBodies.AnyWithin(far, 11.0f, copiesOnly: true), "this machine's own player is taken for another's");

            var reader = player.GetComponent<PlayerInputReader>();
            reader.enabled = false;
            Assert.IsNull(PlayerBodies.NearestAlive(far, 50.0f), "a body nobody plays, with no session, is taken for a player");
            reader.enabled = true;
            player.SetActive(false);
            Assert.IsNull(PlayerBodies.NearestAlive(far, 50.0f), "a player put away is found");
            player.SetActive(true);
            Assert.AreSame(vitals, PlayerBodies.NearestAlive(far, 50.0f), "back again, he is not found");

            Object.Destroy(player);
            yield return null;
            Assert.IsNull(PlayerBodies.NearestAlive(far, 50.0f));
            Assert.IsFalse(PlayerBodies.AnyWithin(far, 50.0f));
#else
            yield break;
#endif
        }
    }
}
