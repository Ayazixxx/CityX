using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Which way the keys walk from (owner, 2026-11-28; MoveHeading): W and its pairs (W+A, W+D) from the camera, steered by it; any other keys from where
    /// the camera looked when they were pressed, kept while it looks round; other keys read the camera again; let go, nothing held.
    /// </summary>
    public sealed class MoveHeadingTests
    {
        private static readonly Vector2 W = Vector2.up, S = Vector2.down, A = Vector2.left, D = Vector2.right;

        [Test]
        public void WAndItsPairsFollowTheCamera()
        {
            foreach (Vector2 keys in new[] { W, (W + A).normalized, (W + D).normalized })
            {
                var heading = new MoveHeading();
                Assert.AreEqual(10.0f, heading.From(keys, 10.0f));
                Assert.AreEqual(70.0f, heading.From(keys, 70.0f), $"{keys} held, the camera turned and the walk did not turn with it");
                Assert.IsFalse(heading.Held);
            }
        }

        [Test]
        public void EveryOtherKeyAndPairKeepsTheWayItWasPressed()
        {
            foreach (Vector2 keys in new[] { S, A, D, (S + A).normalized, (S + D).normalized })
            {
                var heading = new MoveHeading();
                Assert.AreEqual(10.0f, heading.From(keys, 10.0f), $"{keys}: not read from the camera when pressed");
                Assert.AreEqual(10.0f, heading.From(keys, 70.0f), $"{keys}: the camera looked round and the walk went with it");
                Assert.AreEqual(10.0f, heading.From(keys, 250.0f), $"{keys}");
                Assert.IsTrue(heading.Held);
            }
        }

        [Test]
        public void OtherKeysReadTheCameraAgainAndLettingGoHoldsNothing()
        {
            var heading = new MoveHeading();
            heading.From(S, 10.0f);
            Assert.AreEqual(70.0f, heading.From((S + D).normalized, 70.0f), "S and D pressed after S: not read from the camera now");
            Assert.AreEqual(90.0f, heading.From(W, 90.0f), "W again: not the camera's");
            heading.From(A, 90.0f);
            heading.From(Vector2.zero, 120.0f);
            Assert.IsFalse(heading.Held, "let go, the way is still held");
            Assert.AreEqual(150.0f, heading.From(A, 150.0f), "A pressed again: not read from the camera now");
        }

        [Test]
        public void AStickPushedAheadFollowsTheCameraAndOneOutToTheSideDoesNot()
        {
            var heading = new MoveHeading();
            heading.From(new Vector2(1.0f, 0.6f).normalized, 10.0f);
            Assert.AreEqual(70.0f, heading.From(new Vector2(1.0f, 0.6f).normalized, 70.0f), "a stick pushed ahead and to the right did not follow the camera");
            heading.From(new Vector2(1.0f, 0.2f).normalized, 70.0f);
            Assert.IsTrue(heading.Held, "a stick out to the side followed the camera");
        }
    }
}
