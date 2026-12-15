using System.Collections;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>A cyclops's eyeball comes off as a head does, its iris on it, and bursts as one; and so does a head with premade eyes.</summary>
    public sealed partial class DismembermentPlayTests
    {
        /// <summary>A body whose eyes are a cyclops's one or a premade pair, and the name of what they are drawn by.</summary>
        private GameObject WithEyes(bool cyclops, out string drawnBy)
        {
            GameObject body = Body(Vector3.zero);
            if (cyclops) SpeciesBody.Wear(body, Species.Cyclops);
            else FaceParts.Wear(body, new FaceLook { Eyes = Eyes.Round });
            drawnBy = cyclops ? EyeBall.IrisName : FaceEyes.EyesName;
            return body;
        }

        [UnityTest]
        public IEnumerator ACutOffHeadKeepsItsEyes([Values] bool cyclops)
        {
            GameObject body = WithEyes(cyclops, out string drawnBy);
            yield return Stand(body);
            Kill(body, BonePoint(body, HumanBodyBones.Neck, HumanBodyBones.Head, 1.4f), 60.0f, edged: true);
            GameObject flying = body.GetComponent<Dismemberer>().LastPiece;
            Assert.IsNotNull(flying, "the head was not cut off");
            Renderer head = Named(flying, BodySurface.HeadName), eyes = Named(flying, drawnBy);
            Assert.IsNotNull(head, "the cut-off head is not there");
            Assert.IsNotNull(eyes, "the cut-off head lost its eyes");
            Assert.Less(Vector3.Distance(head.transform.position, eyes.transform.position), 0.01f, "the eyes are not on the head");
        }

        [UnityTest]
        public IEnumerator ABurstHeadTakesItsEyesWithIt([Values] bool cyclops)
        {
            GameObject body = WithEyes(cyclops, out string drawnBy);
            yield return Stand(body);
            Kill(body, BonePoint(body, HumanBodyBones.Neck, HumanBodyBones.Head, 1.4f), 60.0f, edged: false);
            Assert.AreEqual(Dismemberment.Burst, body.GetComponent<Dismemberer>().Last);
            Renderer eyes = Named(body, drawnBy);
            Assert.IsTrue(eyes == null || !eyes.enabled || eyes.forceRenderingOff || !eyes.gameObject.activeInHierarchy, "the eyes hang in the air where the head was");
            Assert.GreaterOrEqual(PiecesOf(drawnBy, out _), 1, "no piece of the burst head has its eyes");
        }
    }
}
