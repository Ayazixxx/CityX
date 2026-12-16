using System.Collections;
using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A premade mouth worn (docs/FACE_PARTS.md): put on the head and taken off, painted with it, moved by blows and by a voice, and chosen in
    /// the creator, where the species decides which there are and the brush goes on drawing on the round head under it.
    /// </summary>
    public sealed class MouthPlayTests
    {
        private static readonly FaceLook Grinning = new FaceLook { Mouth = Mouths.Grin, Teeth = Mouths.Ivory };
        private static readonly FaceLook Slit = new FaceLook { Mouth = Mouths.Slit, Teeth = Mouths.Ivory };

        private GameObject _player;
        private Scene _title;

        [UnityTearDown]
        public IEnumerator Clear()
        {
            if (_player != null) Object.Destroy(_player);
            if (_title.IsValid() && _title.isLoaded) yield return SceneManager.UnloadSceneAsync(_title);
            yield return null;
        }

#if UNITY_EDITOR
        private MeshRenderer SpawnThePlayer()
        {
            _player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"));
            _player.GetComponent<PlayerInputReader>().enabled = false;
            _player.GetComponent<PlayerLocomotion>().enabled = false;
            return BodySurface.Head(_player.transform);
        }

        private static Mesh Drawn(Renderer head) => head.GetComponent<MeshFilter>().sharedMesh;

        private static IEnumerator Until(System.Func<bool> so, string what)
        {
            for (float waited = 0.0f; !so(); waited += Time.unscaledDeltaTime)
            {
                Assert.Less(waited, 5.0f, "waited in vain for " + what);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator AMouthGoesOnTheHeadWithThePaintAndComesOffAgain()
        {
            MeshRenderer head = SpawnThePlayer();
            Mesh plain = Drawn(head);
            Material[] were = head.sharedMaterials;
            var paint = new Texture2D(4, 4);
            foreach (FaceLook look in new[] { Grinning, Slit, Grinning })
            {
                FaceMouth.Wear(_player, look);
                _player.GetComponent<CharacterIdentity>().ApplyPaint(paint);
                yield return null;
                Assert.AreEqual(look.Mouth, FaceMouth.Of(_player));
                Assert.AreNotSame(plain, Drawn(head));
                Assert.AreSame(plain, FaceMouth.PlainHead(head));
                Assert.AreEqual(2, head.sharedMaterials.Length);
                Assert.AreSame(paint, head.sharedMaterials[0].mainTexture, "the skin round the mouth does not wear the paint");
                Assert.AreNotSame(paint, head.sharedMaterials[1].mainTexture, "the teeth were painted over");
            }
            FaceMouth.Wear(_player, FaceLook.None);
            yield return null;
            Assert.AreSame(plain, Drawn(head), "the plain head did not come back");
            Assert.AreEqual(were.Length, head.sharedMaterials.Length);
            Object.Destroy(paint);
        }

        [UnityTest]
        public IEnumerator ARobotGetsNoGrinAndAMouthSurvivesTheChangeToALizard()
        {
            MeshRenderer head = SpawnThePlayer();
            SpeciesBody.Wear(_player, Species.Robot);
            FaceMouth.Wear(_player, Grinning);
            Assert.AreEqual(Mouths.None, FaceMouth.Of(_player));
            SpeciesBody.Wear(_player, Species.Lizard);
            FaceMouth.Wear(_player, Grinning);
            yield return null;
            Assert.AreEqual(Mouths.Grin, FaceMouth.Of(_player));
            Assert.IsTrue(head.sharedMaterials[0].IsKeywordEnabled(SpeciesBody.ScalesKeyword), "the lizard's face lost its scales");
            Assert.IsFalse(head.sharedMaterials[1].IsKeywordEnabled(SpeciesBody.ScalesKeyword), "the teeth have scales");
        }

        [UnityTest]
        public IEnumerator ABlowShutsTheGrinAndItOpensAgainWhetherItHappenedHereOrWasTold()
        {
            SpawnThePlayer();
            FaceMouth.Wear(_player, Grinning);
            FaceMouth mouth = FaceMouth.On(_player);
            MeshFilter head = mouth.GetComponent<MeshFilter>();
            yield return null;
            Assert.AreEqual(1.0f, mouth.Open);
            Mesh open = head.sharedMesh;
            var driver = _player.GetComponent<PlayerAnimationDriver>();
            string struck = HitReactions.NameFor(HitDirection.Front, false);
            foreach (System.Action blow in new System.Action[] { () => driver.PlayLocalState(struck), () => driver.PlayRemoteState(struck),
                () => driver.PlayLocalState(FistStrikes.RightStraightName), () => driver.PlayRemoteState(FistStrikes.RightStraightName) })
            {
                blow();
                yield return Until(() => mouth.Open < 0.5f, "the grin to shut");
                Assert.AreNotSame(open, head.sharedMesh, "the mouth shut and the head was drawn as before");
                yield return Until(() => mouth.Open >= 1.0f, "the grin to open again");
                Assert.AreSame(open, head.sharedMesh);
            }
        }

        [UnityTest]
        public IEnumerator AnotherPlayersVoiceMovesTheirCopysMouth()
        {
            SpawnThePlayer();
            VoicePlayback playback = _player.GetComponent<VoicePlayback>();
            if (playback == null) playback = _player.AddComponent<VoicePlayback>();
            FaceMouth.Wear(_player, Slit);
            FaceMouth mouth = FaceMouth.On(_player);
            mouth.enabled = false;   // found again as it wakes, the voice having come after the body
            mouth.enabled = true;
            yield return null;
            var frame = new byte[VoiceCodec.FrameBytes];
            float[] shout = Enumerable.Range(0, VoiceCodec.FrameSamples).Select(i => 0.5f * Mathf.Sin(i * 0.2f)).ToArray();
            VoiceCodec.State coder = default;
            ushort sequence = 0;
            yield return Until(() =>
            {
                VoiceCodec.Encode(shout, sequence++, ref coder, frame);
                playback.Receive(frame);
                return mouth.Open > 0.8f;
            }, "the mouth to open with the voice");
            yield return Until(() => mouth.Open <= 0.0f, "the mouth to shut when the voice stopped");
        }

        private IEnumerator OpenTheCreator(System.Action<CharacterCreator> got)
        {
            yield return CharacterCreatorPlayTests.LoadTitle();
            _title = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            Object.FindFirstObjectByType<TitleScreen>().Show(TitleScreen.Panel.Creator);
            yield return null;
            got(Object.FindFirstObjectByType<CharacterCreator>());
        }

        [UnityTest]
        public IEnumerator PressingAMouthInTheCreatorPutsItOnAndTheSpeciesDecidesWhichThereAre()
        {
            CharacterCreator creator = null;
            yield return OpenTheCreator(c => creator = c);
            FacePartTiles tiles = Object.FindObjectsByType<FacePartTiles>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(t => t.Of == FacePartTiles.Kind.Mouth);
            UnityEngine.UI.Button Tile(string mouth) => tiles.Frames[System.Array.FindIndex(Mouths.All, m => m.Key == mouth)].GetComponent<UnityEngine.UI.Button>();
            int paintable = creator.Paint.TriangleCount;

            Tile(Mouths.Slit).onClick.Invoke();
            Assert.AreEqual(Mouths.Slit, creator.Face.Mouth);
            FaceMouth worn = FaceMouth.On(creator.gameObject);
            yield return Until(() => worn.Open > 0.8f, "the mouth just chosen to show that it opens");
            yield return Until(() => worn.Open <= 0.0f, "it to shut again");

            Tile(Mouths.Grin).onClick.Invoke();
            yield return null;
            Assert.AreEqual(Mouths.Grin, FaceMouth.Of(creator.gameObject));
            Assert.AreEqual(CreatorPageKit.TileLit, Tile(Mouths.Grin).image.color);

            creator.SetSpecies(Species.Robot);
            yield return null;
            Assert.AreEqual(Mouths.None, creator.Face.Mouth, "a robot would be made with a grin");
            Assert.AreEqual(Mouths.None, FaceMouth.Of(creator.gameObject));
            Assert.IsFalse(Tile(Mouths.Grin).interactable, "a grin can be pressed for a robot");
            Assert.IsTrue(Tile(Mouths.Slit).interactable);

            creator.SetSpecies(Species.Human);
            yield return null;
            Assert.AreEqual(Mouths.Grin, FaceMouth.Of(creator.gameObject), "looking at the robot lost the mouth that was chosen");
            Assert.IsTrue(Tile(Mouths.Grin).interactable);
            Assert.AreEqual(paintable, creator.Paint.TriangleCount, "the brush no longer knows the round head");
        }

        /// <summary>Owner, 2026-12-15: "add ability so adjust move mouth up or down and adjust mouth size".</summary>
        [UnityTest]
        public IEnumerator InTheCreatorTheMouthIsDraggedUpAndDownSizedByItsKnobAndPutBack()
        {
            yield return CharacterCreatorPlayTests.LoadTitle();
            _title = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            Object.FindFirstObjectByType<TitleScreen>().Show(TitleScreen.Panel.Creator);
            yield return null;
            var creator = Object.FindFirstObjectByType<CharacterCreator>();
            FacePlacing placing = Object.FindObjectsByType<FacePlacing>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(p => p.Part == CharacterCreator.Part.Mouth);
            Object.FindFirstObjectByType<CreatorTabs>().Show(CreatorTabs.Face);
            var chips = Object.FindFirstObjectByType<FacePartChips>();
            chips.Show(System.Array.FindIndex(chips.ChipFaces, f => f.name == $"Face{FacePage.MouthKey}Chip"));
            creator.SetMouth(Mouths.Slit);
            creator.TurnToFront(1.0f);
            yield return null;
            yield return null;
            Assert.IsTrue(placing.Box.isActiveAndEnabled && placing.Size.isActiveAndEnabled, "there is no box round the mouth");
            Assert.IsFalse(placing.Reset.IsInteractable());

            Vector2 OnScreen(float aside, float up)
            {
                Vector3 way = Quaternion.AngleAxis(-up, Vector3.right) * Quaternion.AngleAxis(-aside, Vector3.up) * Vector3.forward;
                return creator.Camera.WorldToScreenPoint(creator.HeadRenderer.transform.TransformPoint(way * FusedBodyShape.HeadRadius));
            }
            MouthShape first = MouthShape.Load(Mouths.Slit);
            float middle = (first.Top + first.Bottom) * 0.5f;
            Quaternion stood = creator.RotationPivot.localRotation;
            Mesh head = Drawn(creator.HeadRenderer);
            foreach (int up in new[] { 14, -10 })
            {
                creator.PressAt(OnScreen(0.0f, middle + creator.Face.MouthUp));
                creator.Drag(OnScreen(9.0f, middle + up), new Vector2(40.0f, 0.0f));
                creator.Release();
                Assert.AreEqual(up, creator.Face.MouthUp, 1.0f, "the mouth is not where the mouse let it go");
                Assert.AreEqual(0.0f, Quaternion.Angle(stood, creator.RotationPivot.localRotation), 0.01f, "moving the mouth turned the body");
                yield return null;
            }

            Vector2 knob = placing.Size.transform.position, center = OnScreen(0.0f, middle + creator.Face.MouthUp);
            creator.TakeAKnob(CharacterCreator.Knob.Size, knob);
            creator.Drag(center + (knob - center) * (Mathf.Sin(first.Aside * 1.5f * Mathf.Deg2Rad) / Mathf.Sin(first.Aside * Mathf.Deg2Rad)), Vector2.zero);
            creator.Release();
            Assert.AreEqual(10, creator.Face.MouthSize, 1.0f, "the knob pulled out to where the lips of half as big a one again end did not make it that");
            int put = creator.Face.MouthUp, size = creator.Face.MouthSize;
            for (int i = 0; i < 120; i++) yield return null;   // it has shown that it moves and rests again
            CollectionAssert.AreEqual(MouthShape.Load(Mouths.Slit, put, size).At(0.0f).vertices, Drawn(creator.HeadRenderer).vertices, "the others will see another mouth than this");

            placing.Reset.onClick.Invoke();
            Assert.AreEqual((0, 0, Mouths.Slit), (creator.Face.MouthUp, creator.Face.MouthSize, creator.Face.Mouth));
            yield return null;
            CollectionAssert.AreEqual(first.At(0.0f).vertices, Drawn(creator.HeadRenderer).vertices);
        }
#endif
    }
}
