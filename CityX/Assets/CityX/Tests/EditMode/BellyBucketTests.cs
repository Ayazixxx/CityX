using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The bucket on a lizard person's belly and on the scales round it (BodyPaint.Belly.cs): each takes its own colour, and the fade between them, as wide as
    /// it was made, is always the two mixed. On the real body; with the creator's clicks, and the tail: SpeciesPlayTests.
    /// </summary>
    public sealed class BellyBucketTests
    {
        private Mesh _mesh;
        private SpeciesPaint _lizard;
        private BodyPaint _paint;
        private Vector3 _belly, _back;

        [SetUp]
        public void SetUp()
        {
            _mesh = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Assets/CityX/Character/FusedBody.asset");
            _lizard = SpeciesPaint.Of(Species.Lizard);
            Assert.IsNotNull(_lizard.Belly, "the lizard's belly is not in the game's resources");
            _paint = new BodyPaint(CharacterCreator.EraseColour);
            _paint.StandOn(_lizard);
            _paint.Bind(_mesh);
            _belly = OnTheTrunk(Vector3.forward);
            _back = OnTheTrunk(Vector3.back);
        }

        /// <summary>The middle of the trunk, as high as a belly is, on the side facing <paramref name="way"/>.</summary>
        private Vector3 OnTheTrunk(Vector3 way)
        {
            Vector3[] vertices = _mesh.vertices, normals = _mesh.normals;
            var aim = new Vector3(0.0f, 1.35f, 0.0f);
            int best = -1;
            for (int i = 0; i < vertices.Length; i++)
            {
                if (Vector3.Dot(normals[i], way) < 0.8f) continue;
                Vector3 off = vertices[i] - aim;
                off.z = 0.0f;
                if (best < 0 || off.sqrMagnitude < ((Vector2)(vertices[best] - aim)).sqrMagnitude) best = i;
            }
            return vertices[best];
        }

        private void Pour(Vector3 at, Color colour) => _paint.BucketFillAt(at, _paint.FindTriangle(at, 0.03f), colour);

        private Color32 At(Vector3 point) => _paint.SampleAt(point, _paint.FindTriangle(point, 0.03f));

        /// <summary>Every place on the belly and in its fade is the two colours mixed as the species' own two are, but for a few off the body no fill comes to.</summary>
        private void AssertFades(Color32 scales, Color32 belly, string when)
        {
            _paint.Apply();
            Color32[] texels = _paint.Atlas.GetPixels32();
            int fade = 0, wrong = 0;
            for (int i = 0; i < texels.Length; i++)
            {
                float share = _lizard.BellyAt(i, out bool tail);
                if (tail || share <= 0.0f) continue;
                fade++;
                if (!Near(SpeciesPaint.Mix(scales, belly, share), texels[i], 6)) wrong++;
            }
            Assert.Greater(fade, 10000);
            Assert.Less(wrong, fade / 100, $"{when}: {wrong} of {fade} places are not the two colours mixed");
            Assert.IsTrue(Near(scales, At(_back), 3), $"{when}: the back is {At(_back)}");
        }

        private static bool Near(Color32 a, Color32 b, int within) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) <= within;

        [Test]
        public void ABellyAndScalesOfAnyTwoColoursFadeIntoEachOther()
        {
            AssertFades(_lizard.ScalesColour, _lizard.BellyColour, "before anything is poured");
            Pour(_belly, Color.red);
            AssertFades(_lizard.ScalesColour, Color.red, "the belly poured");
            Pour(_back, Color.black);
            AssertFades(Color.black, Color.red, "then the scales");
            Pour(_back, Color.white);
            Pour(_belly, Color.blue);
            AssertFades(Color.white, Color.blue, "both poured again");
        }

        [Test]
        public void TheBellyStaysAPatchOfItsOwnWhenBothAreOneColour()
        {
            Pour(_belly, Color.red);
            Pour(_back, Color.red);
            AssertFades(Color.red, Color.red, "one colour");
            Pour(_belly, Color.yellow);
            AssertFades(Color.red, Color.yellow, "the belly alone poured again");
        }

        [Test]
        public void UndoTheErasingBucketAndASavedLizardKeepTheFade()
        {
            _paint.PushUndoSnapshot();
            Pour(_belly, Color.red);
            _paint.Undo();
            AssertFades(_lizard.ScalesColour, _lizard.BellyColour, "undone");
            Pour(_belly, Color.red);
            Pour(_back, Color.black);

            var loaded = new BodyPaint(CharacterCreator.EraseColour);
            loaded.StandOn(_lizard);
            loaded.Bind(_mesh);
            Assert.IsTrue(loaded.Decode(_paint.Encode()));
            _paint = loaded;
            Pour(_back, Color.green);
            AssertFades(Color.green, Color.red, "poured after loading");

            _paint.Erasing = true;
            Pour(_back, Color.black);
            AssertFades(_lizard.ScalesColour, Color.red, "the scales erased");
            Pour(_belly, Color.black);
            AssertFades(_lizard.ScalesColour, _lizard.BellyColour, "and the belly");
        }

        [Test]
        public void AShinyBellyFadesIntoDullScales()
        {
            _paint.BrushFinish = PaintFinish.Percent(100, 0, 0);
            Pour(_belly, Color.red);
            _paint.Apply();
            Color32[] finish = _paint.Finish.GetPixels32();
            for (int i = 0; i < finish.Length; i++)
            {
                float share = _lizard.BellyAt(i, out bool tail);
                if (!tail && share > 0.45f && share < 0.55f && finish[i].r != 0) Assert.That(finish[i].r, Is.InRange(112, 143), "the shine does not fade with the colour");
            }
            Assert.IsFalse(_paint.FinishAt(_belly, _paint.FindTriangle(_belly, 0.03f)).IsNone, "the belly is not shiny");
            Assert.IsTrue(_paint.FinishAt(_back, _paint.FindTriangle(_back, 0.03f)).IsNone, "the back is shiny");
        }

        [Test]
        public void SomethingDrawnAcrossTheFadeIsFilledFlat()
        {
            Vector3[] vertices = _mesh.vertices;
            int[] corners = _mesh.triangles;
            int triangle = _paint.FindTriangle(new Vector3(0.19f, 1.35f, 0.17f), 0.1f) * 3;
            Assert.GreaterOrEqual(triangle, 0, "no skin where the belly's edge should be");
            Vector3 at = (vertices[corners[triangle]] + vertices[corners[triangle + 1]] + vertices[corners[triangle + 2]]) / 3.0f;
            _paint.PaintAt(at, triangle / 3, Color.blue, 15);
            Assert.IsTrue(Near(Color.blue, At(at), 3), "nothing was drawn where the bucket is poured");
            _paint.Apply();
            Color32[] before = _paint.Atlas.GetPixels32();
            Pour(at, Color.yellow);
            _paint.Apply();
            Color32[] after = _paint.Atlas.GetPixels32();
            int drawn = 0, inTheFade = 0;
            for (int i = 0; i < before.Length; i++)
            {
                bool blob = Near(before[i], Color.blue, 3);
                float share = _lizard.BellyAt(i, out _);
                if (blob) drawn++;
                if (blob && share > 0.0f && share < 1.0f) inTheFade++;
                if (!Near(blob ? (Color32)Color.yellow : before[i], after[i], 3)) Assert.Fail($"a place that was {before[i]} came out {after[i]}");
            }
            Assert.Greater(inTheFade, 20, $"the blob is not on the fade ({drawn} places)");
        }
    }
}
