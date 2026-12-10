using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Unity's NonAlloc queries fill a list of a fixed length, in no order, and say nothing of what did not fit: in a crowd or among gore
    /// the wall, the ground or the enemy asked about was among what was left out (a blade through a wall behind ten swordsmen, a rocket's
    /// back-blast that struck only gore). Every such query goes through CityX.Core.Overlaps or CityX.Core.Casts, which ask again with a
    /// longer list; the two that keep Unity's own call deal with a full list themselves.
    /// </summary>
    public sealed class PhysicsListsGuardTests
    {
        /// <summary>The files that call Unity's NonAlloc queries themselves: the two helpers, and two that fall back to the exact answer when their list is full.</summary>
        private static readonly string[] MayAskUnityItself =
        {
            "Core/Overlaps.cs", "Core/Casts.cs", "Weapons/Archery/ArrowProjectile.cs", "Weapons/Firearms/PistolWeapon.cs",
        };

        [Test]
        public void NoQueryReadsItsHitsIntoAListThatCannotGrow()
        {
            string root = Path.Combine(Application.dataPath, "CityX");
            var left = new List<string>();
            foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                string relative = file.Substring(root.Length + 1).Replace('\\', '/');
                if (relative.StartsWith("Tests/") || relative.StartsWith("Spike/") || System.Array.IndexOf(MayAskUnityItself, relative) >= 0)
                {
                    continue;
                }
                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (System.Text.RegularExpressions.Regex.IsMatch(lines[i], @"Physics\.\w+NonAlloc\("))
                    {
                        left.Add($"{relative}:{i + 1}");
                    }
                }
            }
            CollectionAssert.IsEmpty(left, "these ask Unity for hits into a list of a fixed length (use CityX.Core.Overlaps or Casts): " + string.Join(", ", left));
        }

        [Test]
        public void AListTooShortForWhatALineMeetsGrowsUntilItHoldsAllOfIt()
        {
            var made = new List<GameObject>();
            try
            {
                // Forty thin slabs across a line, and a ball round the middle of them: far more than a list of four holds.
                for (int i = 0; i < 40; i++)
                {
                    var slab = new GameObject("Slab" + i);
                    slab.transform.position = new Vector3(1000.0f, 500.0f, 1.0f + i * 0.5f);
                    slab.AddComponent<BoxCollider>().size = new Vector3(2.0f, 2.0f, 0.1f);
                    made.Add(slab);
                }
                Physics.SyncTransforms();
                var origin = new Vector3(1000.0f, 500.0f, 0.0f);
                var hits = new RaycastHit[4];
                Assert.AreEqual(40, CityX.Core.Casts.Ray(origin, Vector3.forward, ref hits, 100.0f), "a ray's hits were left out");
                Assert.Greater(hits.Length, 40, "the list did not grow");
                var swept = new RaycastHit[4];
                Assert.AreEqual(40, CityX.Core.Casts.Sphere(origin, 0.2f, Vector3.forward, ref swept, 100.0f), "a swept ball's hits were left out");
                var boxed = new RaycastHit[4];
                Assert.AreEqual(40, CityX.Core.Casts.Box(origin, Vector3.one * 0.2f, Vector3.forward, ref boxed, Quaternion.identity, 100.0f));
                var capsuled = new RaycastHit[4];
                Assert.AreEqual(40, CityX.Core.Casts.Capsule(origin + Vector3.down * 0.3f, origin + Vector3.up * 0.3f, 0.2f, Vector3.forward, ref capsuled, 100.0f));
                var touching = new Collider[4];
                Assert.AreEqual(40, CityX.Core.Overlaps.Sphere(new Vector3(1000.0f, 500.0f, 11.0f), 30.0f, ref touching), "an overlap's colliders were left out");
                var inABox = new Collider[4];
                Assert.AreEqual(40, CityX.Core.Overlaps.Box(new Vector3(1000.0f, 500.0f, 11.0f), Vector3.one * 30.0f, ref inABox, Quaternion.identity));

                // And one that fits is left as it is: nothing is made anew.
                var roomy = new RaycastHit[64];
                RaycastHit[] same = roomy;
                Assert.AreEqual(40, CityX.Core.Casts.Ray(origin, Vector3.forward, ref roomy, 100.0f));
                Assert.AreSame(same, roomy);
            }
            finally
            {
                foreach (GameObject go in made)
                {
                    Object.DestroyImmediate(go);
                }
            }
        }
    }
}
