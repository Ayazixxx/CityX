using System.Collections;
using System.Collections.Generic;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Core.Overlaps: a query finds everything it touches however short the list it was handed (the RPG's back-blast, the sword and the
    /// claw each looked at the first 32 things in reach, and over gore or in a crowd those need not include who was struck).
    /// </summary>
    public sealed class OverlapsPlayTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [UnityTearDown]
        public IEnumerator DestroyWhatWasMade()
        {
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator AQueryFindsEverythingItTouchesAndItsListGrowsOnce()
        {
            // High over everything else, a heap of little things with one thing among them that matters.
            var middle = new Vector3(0.0f, 900.0f, 0.0f);
            for (int i = 0; i < 100; i++)
            {
                GameObject bit = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bit.transform.localScale = Vector3.one * 0.1f;
                bit.transform.position = middle + new Vector3((i % 10) * 0.15f - 0.7f, (i / 10) * 0.15f - 0.7f, 0.0f);
                _made.Add(bit);
            }
            GameObject wanted = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wanted.name = "Wanted";
            wanted.transform.localScale = Vector3.one * 0.2f;
            wanted.transform.position = middle + Vector3.forward * 0.5f;
            _made.Add(wanted);
            yield return null;
            Physics.SyncTransforms();

            var found = new Collider[4];
            int count = Overlaps.Sphere(middle, 3.0f, ref found);
            Assert.AreEqual(101, count, "a sphere's query lost things past the end of its list");
            Assert.Greater(found.Length, count, "the list has no room past what was found: a full list means more may be there");
            Assert.IsTrue(System.Array.Exists(found, c => c != null && c.gameObject == wanted), "the one thing that matters is not among what was found");
            Collider[] grown = found;
            Assert.AreEqual(101, Overlaps.Sphere(middle, 3.0f, ref found));
            Assert.AreSame(grown, found, "a list long enough was made again");

            var capsule = new Collider[4];
            Assert.AreEqual(101, Overlaps.Capsule(middle - Vector3.right, middle + Vector3.right, 2.5f, ref capsule), "a capsule's query lost things");
            var box = new Collider[4];
            Assert.AreEqual(101, Overlaps.Box(middle, Vector3.one * 2.0f, Quaternion.identity, ref box), "a box's query lost things");
            var none = new Collider[4];
            Assert.AreEqual(0, Overlaps.Sphere(middle + Vector3.up * 50.0f, 1.0f, ref none));
            Assert.AreEqual(4, none.Length, "a list with room to spare grew");
        }
    }
}
