#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A drink goes to the mouth of whoever drinks it (docs/PHIZZ_CAN.md; owner, 2026-12-16: "he puts the drink up to wherever the mouth is on the face",
    /// "make the mouth open up and have the liquid pour into it", "assuming the mouth isnt open already"): whatever the mouth, wherever it is put on the
    /// head and whatever the drink, its lip is held over it clear of the head, what is in it falls in, and the mouth is open for it and then as it was.
    /// </summary>
    public sealed class DrinkAtTheMouthPlayTests
    {
        private const float Frame = 1.0f / 60.0f;

        /// <summary>The liquid may still be on its way from the lip to the mouth this long after it begins to pour.</summary>
        private const float Falling = DrinkPour.FallSeconds + 2.0f * Frame;


        /// <summary>Where the lip is held from the mouth (can_drink.py's POUR_UP and POUR_AHEAD), metres.</summary>
        private const float Over = 0.11f, Ahead = 0.08f;

        private static readonly string[] Drinks = { "phizz_can", "phizz_bottle", "phizz_plastic_bottle", "phizz_two_litre", "water_bottle", "oil_can" };

        private static IEnumerable<TestCaseData> Faces()
        {
            foreach (string drink in Drinks)
            {
                yield return new TestCaseData(Species.Human, Mouths.Slit, 0, drink).Returns(null);
            }
            foreach (string drink in new[] { "phizz_can", "water_bottle" })
            {
                yield return new TestCaseData(Species.Human, Mouths.None, 0, drink).Returns(null);
                yield return new TestCaseData(Species.Human, Mouths.Slit, Mouths.Lowest, drink).Returns(null);
                yield return new TestCaseData(Species.Human, Mouths.Slit, Mouths.Highest, drink).Returns(null);
                yield return new TestCaseData(Species.Lizard, Mouths.Grin, 0, drink).Returns(null);
                yield return new TestCaseData(Species.Cyclops, Mouths.None, 0, drink).Returns(null);
            }
        }

        [UnityTest, TestCaseSource(nameof(Faces))]
        public IEnumerator ItIsPouredIntoThisFacesOwnMouthWhichOpensForItAndThenIsAsItWas(string species, string mouth, int up, string drink)
        {
            Time.captureFramerate = 60;
            FaceLook look = DrinkStage.With(mouth, up);
            var mine = new DrinkStage(new Vector3(0.0f, 0.05f, 0.0f), species, look, drink);
            var copy = new DrinkStage(new Vector3(8.0f, 0.05f, 0.0f), species, look, drink, true);
            try
            {
                mine.Drinker.Fired += copy.Drinker.PlayRemote;
                for (int i = 0; i < 40; i++)
                {
                    mine.Stand();
                    copy.Stand();
                    yield return null;
                }
                FaceMouth face = FaceMouth.On(mine.Body);
                float rests = face != null ? face.Open : 0.0f;
                Assert.IsTrue(mine.Drink.Drink(), "the click did not begin a drink");
                var mineSeen = new Pour();
                var copySeen = new Pour();
                for (float seconds = Frame; seconds < Drinker.Seconds + 0.4f; seconds += Frame)
                {
                    mine.Stand();
                    copy.Stand();
                    yield return null;
                    if (seconds < Drinker.DropSeconds)
                    {
                        mineSeen.Look(mine, seconds);
                        copySeen.Look(copy, seconds);
                    }
                }
                Debug.Log($"DRINK AT THE MOUTH: {species}, {mouth} {up}, {drink}: {mineSeen}; the copy: {copySeen}");
                mineSeen.Check("");
                copySeen.Check("on another player's screen: ");
                if (face != null)
                {
                    Assert.AreEqual(rests, face.Open, 0.01f, "the mouth is not as it was before the drink");
                }
            }
            finally
            {
                mine.Destroy();
                copy.Destroy();
                Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            }
        }

        /// <summary>The drink as it is poured, at its worst.</summary>
        private sealed class Pour
        {
            private float _aside, _missed, _clear = float.MaxValue, _nearestAt, _leastOpen = 1.0f;
            private int _frames, _dry, _early;

            public void Look(DrinkStage stage, float seconds)
            {
                bool pours = stage.Drink.Stream.Shown;
                Vector3 head = stage.Head.position, mouth = stage.Head.TransformPoint(FaceMouth.OpeningOn(stage.Body));
                float clear = Nearest(stage.Drink, head) - FusedBodyShape.HeadRadius;
                if (clear < _clear)
                {
                    (_clear, _nearestAt) = (clear, seconds);
                }
                if (seconds < Drinker.HealFromSeconds - 2.0f * Frame || seconds > Drinker.DrunkBySeconds + Falling)
                {
                    _early += pours ? 1 : 0;
                }
                if (seconds < Drinker.HealFromSeconds + Falling || seconds > Drinker.DrunkBySeconds - 2.0f * Frame)
                {
                    return;
                }
                _frames++;
                Vector3 ahead = mouth - head;
                ahead.y = 0.0f;
                Vector3 wanted = mouth + Vector3.up * Over + ahead.normalized * Ahead;
                _aside = Mathf.Max(_aside, Vector3.Distance(stage.Drink.transform.TransformPoint(stage.Drink.Lip), wanted));
                _dry += pours ? 0 : 1;
                if (pours)
                {
                    _missed = Mathf.Max(_missed, Vector3.Distance(Foot(stage.Drink.Stream), mouth));
                }
                FaceMouth face = FaceMouth.On(stage.Body);
                _leastOpen = face != null ? Mathf.Min(_leastOpen, face.Open) : _leastOpen;
            }

            /// <summary>How near the middle of the head the drink's side comes.</summary>
            private static float Nearest(HeldDrink drink, Vector3 head)
            {
                Vector3 lip = drink.Lip, from = drink.transform.position, to = drink.transform.TransformPoint(new Vector3(0.0f, lip.y, 0.0f));
                Vector3 along = to - from;
                Vector3 near = from + along * Mathf.Clamp01(Vector3.Dot(head - from, along) / along.sqrMagnitude);
                return Vector3.Distance(near, head) + lip.x;   // (no thinner than its mouth, anywhere)
            }

            private static Vector3 Foot(PourTube stream)
            {
                Vector3[] points = stream.Mesh.vertices;
                Vector3 sum = Vector3.zero;
                for (int i = points.Length - PourStream.Sides; i < points.Length; i++) sum += points[i];
                return stream.Transform.TransformPoint(sum / PourStream.Sides);
            }

            public void Check(string who)
            {
                Assert.Greater(_frames, 30, who + "the pour was hardly looked at");
                Assert.AreEqual(0, _dry, who + "nothing falls from it while it is drunk");
                Assert.AreEqual(0, _early, who + "it pours before it is at the mouth or after it is drunk");
                Assert.Less(_aside, 0.03f, who + "its lip is not held over the mouth");
                Assert.Less(_missed, 0.10f, who + "what is poured does not fall into the mouth");
                Assert.Greater(_clear, 0.0f, who + $"it goes into the head at {_nearestAt:F2} s");
                Assert.Greater(_leastOpen, 0.9f, who + "the mouth is not open while it is poured in");
            }

            public override string ToString() => $"lip {_aside * 100.0f:F1} cm off, the stream's foot {_missed * 100.0f:F1} cm from the mouth, "
                + $"{_clear * 100.0f:F1} cm clear of the head at {_nearestAt:F2} s, the mouth {_leastOpen:F2} open";
        }

        [UnityTest]
        public IEnumerator TakenAwayWhileItIsPouredItStopsAndTheMouthShuts()
        {
            Time.captureFramerate = 60;
            var stage = new DrinkStage(new Vector3(0.0f, 0.05f, 0.0f), Species.Human, DrinkStage.With(Mouths.Slit), "water_bottle");
            try
            {
                yield return null;
                Assert.IsTrue(stage.Drink.Drink());
                for (float seconds = 0.0f; seconds < 1.9f; seconds += Frame)
                {
                    stage.Stand();
                    yield return null;
                }
                FaceMouth face = FaceMouth.On(stage.Body);
                Assert.Greater(face.Open, 0.9f, "the mouth is not open while it is poured in");
                stage.Drink.OnUnequip(stage.Body);
                for (int i = 0; i < 30; i++)
                {
                    stage.Stand();
                    yield return null;
                }
                Assert.AreEqual(0.0f, face.Open, 0.01f, "the mouth still waits for a drink that is gone");
            }
            finally
            {
                stage.Destroy();
                Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            }
        }
    }
}
#endif
