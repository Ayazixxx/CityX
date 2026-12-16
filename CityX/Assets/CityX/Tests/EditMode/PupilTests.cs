using System;
using System.IO;
using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using CityX.UIEditor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CityX.Tests
{
    /// <summary>
    /// Pupils (docs/FACE_PARTS.md): the round one, the one like the cyclops's, and the player's own drawing. How a drawing is drawn, kept and sent, how it lies on the eye, and the
    /// creator's page offering it.
    /// </summary>
    public sealed class PupilTests
    {
        private static readonly Vector2 Middle = PupilDrawing.Middle;
        private static readonly Color32 Red = new Color32(220, 30, 30, 255), Blue = new Color32(30, 60, 220, 255);

        private static Color32 At(PupilDrawing drawing, float x, float y) => drawing.Pixels[(int)y * PupilDrawing.Size + (int)x];

        private static PupilDrawing WithADot(Vector2 at, float radius, Color32 colour)
        {
            var drawing = new PupilDrawing();
            drawing.Begin();
            drawing.Draw(at, at, radius, colour);
            return drawing;
        }

        [Test]
        public void TheRoundOneComesFirstAndAnEyeAlwaysHasOne()
        {
            Assert.AreEqual(Pupils.Circle, Pupils.All[0].Key);
            Assert.AreEqual(Pupils.Drawn, Pupils.All[Pupils.All.Length - 1].Key, "the pencil is not the last");
            Assert.IsTrue(Pupils.Exists(Pupils.Iris));
            Assert.IsFalse(Pupils.Exists(FacePart.None));
            Assert.IsFalse(Pupils.Exists(null));
            Assert.AreEqual(Pupils.Circle, FaceLook.None.PupilShape);
        }

        [Test]
        public void TheBrushIsRoundWithACleanEdgeAndALineCrossingItselfIsNoThicker()
        {
            PupilDrawing dot = WithADot(Middle, 20.0f, Red);
            for (int y = 0; y < PupilDrawing.Size; y++)
            {
                for (int x = 0; x < PupilDrawing.Size; x++)
                {
                    float off = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Middle);
                    Color32 pixel = At(dot, x, y);
                    if (off < 19.4f) Assert.AreEqual(Red, pixel);
                    if (off > 20.6f) Assert.AreEqual(0, pixel.a, "the brush reaches over its edge");
                }
            }

            PupilDrawing once = new PupilDrawing(), over = new PupilDrawing();
            Vector2 from = new Vector2(30.3f, 41.7f), to = new Vector2(88.1f, 70.2f);
            once.Begin();
            once.Draw(from, to, 3.0f, Red);
            over.Begin();
            for (int i = 0; i < 6; i++) over.Draw(i % 2 == 0 ? from : to, i % 2 == 0 ? to : from, 3.0f, Red);
            CollectionAssert.AreEqual(once.Pixels, over.Pixels, "going over a line thickens it");
        }

        [Test]
        public void ABigBrushColoursTheWholeEyeAndNothingOffIt([Values(Eyes.Round, Eyes.Slant)] string eyes)
        {
            var all = new PupilDrawing { Eye = EyeOutline.Of(eyes) };
            all.Begin();
            all.Draw(Middle, Middle, PupilDrawing.Size, Blue);
            Assert.IsFalse(all.IsOnTheEye(0, 0));
            Assert.IsTrue(all.IsOnTheEye(64, 64));
            for (int y = 0; y < PupilDrawing.Size; y++)
            {
                for (int x = 0; x < PupilDrawing.Size; x++)
                {
                    Assert.AreEqual(all.IsOnTheEye(x, y) ? 255 : 0, At(all, x, y).a, $"at {x}, {y}");
                }
            }
        }

        [Test]
        public void TheEraserUndoRedoAndClear()
        {
            PupilDrawing drawing = WithADot(Middle, 20.0f, Red);
            Color32[] first = drawing.Pixels.ToArray();
            drawing.Begin();
            drawing.Erase(Middle, Middle, 8.0f);
            Assert.AreEqual(0, At(drawing, 64, 64).a, "the eraser leaves it");
            Assert.AreEqual(Red, At(drawing, 64, 79), "the eraser rubs out more than is under it");
            Color32[] second = drawing.Pixels.ToArray();

            Assert.IsFalse(drawing.CanRedo);
            drawing.Undo();
            CollectionAssert.AreEqual(first, drawing.Pixels);
            drawing.Redo();
            CollectionAssert.AreEqual(second, drawing.Pixels);
            drawing.Clear();
            Assert.AreEqual(string.Empty, drawing.Pack(), "something is left");
            drawing.Undo();
            CollectionAssert.AreEqual(second, drawing.Pixels, "a clear cannot be taken back");
            drawing.Undo();
            drawing.Undo();
            Assert.IsFalse(drawing.CanUndo);
            Assert.AreEqual(string.Empty, drawing.Pack());
            drawing.Undo();

            drawing.Begin();
            drawing.Draw(Middle, Middle, 4.0f, Blue);
            Assert.IsFalse(drawing.CanRedo, "an old step comes back over a new one");
        }

        [Test]
        public void ADrawingIsKeptExactlyAndEveryDrawingFitsWhatMayBeSent()
        {
            PupilDrawing drawing = WithADot(new Vector2(40.5f, 70.0f), 13.0f, Red);
            string kept = drawing.Pack();
            Assert.Less(kept.Length, 4096, "a plain drawing is not small");
            var back = new PupilDrawing();
            back.Take(kept);
            CollectionAssert.AreEqual(drawing.Pixels, back.Pixels);
            Assert.IsFalse(back.CanUndo, "a kept drawing can be undone");

            var noise = new System.Random(5);
            for (int i = 0; i < drawing.Pixels.Length; i++)
            {
                drawing.Pixels[i] = new Color32((byte)noise.Next(256), (byte)noise.Next(256), (byte)noise.Next(256), (byte)noise.Next(1, 256));
            }
            Assert.LessOrEqual(drawing.Pack().Length, Pupils.LongestDrawing, "a busy drawing is refused");

            foreach (string broken in new[] { null, "", "not base64!", Convert.ToBase64String(new byte[] { 1, 2, 3 }), Convert.ToBase64String(PackedPixels.Pack(new Color32[16])) })
            {
                back.Take(broken);
                Assert.IsTrue(back.Pixels.All(p => p.a == 0), $"something came of \"{broken}\"");
            }
        }

        /// <summary>Black in the middle, its own colour round that with a dark rim, the glint at the upper left, and the white of the eye round it all.</summary>
        [Test]
        public void TheDetailedPupilIsAnIrisInTheColourItIsGiven()
        {
            Color32[] red = IrisPupil.In(Color.red), blue = IrisPupil.In(Eyes.Blue);
            Assert.AreEqual(IrisPupil.Size * IrisPupil.Size, red.Length);
            Color32 In(Color32[] picture, float x, float y)   // (from the middle, 1 the edge of the round white)
            {
                int At(float share) => (int)((share * EyeOutline.RoundRadius / IrisPupil.Reach + 1.0f) * 0.5f * IrisPupil.Size);
                return picture[At(y) * IrisPupil.Size + At(x)];
            }
            foreach (Color32[] picture in new[] { red, blue })
            {
                Assert.AreEqual(Iris.Pupil, In(picture, 0.0f, 0.0f), "the middle is not black");
                Assert.AreEqual(new Color32(255, 255, 255, 255), In(picture, -0.30f, 0.34f), "there is no glint");
                foreach (Vector2 off in new[] { Vector2.right, Vector2.down, new Vector2(0.6f, 0.8f) })
                {
                    Assert.AreEqual(255, In(picture, off.x * 0.6f, off.y * 0.6f).a);
                    Assert.AreEqual(0, In(picture, off.x * 0.75f, off.y * 0.75f).a, "it covers the white of the eye");
                }
            }
            Color.RGBToHSV(In(red, 0.5f, 0.0f), out float hue, out float saturation, out float light);
            Assert.AreEqual(0.0f, hue, 0.01f);
            Assert.Greater(saturation, 0.95f);
            Color.RGBToHSV(In(red, 0.0f, -0.63f), out _, out _, out float rim);
            Assert.Less(rim, light * 0.6f, "it has no dark rim");
            Assert.Greater(In(blue, 0.5f, 0.0f).b, In(blue, 0.5f, 0.0f).r * 2, "the colour given is not the colour it has");
        }

        [Test]
        public void EachPupilKeepsAColourOfItsOwn()
        {
            FaceLook look = new FaceLook { Eyes = Eyes.Round }.On(Species.Human);
            Assert.AreEqual(Eyes.Black, look.PupilColour);
            look.ColourThePupil(Color.green);
            look.PupilShape = Pupils.Iris;
            Assert.AreEqual(Eyes.Blue, look.PupilColour, "the iris does not begin as the cyclops's");
            look.ColourThePupil(Color.red);
            var kept = JsonUtility.FromJson<CharacterSave>(JsonUtility.ToJson(new CharacterSave { Face = look }));
            kept.Repair();
            Assert.AreEqual(look, kept.Face);
            Assert.AreEqual(Color.red, kept.Face.PupilColour);
            kept.Face.PupilShape = Pupils.Circle;
            Assert.AreEqual(Color.green, kept.Face.PupilColour);
        }

        [Test]
        public void ASaveKeepsTheDrawingWhileTheRoundOneIsWornAndOthersAreSentOnlyWhatTheySee()
        {
            var old = JsonUtility.FromJson<CharacterSave>("{\"Name\":\"Old\",\"Face\":{\"Eyes\":\"round\"}}");
            old.Repair();
            Assert.AreEqual((Pupils.Circle, string.Empty), (old.Face.PupilShape, old.Face.DrawnPupil), "a save from before there were pupils to pick");

            string drawing = WithADot(Middle, 20.0f, Red).Pack();
            FaceLook look = new FaceLook { Eyes = Eyes.Round, PupilShape = Pupils.Drawn, DrawnPupil = drawing }.On(Species.Human);
            foreach (string shape in new[] { Pupils.Drawn, Pupils.Circle })
            {
                look.PupilShape = shape;
                var kept = JsonUtility.FromJson<CharacterSave>(JsonUtility.ToJson(new CharacterSave { Face = look }));
                kept.Repair();
                Assert.AreEqual(look, kept.Face);
                Assert.AreEqual(drawing, kept.Face.DrawnPupil);
                Assert.AreEqual(shape == Pupils.Drawn ? drawing : string.Empty, kept.Face.AsSeen.DrawnPupil, shape);
            }
            look.PupilShape = Pupils.Drawn;
            Assert.IsTrue(look.HasDrawnPupil);
            look.Eyes = Eyes.None;
            Assert.IsFalse(look.HasDrawnPupil, "a face with no eyes has pupils");
            Assert.AreEqual(string.Empty, look.AsSeen.DrawnPupil);

            look.PupilShape = "not a pupil";
            look.DrawnPupil = new string('A', Pupils.LongestDrawing + 1);
            look = look.On(Species.Human);
            Assert.AreEqual((Pupils.Circle, string.Empty), (look.PupilShape, look.DrawnPupil));
        }

        /// <summary>The picture is the same way round as it was drawn for whoever stands in front (the body's left is their right), on the same shape of eye, edge and all.</summary>
        [Test]
        public void TheDrawingLiesOnTheEyeAsItWasDrawnWithTheEdgeRoundIt()
        {
            for (int step = 0; step <= EyeShape.Steps; step++)
            {
                Mesh plain = EyeTests.Eye(Eyes.Round, 1, step / (float)EyeShape.Steps), drawn = EyeTests.Eye(Eyes.Round, 1, step / (float)EyeShape.Steps, Pupils.Drawn);
                CollectionAssert.AreEqual(plain.vertices, drawn.vertices, "the eye changes its shape with its pupil");
                CollectionAssert.AreEqual(plain.triangles, drawn.triangles);
                Vector2[] was = plain.uv, places = drawn.uv;
                Vector3[] points = drawn.vertices;
                foreach (int i in EyeTests.DrawnPointsOf(drawn))
                {
                    if (was[i] == FaceColours.PlaceOf(FaceColours.Part.Inside))
                    {
                        Assert.AreEqual(EyePicture.PlaceOfEdge, places[i]);
                        continue;
                    }
                    Vector2 off = places[i] - Vector2.one * 0.5f;
                    Assert.LessOrEqual(off.magnitude, 0.5f + 1e-4f, "the eye shows what is round the drawing");
                    if (Mathf.Abs(points[i].x) > 1e-4f) Assert.AreEqual(-Mathf.Sign(points[i].x), Mathf.Sign(off.x), "the drawing is the wrong way round");
                    if (Mathf.Abs(points[i].y) > 1e-4f) Assert.AreEqual(Mathf.Sign(points[i].y), Mathf.Sign(off.y), "the drawing is upside down");
                }
            }

            var skin = new Material(LitShader.Find());
            var eye = new EyePicture(PupilDrawing.Size, skin);
            try
            {
                var white = new Color32(240, 240, 240, 255);
                EyeOutline round = EyeOutline.Of(Eyes.Round);
                eye.Show(WithADot(new Vector2(96.0f, 64.0f), 10.0f, Red).Pixels, white, round.PixelsPastTheWhite);
                Color32 Shown(Vector2 place) => eye.Picture.GetPixel(Mathf.FloorToInt(place.x * PupilDrawing.Size), Mathf.FloorToInt(place.y * PupilDrawing.Size));
                Assert.AreEqual(Red, Shown(EyePicture.PlaceOf(Vector2.right * (EyeOutline.RoundRadius * 0.5f), round.Reach)), "a dot on the pad's right is not on the eye's right");
                Assert.AreEqual(white, Shown(EyePicture.PlaceOf(Vector2.left * (EyeOutline.RoundRadius * 0.5f), round.Reach)));
                Color32 edge = Shown(EyePicture.PlaceOfEdge), dark = FaceColours.Dark;
                Assert.AreEqual((dark.r, dark.g, dark.b), (edge.r, edge.g, edge.b), "the edge is not black");
                Assert.AreEqual(0, edge.a, "the pad is not round");
            }
            finally
            {
                Object.DestroyImmediate(eye.Material);
                Object.DestroyImmediate(eye.Picture);
                Object.DestroyImmediate(skin);
            }
        }

        [Test]
        public void TheEyesPageOffersEveryPupilAColourForThemAndAPencilWithAPadBehindIt()
        {
            var page = new GameObject("FacePage", typeof(RectTransform));
            try
            {
                FacePage.BuildFrom(page.transform, FacePartCatalog.Current);
                FacePartTiles tiles = page.GetComponentsInChildren<FacePartTiles>(true).Single(t => t.Of == FacePartTiles.Kind.Pupil);
                Assert.AreEqual(Pupils.All.Length, tiles.Frames.Length);
                for (int i = 0; i < Pupils.All.Length; i++)
                {
                    var wiring = tiles.Frames[i].GetComponent<ButtonAction>();
                    Assert.AreEqual((ButtonAction.Kind.CreatorPupil, i), (wiring.Action, wiring.Value));
                    Assert.IsNotNull(tiles.Frames[i].GetComponentInChildren<RawImage>(true).texture, $"{Pupils.All[i].Key} has no picture");
                }
                foreach (FacePart pupil in Pupils.All.Where(p => p.Key != Pupils.Drawn))
                {
                    Assert.IsTrue(File.Exists(HairIconBaker.FacePathFor(FacePage.PupilKey, pupil.Key)), $"no picture of {pupil.Key} -- run CityX/Bake Face Icons");
                }

                var white = page.GetComponentInChildren<EyeWhiteControls>(true);
                Assert.IsNotNull(white.Hue, "there is no hue to pick for the white of the eye");
                Assert.AreEqual(0.0f, white.Card.alpha, "its colour is up with no eyes on");
                Assert.AreEqual(CreatorKit.Palette.Length, page.GetComponentsInChildren<ButtonAction>(true).Count(b => b.Action == ButtonAction.Kind.CreatorSwatch && b.Picker == white));

                var worn = page.GetComponentInChildren<PupilColourControls>(true);
                Assert.IsNotNull(worn.Hue, "there is no hue to pick");
                Assert.AreEqual(0.0f, worn.Card.alpha, "the colour is up with no eyes on");
                Assert.AreEqual(CreatorKit.Palette.Length, page.GetComponentsInChildren<ButtonAction>(true).Count(b => b.Action == ButtonAction.Kind.CreatorSwatch && b.Picker == worn));

                var pad = page.GetComponentInChildren<PupilPad>(true);
                Assert.AreEqual(0.0f, pad.Panel.alpha, "the pad is up before a pupil is drawn");
                foreach (PupilPad.Tool tool in Enum.GetValues(typeof(PupilPad.Tool)))
                {
                    Assert.AreEqual(1, page.GetComponentsInChildren<ButtonAction>(true)
                        .Count(b => b.Action == ButtonAction.Kind.CreatorPupilPad && b.Value == (int)tool && b.Pad == pad), $"{tool}");
                }
                var colours = page.GetComponentInChildren<PupilColours>(true);
                Assert.AreSame(pad, colours.Pad);
                Assert.AreEqual(CreatorKit.Palette.Length, page.GetComponentsInChildren<ButtonAction>(true).Count(b => b.Action == ButtonAction.Kind.CreatorSwatch && b.Picker == colours));
                colours.Adopt(Red);
                Assert.AreEqual((Color32)Red, (Color32)pad.Colour, "a picked colour is not the one drawn in");
            }
            finally
            {
                Object.DestroyImmediate(page);
            }
        }
    }
}
