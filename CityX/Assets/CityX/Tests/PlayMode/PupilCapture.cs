using System.Collections;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: the pad a pupil is drawn on (docs/FACE_PARTS.md) in the creator, blank and with drawings on it (Logs/CityShots/pupil-creator-*), the white of the eye's colour (eyewhite-creator-*), and
    /// detailed and drawn pupils on the species, open and half shut (pupil-*). The drawings are only to look at. Explicit; run by name with -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class PupilCapture
    {
        private static readonly Color32 Black = new Color32(10, 10, 12, 255), Gold = new Color32(235, 180, 30, 255), Red = new Color32(200, 25, 25, 255);

        private Scene _title;

        [UnityTearDown]
        public IEnumerator CloseTheTitle()
        {
            if (_title.IsValid() && _title.isLoaded) yield return SceneManager.UnloadSceneAsync(_title);
        }

        private static void Line(PupilDrawing on, float radius, Color32 colour, params (float X, float Y)[] points)
        {
            on.Begin();
            for (int i = 0; i < points.Length; i++)
            {
                (float x, float y) = points[Mathf.Max(0, i - 1)];
                on.Draw(new Vector2(x, y), new Vector2(points[i].X, points[i].Y), radius, colour);
            }
        }

        /// <summary>A cat's slit in a golden eye, a spiral, and a letter: which shows that both eyes are the right way round.</summary>
        private static void Make(PupilDrawing on, string what)
        {
            on.Take(null);
            switch (what)
            {
                case "cat":
                    Line(on, PupilPad.BroadestBrush, Gold, (64, 64));
                    Line(on, 7, Black, (64, 30), (64, 98));
                    break;
                case "spiral":
                    var points = new (float, float)[60];
                    for (int i = 0; i < points.Length; i++) points[i] = (64 + Mathf.Cos(i * 0.3f) * i * 0.75f, 64 + Mathf.Sin(i * 0.3f) * i * 0.75f);
                    Line(on, 3.5f, Red, points);
                    break;
                case "letter":
                    Line(on, 6, Black, (50, 34), (50, 94), (80, 94));
                    Line(on, 6, Black, (50, 66), (74, 66));
                    break;
            }
        }

        [UnityTest]
        public IEnumerator RenderTheDrawingPad()
        {
            CaptureGuard.NeedsGraphics();
            Time.captureFramerate = 60;
            CharacterCreator creator = null;
            Canvas canvas = null;
            yield return CreatorShots.Open((title, opened, panel) => (_title, creator, canvas) = (title, opened, panel));
            Object.FindFirstObjectByType<CreatorTabs>().Show(CreatorTabs.Face);
            Object.FindFirstObjectByType<FacePartChips>().Show(0);
            var box = Object.FindFirstObjectByType<EyeBoxTabs>();
            box.Show(pupil: true);
            creator.SetMouth(Mouths.Slit);
            foreach ((string name, string eyes, string pupil) in new[]
            {
                ("noeyes", Eyes.None, Pupils.Circle), ("circle", Eyes.Round, Pupils.Circle), ("iris", Eyes.Round, Pupils.Iris), ("blank", Eyes.Round, Pupils.Drawn),
                ("cat", Eyes.Round, Pupils.Drawn), ("spiral", Eyes.Slant, Pupils.Drawn), ("letter", Eyes.Slant, Pupils.Drawn),
                ("iris-slant", Eyes.Slant, Pupils.Iris),
            })
            {
                creator.SetEyes(eyes);
                creator.SetPupil(pupil);
                Make(creator.Pupil, name);
                creator.ShowThePupil(finished: true);
                creator.TurnToFront(1.0f);
                for (int i = 0; i < 90; i++) yield return null;
                var pad = Object.FindFirstObjectByType<PupilPad>();
                Vector3 pointed = pad.transform.TransformPoint(new Vector3(40.0f, -50.0f));
                pad.Brush.value = name == "cat" ? 30.0f : PupilPad.UsualBrush;
                pad.OnPointerMove(new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, pointed) });
                CreatorShots.Shoot("pupil-creator-" + name, creator.Camera, canvas);
            }
            box.Show(pupil: false);
            foreach ((string name, string eyes, string pupil, Color white) in new[]
            {
                ("white", Eyes.Round, Pupils.Circle, Eyes.White), ("yellow", Eyes.Round, Pupils.Circle, new Color(0.95f, 0.8f, 0.2f)),
                ("red", Eyes.Slant, Pupils.Iris, new Color(0.85f, 0.15f, 0.12f)), ("black", Eyes.Slant, Pupils.Drawn, new Color(0.04f, 0.04f, 0.05f)),
            })
            {
                creator.SetEyes(eyes);
                creator.SetPupil(pupil);
                creator.SetEyeWhite(white);
                for (int i = 0; i < 90; i++) yield return null;
                CreatorShots.Shoot("eyewhite-creator-" + name, creator.Camera, canvas);
            }
            creator.SetSpecies(Species.Cyclops);
            creator.SetPupilColour(Gold);
            for (int i = 0; i < 90; i++) yield return null;
            CreatorShots.Shoot("pupil-creator-cyclops", creator.Camera, canvas);
        }

        [UnityTest]
        public IEnumerator RenderDrawnPupils()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            var stage = new FaceStage();
            var drawing = new PupilDrawing();
            foreach ((string species, string what, string eyes) in new[]
            {
                (Species.Human, "letter", Eyes.Round), (Species.Lizard, "cat", Eyes.Slant), (Species.Robot, "spiral", Eyes.Round), (Species.Plastivore, "cat", Eyes.Round),
            })
            {
                drawing.Eye = EyeOutline.Of(eyes);
                Make(drawing, what);
                var look = new FaceLook { Eyes = eyes, PupilShape = Pupils.Drawn, DrawnPupil = drawing.Pack(), Mouth = Mouths.Slit };
                GameObject player = stage.Stand(species, look);
                for (int i = 0; i < 20; i++) yield return null;
                FaceEyes.On(player).enabled = false;
                foreach ((string state, float shut) in new[] { ("open", 0.0f), ("half", 0.5f) })
                {
                    EyeCapture.Shut(player, look, shut);
                    stage.Shoot(player, $"pupil-{species}-{what}-{state}");
                }
                Object.Destroy(player);
                yield return null;
            }
            foreach ((string species, string hue, Color iris) in new[]
            {
                (Species.Human, "blue", Eyes.Blue), (Species.Lizard, "gold", new Color(0.95f, 0.65f, 0.1f)), (Species.Robot, "red", new Color(0.9f, 0.12f, 0.1f)),
                (Species.Plastivore, "green", new Color(0.2f, 0.75f, 0.25f)), (Species.Cyclops, "blue", Eyes.Blue), (Species.Cyclops, "green", new Color(0.2f, 0.75f, 0.25f)),
                (Species.Cyclops, "gold", new Color(0.95f, 0.65f, 0.1f)),
            })
            {
                FaceLook look = new FaceLook { Eyes = species == Species.Robot ? Eyes.Slant : Eyes.Round, PupilShape = Pupils.Iris, Iris = iris, Mouth = Mouths.Slit }.On(species);
                GameObject player = stage.Stand(species, look);
                for (int i = 0; i < 20; i++) yield return null;
                stage.Shoot(player, $"pupil-{species}-iris-{hue}");
                if (species == Species.Cyclops)   // (which does not blink)
                {
                    Object.Destroy(player);
                    continue;
                }
                FaceEyes.On(player).enabled = false;
                EyeCapture.Shut(player, look, 0.5f);
                stage.Shoot(player, $"pupil-{species}-iris-{hue}-half");
                Object.Destroy(player);
                yield return null;
            }
            stage.Close();
#endif
            yield return null;
        }
    }
}
