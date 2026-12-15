using System.Collections;
using System.Linq;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>A head with a premade mouth comes off with it, and breaks into pieces of it: it is the head's own mesh (FaceMouth).</summary>
    public sealed partial class DismembermentPlayTests
    {
        private static readonly FaceLook Grinning = new FaceLook { Mouth = Mouths.Grin, Teeth = Mouths.Ivory };

        [UnityTest]
        public IEnumerator ACutOffHeadKeepsItsGrin()
        {
            GameObject body = Body(Vector3.zero);
            FaceMouth.Wear(body, Grinning);
            yield return Stand(body);
            Kill(body, BonePoint(body, HumanBodyBones.Neck, HumanBodyBones.Head, 1.4f), 60.0f, edged: true);
            GameObject flying = body.GetComponent<Dismemberer>().LastPiece;
            Assert.IsNotNull(flying, "the head was not cut off");
            Renderer head = Named(flying, BodySurface.HeadName);
            Assert.IsNotNull(head, "the cut-off head is not there");
            Assert.AreEqual(2, head.sharedMaterials.Length, "the cut-off head lost its teeth");
            Assert.AreEqual(2, head.GetComponent<MeshFilter>().sharedMesh.subMeshCount);
        }

        [UnityTest]
        public IEnumerator ABurstHeadsTeethFlyWithIt()
        {
            GameObject body = Body(Vector3.zero);
            FaceMouth.Wear(body, Grinning);
            yield return Stand(body);
            Material teeth = Skull(body).sharedMaterials[1];
            Kill(body, BonePoint(body, HumanBodyBones.Neck, HumanBodyBones.Head, 1.4f), 60.0f, edged: false);
            Assert.AreEqual(Dismemberment.Burst, body.GetComponent<Dismemberer>().Last);
            Assert.IsTrue(Object.FindObjectsByType<GoreChunk>(FindObjectsSortMode.None)
                .Any(chunk => chunk.GetComponentsInChildren<Renderer>(true).Any(r => r.sharedMaterials.Any(m => m != null && m.mainTexture == teeth.mainTexture))),
                "no piece of the head has its teeth");
        }
    }
}
