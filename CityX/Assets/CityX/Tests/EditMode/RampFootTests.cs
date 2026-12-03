using System;
using System.Collections.Generic;
using System.Linq;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// Where the expressways' ramps come down to their streets (docs/HIGHWAYS.md, "A ramp's foot"), at every ramp of the game's own city, in
    /// the meshes its chunks are built of (RampFootSurvey): nothing lies on a ramp's roadway, no parapet stands in the street, each parapet is
    /// closed where it begins, no ray from above goes through the ground or meets it from behind, the way up from the street has no step and
    /// nothing in it, and no two grounds lie together. Seen before as the block's ground, its paving and kerbs, yards and drives laid over the
    /// foot of half the ramps, and as the parapets of every slanted ramp standing in the street's carriageway. The classic city the other tests
    /// play has ramps whose own plan is at fault (a foot under a bank, a pier's cap through its deck; the doc's history), so this one plays
    /// the game's.
    /// </summary>
    public sealed class RampFootTests
    {
        private CityScale _scaleBefore;
        private CityWorld _world;
        private List<RampFootSurvey.Findings> _near;

        [OneTimeSetUp]
        public void MeasureEveryFoot()
        {
            _scaleBefore = CityScale.Active;
            CityScale.Active = CityScale.Default;   // the city that is played
            _world = new CityWorld(CitySeed.Default);
            _near = RampFootSurvey.Measure(_world, false);
            TestContext.WriteLine($"{_near.Count} ramps' feet; {_near.Sum(f => f.Rays)} rays, {_near.Sum(f => f.Slits)} through a parapet's joint on a bend; "
                + $"steepest drawn {_near.Max(f => f.Steepest):0.000} (planned {_near.Max(f => f.SteepestPlanned):0.000})");
        }

        [OneTimeTearDown]
        public void RestoreScale()
        {
            CityScale.Active = _scaleBefore;
        }

        [Test]
        public void TheGamesCityHasRampsDownToItsStreetsSquareAndSlanted()
        {
            Assert.That(_near.Count(f => f.Angle > 60.0), Is.GreaterThan(0), "no ramp meets its street square");
            Assert.That(_near.Count(f => f.Angle < 60.0), Is.GreaterThan(0), "no ramp meets its street slanted");
        }

        [Test]
        public void NothingIsLaidOnARampsRoadway()
        {
            AssertNone(_near, f => f.Buried > 0.0, "something laid on the roadway");
        }

        [Test]
        public void NoParapetStandsInTheStreet()
        {
            AssertNone(_near, f => f.ParapetInTheStreet > 0.0, "a parapet in the street");
        }

        [Test]
        public void EveryParapetIsClosedWhereItBegins()
        {
            AssertNone(_near, f => f.OpenParapetEnds > 0, "a parapet open at its end");
        }

        [Test]
        public void NoRayFromAboveGoesThroughTheGroundAtAFoot()
        {
            AssertNone(_near, f => f.Holes > 0, "holes");
        }

        [Test]
        public void TheWayUpFromTheStreetHasNoStepAndNothingInIt()
        {
            AssertNone(_near, f => f.Steps > 0 || f.Blocked > 0, "a step or something in the way up");
        }

        [Test]
        public void NoTwoGroundsLieTogetherAtAFoot()
        {
            AssertNone(_near, f => f.Together > 0, "two grounds together");
        }

        /// <summary>
        /// A distant chunk is cut the same way: its terrain and paving lie a whole step apart, and a ramp's foot buried under them shows from far
        /// off. It draws no parapets, and a few decks miss rays along their edges there as they always have (docs/HIGHWAYS.md), so neither is asked.
        /// </summary>
        [Test]
        public void InADistantChunkTooNothingIsLaidOnARampsRoadway()
        {
            List<RampFootSurvey.Findings> far = RampFootSurvey.Measure(_world, true);
            AssertNone(far, f => f.Buried > 0.0 || f.Steps > 0 || f.Blocked > 0 || f.Together > 0, "something on the roadway, a step or two grounds together (distant chunks)");
        }

        private static void AssertNone(List<RampFootSurvey.Findings> all, Func<RampFootSurvey.Findings, bool> flawed, string what)
        {
            Assert.That(all, Is.Not.Empty, "no ramp meets a street");
            List<RampFootSurvey.Findings> bad = all.Where(flawed).ToList();
            Assert.That(bad, Is.Empty, $"{bad.Count} of {all.Count} ramps' feet have {what}:\n" + string.Join("\n", bad));
        }
    }
}
