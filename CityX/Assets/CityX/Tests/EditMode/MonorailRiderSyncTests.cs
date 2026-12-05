using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// What a rider of the monorail says to the other machines (MonorailRiderSync; docs/LAYERED_CITY_PLAN.md): which car, as one number,
    /// and the session clock's lead over its own, as two; and what a copy makes of words no rider would say.
    /// </summary>
    public sealed class MonorailRiderSyncTests
    {
        [Test]
        public void EveryCarComesBackFromItsNumberAndNoNumberIsTooLargeForTheWire()
        {
            for (int line = 0; line < MonorailRiderSync.MostLines; line += 5)
            {
                for (int train = 0; train < MonorailRiderSync.MostTrains; train += 17)
                {
                    for (int car = 0; car < MonorailRiderSync.MostCars; car++)
                    {
                        int number = MonorailRiderSync.Pack(line, train, car);
                        Assert.Greater(number, 0);
                        Assert.LessOrEqual(number, NetworkedAbilitySync.MaxCount);
                        Assert.IsTrue(MonorailRiderSync.TryUnpack(number, out int l, out int t, out int c));
                        Assert.AreEqual((line, train, car), (l, t, c));
                    }
                }
            }
            int last = MonorailRiderSync.Pack(MonorailRiderSync.MostLines - 1, MonorailRiderSync.MostTrains - 1, MonorailRiderSync.MostCars - 1);
            Assert.LessOrEqual(last, NetworkedAbilitySync.MaxCount, "the last car's number does not fit the wire");
            Assert.AreEqual(0, MonorailRiderSync.Pack(-1, 0, 0));
            Assert.AreEqual(0, MonorailRiderSync.Pack(0, MonorailRiderSync.MostTrains, 0));
            Assert.AreEqual(0, MonorailRiderSync.Pack(0, 0, MonorailRiderSync.MostCars));
            Assert.IsFalse(MonorailRiderSync.TryUnpack(0, out _, out _, out _), "no car is a car");
            Assert.IsFalse(MonorailRiderSync.TryUnpack(-7, out _, out _, out _));
            Assert.IsFalse(MonorailRiderSync.TryUnpack(int.MaxValue, out _, out _, out _));
        }

        [Test]
        public void TheClocksLeadCrossesTheWireToAMillisecondAHundredThousandSecondsApart()
        {
            // (A millisecond is 17 mm of a train's way at its full speed.)
            foreach (double ahead in new[] { 0.0, 0.4567, -0.4567, 12.345, -5000.123, 86400.789, 123456.789, -98765.4321 })
            {
                MonorailRiderSync.SplitClock(ahead, out float whole, out float rest);
                Assert.LessOrEqual(Mathf.Abs(whole), NetworkedAbilitySync.MaxSpeedOrDuration, "the server would throw the word away");
                Assert.LessOrEqual(Mathf.Abs(rest), NetworkedAbilitySync.MaxSpeedOrDuration, "the server would throw the word away");
                Assert.AreEqual(ahead, MonorailRiderSync.JoinClock(whole, rest), 0.001, $"a lead of {ahead} s");
            }
        }

        [Test]
        public void ARiderSaysItsCarOnceAndThatItHasLeftOnceAndACopyKeepsNoCarFromAWordThatNamesNone()
        {
            var body = new GameObject("Rider");
            try
            {
                var rider = body.AddComponent<MonorailRiderSync>();
                var said = new List<AbilityEvent>();
                rider.Fired += said.Add;
                rider.Ride(0, 3, 1, 100.0);
                rider.Ride(0, 3, 1, 100.1);
                Assert.AreEqual(1, said.Count, "the same car said twice in a row");
                rider.Ride(0, 3, 2, 100.2);
                Assert.AreEqual(2, said.Count, "the next car not said");
                rider.Leave();
                rider.Leave();
                Assert.AreEqual(3, said.Count, "leaving not said, once");
                Assert.IsFalse(MonorailRiderSync.TryUnpack(said[2].N, out _, out _, out _), "leaving names a car");
                rider.Leave();
                rider.Ride(0, 3, 2, 100.3);
                Assert.AreEqual(4, said.Count, "the car not said again after leaving it");

                // A copy: told a car, it is on the riders' list; told nothing, or something no rider says, it is off it.
                rider.Shown = () => new BodyMoment { Time = 50.0, Position = Vector3.one, Rotation = Quaternion.identity, Scale = Vector3.one };
                rider.PlayRemote(said[1]);
                CollectionAssert.Contains(MonorailRiderSync.Copies, rider);
                Assert.IsTrue(rider.TryCar(out int line, out int train, out int car, out double clock, out Vector3 at, out _));
                Assert.AreEqual((0, 3, 2), (line, train, car));
                Assert.AreEqual(50.0 + MonorailRiderSync.JoinClock(said[1].A, said[1].B), clock, 1e-6);
                Assert.AreEqual(Vector3.one, at);
                rider.PlayRemote(new AbilityEvent(0, Vector3.zero, Vector3.zero, float.NaN, 0.0f, said[1].N));
                CollectionAssert.DoesNotContain(MonorailRiderSync.Copies, rider, "a word with no clock in it left the copy riding");
                rider.PlayRemote(said[1]);
                rider.PlayRemote(new AbilityEvent(0, Vector3.zero, Vector3.zero, 0.0f, 0.0f, int.MaxValue));
                CollectionAssert.DoesNotContain(MonorailRiderSync.Copies, rider, "a word that names no car left the copy riding");
                Assert.IsFalse(rider.TryCar(out _, out _, out _, out _, out _, out _));
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
            Assert.AreEqual(0, MonorailRiderSync.Copies.Count, "a destroyed body is still on the riders' list");
        }
    }
}
