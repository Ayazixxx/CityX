using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// What lies under a character's paint (BodyPaint.StandOn): choosing another species in the creator keeps what has been drawn and changes
    /// the rest, in the undo history too, and the eraser and the erasing bucket bring the species' own colours back.
    /// </summary>
    public sealed class SpeciesPaintTests
    {
        private const float Side = 0.4f;
        private static readonly Vector3 Middle = new Vector3(Side * 0.5f, Side * 0.5f, 0.0f);
        private static readonly Vector3 Corner = new Vector3(Side * 0.06f, Side * 0.9f, 0.0f);

        /// <summary>The triangle of the square both points lie on.</summary>
        private const int Half = 0;

        /// <summary>Paint on a flat square facing -z, which takes up a tenth of the atlas.</summary>
        private static BodyPaint OnASquare()
        {
            var mesh = new Mesh
            {
                vertices = new[] { Vector3.zero, new Vector3(0.0f, Side, 0.0f), new Vector3(Side, Side, 0.0f), new Vector3(Side, 0.0f, 0.0f) },
                uv = new[] { new Vector2(0.1f, 0.02f), new Vector2(0.1f, 0.12f), new Vector2(0.9f, 0.12f), new Vector2(0.9f, 0.02f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            var paint = new BodyPaint(CharacterCreator.EraseColour);
            paint.Bind(mesh);
            return paint;
        }

        private static Color At(BodyPaint paint, Vector3 point) => paint.SampleAt(point, Half);

        private static PaintFinish FinishAt(BodyPaint paint, Vector3 point) => paint.FinishAt(point, Half);

        private static void AssertIs(Color expected, Color actual, string message)
        {
            Assert.Less(Mathf.Abs(expected.r - actual.r) + Mathf.Abs(expected.g - actual.g) + Mathf.Abs(expected.b - actual.b), 0.02f,
                $"{message}: {actual}, not {expected}");
        }

        [Test]
        public void ChoosingAnotherSpeciesKeepsWhatIsDrawnAndChangesTheRest()
        {
            BodyPaint paint = OnASquare();
            paint.PaintAt(Middle, Half, Color.blue, 4);
            paint.StandOn(SpeciesPaint.Of(Species.Plastivore));
            AssertIs(Color.blue, At(paint, Middle), "the drawing is gone");
            AssertIs(SpeciesPaint.PlastivorePink, At(paint, Corner), "the rest did not take the species' colour");
            Assert.AreEqual(SpeciesPaint.PlastivoreFinish, FinishAt(paint, Corner));
            Assert.IsTrue(FinishAt(paint, Middle).IsNone, "what was drawn took the species' shine");

            paint.StandOn(SpeciesPaint.Of(Species.Human));
            AssertIs(Color.blue, At(paint, Middle), "the drawing went on the way back");
            AssertIs(CharacterCreator.EraseColour, At(paint, Corner), "the rest did not go back to white");
            Assert.IsTrue(FinishAt(paint, Corner).IsNone, "a human was left shiny");
        }

        [Test]
        public void UndoingAStrokeMadeBeforeTheChangeShowsTheSpeciesThereIsNow()
        {
            BodyPaint paint = OnASquare();
            paint.PushUndoSnapshot();
            paint.PaintAt(Middle, Half, Color.blue, 4);
            paint.StandOn(SpeciesPaint.Of(Species.Plastivore));
            paint.Undo();
            AssertIs(SpeciesPaint.PlastivorePink, At(paint, Middle), "undo brought the other species' skin back");
            Assert.AreEqual(SpeciesPaint.PlastivoreFinish, FinishAt(paint, Middle));
            paint.Redo();
            AssertIs(Color.blue, At(paint, Middle), "redo did not bring the stroke back");
        }

        [Test]
        public void TheEraserBringsTheSpeciesOwnColourAndShineBack()
        {
            BodyPaint paint = OnASquare();
            paint.StandOn(SpeciesPaint.Of(Species.Plastivore));
            paint.PaintAt(Middle, Half, Color.blue, 4);
            paint.Erasing = true;
            paint.PaintAt(Middle, Half, Color.black, 4);
            AssertIs(SpeciesPaint.PlastivorePink, At(paint, Middle), "the eraser left another colour");
            Assert.AreEqual(SpeciesPaint.PlastivoreFinish, FinishAt(paint, Middle));
        }

        [Test]
        public void AnErasingBucketTakesOneColourOffAndLeavesOrdinaryPaintBehind()
        {
            BodyPaint paint = OnASquare();
            paint.StandOn(SpeciesPaint.Of(Species.Plastivore));
            paint.BucketFillAt(Middle, Half, Color.blue);
            AssertIs(Color.blue, At(paint, Corner), "the bucket did not fill, so this would prove nothing");
            paint.Erasing = true;
            paint.BucketFillAt(Middle, Half, Color.black);
            AssertIs(SpeciesPaint.PlastivorePink, At(paint, Middle), "the bucket did not erase where it was poured");
            AssertIs(SpeciesPaint.PlastivorePink, At(paint, Corner), "the bucket did not erase all of the colour");
            paint.Apply();
            foreach (Color32 texel in paint.Atlas.GetPixels32())
            {
                if (texel.a != byte.MaxValue) Assert.Fail("a texel was left marked as reached by the bucket");
            }
        }

        [Test]
        public void ASpeciesPaintIsNeverWrittenTo()
        {
            BodyPaint paint = OnASquare();
            SpeciesPaint pink = SpeciesPaint.Of(Species.Plastivore);
            paint.StandOn(pink);
            paint.BucketFillAt(Middle, Half, Color.blue);
            foreach (Color32 texel in pink.Texels)
            {
                if (texel.b != ((Color32)SpeciesPaint.PlastivorePink).b) Assert.Fail("painting one character painted its whole species");
            }
        }
    }
}
