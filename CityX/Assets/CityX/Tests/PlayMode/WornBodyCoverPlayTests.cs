using System.Collections;
using System.Collections.Generic;
using CityX.Wearables;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A body that is asleep is not cut for a garment that comes off it (WornBodyCover): a row of sleeping figures taken off the character
    /// select's belt at once each cut their skin for the shoes going with them, 30 ms in one frame as a new body rolled in (owner,
    /// 2026-12-11: "the frames often drops as its rolling the blank playermodel into frame"). It is cut when it wakes.
    /// </summary>
    public sealed class WornBodyCoverPlayTests
    {
        private readonly List<Object> _made = new List<Object>();

        [UnityTearDown]
        public IEnumerator DestroyWhatWasMade()
        {
            foreach (Object made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator AGarmentTakenOffASleepingBodyIsCutOutWhenItWakes()
        {
            // A body of eight triangles.
            var vertices = new Vector3[24];
            var triangles = new int[24];
            for (int i = 0; i < 24; i++)
            {
                vertices[i] = new Vector3(i, i % 3, 0.0f);
                triangles[i] = i;
            }
            var whole = new Mesh { vertices = vertices, triangles = triangles };
            var body = new GameObject("Skin");
            var shoes = new GameObject("Shoes");
            var shirt = new GameObject("Shirt");
            _made.AddRange(new Object[] { whole, body, shoes, shirt });
            var skin = body.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = whole;
            byte[] underTheShoes = { 0b00001111 }, underTheShirt = { 0b00110000 };

            WornBodyCover.HideUnderShoes(skin, shoes, underTheShoes, 8);
            Assert.AreEqual(4, skin.sharedMesh.triangles.Length / 3, "awake, the feet are still drawn under the shoes");
            Mesh shod = skin.sharedMesh;

            // Asleep: the shoes come off (they are going, and the body with them, or it is not), and nothing is cut for it.
            body.SetActive(false);
            WornBodyCover.Show(skin, shoes);
            Assert.AreSame(shod, skin.sharedMesh, "a sleeping body's skin was cut again for shoes that came off it");
            Assert.AreSame(whole, WornBodyCover.Whole(skin), "the body's whole mesh is not known while it sleeps");
            // A shirt put on it meanwhile waits too.
            WornBodyCover.Hide(skin, shirt, underTheShirt, 8);
            Assert.AreSame(shod, skin.sharedMesh);

            body.SetActive(true);
            yield return null;
            Assert.AreEqual(6, skin.sharedMesh.triangles.Length / 3, "woken, the body is not drawn by what it wears now: bare feet, under a shirt");
            WornBodyCover.Show(skin, shirt);
            Assert.AreSame(whole, skin.sharedMesh, "undressed, the body is not whole again");
        }
    }
}
