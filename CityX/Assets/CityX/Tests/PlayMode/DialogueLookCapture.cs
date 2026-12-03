using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.UI;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the conversation's look (owner, 2026-12-01, DialogueFrame): a hobo's talk sliding in (the box from the right, him rising)
    /// and settled with the second answer chosen, by day and by night; Old Guy's offer with its two answers. Written to
    /// Logs/CityShots/dialogue-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class DialogueLookCapture
    {
        private static GameObject Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);

        [UnityTest]
        public IEnumerator RenderTheConversations()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var made = new List<Object>();
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
            made.Add(ground);
            for (int i = 0; i < 6; i++)
            {
                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.transform.position = new Vector3(-12.0f + i * 5.0f, 6.0f, 14.0f + (i % 2) * 3.0f);
                block.transform.localScale = new Vector3(4.0f, 12.0f + i % 3 * 4.0f, 4.0f);
                made.Add(block);
            }
            Light sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(35.0f, 200.0f, 0.0f);
            made.Add(sun.gameObject);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 50.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            made.Add(camera.gameObject);
            string folder = BuildingShapeCapture.ShotsFolder;

            GameObject npcBody = Object.Instantiate(Load("Assets/CityX/Character/Hobos/Hobo_3_Bottle.prefab"), new Vector3(0.0f, 0.05f, 3.0f),
                Quaternion.LookRotation(Vector3.back));
            npcBody.GetComponent<NpcPersona>().Settle(77);
            npcBody.GetComponent<SwordsmanBrain>().enabled = false;
            made.Add(npcBody);
            GameObject player = Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            player.GetComponent<PlayerInputReader>().enabled = false;
            made.Add(player);
            if (player.GetComponent<Inventory>() == null) player.AddComponent<Inventory>();
            NpcTalker talker = player.GetComponent<NpcTalker>() ?? player.AddComponent<NpcTalker>();
            var talkView = new GameObject("TalkWindow").AddComponent<TalkWindowView>();
            made.Add(talkView.gameObject);
            for (int i = 0; i < 20; i++) yield return null;
            OntoCamera(camera);

            Vector3 eye = new Vector3(0.9f, 3.3f, -4.5f), at = new Vector3(0.0f, 1.8f, 3.0f);
            talker.Talk(npcBody.GetComponent<NpcTalk>());
            for (int i = 0; i < 3; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "dialogue-hobo-sliding", eye, at);
            for (int i = 0; i < 6; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "dialogue-hobo-sliding2", eye, at);
            for (int i = 0; i < 40; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "dialogue-hobo", eye, at);
            talker.MoveChoice(1);
            talker.AskAboutHim();
            for (int i = 0; i < 3; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "dialogue-hobo-story", eye, at);
            camera.backgroundColor = new Color(0.01f, 0.015f, 0.06f);
            sun.intensity = 0.05f;
            BuildingShapeCapture.Shoot(camera, folder, "dialogue-hobo-night", eye, at);
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            sun.intensity = 1.3f;
            talker.Close();
            for (int i = 0; i < 60; i++) yield return null;

            GameObject oldGuyBody = Object.Instantiate(Load("Assets/CityX/Character/OldGuy.prefab"), new Vector3(3.0f, 0.05f, 3.0f),
                Quaternion.LookRotation(Vector3.back));
            made.Add(oldGuyBody);
            for (int i = 0; i < 5; i++) yield return null;
            var oldGuy = oldGuyBody.GetComponent<UniqueNpc>();
            oldGuy.Talk();
            yield return null;
            OntoCamera(camera);
            DialogueBox box = oldGuyBody.GetComponentInChildren<DialogueBox>();
            for (int i = 0; i < 40; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "dialogue-oldguy-line", eye, at);
            box.Advance();
            box.MoveSelection(1);
            for (int i = 0; i < 40; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "dialogue-oldguy-offer", eye, at);

            foreach (Object each in made)
            {
                if (each != null) Object.Destroy(each);
            }
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            yield break;
#endif
        }

        /// <summary>
        /// A hobo's weapon and clothes in the trade window, marked as what he uses them for, and him before and after he is given a sledgehammer, other
        /// trousers and a cap for his coat. Written to Logs/CityShots/trade-*.png.
        /// </summary>
        [UnityTest]
        public IEnumerator RenderATradeOfHisThings()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var made = new List<Object>();
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
            made.Add(ground);
            Light sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(35.0f, 20.0f, 0.0f);
            made.Add(sun.gameObject);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 50.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            made.Add(camera.gameObject);
            string folder = BuildingShapeCapture.ShotsFolder;
            GameObject npcBody = Object.Instantiate(Load("Assets/CityX/Character/Hobos/Hobo_2_Machete.prefab"), new Vector3(0.0f, 0.05f, 3.0f),
                Quaternion.LookRotation(Vector3.back));
            npcBody.GetComponent<SwordsmanBrain>().CalmArmedShare = 1.0f;
            npcBody.GetComponent<NpcPersona>().Settle(77);
            made.Add(npcBody);
            GameObject player = Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            player.GetComponent<PlayerInputReader>().enabled = false;
            made.Add(player);
            Inventory bag = player.GetComponent<Inventory>() ?? player.AddComponent<Inventory>();
            bag.ItemPrefabs = Load("Assets/CityX/Character/NetworkedPlayer.prefab").GetComponent<Inventory>().ItemPrefabs;
            string[] given = { Items.ItemRegistry.Sledgehammer, Items.ItemRegistry.Khakis, Items.ItemRegistry.BlackJeans, Items.ItemRegistry.KnightHelmet };
            foreach (string id in given) bag.AddItem(id, 1);
            NpcTalker talker = player.GetComponent<NpcTalker>() ?? player.AddComponent<NpcTalker>();
            var view = new GameObject("TradeWindow").AddComponent<TradeWindowView>();
            made.Add(view.gameObject);
            for (int i = 0; i < 20; i++) yield return null;

            var talk = npcBody.GetComponent<NpcTalk>();
            talker.Talk(talk);
            talker.StartTrade();
            for (int i = 0; i < 90; i++) yield return null;   // (he turns to the player)
            foreach (Canvas canvas in view.GetComponentsInChildren<Canvas>(true))
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 0.5f;
            }
            Vector3 eye = new Vector3(0.9f, 2.3f, -0.6f), at = new Vector3(0.0f, 1.4f, 3.0f);
            for (int i = 0; i < 3; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "trade-mine", eye, at);
            foreach (UnityEngine.UI.Button button in view.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                var label = button.GetComponentInChildren<UnityEngine.UI.Text>();
                if (label != null && label.text.EndsWith("'s inventory")) button.onClick.Invoke();
            }
            for (int i = 0; i < 3; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "trade-his", eye, at);
            view.gameObject.SetActive(false);
            BuildingShapeCapture.Shoot(camera, folder, "trade-him-before", eye, at);
            foreach (string id in given) talker.PutMine(TradeOffer.NotOffered(talker.Mine, talker.Offer.Yours).IndexOf(id));
            foreach (string id in new List<string>(npcBody.GetComponent<RandomOutfit>().Worn))
            {
                if (Items.ItemRegistry.TryGet(id, out Items.ItemDefinition item) && (item.EquipSlot == Items.EquipSlots.Torso || item.EquipSlot == Items.EquipSlots.Legs))
                {
                    talker.PutHis(TradeOffer.NotOffered(talker.His, talker.Offer.Theirs).IndexOf(id));
                }
            }
            talker.MakeOffer();
            for (int i = 0; i < 30; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "trade-him-after", eye, at);
            view.gameObject.SetActive(true);
            for (int i = 0; i < 3; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "trade-after", eye, at);
            talker.Close();

            foreach (Object each in made)
            {
                if (each != null) Object.Destroy(each);
            }
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            yield break;
#endif
        }

        /// <summary>The conversation canvases drawn into the capture camera, which an overlay canvas is not.</summary>
        private static void OntoCamera(Camera camera)
        {
            foreach (DialogueFrame frame in Object.FindObjectsByType<DialogueFrame>(FindObjectsSortMode.None))
            {
                Canvas canvas = frame.GetComponentInChildren<Canvas>(true);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 0.5f;
            }
        }
    }
}
