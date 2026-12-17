using System.Collections.Generic;
using System.Linq;
using CityX.Character;
using CityX.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CityX.Tests
{
    /// <summary>
    /// Checks that every button on the title screen is actually connected to
    /// something.
    ///
    /// THIS TEST EXISTS BECAUSE ALL OF THEM WERE DEAD AND NOTHING SAID SO.
    /// The screens are authored by editor scripts, and wiring a button there
    /// with onClick.AddListener adds a NON-PERSISTENT listener: it lives in
    /// memory, the scene is written to disk without it, and every button is
    /// inert the next time the scene is opened. It compiles, it builds, the
    /// buttons highlight and press -- and SINGLEPLAYER went nowhere. The fix
    /// was ButtonAction, a component whose behaviour is serialized data; this
    /// is what notices if anything goes back to the old way, or if a new
    /// button is added and its references are left blank.
    ///
    /// The three bugs this file's own subject has produced so far were all the
    /// same shape: something that only runs in play mode was relied on at
    /// author time. A button's listener, a panel's OnEnable, a component's
    /// Awake. None of them fail loudly.
    /// </summary>
    public class TitleScreenWiringTests
    {
        private const string ScenePath = "Assets/CityX/Scenes/Title.unity";

        private Scene _scene;

        [SetUp]
        public void OpenTitleScene()
        {
            _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            Assert.IsTrue(_scene.IsValid(),
                $"no title scene at {ScenePath} -- run CityX/Rebuild Title Screen");
        }

        [TearDown]
        public void CloseTitleScene()
        {
            if (_scene.IsValid())
            {
                EditorSceneManager.CloseScene(_scene, removeScene: true);
            }
        }

        private IEnumerable<GameObject> Everything()
        {
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    yield return t.gameObject;
                }
            }
        }

        private T Find<T>() where T : Component
        {
            return Everything()
                .Select(go => go.GetComponent<T>())
                .FirstOrDefault(found => found != null);
        }

        /// <summary>
        /// The row template is the one legitimate exception: its PLAY and
        /// DELETE are bound per row at runtime, on clones that are never
        /// saved, where a listener is real.
        /// </summary>
        private static bool IsRowTemplate(GameObject button)
        {
            // The FACE tab's category chips light a page of this screen only, wired at runtime by their row (FacePartChips), as nothing is saved by them.
            FacePartChips chips = button.GetComponentInParent<FacePartChips>(true);
            if (chips != null && System.Array.IndexOf(chips.Chips, button.GetComponent<Button>()) >= 0)
            {
                return true;
            }
            // So do the two tabs of the box beside the eyes (EyeBoxTabs).
            EyeBoxTabs box = button.GetComponentInParent<EyeBoxTabs>(true);
            if (box != null && (button == box.WhiteTab.gameObject || button == box.PupilTab.gameObject))
            {
                return true;
            }
            // The pages over the settings and the buttons opening them are wired at runtime by their views, which list them.
            Button pressed = button.GetComponent<Button>();
            SteppedSettingsPanel page = button.GetComponentInParent<SteppedSettingsPanel>(true);
            if (page != null && (page.PreviousButtons.Contains(pressed) || page.NextButtons.Contains(pressed) || page.BackButton == pressed))
            {
                return true;
            }
            TitleSettingsView settings = button.GetComponentInParent<TitleSettingsView>(true);
            if (settings != null && ((settings.GraphicsButton == pressed && settings.Graphics != null) || (settings.PlayButton == pressed && settings.Play != null)))
            {
                return true;
            }
            for (Transform t = button.transform; t != null; t = t.parent)
            {
                if (t.name == "RowTemplate")
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// The character list stands its characters on the creator's belt (docs/CHARACTER_SELECT.md): its row is on the creator's stage, seen
        /// through the creator's camera, and the creator's belt sequence brings a new body in behind it. CREATE NEW is up whatever else is (owner,
        /// 2026-11-11: "make it so a create new button is on screen always"); deleting is a little bin on the card (owner, 2026-10-26: "move the
        /// delete button to just a little trash icon"), with no DELETE beside PLAY.
        /// </summary>
        [Test]
        public void TheCharacterListStandsOnTheCreatorsBeltWithCreateNewAlwaysUp()
        {
            var select = Find<CharacterSelect>();
            var intro = Find<BeltIntro>();
            Assert.IsNotNull(select.Lineup, "the character list stands nobody on the belt");
            Assert.AreSame(intro, select.Intro, "the character list cannot hand the belt to the creator");
            Assert.AreSame(select.Lineup, intro.Lineup, "the creator does not know the row it brings a new body in behind");
            Assert.AreSame(intro.MakingCamera, select.Lineup.View, "the row is not seen through the creator's camera");
            Assert.AreSame(intro.Belt, select.Lineup.Belt, "the row does not ride the creator's belt");
            Assert.AreSame(intro.GetComponent<CreatorStage>().Stage, select.GetComponent<CreatorStage>().Stage, "the list and the creator are on two stages");
            Assert.AreSame(intro.GetComponent<CreatorStage>().Stage, select.Lineup.gameObject);
            Component[] parts = select.GetComponents<Component>();
            Assert.Less(System.Array.IndexOf(parts, select.GetComponent<CreatorStage>()), System.Array.IndexOf(parts, select),
                "the stage comes up after the list stands its figures on it (an inactive stage wakes them after they were stripped)");
            Assert.IsNotNull(select.Lineup.BodyPrefab, "the row has no body to make figures of");
            Assert.IsNull(Everything().Select(go => go.GetComponent<Camera>()).FirstOrDefault(c => c != null && c.name == "SelectCamera"),
                "the old pedestals' camera is still in the scene");

            Transform create = select.transform.Find("NewButton");
            Assert.IsNotNull(create, "CREATE NEW is not on the list itself, so it is not always up");
            Assert.AreEqual(ButtonAction.Kind.SelectCreateNew, create.GetComponent<ButtonAction>().Action);
            Assert.AreEqual("CREATE NEW", create.GetComponentInChildren<Text>(true).text);

            Transform[] card = select.CardPanel.GetComponentsInChildren<Transform>(true);
            Transform bin = card.First(t => t.name == "TrashButton");
            Assert.AreEqual(ButtonAction.Kind.SelectBeginDeleteSelected, bin.GetComponent<ButtonAction>().Action);
            Assert.LessOrEqual(((RectTransform)bin).sizeDelta.x, 32.0f, "the bin is not little");
            Transform pencil = card.First(t => t.name == "PencilButton");
            Assert.AreEqual(ButtonAction.Kind.SelectBeginRedrawSelected, pencil.GetComponent<ButtonAction>().Action);
            Assert.AreSame(bin.parent, pencil.parent, "the pencil is not beside the bin");
            float gap = ((RectTransform)bin).anchoredPosition.x - ((RectTransform)pencil).anchoredPosition.x - ((RectTransform)pencil).sizeDelta.x;
            Assert.That(gap, Is.InRange(0.0f, 16.0f), "the pencil is not next to the bin, on its left");
            Assert.AreEqual(ButtonAction.Kind.SelectPlaySelected, card.First(t => t.name == "PlayButton").GetComponent<ButtonAction>().Action);
            Assert.IsNull(card.FirstOrDefault(t => t.name == "DeleteButton"), "the card has a DELETE button beside PLAY");
            Assert.AreEqual(ButtonAction.Kind.TitleBack, card.First(t => t.name == "BackButton").GetComponent<ButtonAction>().Action);
            Assert.IsNotNull(select.Tag, "no name over the middle character");
            Assert.AreEqual(ButtonAction.Kind.SelectPrevious, select.PreviousButton.GetComponent<ButtonAction>().Action);
            Assert.AreEqual(ButtonAction.Kind.SelectNext, select.NextButton.GetComponent<ButtonAction>().Action);
        }

        [Test]
        public void EveryButtonDoesSomething()
        {
            var dead = new List<string>();

            foreach (GameObject go in Everything())
            {
                if (go.GetComponent<Button>() == null || IsRowTemplate(go))
                {
                    continue;
                }

                var action = go.GetComponent<ButtonAction>();
                if (action == null)
                {
                    dead.Add($"{Path(go)} (no ButtonAction at all)");
                }
                else if (action.Action == ButtonAction.Kind.None)
                {
                    dead.Add($"{Path(go)} (ButtonAction set to None)");
                }
            }

            Assert.IsEmpty(dead,
                "these buttons press and do nothing:\n  " + string.Join("\n  ", dead));
        }

        /// <summary>
        /// A ButtonAction with the right Kind and a null target is exactly as
        /// dead as no ButtonAction -- Invoke checks for null and silently
        /// returns, which is right at runtime and useless as a signal.
        /// </summary>
        [Test]
        public void EveryButtonActionHasWhateverItActsOn()
        {
            var unwired = new List<string>();

            foreach (GameObject go in Everything())
            {
                var action = go.GetComponent<ButtonAction>();
                if (action == null || action.Action == ButtonAction.Kind.None)
                {
                    continue;
                }

                switch (action.Action)
                {
                    case ButtonAction.Kind.ShowMenu:
                    case ButtonAction.Kind.ShowCharacterSelect:
                    case ButtonAction.Kind.ShowCreator:
                    case ButtonAction.Kind.ShowMultiplayer:
                    case ButtonAction.Kind.ShowSettings:
                    case ButtonAction.Kind.TitleBack:
                        Require(unwired, go, action.Title, "a TitleScreen");
                        break;

                    case ButtonAction.Kind.SelectBeginCreate:
                    case ButtonAction.Kind.SelectConfirmCreate:
                    case ButtonAction.Kind.SelectChooseSkin:
                    case ButtonAction.Kind.SelectConfirmDelete:
                    case ButtonAction.Kind.SelectCancelDelete:
                    case ButtonAction.Kind.SelectNext:
                    case ButtonAction.Kind.SelectPrevious:
                    case ButtonAction.Kind.SelectPlaySelected:
                    case ButtonAction.Kind.SelectBeginDeleteSelected:
                    case ButtonAction.Kind.SelectCreateNew:
                    case ButtonAction.Kind.SelectBeginRedrawSelected:
                        Require(unwired, go, action.Select, "a CharacterSelect");
                        break;

                    case ButtonAction.Kind.SettingsResolutionPrevious:
                    case ButtonAction.Kind.SettingsResolutionNext:
                    case ButtonAction.Kind.SettingsInputDevicePrevious:
                    case ButtonAction.Kind.SettingsInputDeviceNext:
                    case ButtonAction.Kind.SettingsOutputDevicePrevious:
                    case ButtonAction.Kind.SettingsOutputDeviceNext:
                    case ButtonAction.Kind.SettingsFpsPrevious:
                    case ButtonAction.Kind.SettingsFpsNext:
                        Require(unwired, go, action.Settings, "a TitleSettingsView");
                        break;

                    case ButtonAction.Kind.MultiplayerHost:
                    case ButtonAction.Kind.MultiplayerJoin:
                    case ButtonAction.Kind.MultiplayerBack:
                        Require(unwired, go, action.Multiplayer, "a TitleMultiplayerView");
                        break;

                    case ButtonAction.Kind.CreatorAskName:
                    case ButtonAction.Kind.CreatorConfirmName:
                    case ButtonAction.Kind.CreatorTryBack:
                    case ButtonAction.Kind.CreatorDiscard:
                    case ButtonAction.Kind.CreatorKeepEditing:
                        Require(unwired, go, action.Overlays, "a CreatorOverlays");
                        break;

                    case ButtonAction.Kind.CreatorColour:
                        Require(unwired, go, action.Controls, "a CreatorControls");
                        break;

                    case ButtonAction.Kind.CreatorSwatch:
                        Require(unwired, go, action.Picker, "a SquarePicker");
                        break;

                    case ButtonAction.Kind.CreatorPupilPad:
                        Require(unwired, go, action.Pad, "a PupilPad");
                        break;

                    case ButtonAction.Kind.CreatorTab:
                        Require(unwired, go, action.Tabs, "a CreatorTabs");
                        break;

                    default:
                        Require(unwired, go, action.Creator, "a CharacterCreator");
                        break;
                }
            }

            Assert.IsEmpty(unwired,
                "these buttons are wired to nothing:\n  " + string.Join("\n  ", unwired));
        }

        private static void Require(List<string> into, GameObject go, Object target, string what)
        {
            if (target == null)
            {
                into.Add($"{Path(go)} needs {what}");
            }
        }

        /// <summary>
        /// The title has NO music. Requested: "remove the title screen music
        /// also" -- title_screen.gd's StarsPlayer (stars.mp3) is gone. The rain
        /// sound is ambience and is the one looping sound the title still has.
        /// </summary>
        [Test]
        public void TheTitleHasNoMusic()
        {
            var title = Find<TitleScreen>();
            Assert.IsNotNull(title, "there is no TitleScreen in the title scene");
            Assert.IsNull(title.MusicPlayer, "the title screen should have no music player");

            foreach (AudioSource source in _scene.GetRootGameObjects()
                         .SelectMany(root => root.GetComponentsInChildren<AudioSource>(true)))
            {
                Assert.IsFalse(source.clip != null && source.clip.name.ToLowerInvariant().Contains("stars"),
                    $"{source.name} still plays the music track");
            }
        }

        /// <summary>
        /// The panel that lets somebody leave the creator, and the one that
        /// asks for a name. Either left unwired means a screen with no way out
        /// or no way forward.
        /// </summary>
        [Test]
        public void TheCreatorsPromptsAreWiredAndHidden()
        {
            var overlays = Find<CreatorOverlays>();
            Assert.IsNotNull(overlays, "the creator has no CreatorOverlays");

            Assert.IsNotNull(overlays.Creator, "the prompts do not know their creator");
            Assert.IsNotNull(overlays.Title, "the prompts cannot get back to the title screen");
            Assert.IsNotNull(overlays.NamePanel, "there is no name prompt");
            Assert.IsNotNull(overlays.NameField, "the name prompt has nothing to type into");
            Assert.IsNotNull(overlays.ConfirmPanel, "there is no discard check");

            Assert.IsFalse(overlays.NamePanel.activeSelf,
                "the name prompt ships open -- it would cover the creator from the first frame");
            Assert.IsFalse(overlays.ConfirmPanel.activeSelf, "the discard check ships open");
        }

        [Test]
        public void TheCreatorsControlsAreWired()
        {
            var controls = Find<CreatorControls>();
            Assert.IsNotNull(controls, "the creator has no CreatorControls");

            Assert.IsNotNull(controls.Creator, "the controls drive nothing");
            Assert.IsNotNull(controls.SVSquare, "no saturation/value square");
            Assert.IsNotNull(controls.SVSquare.texture,
                "the saturation/value square has no texture -- it would draw blank");
            Assert.IsNotNull(controls.Hue, "no hue slider -- only one hue would ever be reachable");
            Assert.IsNotNull(controls.BrushSize, "no brush size slider");
            Assert.IsNotNull(controls.Preview, "no colour preview");

            Assert.AreEqual(4, controls.ToolButtons.Length, "expected brush, bucket, eyedropper, select");
            Assert.AreEqual(4, controls.ToolIconImages.Length, "expected four tool icons");
            for (int i = 0; i < controls.ToolIconImages.Length; i++)
            {
                Assert.IsNotNull(controls.ToolIconImages[i], $"tool {i} has no icon");
                Assert.IsNotNull(controls.ToolIconImages[i].texture,
                    $"tool {i}'s icon has no texture -- it would be a blank button");
            }

            Assert.AreEqual(4, controls.FinishSliders.Length, "expected the metal, plastic, rubber and cloth sliders (PaintFinish)");
            Assert.AreEqual(4, controls.FinishLabels.Length);
            for (int i = 0; i < controls.FinishSliders.Length; i++)
            {
                Assert.IsNotNull(controls.FinishSliders[i], $"no {CreatorKit.FinishNames[i]} slider");
                Assert.IsNotNull(controls.FinishLabels[i], $"the {CreatorKit.FinishNames[i]} slider has no label");
            }
            Assert.IsNotNull(controls.Hint, "the hint cannot say how the select tool picks");

            Assert.IsNotNull(controls.UndoButton, "undo cannot be greyed out");
            Assert.IsNotNull(controls.RedoButton, "redo cannot be greyed out");
        }

        /// <summary>The creator's own object called <paramref name="name"/>, on its panel (several panels have a BackButton).</summary>
        private Transform OnTheCreator(string name)
        {
            var tabs = Find<CreatorTabs>();
            Assert.IsNotNull(tabs, "the creator has no tabs -- rebuild the title screen");
            Transform found = Core.TransformSearch.FindDeep(tabs.transform, name);
            Assert.IsNotNull(found, $"the creator's panel has no {name}");
            return found;
        }

        /// <summary>
        /// The creator's SPECIES, PAINT, HAIR and FACE tabs: each a button that puts up its own page, the pages on the creator's panel and SAVED SWITCHED
        /// ON. A page is hidden by its CanvasGroup, never switched off: one saved off would wake with its buttons unwired the first time its tab
        /// came up (ButtonAction wires itself in Awake). No tab sits on a page, or it would go with it.
        /// </summary>
        [Test]
        public void TheCreatorHasSpeciesPaintHairAndFaceTabsEachWiredToItsOwnPage()
        {
            var tabs = Find<CreatorTabs>();
            Assert.IsNotNull(tabs, "the creator has no tabs -- rebuild the title screen");
            Assert.AreSame(Find<CharacterCreator>(), tabs.Creator, "the tabs cannot switch the painting on the creator's body off");
            Assert.IsNotNull(tabs.Pages, "the tabs have no pages");
            Assert.AreEqual(4, tabs.Pages.Length, "expected a PAINT, a HAIR, a FACE and a SPECIES page");
            Assert.AreEqual(CreatorTabs.Species, tabs.First, "the creator does not open on the species");
            CollectionAssert.AllItemsAreNotNull(tabs.Pages, "a page is missing");

            foreach ((int index, string tab, string page) in new[]
            {
                (CreatorTabs.Paint, "PaintTab", "PaintPage"),
                (CreatorTabs.Hair, "HairTab", "HairPage"),
                (CreatorTabs.Face, "FaceTab", "FacePage"),
                (CreatorTabs.Species, "SpeciesTab", "SpeciesPage"),
            })
            {
                CanvasGroup group = tabs.Pages[index];
                Assert.AreEqual(page, group.name, $"{tab} puts up {group.name}");
                Assert.IsTrue(group.transform.IsChildOf(tabs.transform), $"{page} is not on the creator's panel");
                Assert.IsTrue(group.gameObject.activeSelf, $"{page} is saved switched off: its buttons would wake up dead");

                var action = OnTheCreator(tab).GetComponent<ButtonAction>();
                Assert.IsNotNull(action, $"{tab} has no ButtonAction");
                Assert.AreEqual(ButtonAction.Kind.CreatorTab, action.Action, $"{tab} does not change the tab");
                Assert.AreEqual(index, action.Value, $"{tab} puts up another page");
                Assert.AreSame(tabs, action.Tabs, $"{tab} is not wired to the creator's tabs");
                foreach (CanvasGroup other in tabs.Pages)
                {
                    Assert.IsFalse(action.transform.IsChildOf(other.transform), $"{tab} is on {other.name}: it would go when that page does");
                }
            }
        }

        /// <summary>
        /// A row for each species (owner, 2026-12-15: "leave the rest as coming soon"): one that can be played is a button that makes the body it,
        /// the rest say they are coming soon and cannot be pressed.
        /// </summary>
        [Test]
        public void TheSpeciesPageHasARowForEachAndTheOnesStillToComeCannotBePressed()
        {
            Transform page = OnTheCreator("SpeciesPage");
            var rows = page.GetComponent<SpeciesRows>();
            Assert.IsNotNull(rows, "nothing frames the species that is chosen");
            Assert.AreSame(Find<CharacterCreator>(), rows.Creator);
            Assert.AreEqual(Core.Species.All.Length, rows.Frames.Length);
            Assert.IsTrue(rows.Traits != null && rows.TraitsName != null, "nothing says what a species is good and bad at");
            for (int i = 0; i < rows.Frames.Length; i++)
            {
                Core.Species.Entry species = Core.Species.All[i];
                GameObject row = rows.Frames[i].gameObject;
                Assert.AreEqual("Species_" + species.Key, row.name);
                string caption = row.GetComponentInChildren<Text>(true).text;
                StringAssert.StartsWith(species.Label, caption);
                Assert.AreEqual(species.Playable, !caption.Contains(SpeciesPage.ComingSoon), $"{species.Key}'s row reads '{caption}'");
                Assert.AreEqual(species.Playable, row.GetComponent<Button>() != null, $"{species.Key}'s row");
                if (!species.Playable) continue;
                var action = row.GetComponent<ButtonAction>();
                Assert.AreEqual(ButtonAction.Kind.CreatorSpecies, action.Action);
                Assert.AreEqual(i, action.Value, $"{species.Key}'s row makes the body something else");
                Assert.AreSame(Find<CharacterCreator>(), action.Creator);
            }
        }

        /// <summary>
        /// What was the whole column is the PAINT page, the hair colour is on the HAIR page, and ENTER THE CITY and BACK stay on the column
        /// itself, outside every page, so they are there whichever tab is up.
        /// </summary>
        [Test]
        public void EachToolSitsOnItsOwnTabsPageAndTheActionBarUnderThemAll()
        {
            var tabs = Find<CreatorTabs>();
            Assert.IsNotNull(tabs, "the creator has no tabs -- rebuild the title screen");
            Transform paint = OnTheCreator("PaintPage");
            Transform hair = OnTheCreator("HairPage");

            var controls = Find<CreatorControls>();
            Assert.IsNotNull(controls, "the creator has no CreatorControls");
            var paintTools = new List<Component>
            {
                controls.SVSquare, controls.Hue, controls.BrushSize, controls.Preview,
                controls.MirrorButton, controls.EraserButton, controls.UndoButton, controls.RedoButton,
            };
            paintTools.AddRange(controls.ToolButtons);
            foreach (Component tool in paintTools)
            {
                Assert.IsNotNull(tool, "a paint tool is not wired (TheCreatorsControlsAreWired says which)");
                Assert.IsTrue(tool.transform.IsChildOf(paint), $"{tool.name} is not on the PAINT page");
            }
            Assert.IsNotNull(Core.TransformSearch.FindDeep(paint, "Swatch0"), "the palette is not on the PAINT page");

            var picker = Find<HairColourControls>();
            Assert.IsNotNull(picker, "the creator has no hair colour picker");
            Assert.IsTrue(picker.transform.IsChildOf(hair), "the hair colour is not on the HAIR page");

            foreach (string name in new[] { "EnterCityButton", "BackButton" })
            {
                Transform button = OnTheCreator(name);
                foreach (CanvasGroup page in tabs.Pages)
                {
                    Assert.IsFalse(button.IsChildOf(page.transform), $"{name} is on {page.name}: it would go when another tab comes up");
                }
            }
        }

        /// <summary>
        /// The body, its collider and its camera. Without the collider a click
        /// finds nothing and every stroke silently does nothing, which is the
        /// failure mode that looks most like the paint system being broken.
        /// </summary>
        [Test]
        public void TheCreatorsBodyCanBePaintedOn()
        {
            var creator = Find<CharacterCreator>();
            Assert.IsNotNull(creator, "there is no CharacterCreator in the title scene");

            Assert.IsNotNull(creator.Camera, "the creator has no camera");
            Assert.IsNotNull(creator.RotationPivot, "the body cannot be turned");
            Assert.IsNotNull(creator.BodyRenderer, "there is no body");
            Assert.IsNotNull(creator.BodyCollider,
                "the body has no mesh collider -- every stroke would land on nothing");
            Assert.IsNotNull(creator.BodyCollider.sharedMesh,
                "the body's collider has no mesh");
            Assert.IsNotNull(creator.Hair, "the Hair buttons have nothing to change");
        }

        /// <summary>
        /// The creator's body carries its ragdoll WHOLE and nothing else physical but the two mesh colliders a click is tested against:
        /// it is the body that is dropped off the belt's end (BeltIntro), held still by its Ragdoll until then.
        ///
        /// A HALF-STRIPPED RAGDOLL IS WHAT WENT WRONG BEFORE. The prefab it is cloned from is a full ragdoll -- a rigidbody, a joint and a
        /// collider on every bone -- and the first attempt to take that off destroyed the rigidbodies before the joints. Unity will not
        /// remove a component another one depends on, so ten of each went into the saved scene with their colliders gone. On play the bones
        /// fell through the world and dragged the skin out into a twisted ribbon. Nothing said so: not the build, not the tests, not the
        /// screenshot, which does not run physics.
        /// </summary>
        [Test]
        public void TheCreatorsBodyKeepsItsRagdollWholeAndNothingElsePhysical()
        {
            var creator = Find<CharacterCreator>();
            Assert.IsNotNull(creator, "there is no CharacterCreator in the title scene");
            Assert.IsTrue(creator.KeepsRagdoll, "the creator would take its body's ragdoll off when it wakes: nothing to drop off the belt");
            var ragdoll = creator.GetComponentInChildren<Ragdoll>(true);
            Assert.IsNotNull(ragdoll, "the creator's body has no Ragdoll to hold its bones still, or to let them go");
            Assert.IsNotNull(ragdoll.Torso, "the ragdoll has no torso");
            Assert.IsNotEmpty(ragdoll.Bodies, "the ragdoll has no bodies");

            var parts = new System.Collections.Generic.HashSet<GameObject>();
            foreach (Rigidbody part in ragdoll.Bodies)
            {
                Assert.IsNotNull(part, "the ragdoll lists a body that is gone");
                Assert.IsNotNull(part.GetComponent<Collider>(), $"{part.name} has no collider: it would fall through everything");
                parts.Add(part.gameObject);
            }
            foreach (Rigidbody rigid in creator.GetComponentsInChildren<Rigidbody>(true))
            {
                Assert.IsTrue(parts.Contains(rigid.gameObject), $"{rigid.name} is a rigidbody the Ragdoll does not hold: it would fall on play");
            }
            foreach (Joint joint in creator.GetComponentsInChildren<Joint>(true))
            {
                Assert.IsTrue(parts.Contains(joint.gameObject), $"{joint.name} has a joint with no body of the ragdoll's");
            }

            // BESIDES THE RAGDOLL'S, TWO AND EXACTLY TWO: the body's and the skull's. The head is its
            // own mesh on its own collider -- see HeadMesh -- so the body's
            // collider stops at the shoulders and a click on the face would
            // find nothing without the second one.
            var colliders = new System.Collections.Generic.List<Collider>();
            foreach (Collider collider in creator.RotationPivot.GetComponentsInChildren<Collider>(true))
            {
                if (!parts.Contains(collider.gameObject))
                {
                    colliders.Add(collider);
                }
            }
            Assert.AreEqual(2, colliders.Count,
                "the creator's body should carry exactly two colliders besides its ragdoll's: the body and the skull");
            foreach (Collider collider in colliders)
            {
                Assert.IsInstanceOf<MeshCollider>(collider,
                    $"{collider.name} is not a mesh -- a click on it cannot become a triangle");
            }
            Assert.Contains(creator.BodyCollider, colliders);
            Assert.Contains(creator.HeadCollider, colliders);
        }

        /// <summary>
        /// And the animator has to be off, because the mesh collider above is
        /// baked from the UNPOSED mesh. A body that animates under a collider
        /// that does not is a body where every stroke lands somewhere other
        /// than where it was aimed.
        /// </summary>
        [Test]
        public void TheCreatorsBodyHoldsStillSoTheColliderStaysTrue()
        {
            var creator = Find<CharacterCreator>();
            Assert.IsNotNull(creator, "there is no CharacterCreator in the title scene");

            foreach (Animator animator in creator.GetComponentsInChildren<Animator>(true))
            {
                Assert.IsFalse(animator.enabled,
                    $"{animator.name} would animate the body away from its paint collider");
            }
        }

        /// <summary>
        /// character_creator.tscn's own camera, to the number, but for its pitch: getting this wrong is not subtle -- the last invented
        /// one put the whole character high in the frame and cropped it. Pitched so the lower edge of the belt's frame rests on the
        /// bottom of the screen, with no sky under it (owner, 2026-11-10: "make the default camera angle throughout the whole thing have
        /// the bottom black line of the conveyer belt resting at the bottom of the screen").
        /// </summary>
        [Test]
        public void TheCreatorsCameraIsGodotsSetOnTheBeltsFrame()
        {
            var creator = Find<CharacterCreator>();
            Assert.IsNotNull(creator, "there is no CharacterCreator in the title scene");

            Transform camera = creator.Camera.transform;
            Assert.AreEqual(0.0f, camera.localPosition.x, 0.001f);
            Assert.AreEqual(1.6f, camera.localPosition.y, 0.001f, "camera height");
            Assert.AreEqual(4.0f, Mathf.Abs(camera.localPosition.z), 0.001f, "camera distance");
            Assert.AreEqual(75.0f, creator.Camera.fieldOfView, 0.01f, "field of view");

            var belt = Find<ConveyorBelt>();
            Assert.IsNotNull(belt, "there is no conveyor belt in the title scene");
            Assert.AreEqual(camera.parent, belt.transform.parent, "the belt and the camera are not on the one stage");
            Assert.AreEqual(0.0f, belt.transform.localPosition.y, 0.001f, "the belt is not where the camera was pitched for");
            Vector3 edge = camera.parent.TransformPoint(new Vector3(0.0f, ConveyorBelt.FrameBottom, ConveyorBelt.FrameOutside));
            float onScreen = creator.Camera.WorldToViewportPoint(edge).y;
            Assert.That(onScreen, Is.InRange(0.002f, 0.02f), "the frame's lower edge is not on the bottom of the screen: sky under it, or off the screen");
        }

        /// <summary>No heading over the creator's tabs (owner, 2026-11-10: "get rid of the text that says create above paint hair and face"), the one for
        /// drawing reads WAR PAINT (owner, 2026-12-15), and every caption fits its tab.</summary>
        [Test]
        public void TheCreatorsTabsHaveNoHeadingAndDrawingIsWarPaint()
        {
            var tabs = Find<CreatorTabs>();
            Assert.IsNotNull(tabs, "the creator has no tabs -- rebuild the title screen");
            Assert.IsNull(Core.TransformSearch.FindDeep(tabs.transform, "Heading"), "there is still a heading over the tabs");
            Assert.AreEqual("WAR PAINT", OnTheCreator("PaintTab").GetComponentInChildren<Text>(true).text);
            foreach (Text caption in tabs.Labels)
            {
                Assert.Less(caption.preferredWidth, ((RectTransform)caption.transform.parent).rect.width, $"{caption.text} does not fit its tab");
            }
        }

        /// <summary>The sky behind the belt is a pale grey, no blue (owner, 2026-11-10: "make the background white no blue"; "make it slightly grey background like cloud grey").</summary>
        [Test]
        public void TheBeltsSkyIsAPaleGreyAndNoBlue()
        {
            var creator = Find<CharacterCreator>();
            Assert.IsNotNull(creator, "there is no CharacterCreator in the title scene");
            Assert.That(BeltSky.Colour.grayscale, Is.InRange(0.8f, 0.95f), "not a pale grey");
            Assert.Less(BeltSky.Colour.b - BeltSky.Colour.r, 0.05f, "it is blue");
            Assert.AreEqual(BeltSky.Colour, creator.Camera.backgroundColor, "the creator's camera clears to another colour");
        }

        /// <summary>
        /// The creator's camera renders ONLY its own layer, and its lights only
        /// light it. Both were missed once and the result was the night city
        /// showing through behind the character with the creator's own key
        /// light spent on the skyline -- too dark to see what you were
        /// painting.
        /// </summary>
        [Test]
        public void TheCreatorSeesNothingButItself()
        {
            var creator = Find<CharacterCreator>();
            Assert.IsNotNull(creator, "there is no CharacterCreator in the title scene");

            int layer = creator.gameObject.layer;
            Assert.AreNotEqual(0, layer, "the creator is on the default layer with the city");
            Assert.AreEqual(1 << layer, creator.Camera.cullingMask,
                "the creator's camera renders more than the creator");

            Light[] lights = creator.GetComponentsInChildren<Light>(true);
            Assert.AreEqual(3, lights.Length,
                "expected a key, a fill and a back light -- one alone leaves a black side");
            foreach (Light light in lights)
            {
                Assert.AreEqual(1 << layer, light.cullingMask,
                    $"{light.name} also lights the city behind the creator");
            }
        }

        /// <summary>
        /// The menu's three ways in are the owner's own drawings (owner, 2026-11-11: "replace the singleplayer, multiplayer, and settings buttons
        /// with these new drawings i made"), each with its aura for being pointed at.
        /// </summary>
        [Test]
        public void TheMenuIsTheOwnersDrawingsEachWithItsAura()
        {
            foreach ((string button, string art) in new[]
            {
                ("SingleplayerButton", "MenuSingleplayer"), ("MultiplayerButton", "MenuMultiplayer"), ("SettingsButton", "MenuSettings"),
            })
            {
                GameObject found = Everything().FirstOrDefault(go => go.name == button && go.GetComponent<DrawnFace>() != null);
                Assert.IsNotNull(found, $"{button} is not a drawing");
                var face = found.GetComponent<DrawnFace>();
                Assert.IsNotNull(face.Drawing.sprite, $"{button} has no drawing");
                StringAssert.EndsWith(art + ".png", AssetDatabase.GetAssetPath(face.Drawing.sprite), $"{button} is not its own drawing");
                StringAssert.EndsWith(art + "Aura.png", AssetDatabase.GetAssetPath(face.Aura.sprite), $"{button} has not its own aura");
                Assert.IsNotNull(face.Embers.Dot, $"{button}'s embers have no look (the Bloodrage aura's dot)");
                Assert.Greater(face.Embers.Sources.Length, 50, $"{button}'s embers have nothing of the drawing to rise off");
                Assert.IsNotNull(found.GetComponent<ButtonLook>(), $"{button} does not answer being pointed at");
            }
        }

        /// <summary>
        /// The 3D logo (owner, 2026-11-11) is held to the title camera, its neon a glowing material the flicker can reach, its light on the
        /// letters alone (not the city), and the title is told of it.
        /// </summary>
        [Test]
        public void TheLogoIsWiredToItsCameraItsNeonAndItsLight()
        {
            var logo = Find<TitleLogo>();
            Assert.IsNotNull(logo, "there is no 3D logo in the title scene");
            Assert.AreSame(Find<TitleScreen>().Logo, logo, "the title is not told of its logo");
            Assert.IsNotNull(logo.View, "the logo is held to no camera");
            Assert.IsTrue(logo.View.CompareTag("MainCamera"), "the logo is held to some other camera than the title's");
            Assert.IsNotNull(logo.Neon, "the logo's neon is not wired");
            Assert.IsTrue(logo.Neon.sharedMaterial.IsKeywordEnabled("_EMISSION"), "the neon's material cannot glow");
            Assert.IsNotNull(logo.Glow, "the neon throws no light");
            Assert.AreEqual((int)UIEditor.TitleScreenBuilder.DefaultRenderingLayer, logo.Glow.renderingLayerMask, "the neon's light reaches the city");
            Assert.Greater(logo.Bounds.size.x, logo.Bounds.size.y, "the logo's extent is not its own (wider than tall)");
            Assert.Greater(logo.Bounds.size.y, logo.Bounds.size.z, "the logo stands deeper than it is tall: turned the wrong way");

            // Its hum, low and looped, and the owner's two flicker sounds (owner, 2026-11-11).
            Assert.IsNotNull(logo.Hum, "the sign has no hum");
            Assert.IsNotNull(logo.Hum.clip, "the sign's hum has no sound");
            Assert.IsTrue(logo.Hum.loop && logo.Hum.playOnAwake, "the hum does not loop from the start");
            Assert.LessOrEqual(logo.Hum.volume, 0.25f, "the hum is not low");
            Assert.IsNotNull(logo.Faulting, "nothing plays the flickers");
            Assert.AreEqual(2, logo.FlickerSounds.Length, "not the two flicker sounds");
            Assert.IsTrue(logo.FlickerSounds.All(clip => clip != null), "a flicker sound is missing");
        }

        /// <summary>
        /// The rooftop's body (owner, 2026-11-11: the last played character standing there) is a whole player's, kept off until it is given a
        /// character; it cannot be walked by the menu's keys, and it has a bag to hold its weapon and clothes, and hair.
        /// </summary>
        [Test]
        public void TheRooftopBodyIsAPlayersKeptOffWithNoInputABagAndHair()
        {
            var hero = Find<TitleHero>();
            Assert.IsNotNull(hero, "there is no rooftop character in the title scene");
            Assert.AreSame(Find<TitleScreen>().Hero, hero, "the title is not told of its rooftop");
            Assert.IsNotNull(hero.Body, "the rooftop has no body");
            Assert.IsFalse(hero.Body.activeSelf, "the body wakes before it is told it is nobody's to play");
            Assert.IsNotNull(hero.Body.GetComponent<PlayerLocomotion>(), "the body cannot stand in its idle");
            Assert.IsNotNull(hero.Body.GetComponent<CharacterIdentity>());
            Assert.IsNull(hero.Body.GetComponent<PlayerInputReader>(), "the menu's keys would walk the body");
            Assert.IsNotNull(hero.Body.GetComponent<Inventory>(), "the body has nothing to hold a weapon or clothes with");
            Assert.IsNotNull(hero.Body.GetComponent<CharacterHair>(), "the body cannot wear hair");
        }

        /// <summary>Every hairstyle, HYDE included, has its tile on the title creator's HAIR tab, and the tile picks that style.</summary>
        [Test]
        public void EveryHairstyleHasAButtonInTheCreator()
        {
            var creator = Find<CharacterCreator>();
            Assert.IsNotNull(creator, "there is no CharacterCreator in the title scene");
            CharacterHair hair = creator.Hair;
            Assert.IsNotNull(hair, "the creator's body wears no CharacterHair");
            Assert.AreEqual(CharacterHair.ValidStyles.Length - 1, hair.StyleMeshes.Length,
                "the creator's head was built with a different list of styles -- rebuild the title screen");
            for (int i = 0; i < hair.StyleMeshes.Length; i++)
            {
                Assert.IsNotNull(hair.StyleMeshes[i], $"the creator's head has no mesh for \"{CharacterHair.ValidStyles[i + 1]}\"");
            }
            Transform hairPage = OnTheCreator("HairPage");
            for (int i = 0; i < CharacterHair.ValidStyles.Length; i++)
            {
                string style = CharacterHair.ValidStyles[i];
                Transform tile = Core.TransformSearch.FindDeep(hairPage, $"Hair{style}Button");
                Assert.IsNotNull(tile, $"the creator's HAIR tab has no button for \"{style}\"");
                var action = tile.GetComponent<ButtonAction>();
                Assert.IsTrue(action != null && action.Action == ButtonAction.Kind.CreatorHair && action.Value == i,
                    $"the \"{style}\" button does not pick \"{style}\"");
            }
        }

        /// <summary>
        /// The select screen dresses each character in what it was saved wearing, from its own list of the clothes; one built before a garment
        /// came shows a character in it without (the jeans and the sneakers, 2026-10-25).
        /// </summary>
        [Test]
        public void TheSelectScreenCanDressACharacterInEveryGarment()
        {
            var select = Find<CharacterSelect>();
            Assert.IsNotNull(select, "there is no CharacterSelect in the title scene");
            var networked = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/NetworkedPlayer.prefab").GetComponent<Inventory>();
            foreach (Inventory.ItemPrefabEntry entry in networked.ItemPrefabs)
            {
                if (!CityX.Items.ItemRegistry.TryGet(entry.ItemId, out CityX.Items.ItemDefinition item) || !item.IsWearable)
                {
                    continue;
                }
                Assert.IsTrue(select.Lineup.ClothingPrefabs.Any(worn => worn.ItemId == entry.ItemId && worn.Prefab != null),
                    $"the select screen cannot show a character wearing {item.DisplayName} -- rebuild the title screen");
            }
        }

        private static string Path(GameObject go)
        {
            string path = go.name;
            for (Transform t = go.transform.parent; t != null; t = t.parent)
            {
                path = t.name + "/" + path;
            }
            return path;
        }
    }
}
