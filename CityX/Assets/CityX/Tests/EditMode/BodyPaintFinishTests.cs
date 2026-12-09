using System.Linq;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// THE PAINT'S FINISH (owner, 2026-12-08, after ModNation Racers' creator: "id like to be able to paint yellow teeth and then use the
    /// metallic slider to make them shiny ... you can select things you have painted on and adjust their material effect"): the brush and
    /// the bucket lay a finish with their colour, the select tool picks a painted patch and the sliders change it alone, it is saved with
    /// the paint and undone with it, and paint with none is what it always was.
    /// </summary>
    public sealed class BodyPaintFinishTests
    {
        private const float Side = 0.4f;

        private static readonly Color Yellow = new Color(0.92f, 0.8f, 0.2f);
        private static readonly Color Red = new Color(0.72f, 0.16f, 0.16f);
        private static readonly Vector3 YellowSpot = new Vector3(0.1f, 0.1f, 0.0f);
        private static readonly Vector3 RedSpot = new Vector3(0.3f, 0.3f, 0.0f);
        private static readonly Vector3 BareSpot = new Vector3(0.3f, 0.1f, 0.0f);
        private static readonly PaintFinish Chrome = PaintFinish.Percent(80, 0, 0);
        private static readonly PaintFinish Vinyl = PaintFinish.Percent(0, 75, 0);
        private static readonly PaintFinish Toy = PaintFinish.Percent(0, 0, 0, plastic: 60);

        /// <summary>A white square facing -z, x and y from 0 to <see cref="Side"/>, on one row of the atlas.</summary>
        private static BodyPaint Square()
        {
            var paint = new BodyPaint(Color.white);
            paint.Bind(SquareMesh());
            return paint;
        }

        private static Mesh SquareMesh()
        {
            return new Mesh
            {
                vertices = new[]
                {
                    new Vector3(0, 0, 0), new Vector3(0, Side, 0), new Vector3(Side, Side, 0),
                    new Vector3(0, 0, 0), new Vector3(Side, Side, 0), new Vector3(Side, 0, 0),
                },
                uv = new[]
                {
                    new Vector2(0.1f, 0.02f), new Vector2(0.1f, 0.06f), new Vector2(0.3f, 0.06f),
                    new Vector2(0.1f, 0.02f), new Vector2(0.3f, 0.06f), new Vector2(0.3f, 0.02f),
                },
                triangles = new[] { 0, 1, 2, 3, 4, 5 },
            };
        }

        private static void Dab(BodyPaint paint, Vector3 at, Color colour)
        {
            paint.PaintAt(at, paint.FindTriangle(at, 0.5f), colour, 6);
        }

        private static PaintFinish FinishAt(BodyPaint paint, Vector3 at) => paint.FinishAt(at, paint.FindTriangle(at, 0.5f));

        /// <summary>How many texels the picture of what is picked shows with a mark (BodyPaint.Selected, PickedQuietly).</summary>
        private static int Marked(BodyPaint paint, byte mark) => paint.Picked == null ? 0 : paint.Picked.GetPixels32().Count(t => t.r == mark);

        /// <summary>A yellow dab and a red dab apart on the white square, in plain paint.</summary>
        private static BodyPaint TwoDabs()
        {
            BodyPaint paint = Square();
            Dab(paint, YellowSpot, Yellow);
            Dab(paint, RedSpot, Red);
            paint.Apply();
            return paint;
        }

        [Test]
        public void EverySliderAmountComesBackAsItWasSet()
        {
            for (int percent = 0; percent <= 100; percent++)
            {
                PaintFinish finish = PaintFinish.Percent(percent, 100 - percent, percent, 100 - percent);
                Assert.AreEqual(percent, finish.MetalPercent);
                Assert.AreEqual(100 - percent, finish.RubberPercent);
                Assert.AreEqual(percent, finish.ClothPercent);
                Assert.AreEqual(100 - percent, finish.PlasticPercent);
                Assert.AreEqual(finish, PaintFinish.Of(finish.Texel()), "a finish did not come back from its texel of the finish map");
            }
            Assert.IsTrue(PaintFinish.Percent(0, 0, 0).IsNone);
            Assert.IsFalse(Toy.IsNone, "plastic alone is a finish");
            Assert.AreNotEqual(PaintFinish.None, Toy);
        }

        [Test]
        public void PlainPaintHasNoFinishMapAndSavesAsItAlwaysDid()
        {
            BodyPaint paint = TwoDabs();
            Assert.IsNull(paint.Finish, "plain paint made a finish map");
            Assert.IsFalse(paint.HasFinish);

            Assert.IsNotNull(BodyPaint.Unpack(paint.Encode(), out Color32[] finish));
            Assert.IsNull(finish, "plain paint was saved with a finish");
        }

        [Test]
        public void TheBrushLaysItsFinishWithItsColourAndTheEraserTakesItOff()
        {
            BodyPaint paint = Square();
            paint.BrushFinish = Chrome;
            Dab(paint, YellowSpot, Yellow);
            Assert.AreEqual(Chrome, FinishAt(paint, YellowSpot));
            Assert.AreEqual(PaintFinish.None, FinishAt(paint, BareSpot), "the finish went on paint the brush never touched");
            Assert.IsNotNull(paint.Finish);

            paint.BrushFinish = PaintFinish.None;
            Dab(paint, YellowSpot, Color.white);
            Assert.AreEqual(PaintFinish.None, FinishAt(paint, YellowSpot), "painting over it in plain paint left the finish");
        }

        [Test]
        public void APickedPatchAloneTakesTheFinishAndStaysPickedUntilLetGo()
        {
            BodyPaint paint = TwoDabs();
            Assert.IsTrue(paint.SelectAt(YellowSpot, paint.FindTriangle(YellowSpot, 0.5f)));
            Assert.Greater(paint.SelectionCount, 0);
            paint.Apply();
            Assert.AreEqual(paint.SelectionCount, Marked(paint, BodyPaint.Selected), "what is picked is not what is marked");
            Assert.IsFalse(paint.HasFinish, "picking a patch gave paint a finish");

            paint.SetSelectionFinish(Chrome);
            paint.Apply();
            Assert.AreEqual(0, Marked(paint, BodyPaint.Selected), "the patch went on flashing over the finish just set");
            Assert.AreEqual(paint.SelectionCount, Marked(paint, BodyPaint.PickedQuietly));
            Assert.AreEqual(Chrome, FinishAt(paint, YellowSpot));
            Assert.AreEqual(PaintFinish.None, FinishAt(paint, RedSpot), "the red dab took the yellow one's finish");
            Assert.AreEqual(PaintFinish.None, FinishAt(paint, BareSpot), "the bare paint took the yellow dab's finish");

            paint.SetSelectionFinish(Vinyl);
            Assert.AreEqual(Vinyl, FinishAt(paint, YellowSpot), "a second change of the sliders did not reach the patch still picked");

            paint.ClearSelection();
            paint.Apply();
            Assert.AreEqual(paint.Picked.width * paint.Picked.height, Marked(paint, BodyPaint.Unselected), "marks were left after the patch was let go");
            Assert.AreEqual(Vinyl, FinishAt(paint, YellowSpot), "letting go of the patch took its finish off");

            // Picked again by its colour, whatever its finish now is; and the other dab added to it.
            paint.SelectAt(YellowSpot, paint.FindTriangle(YellowSpot, 0.5f));
            int yellow = paint.SelectionCount;
            paint.SelectAt(RedSpot, paint.FindTriangle(RedSpot, 0.5f), add: true);
            Assert.Greater(paint.SelectionCount, yellow);
            paint.SetSelectionFinish(Chrome);
            Assert.AreEqual(Chrome, FinishAt(paint, RedSpot));
            Assert.AreEqual(Chrome, FinishAt(paint, YellowSpot));
        }

        [Test]
        public void TheFinishIsSavedWithThePaintAndWhatIsPickedIsNot()
        {
            BodyPaint paint = TwoDabs();
            paint.SelectAt(YellowSpot, paint.FindTriangle(YellowSpot, 0.5f));
            paint.SetSelectionFinish(Chrome);
            byte[] saved = paint.Encode();   // with the patch still picked
            Assert.Less(saved.Length, 200 * 1024, $"paint with a finish saves to {saved.Length / 1024} KB");

            var back = new BodyPaint(Color.white);
            Assert.IsTrue(back.Decode(saved));
            Assert.IsTrue(back.HasFinish);
            Assert.IsNull(back.Picked, "what was picked was saved");

            Color32[] texels = BodyPaint.Unpack(saved, out Color32[] finish);
            Assert.IsNotNull(texels);
            Assert.IsNotNull(finish, "the finish was not saved");
            Assert.AreEqual(paint.SelectionCount, finish.Count(t => PaintFinish.Of(t) == Chrome));
            Texture2D worn = BodyPaint.WornFinish(finish);
            Assert.AreEqual(PaintAtlas.Width, worn.width);
            Object.DestroyImmediate(worn);

            // Plain paint loaded over it is plain again.
            Assert.IsTrue(back.Decode(TwoDabs().Encode()));
            Assert.IsFalse(back.HasFinish, "paint saved with no finish kept the finish of the paint it replaced");
        }

        [Test]
        public void PlasticIsSavedAndPaintSavedBeforeThereWasPlasticStillLoads()
        {
            BodyPaint paint = TwoDabs();
            paint.SelectAt(YellowSpot, paint.FindTriangle(YellowSpot, 0.5f));
            paint.SetSelectionFinish(Toy);
            paint.SelectAt(RedSpot, paint.FindTriangle(RedSpot, 0.5f));
            paint.SetSelectionFinish(Chrome);
            byte[] saved = paint.Encode();

            var back = new BodyPaint(Color.white);
            back.Bind(Object.Instantiate(SquareMesh()));
            Assert.IsTrue(back.Decode(saved));
            Assert.AreEqual(Toy, FinishAt(back, YellowSpot), "the plastic was not saved");
            Assert.AreEqual(Chrome, FinishAt(back, RedSpot));
            Assert.AreEqual(PaintFinish.None, FinishAt(back, BareSpot));

            // As 2026-12-08's first builds saved it: three bytes of finish a texel (metal, rubber, cloth), after the paint's four.
            int texels = PaintAtlas.Width * PaintAtlas.Height;
            byte[] raw = Unzipped(saved);
            Assert.AreEqual(texels * 8, raw.Length);
            var old = new byte[texels * 7];
            System.Array.Copy(raw, old, texels * 4);
            for (int i = 0; i < texels; i++)
            {
                System.Array.Copy(raw, texels * 4 + i * 4, old, texels * 4 + i * 3, 3);
            }
            Assert.IsTrue(back.Decode(Zipped(old)), "paint saved with a finish before there was plastic would not load");
            Assert.AreEqual(Chrome, FinishAt(back, RedSpot), "its finish was lost");
            Assert.AreEqual(PaintFinish.None, FinishAt(back, YellowSpot), "it has no plastic to have");
        }

        private static byte[] Unzipped(byte[] saved)
        {
            int mark = BodyPaint.LayoutMark.Length;
            using var input = new System.IO.MemoryStream(saved, mark, saved.Length - mark);
            using var zip = new System.IO.Compression.GZipStream(input, System.IO.Compression.CompressionMode.Decompress);
            using var output = new System.IO.MemoryStream();
            zip.CopyTo(output);
            return output.ToArray();
        }

        private static byte[] Zipped(byte[] raw)
        {
            using var output = new System.IO.MemoryStream();
            output.Write(BodyPaint.LayoutMark, 0, BodyPaint.LayoutMark.Length);
            using (var zip = new System.IO.Compression.GZipStream(output, System.IO.Compression.CompressionLevel.Fastest))
            {
                zip.Write(raw, 0, raw.Length);
            }
            return output.ToArray();
        }

        [Test]
        public void UndoTakesAFinishBackAndRedoPutsItOn()
        {
            BodyPaint paint = TwoDabs();
            paint.SelectAt(YellowSpot, paint.FindTriangle(YellowSpot, 0.5f));
            paint.PushUndoSnapshot(keepSelection: true);
            Assert.Greater(paint.SelectionCount, 0, "taking the snapshot let go of the patch a slider is about to change");
            paint.SetSelectionFinish(Chrome);

            paint.Undo();
            Assert.AreEqual(PaintFinish.None, FinishAt(paint, YellowSpot));
            Assert.AreEqual(0, paint.SelectionCount);
            paint.Redo();
            Assert.AreEqual(Chrome, FinishAt(paint, YellowSpot));
            Assert.AreEqual(0, Marked(paint, BodyPaint.Selected) + Marked(paint, BodyPaint.PickedQuietly), "an undone and redone patch came back marked as picked");

            // A stroke of plain paint on it, undone, leaves the finish under it.
            paint.PushUndoSnapshot();
            Dab(paint, YellowSpot, Color.white);
            Assert.AreEqual(PaintFinish.None, FinishAt(paint, YellowSpot));
            paint.Undo();
            Assert.AreEqual(Chrome, FinishAt(paint, YellowSpot));
        }

        [Test]
        public void TheBucketPoursAFinishOverAPatchOfItsOwnColour()
        {
            BodyPaint paint = TwoDabs();
            paint.BrushFinish = Vinyl;
            paint.BucketFillAt(YellowSpot, paint.FindTriangle(YellowSpot, 0.5f), Yellow);
            Assert.AreEqual(Vinyl, FinishAt(paint, YellowSpot), "a fill of the colour already there laid no finish");
            Assert.AreEqual(PaintFinish.None, FinishAt(paint, RedSpot));
            Assert.AreEqual(PaintFinish.None, FinishAt(paint, BareSpot));

            // A fill of another colour takes the whole patch, whatever finishes are in it, and lays the brush's.
            paint.BrushFinish = Chrome;
            Dab(paint, YellowSpot + new Vector3(0.02f, 0.0f, 0.0f), Yellow);
            paint.BrushFinish = PaintFinish.None;
            paint.BucketFillAt(YellowSpot, paint.FindTriangle(YellowSpot, 0.5f), Red);
            Assert.AreEqual(PaintFinish.None, FinishAt(paint, YellowSpot));
            Assert.AreEqual(PaintFinish.None, FinishAt(paint, YellowSpot + new Vector3(0.02f, 0.0f, 0.0f)), "the fill stopped at a change of finish");
        }
    }
}
