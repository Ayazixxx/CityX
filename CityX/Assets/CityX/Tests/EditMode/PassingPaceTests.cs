using CityX.View;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    public sealed class PassingPaceTests
    {
        [Test]
        public void ASprinterIsNotPassingAndAFlyerIs()
        {
            var pace = new PassingPace();
            Assert.IsFalse(pace.Note(Vector3.zero, 0.0f), "the first look has no speed");
            Assert.IsFalse(pace.Note(new Vector3(8.25f * 0.5f, 0.0f, 0.0f), 0.5f), "a sprint counted as passing through");
            Assert.IsTrue(pace.Note(new Vector3(8.25f * 0.5f + 22.0f * 0.5f, 0.0f, 0.0f), 1.0f), "a boosted jetpack did not");
            Assert.AreEqual(22.0f, pace.Speed, 0.01f);
            Assert.IsFalse(pace.Note(new Vector3(8.25f * 0.5f + 22.0f * 0.5f, 0.0f, 0.0f), 1.5f), "stopped, and still passing");
        }

        [Test]
        public void AViewerPutSomewhereElseIsNotPassing()
        {
            var pace = new PassingPace();
            pace.Note(Vector3.zero, 0.0f);
            Assert.IsFalse(pace.Note(new Vector3(900.0f, 0.0f, 0.0f), 0.5f), "a move across the city counted as flying");
        }

        [Test]
        public void EnemiesWaitOnlyForOnePassingHighOverhead()
        {
            Assert.IsTrue(MobSpawnRules.PassingOverhead(true, 40.0f));
            Assert.IsFalse(MobSpawnRules.PassingOverhead(true, 3.0f), "someone fast on the street (a car) has no enemies");
            Assert.IsFalse(MobSpawnRules.PassingOverhead(false, 40.0f), "someone standing on a roof has no enemies below");
        }
    }
}
