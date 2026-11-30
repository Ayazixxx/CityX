using System.Collections;
using System.IO;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.UI;
using CityX.Wearables;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The hoodie at the heat press (docs/HOODIE.md; owner, 2026-11-30: "a basic hoodie item ... that we can put images on using the heat press"):
    /// worn, it is offered at the press, goes through it and comes back worn with the print; another player's copy of the wearer wears the
    /// same hoodie in the same colour with the same print.
    /// </summary>
    public sealed class HoodiePlayTests
    {
        private string _folder;
        private GameObject _ground;
        private GameObject _player;
        private GameObject _press;
        private GameObject _view;
        private GameObject _copy;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "cityx-hoodie-" + System.Guid.NewGuid().ToString("N"));
            DesignLibrary.Store = new DesignStore(_folder);
            DesignLibrary.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            foreach (GameObject made in new[] { _view, _press, _player, _copy, _ground })
            {
                if (made != null) Object.Destroy(made);
            }
            DesignLibrary.Store = null;
            DesignLibrary.Reset();
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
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

        private (Inventory inventory, HeatPress press, HeatPressView view) Make()
        {
            Time.captureFramerate = 60;
            _ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            _ground.transform.localScale = new Vector3(60.0f, 1.0f, 60.0f);
            _player = Object.Instantiate(Asset("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            _player.GetComponent<PlayerInputReader>().enabled = false;
            var inventory = _player.AddComponent<Inventory>();
            inventory.ItemPrefabs = System.Array.ConvertAll(HoodieColourways.All,
                colourway => new Inventory.ItemPrefabEntry { ItemId = colourway.ItemId, Prefab = Asset(HoodieColourways.PrefabPath(colourway.ItemId)) });
            _press = Object.Instantiate(Asset("Assets/CityX/Wearables/HeatPress/HeatPress.prefab"), new Vector3(0.0f, 0.0f, 1.6f), Quaternion.Euler(0, 180, 0));
            _view = new GameObject("HeatPressView");
            return (inventory, _press.GetComponentInChildren<HeatPress>(), _view.AddComponent<HeatPressView>());
        }

        private static IEnumerator ThroughThePress()
        {
            for (float t = 0.0f; t < HeatPressCycle.TotalSeconds + 0.5f; t += 1.0f / 60.0f)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator AWornHoodieIsOfferedAtThePressAndComesBackWornWithItsPrint()
        {
            (Inventory inventory, HeatPress press, HeatPressView view) = Make();
            Assert.IsTrue(inventory.EquipItemId(HoodieColourways.BlackItemId, _player), "the hoodie could not be put on");
            Assert.IsTrue(inventory.AddItem(HoodieColourways.WhiteItemId, 1));
            yield return null;
            view.Open(press, _player);
            Assert.AreEqual(2, view.Shirts.Count, "the press does not offer the worn hoodie and the carried one");
            Assert.AreEqual(HoodieColourways.BlackItemId, view.Shirts[0].ItemId);
            view.Choose(0);
            Assert.IsTrue(System.Array.Exists(view.Overlay.GetComponentsInChildren<UnityEngine.UI.RawImage>(true), image => image.texture != null && image.texture.name == "Shirt front"),
                "the press screen cannot draw the hoodie to print on");
            view.Canvas.BeginChange(ShirtDesignCanvas.Side.Front);
            view.Canvas.Stroke(ShirtDesignCanvas.Side.Front, new Vector2(100, 280), new Vector2(350, 280), 20.0f, Color.red, false);
            Assert.IsTrue(view.PressIt(), view.Status);
            Assert.IsNotNull(press.ShirtShown, "no hoodie on the drawer");

            yield return ThroughThePress();
            Assert.AreEqual(HoodieColourways.BlackItemId, inventory.EquippedItemId(TopLayers.Top), "the hoodie was not put back on");
            var hoodie = inventory.EquippedInstance(TopLayers.Top).GetComponent<Hoodie>();
            Assert.IsTrue(DesignStore.IsValidId(hoodie.DesignId), "it came back without a design");
            Assert.IsTrue(hoodie.ShowsDesign, "it does not show its design");
            CollectionAssert.Contains(inventory.VisibleItemIds(), HoodieColourways.BlackItemId + Inventory.DesignMark + hoodie.DesignId,
                "other players are not told the design");
        }

        [UnityTest]
        public IEnumerator AnotherPlayersCopyWearsTheHoodieInItsColourWithItsPrint()
        {
            (Inventory inventory, HeatPress press, HeatPressView view) = Make();
            Assert.IsTrue(inventory.EquipItemId(HoodieColourways.GreyItemId, _player));
            yield return null;
            view.Open(press, _player);
            view.Canvas.BeginChange(ShirtDesignCanvas.Side.Back);
            view.Canvas.Stroke(ShirtDesignCanvas.Side.Back, new Vector2(224, 100), new Vector2(224, 450), 30.0f, Color.blue, false);
            Assert.IsTrue(view.PressIt(), view.Status);
            yield return ThroughThePress();
            string design = inventory.EquippedInstance(TopLayers.Top).GetComponent<Hoodie>().DesignId;

            // Made outside a session, the networked body says it was never started on a network (as in HeatPressPlayTests).
            LogAssert.ignoreFailingMessages = true;
            _copy = Object.Instantiate(Asset("Assets/CityX/Character/NetworkedPlayer.prefab"), new Vector3(5.0f, 0.0f, 0.0f), Quaternion.identity);
            yield return null;
            _copy.GetComponent<NetworkedEquipmentSync>().Show(new[] { HoodieColourways.GreyItemId + Inventory.DesignMark + design });
            yield return null;
            var worn = _copy.GetComponentInChildren<Hoodie>();
            Assert.IsNotNull(worn, "the copy wears no hoodie");
            Assert.AreEqual(HoodieColourways.GreyItemId, worn.ItemId, "the copy wears another colour");
            Assert.AreEqual(design, worn.DesignId);
            Assert.IsTrue(worn.ShowsDesign, "the copy's hoodie is plain");
        }
    }
}
