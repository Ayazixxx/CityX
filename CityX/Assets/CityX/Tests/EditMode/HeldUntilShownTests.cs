using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// What another player did, kept until their body is shown at the time they did it (docs/MULTIPLAYER_MOVEMENT.md, "In step"): in the order it
    /// was done, and none of it kept for ever.
    /// </summary>
    public sealed class HeldUntilShownTests
    {
        private const float Longest = 0.1f;

        private static List<string> TakeAll(HeldUntilShown<string> held, double shown, double now)
        {
            var taken = new List<string>();
            while (held.TakeDue(shown, now, Longest, out string what))
            {
                taken.Add(what);
            }
            return taken;
        }

        [Test]
        public void AThingWaitsUntilTheCopyIsShownAtItsTime()
        {
            var held = new HeldUntilShown<string>();
            held.Hold(10.0, 0.0, "swing");
            CollectionAssert.IsEmpty(TakeAll(held, 9.95, 0.02), "it was shown before the body had got to where it was done");
            CollectionAssert.AreEqual(new[] { "swing" }, TakeAll(held, 10.0, 0.04));
            CollectionAssert.IsEmpty(TakeAll(held, 11.0, 1.0), "it was shown twice");
        }

        [Test]
        public void ThingsComeOutInTheOrderTheyWereDoneWhateverOrderTheyCameIn()
        {
            var held = new HeldUntilShown<string>();
            held.Hold(10.2, 0.0, "third");
            held.Hold(10.0, 0.0, "first");
            held.Hold(10.1, 0.0, "second");
            CollectionAssert.AreEqual(new[] { "first", "second" }, TakeAll(held, 10.15, 0.01), "what is done later came out with what is due");
            CollectionAssert.AreEqual(new[] { "third" }, TakeAll(held, 10.2, 0.02));
        }

        [Test]
        public void ThingsDoneAtTheSameTimeComeOutAsTheyCame()
        {
            var held = new HeldUntilShown<string>();
            held.Hold(10.0, 0.0, "guard up");
            held.Hold(10.0, 0.0, "guard down");
            held.Hold(10.0, 0.0, "swing");
            CollectionAssert.AreEqual(new[] { "guard up", "guard down", "swing" }, TakeAll(held, 10.0, 0.0));
        }

        [Test]
        public void NothingWaitsLongerThanTheLongest()
        {
            var held = new HeldUntilShown<string>();
            held.Hold(10.0, 5.0, "swing");
            CollectionAssert.IsEmpty(TakeAll(held, 0.0, 5.09));
            CollectionAssert.AreEqual(new[] { "swing" }, TakeAll(held, 0.0, 5.11), "a body standing still is told of only now and then: a thing must not wait for that");
        }

        [Test]
        public void WhatComesInLateAheadOfOthersDoesNotMakeThemWaitLonger()
        {
            var held = new HeldUntilShown<string>();
            held.Hold(10.1, 5.0, "second");
            held.Hold(10.0, 5.09, "first");   // overtaken on the way
            CollectionAssert.AreEqual(new[] { "first", "second" }, TakeAll(held, 0.0, 5.11));
        }

        [Test]
        public void ClearForgetsThemAll()
        {
            var held = new HeldUntilShown<string>();
            held.Hold(10.0, 0.0, "swing");
            held.Clear();
            Assert.AreEqual(0, held.Count);
            CollectionAssert.IsEmpty(TakeAll(held, 20.0, 20.0), "what was done in the last session was shown in this one");
        }
    }
}
