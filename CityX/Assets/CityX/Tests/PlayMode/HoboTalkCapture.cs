using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.UI;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the hobos dressed at random (six in a row, each look and persona), a hobo turning to the player who talks to him and then
    /// facing them (seen from the side: hobotalk-faced), the talk window over him after "Tell me about yourself",
    /// and the trade window with an offer on both sides (docs/HOBO_TALK.md). Written to Logs/CityShots/hobotalk-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class HoboTalkCapture
    {
        private static GameObject Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);

        [UnityTest]
        public IEnumerator RenderTheHobosTalkAndTrade()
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
            sun.transform.rotation = Quaternion.Euler(35.0f, 200.0f, 0.0f);
            made.Add(sun.gameObject);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 40.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            made.Add(camera.gameObject);
            string folder = BuildingShapeCapture.ShotsFolder;

            // ---- six hobos, each dressed by his persona ----
            for (int i = 0; i < 6; i++)
            {
                GameObject hobo = Object.Instantiate(Load($"Assets/CityX/Character/Hobos/Hobo_{i % 4 + 1}_Pole.prefab"),
                    new Vector3(40.0f + i * 2.2f, 0.05f, 40.0f), Quaternion.LookRotation(Vector3.back));
                hobo.GetComponent<SwordsmanBrain>().enabled = false;
                hobo.GetComponent<NpcPersona>().Settle(1000 + i * 37);
                made.Add(hobo);
            }
            for (int i = 0; i < 30; i++) yield return null;
            var row = new Vector3(45.5f, 1.4f, 40.0f);
            BuildingShapeCapture.Shoot(camera, folder, "hobotalk-outfits", row + new Vector3(0.0f, 1.0f, -14.0f), row);

            // ---- the talk and the trade, over a hobo ----
            // (He faces away to the side, his brain on: talked to, he comes round to face the player.)
            GameObject npcBody = Object.Instantiate(Load("Assets/CityX/Character/Hobos/Hobo_3_Bottle.prefab"), new Vector3(0.0f, 0.05f, 3.0f),
                Quaternion.LookRotation(Vector3.right));
            npcBody.GetComponent<NpcPersona>().Settle(77);
            made.Add(npcBody);
            GameObject player = Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            made.Add(player);
            Inventory bag = player.GetComponent<Inventory>() ?? player.AddComponent<Inventory>();
            bag.AddItem(ThrowingStoneKinds.Brick, 1);
            bag.AddItem(ThrowingStoneKinds.Rock, 1);
            bag.AddItem(ItemRegistry.PhizzCan, 3);
            NpcTalker talker = player.GetComponent<NpcTalker>() ?? player.AddComponent<NpcTalker>();
            var talkView = new GameObject("TalkWindow").AddComponent<TalkWindowView>();
            var tradeView = new GameObject("TradeWindow").AddComponent<TradeWindowView>();
            made.Add(talkView.gameObject);
            made.Add(tradeView.gameObject);
            foreach (Canvas canvas in new[] { talkView.GetComponentInChildren<Canvas>(), tradeView.GetComponentInChildren<Canvas>() })
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 0.5f;
            }
            for (int i = 0; i < 20; i++) yield return null;
            Vector3 eye = new Vector3(0.87f, 3.0f, -4.0f), at = npcBody.transform.position + Vector3.up * 1.6f;
            var npc = npcBody.GetComponent<NpcTalk>();
            talker.Talk(npc);
            for (int i = 0; i < 20; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "hobotalk-turning", eye, npcBody.transform.position + Vector3.up * 1.6f);
            for (int i = 0; i < 70; i++) yield return null;
            at = npcBody.transform.position + Vector3.up * 1.6f;
            Vector3 between = Vector3.Lerp(player.transform.position, npcBody.transform.position, 0.5f) + Vector3.up * 1.4f;
            BuildingShapeCapture.Shoot(camera, folder, "hobotalk-faced", between + new Vector3(7.0f, 1.0f, 0.0f), between);
            BuildingShapeCapture.Shoot(camera, folder, "hobotalk-greeting", eye, at);
            talker.AskAboutHim();
            for (int i = 0; i < 3; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "hobotalk-story", eye, at);
            talker.StartTrade();
            talker.PutMine(talker.Mine.IndexOf(ThrowingStoneKinds.Brick));
            talker.PutHis(0);
            for (int i = 0; i < 3; i++) yield return null;
            BuildingShapeCapture.Shoot(camera, folder, "hobotalk-trade", eye, at);
            talker.Close();
            yield return null;
            foreach (Object each in made)
            {
                if (each != null) Object.Destroy(each);
            }
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#else
            yield break;
#endif
        }
    }
}
