using System.Collections;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>A cyclops's eyeball comes off as a head does, its iris on it, and bursts as one.</summary>
    public sealed partial class DismembermentPlayTests
    {
        [UnityTest]
        public IEnumerator ACutOffEyeballKeepsItsIris()
        {
            GameObject body = Body(Vector3.zero);
            SpeciesBody.Wear(body, Species.Cyclops);
            yield return Stand(body);
            Kill(body, BonePoint(body, HumanBodyBones.Neck, HumanBodyBones.Head, 1.4f), 60.0f, edged: true);
            GameObject flying = body.GetComponent<Dismemberer>().LastPiece;
            Assert.IsNotNull(flying, "the eyeball was not cut off");
            Renderer ball = Named(flying, BodySurface.HeadName), iris = Named(flying, EyeBall.IrisName);
            Assert.IsNotNull(ball, "the cut-off eyeball is not there");
            Assert.IsNotNull(iris, "the cut-off eyeball lost its iris");
            Assert.Less(Vector3.Distance(ball.transform.position, iris.transform.position), 0.01f, "the iris is not on the ball");
        }

        [UnityTest]
        public IEnumerator ABurstEyeballTakesItsIrisWithIt()
        {
            GameObject body = Body(Vector3.zero);
            SpeciesBody.Wear(body, Species.Cyclops);
            yield return Stand(body);
            Kill(body, BonePoint(body, HumanBodyBones.Neck, HumanBodyBones.Head, 1.4f), 60.0f, edged: false);
            Assert.AreEqual(Dismemberment.Burst, body.GetComponent<Dismemberer>().Last);
            Renderer iris = Named(body, EyeBall.IrisName);
            Assert.IsTrue(iris == null || !iris.enabled || iris.forceRenderingOff || !iris.gameObject.activeInHierarchy, "the iris hangs in the air where the head was");
            Assert.GreaterOrEqual(PiecesOf(EyeBall.IrisName, out _), 1, "no piece of the burst eyeball has its iris");
        }
    }
}
