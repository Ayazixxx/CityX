using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.UI;
using CityX.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A street door says what E does: the real player beside one, looking at it, has "Door / [E] Open" under the crosshair, a tap of E
    /// opens it and the prompt offers to close it; looking away nothing is named and E is not the door's. Until 2026-12-12 street and
    /// balcony doors answered E with no prompt, by a press read off the key itself (and so while typing in the chat too).
    /// </summary>
    public sealed class DoorPromptPlayTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private readonly List<GameObject> _made = new List<GameObject>();

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            DroppedItems.Shared.Clear();
        }

        public override void TearDown()
        {
            foreach (GameObject go in _made)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            _made.Clear();
            base.TearDown();
        }

        private IEnumerator TapE()
        {
            Press(_keyboard.eKey);
            yield return null;
            yield return null;
            Release(_keyboard.eKey);
            for (int i = 0; i < 4; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator AStreetDoorLookedAtNamesItselfAndATapOfEOpensAndShutsIt()
        {
#if UNITY_EDITOR
            // Well away from the middle of the ground, where other tests leave things lying.
            var origin = new Vector3(80.0f, 0.0f, 80.0f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(ground);
            ground.transform.position = origin + new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(30.0f, 1.0f, 30.0f);
            var doorObject = new GameObject("Door");
            _made.Add(doorObject);
            var door = doorObject.AddComponent<BuildingDoor>();
            door.Hang(new BuildingDoor.Panel(origin, 1.4f, 3.2f, Vector3.forward), null, null, false);

            var player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                origin + new Vector3(0.7f, 0.05f, 1.8f), Quaternion.Euler(0.0f, 180.0f, 0.0f));
            _made.Add(player);
            var eye = new GameObject("Eye");
            _made.Add(eye);
            eye.transform.position = player.transform.position + Vector3.up * 2.2f;
            eye.transform.rotation = Quaternion.LookRotation(door.Centre - eye.transform.position, Vector3.up);
            player.GetComponent<PlayerInputReader>().YawSource = eye.transform;
            var prompt = new GameObject("ItemPrompt").AddComponent<ItemPromptView>();
            _made.Add(prompt.gameObject);
            ItemInspector inspector = player.GetComponent<ItemInspector>();
            for (int i = 0; i < 20; i++) yield return null;

            Assert.AreSame(door, inspector.HoveredTarget, "the door is not what the player is looking at");
            Assert.IsTrue(prompt.Showing, "no prompt for the door");
            Assert.AreEqual(BuildingDoor.Name, prompt.NameText);
            Assert.AreEqual(BuildingDoor.OpenKeys, prompt.KeysText);

            yield return TapE();
            Assert.IsTrue(door.IsOpen, "a tap of E on the door named did not open it");
            for (int i = 0; i < 4; i++) yield return null;
            Assert.AreEqual(BuildingDoor.ShutKeys, prompt.KeysText, "an open door still offers to open");

            // Looking away from it: nothing named, and E leaves the door as it is.
            eye.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.IsNull(inspector.HoveredTarget, "a door behind the player is still named");
            Assert.IsFalse(prompt.Showing, "the prompt stays up with the door behind the player");
            yield return TapE();
            Assert.IsTrue(door.IsOpen, "E moved a door the player was not looking at");

            eye.transform.rotation = Quaternion.LookRotation(door.Centre - eye.transform.position, Vector3.up);
            for (int i = 0; i < 4; i++) yield return null;
            yield return TapE();
            Assert.IsFalse(door.IsOpen, "a tap of E on the open door named did not shut it");
#else
            Assert.Ignore("the player prefab can only be loaded by path inside the editor");
            yield break;
#endif
        }
    }
}
