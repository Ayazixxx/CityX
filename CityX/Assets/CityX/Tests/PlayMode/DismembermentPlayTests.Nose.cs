using System.Collections;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>A head with a premade nose comes off with it, and bursts with it (FaceNose).</summary>
    public sealed partial class DismembermentPlayTests
    {
        [UnityTest]
        public IEnumerator AHeadKeepsItsNoseCutOffOrBurst([Values] bool cutOff, [Values(Noses.Slits, Noses.Human)] string nose)
        {
            GameObject body = Body(Vector3.zero);
            FaceParts.Wear(body, new FaceLook { Nose = nose });
            yield return Stand(body);
            Kill(body, BonePoint(body, HumanBodyBones.Neck, HumanBodyBones.Head, 1.4f), 60.0f, edged: cutOff);
            string[] pieces = nose == Noses.Human ? new[] { FaceNose.NoseName, BodySurface.NoseName } : new[] { FaceNose.NoseName };
            if (cutOff)
            {
                foreach (string piece in pieces) Assert.IsNotNull(Named(body.GetComponent<Dismemberer>().LastPiece, piece), "the cut-off head lost its nose");
                yield break;
            }
            Assert.AreEqual(Dismemberment.Burst, body.GetComponent<Dismemberer>().Last);
            foreach (string piece in pieces)
            {
                Renderer left = Named(body, piece);
                Assert.IsTrue(left == null || !left.enabled || left.forceRenderingOff || !left.gameObject.activeInHierarchy, "the nose hangs in the air where the head was");
                Assert.GreaterOrEqual(PiecesOf(piece, out _), 1, "no piece of the burst head has its nose");
            }
        }
    }
}
