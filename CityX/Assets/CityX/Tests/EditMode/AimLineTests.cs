using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>Where a shot aimed from the camera begins: at the shooter's back, so whoever stands between the camera and the shooter is not in its way.</summary>
    public sealed class AimLineTests
    {
        private Transform _body;

        [SetUp]
        public void SetUp()
        {
            _body = new GameObject("Body").transform;
            _body.position = new Vector3(3.0f, 1.0f, 5.0f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_body.gameObject);
        }

        [Test]
        public void FromTheCameraItBeginsJustBehindTheBodyHoweverFarUpOrDownItLooks()
        {
            Vector3 eye = _body.position + new Vector3(0.9f, 2.4f, -4.0f);
            foreach (Vector3 look in new[] { Vector3.forward, new Vector3(0.0f, -1.0f, 1.0f).normalized, new Vector3(0.0f, 0.6f, 0.8f) })
            {
                Vector3 begins = eye + look * AimLine.PastTheBody(eye, look, _body);
                Assert.AreEqual(_body.position.z - AimLine.BehindTheBodyMetres, begins.z, 1e-3f, $"looking along {look}");
            }
        }

        [Test]
        public void AShotFromTheBodyItselfOrStraightDownOrByNobodyBeginsWhereItIsFired()
        {
            Vector3 eye = _body.position - Vector3.forward * 4.0f;
            Assert.AreEqual(0.0f, AimLine.PastTheBody(_body.position + Vector3.forward * 0.3f, Vector3.forward, _body), "from the body");
            Assert.AreEqual(0.0f, AimLine.PastTheBody(eye, Vector3.down, _body), "straight down");
            Assert.AreEqual(0.0f, AimLine.PastTheBody(eye, Vector3.forward, null), "by nobody");
        }
    }
}
