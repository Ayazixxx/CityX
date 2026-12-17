using System.Collections;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// THE SELF-OVERLAP REGRESSION. Bind() puts the interact trigger
    /// SphereCollider on the same GameObject the CharacterController
    /// RequireComponent demands, and with no Rigidbody grouping the two,
    /// Unity treats them as separate bodies that collide with each other --
    /// confirmed live via CityX-NPC-DIAG log output showing OnTriggerEnter
    /// firing with `other` equal to the NPC itself, at distance 0.00,
    /// forever (self-distance can never exceed InteractRange, so the
    /// stale-reference self-heal in HandleInteractInput never kicks in
    /// either). Only this machine's player is noticed. Needs
    /// PlayMode, not EditMode -- OnTriggerEnter/Exit do not fire without a
    /// real physics step (see OldGuyTests's own note on the same split).
    /// </summary>
    public sealed class UniqueNpcPlayTests
    {
        private GameObject _npcObject;
        private GameObject _ground;
        private UniqueNpc _npc;

        [SetUp]
        public void SetUp()
        {
            _ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _ground.transform.position = new Vector3(0.0f, -1.5f, 0.0f);
            _ground.transform.localScale = new Vector3(200.0f, 1.0f, 200.0f);
            _npcObject = new GameObject("Npc", typeof(CharacterController));
            _npc = _npcObject.AddComponent<UniqueNpc>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_npcObject);
            Object.DestroyImmediate(_ground);
        }

        [UnityTest]
        public IEnumerator AloneInTheSceneNeverTreatsItselfAsANearbyPlayer()
        {
            for (int step = 0; step < 10; step++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.IsFalse(_npc.HasNearbyPlayer,
                "an NPC's own CharacterController overlaps its own interact trigger every single time -- " +
                "OnTriggerEnter has to exclude it by identity, not just null-check for *a* CharacterController");
        }

        [UnityTest]
        public IEnumerator ARealPlayerWalkingUpAndAwayIsTrackedCorrectly()
        {
            GameObject player = PlayerAt(new Vector3(0.0f, 0.0f, -6.0f));
            CharacterController controller = player.GetComponent<CharacterController>();

            Vector3 towardNpc = (_npcObject.transform.position - player.transform.position).normalized;
            for (int step = 0; step < 400 && !_npc.HasNearbyPlayer; step++)
            {
                controller.Move(towardNpc * (4.0f * Time.fixedDeltaTime));
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(_npc.HasNearbyPlayer,
                "walking a real CharacterController into the real trigger should still register a real player");

            for (int step = 0; step < 400 && _npc.HasNearbyPlayer; step++)
            {
                controller.Move(-towardNpc * (4.0f * Time.fixedDeltaTime));
                yield return new WaitForFixedUpdate();
            }
            Assert.IsFalse(_npc.HasNearbyPlayer, "walking back out of range should clear it, same as before this fix");

            Object.DestroyImmediate(player);
        }

        /// <summary>Another player's copy (its input reader is off) is no one to talk to, and its going is not this player's going.</summary>
        [UnityTest]
        public IEnumerator AnotherPlayersCopyIsNeitherTalkedToNorTakenForThisPlayer()
        {
            GameObject copy = PlayerAt(new Vector3(0.0f, 0.0f, -1.0f));
            copy.GetComponent<PlayerInputReader>().enabled = false;
            GameObject player = PlayerAt(new Vector3(0.0f, 0.0f, 40.0f));
            for (int step = 0; step < 5; step++) yield return new WaitForFixedUpdate();
            Assert.IsFalse(_npc.HasNearbyPlayer, "E would start his talk here for a friend standing by him there");

            Put(player, new Vector3(0.0f, 0.0f, 1.5f));
            for (int step = 0; step < 5; step++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(_npc.HasNearbyPlayer, "this machine's own player by him is not noticed");
            copy.GetComponent<CharacterController>().Move(Vector3.back * 40.0f);
            for (int step = 0; step < 5; step++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(_npc.HasNearbyPlayer, "the friend walked off, and this player with him");

            Object.DestroyImmediate(copy);
            Object.DestroyImmediate(player);
        }

        private static GameObject PlayerAt(Vector3 at)
        {
            var player = new GameObject("Player", typeof(CharacterController), typeof(PlayerVitals), typeof(PlayerInputReader));
            Put(player, at);
            return player;
        }

        private static void Put(GameObject player, Vector3 at)
        {
            player.GetComponent<CharacterController>().enabled = false;
            player.transform.position = at;
            player.GetComponent<CharacterController>().enabled = true;
        }
    }
}
