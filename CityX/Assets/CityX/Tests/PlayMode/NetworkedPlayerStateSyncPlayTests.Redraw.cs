using System.Collections;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    // A look redrawn in the middle of a game: the others were told of it once, as the body joined, and saw the old one until they left.
    public sealed partial class NetworkedPlayerStateSyncPlayTests
    {
        [UnityTest]
        public IEnumerator ALookRedrawnInTheGameShowsOnAnotherPlayersCopy()
        {
#if UNITY_EDITOR
            PlaySession.Begin(new CharacterSave { Name = "Tester", HairStyle = CharacterHair.Hyde }, false);
            yield return StartTwoPlayers();
            var copyHair = _aOnB.GetComponentInChildren<CharacterHair>(true);
            yield return WaitUntil(() => copyHair.Style == CharacterHair.Hyde, "the look player A came in with to arrive");

            var identity = _aOnA.GetComponent<CharacterIdentity>();
            identity.Character.HairStyle = CharacterHair.SpikeX;
            identity.Character.Species = Species.Lizard;
            identity.ApplyLook(identity.Character);
            yield return WaitUntil(() => copyHair.Style == CharacterHair.SpikeX, "the new hair to show on player A's copy");
            Assert.AreEqual(Species.Lizard, SpeciesBody.Of(_aOnB.gameObject), "the new species did not come with it");
#else
            Assert.Ignore("needs the editor to load the networked player prefab.");
            yield break;
#endif
        }
    }
}
