using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// What the server passes on without a look (bug hunt M14, 2026-11-06): a player's look is kept for every player who joins, so it must be
    /// one a character could have; a real one always passes.
    /// </summary>
    public sealed class RelayChecksTests
    {
        private static readonly Color Skin = new Color(0.8f, 0.6f, 0.5f);
        private static readonly Color Brown = new Color(0.35f, 0.2f, 0.1f);

        [Test]
        public void ARealLookPasses()
        {
            Assert.IsTrue(NetworkedPlayerIdentity.AppearanceIsSane("dood", Skin, CharacterHair.SpikeX, Brown, null, null, FaceLook.None, new byte[15000]), "a saved character's look");
            Assert.IsTrue(NetworkedPlayerIdentity.AppearanceIsSane("bald", Skin, CharacterHair.None, Brown, null, null, FaceLook.None, null), "a bald unpainted one");
            Assert.IsTrue(NetworkedPlayerIdentity.AppearanceIsSane("old save", Skin, "", Brown, null, null, FaceLook.None, new byte[0]), "an old save with no hairstyle written");
            Assert.IsTrue(NetworkedPlayerIdentity.AppearanceIsSane(new string('a', CharacterSave.MaximumNameLength), Skin, CharacterHair.Hyde, Brown, null, null, FaceLook.None, null),
                "a name as long as a character's may be");
            foreach (string style in CharacterHair.ValidStyles)
            {
                Assert.IsTrue(NetworkedPlayerIdentity.AppearanceIsSane("x", Skin, style, Brown, null, null, FaceLook.None, null), $"the hairstyle {style}");
            }
            foreach (string beard in CharacterHair.ValidBeards)
            {
                Assert.IsTrue(NetworkedPlayerIdentity.AppearanceIsSane("x", Skin, CharacterHair.Hyde, Brown, beard, null, FaceLook.None, null), $"the beard {beard}");
            }
            foreach (Species.Entry species in Species.All)
            {
                Assert.AreEqual(species.Playable, NetworkedPlayerIdentity.AppearanceIsSane("x", Skin, CharacterHair.Hyde, Brown, null, species.Key, FaceLook.None, null),
                    $"the species {species.Key}: only those that can be played yet");
            }
            foreach (FacePart mouth in Mouths.All)
            {
                Assert.IsTrue(WithMouth(mouth.Key, Species.Lizard, Mouths.Ivory), $"the mouth {mouth.Key}");
            }
            foreach (FacePart eyes in Eyes.All)
            {
                Assert.IsTrue(WithFace(new FaceLook { Eyes = eyes.Key }, Species.Robot), $"the eyes {eyes.Key}");
            }
            foreach (FacePart nose in Noses.All)
            {
                Assert.IsTrue(WithFace(new FaceLook { Nose = nose.Key }, Species.Plastivore), $"the nose {nose.Key}");
            }
            foreach (FacePart pupil in Pupils.All)
            {
                Assert.IsTrue(WithFace(new FaceLook { Eyes = Eyes.Round, PupilShape = pupil.Key, DrawnPupil = new string('A', Pupils.LongestDrawing) }, Species.Human), $"the pupil {pupil.Key}");
            }
            Assert.IsTrue(WithMouth(null, null, default), "a look from before there were mouths");
        }

        [Test]
        public void AnImpossibleLookIsNotPassedOn()
        {
            Assert.IsFalse(NetworkedPlayerIdentity.AppearanceIsSane("x", Skin, CharacterHair.Hyde, Brown, null, null, FaceLook.None, new byte[NetworkedPlayerIdentity.MaxPaintBytes + 1]),
                "paint bigger than any could be");
            Assert.IsFalse(NetworkedPlayerIdentity.AppearanceIsSane(new string('a', CharacterSave.MaximumNameLength + 1), Skin, CharacterHair.Hyde, Brown, null, null, FaceLook.None, null),
                "a name longer than a character's may be");
            Assert.IsFalse(NetworkedPlayerIdentity.AppearanceIsSane("x", Skin, "not a hairstyle", Brown, null, null, FaceLook.None, null), "a hairstyle the game does not have");
            Assert.IsFalse(NetworkedPlayerIdentity.AppearanceIsSane("x", Skin, CharacterHair.Hyde, Brown, "not a beard", null, FaceLook.None, null), "a beard the game does not have");
            Assert.IsFalse(NetworkedPlayerIdentity.AppearanceIsSane("x", Skin, CharacterHair.Hyde, Brown, null, "not a species", FaceLook.None, null), "a species the game does not have");
            Assert.IsFalse(NetworkedPlayerIdentity.AppearanceIsSane("x", new Color(float.NaN, 0.0f, 0.0f), CharacterHair.Hyde, Brown, null, null, FaceLook.None, null), "a broken skin colour");
            Assert.IsFalse(WithMouth("not a mouth", Species.Human, Mouths.Ivory), "a mouth the game does not have");
            Assert.IsFalse(WithMouth(Mouths.Grin, Species.Robot, Mouths.Ivory), "a mouth its species cannot have");
            Assert.IsFalse(WithMouth(Mouths.Grin, Species.Human, new Color(1.0f, float.PositiveInfinity, 1.0f)), "teeth of a broken colour");
            Assert.IsFalse(WithFace(new FaceLook { Nose = "not a nose" }, Species.Human), "a nose the game does not have");
            Assert.IsFalse(WithFace(new FaceLook { Nose = Noses.Slits }, Species.Cyclops), "a nose its species cannot have");
            Assert.IsFalse(WithFace(new FaceLook { Eyes = "not eyes" }, Species.Human), "eyes the game does not have");
            Assert.IsFalse(WithFace(new FaceLook { Eyes = Eyes.Round }, Species.Cyclops), "eyes its species cannot have");
            Assert.IsFalse(WithFace(new FaceLook { Eyes = Eyes.Round, Pupil = new Color(float.NaN, 0.0f, 0.0f) }, Species.Human), "a pupil of a broken colour");
            Assert.IsFalse(WithFace(new FaceLook { Eyes = Eyes.Round, PupilShape = Pupils.Iris, Iris = new Color(0.0f, float.NaN, 0.0f, 1.0f) }, Species.Human), "an iris of a broken colour");
            Assert.IsFalse(WithFace(new FaceLook { Eyes = Eyes.Round, EyeWhite = new Color(0.0f, 0.0f, float.NaN, 1.0f) }, Species.Human), "a white of a broken colour");
            Assert.IsFalse(WithFace(new FaceLook { Eyes = Eyes.Round, PupilShape = "not a pupil" }, Species.Human), "a pupil the game does not have");
            Assert.IsFalse(WithFace(new FaceLook { Eyes = Eyes.Round, PupilShape = Pupils.Drawn, DrawnPupil = new string('A', Pupils.LongestDrawing + 1) }, Species.Human), "a drawing longer than any is");
        }

        private static bool WithMouth(string mouth, string species, Color teeth) => WithFace(new FaceLook { Mouth = mouth, Teeth = teeth }, species);

        private static bool WithFace(FaceLook face, string species)
        {
            return NetworkedPlayerIdentity.AppearanceIsSane("x", Skin, CharacterHair.Hyde, Brown, null, species, face, null);
        }
    }
}
