using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>The way a lizard's tail lies when it is held before it as a shield (TailCoil; docs/SPECIES.md): round its left side and across the front, clear of the body and under a gun.</summary>
    public sealed class TailCoilTests
    {
        /// <summary>As the tail of the model is: so many bones, the first of such a length and each after it swelled, and its root so high on a crouched body.</summary>
        private const int Bones = 8;

        private const float FirstBone = 0.235f * TailSway.SwellsByBone, RootHeight = 0.75f;

        private static float Length(int bone) => FirstBone * Mathf.Pow(TailSway.SwellsByBone, bone);

        /// <summary>Where the ends of its bones come to, laid along it as TailSway lays them.</summary>
        private static List<Vector3> Laid(float left = 1.0f, float knocked = 0.0f)
        {
            var at = new List<Vector3> { TailCoil.At(0.0f, RootHeight, left, knocked) };
            float round = 0.0f;
            for (int k = 0; k < Bones; k++)
            {
                round = TailCoil.Next(at[k], round, Length(k), RootHeight, left, knocked);
                Vector3 heading = round < TailCoil.MostRound - 1.0f ? TailCoil.At(round, RootHeight, left, knocked) - at[k] : at[k] - at[k - 1];   // (past the end of its way it goes straight on)
                at.Add(at[k] + heading.normalized * Length(k));
            }
            return at;
        }

        [Test]
        public void ItGoesFromTheHipsRoundTheLeftSideAndAcrossTheFront()
        {
            List<Vector3> at = Laid();
            Assert.Less(at[0].z, 0.0f, "it does not begin behind");
            Assert.AreEqual(RootHeight, at[0].y, 1e-4f, "it begins off the hips");
            Assert.IsTrue(at.Exists(p => p.x < -0.45f && Mathf.Abs(p.z) < 0.35f), "it does not pass the left side");
            Assert.IsFalse(at.Exists(p => p.x > 0.2f && p.z < 0.0f), "it went round the right");
            Assert.IsTrue(at.Exists(p => Mathf.Abs(p.x) < 0.25f && p.z > 0.6f), "it does not come across the front");
            Assert.Greater(at[Bones].x, 0.25f, "it does not come all the way across");
        }

        [Test]
        public void ItIsClearOfTheBodyAndUnderAGun()
        {
            List<Vector3> at = Laid();
            for (int k = 0; k < Bones - 1; k++)
            {
                float round = 180.0f + Mathf.Atan2(at[k + 1].x, at[k + 1].z) * Mathf.Rad2Deg;
                Assert.That(round, Is.InRange(0.0f, TailCoil.MostRound + 20.0f), $"bone {k} is off its way");
            }
            foreach (Vector3 p in at)
            {
                Assert.That(p.y, Is.InRange(0.3f, 1.05f), "it is in the ground, or over the gun");
                if (p.z > 0.0f) Assert.Greater(new Vector2(p.x, p.z).magnitude, 0.5f, "it is in the knees");
            }
        }

        [Test]
        public void SpentItSagsAndStruckItIsKnockedInButNeverToTheBody()
        {
            Vector3 whole = TailCoil.At(180.0f, RootHeight, 1.0f, 0.0f);
            Assert.Less(TailCoil.At(180.0f, RootHeight, 0.0f, 0.0f).y, whole.y - 0.15f);
            float knocked = TailCoil.At(180.0f, RootHeight, 1.0f, 1.0f).z;
            Assert.That(knocked, Is.InRange(0.5f, whole.z - 0.08f));
        }
    }
}
