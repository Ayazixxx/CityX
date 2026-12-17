using CityX.Character;
using FishNet.Serializing;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>A word of a body's movement (docs/MULTIPLAYER_MOVEMENT.md) arrives as it was sent, in 29 bytes.</summary>
    public sealed class BodyWordTests
    {
        /// <summary>The most a turn may be out, in degrees: at a body's shoulder a hundredth of a millimetre.</summary>
        private const float MostTurnedWrong = 0.001f;

        [Test]
        public void WhatIsSentIsWhatArrives()
        {
            var random = new System.Random(5);
            for (int i = 0; i < 2000; i++)
            {
                var word = new BodyWord
                {
                    Time = random.NextDouble() * 100000.0,
                    Position = new Vector3((float)random.NextDouble() * 9000.0f - 4500.0f, (float)random.NextDouble() * 400.0f - 60.0f, (float)random.NextDouble() * 9000.0f),
                    Rotation = i % 2 == 0
                        ? Quaternion.Euler(0.0f, (float)random.NextDouble() * 720.0f - 360.0f, 0.0f)
                        : Quaternion.Euler((float)random.NextDouble() * 360.0f, (float)random.NextDouble() * 360.0f, (float)random.NextDouble() * 360.0f),
                    Scale = i % 5 == 0 ? Vector3.one * (0.2f + (float)random.NextDouble() * 3.0f) : Vector3.one,
                };
                BodyWord arrived = Sent(word, out int bytes);
                Assert.AreEqual(word.Time, arrived.Time);
                Assert.IsTrue(word.Position.Equals(arrived.Position), "a body somewhere else");
                Assert.IsTrue(word.Scale.Equals(arrived.Scale), "a body of another size");
                Assert.Less(Between(word.Rotation, arrived.Rotation), MostTurnedWrong, $"a body turned another way: {word.Rotation} arrived as {arrived.Rotation}");
                Assert.AreEqual(word.Scale == Vector3.one ? 29 : 41, bytes);
            }
        }

        /// <summary>The trouble a coarser packing had: a fast spin, sent sixty times a second, must turn as far in each word as in the next.</summary>
        [Test]
        public void AFastSpinGoesRoundEvenly()
        {
            const float DegreesAWord = 1080.0f / 60.0f;
            Quaternion before = Sent(new BodyWord { Rotation = Quaternion.identity, Scale = Vector3.one }, out _).Rotation;
            for (int i = 1; i <= 120; i++)
            {
                Quaternion now = Sent(new BodyWord { Rotation = Quaternion.Euler(0.0f, i * DegreesAWord, 0.0f), Scale = Vector3.one }, out _).Rotation;
                Assert.AreEqual(DegreesAWord, Between(before, now), 2.0f * MostTurnedWrong, $"word {i} of a spin");
                before = now;
            }
        }

        private static BodyWord Sent(BodyWord word, out int bytes)
        {
            PooledWriter writer = WriterPool.Retrieve();
            writer.WriteBodyWord(word);
            bytes = writer.Length;
            PooledReader reader = ReaderPool.Retrieve(writer.GetArraySegment(), null);
            BodyWord arrived = reader.ReadBodyWord();
            reader.Store();
            writer.Store();
            return arrived;
        }

        /// <summary>The angle between two turns, exact for tiny ones (Quaternion.Angle calls anything under a tenth of a degree none).</summary>
        private static float Between(Quaternion a, Quaternion b)
        {
            Quaternion d = Quaternion.Inverse(a) * b;
            return 2.0f * Mathf.Rad2Deg * Mathf.Atan2(new Vector3(d.x, d.y, d.z).magnitude, Mathf.Abs(d.w));
        }
    }
}
