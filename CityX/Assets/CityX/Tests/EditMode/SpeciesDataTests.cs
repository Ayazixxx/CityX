using System.Collections.Generic;
using System.IO;
using System.Linq;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The species (docs/SPECIES.md) as data: the list, what a save keeps of it, and the files their models come in, which name the body's points
    /// and triangles by number and so have to be made again whenever the body is.
    /// </summary>
    public sealed class SpeciesDataTests
    {
        private const string BodyPath = "Assets/CityX/Character/FusedBody.asset";

        private static Mesh Body => AssetDatabase.LoadAssetAtPath<Mesh>(BodyPath);

        private static SpeciesBodyData DataOf(string name)
        {
            SpeciesBodyData data = SpeciesBodyData.Load("Species/" + name + "Body");
            Assert.IsNotNull(data, $"{name}'s body is not in the game's resources, or cannot be read");
            return data;
        }

        private static Matrix4x4[] NoBinds(SpeciesBodyData data) => Enumerable.Repeat(Matrix4x4.identity, data.BodyBones.Length + data.TailBones).ToArray();

        [Test]
        public void ThoseWithABodyOfTheirOwnCanBePlayedAndTheRestAreStillToCome()
        {
            CollectionAssert.AreEqual(new[] { Species.Human, Species.Lizard, Species.Plastivore, Species.Robot, Species.Cyclops, Species.Cactarian, Species.Phantom, Species.Beast },
                Species.All.Where(s => s.Playable).Select(s => s.Key));
            CollectionAssert.AllItemsAreUnique(Species.All.Select(s => s.Key));
            Assert.Greater(Species.All.Count(s => !s.Playable), 0, "nothing is shown as coming soon");
            Assert.AreEqual(Species.Lizard, Species.OrHuman(Species.Lizard));
            foreach (string unknown in new[] { null, "", "angel", "dragon" })
            {
                Assert.AreEqual(Species.Human, Species.OrHuman(unknown), $"'{unknown}' can be played");
            }
        }

        [Test]
        public void ASaveFromBeforeThereWereSpeciesIsHumanAndOneWithAnUnknownKeyIsMadeSo()
        {
            var old = new CharacterSave { Name = "Old" };
            JsonUtility.FromJsonOverwrite("{\"Name\":\"Old\"}", old);
            Assert.AreEqual(Species.Human, old.Species);

            var strange = new CharacterSave { Name = "Strange", Species = "dragon" };
            Assert.IsTrue(strange.Repair(), "an unknown species was left in the save");
            Assert.AreEqual(Species.Human, strange.Species);
            var robot = new CharacterSave { Name = "Robot", Species = Species.Robot };
            robot.Repair();
            Assert.AreEqual(Species.Robot, robot.Species, "repairing a save changed what it is");
        }

        [Test]
        public void TheModelsWereMadeFromTheBodyTheGameHas([Values("Lizard", "Robot", "Cyclops", "Plastivore", "Cactarian", "Phantom", "Beast")] string name)
        {
            Assert.IsTrue(DataOf(name).Fits(Body), $"the body was rebuilt and {name}'s files were not: run its build.sh in SourceArt");
        }

        /// <summary>Clothes hide the skin triangle by triangle, by number, so a species' skin must have the body's, each where it was in the paint.</summary>
        [Test]
        public void ASpeciesSkinHasTheBodysTrianglesInTheBodysOrderWithTheBodysPaint([Values("Lizard", "Robot", "Cyclops", "Plastivore", "Cactarian", "Beast")] string name)
        {
            Mesh body = Body, skin = DataOf(name).BodyFrom(body);
            int[] ours = body.triangles, theirs = skin.triangles;
            Vector2[] paint = body.uv, theirPaint = skin.uv;
            BoneWeight[] weights = body.boneWeights, theirWeights = skin.boneWeights;
            Assert.AreEqual(ours.Length, theirs.Length);
            for (int c = 0; c < ours.Length; c++)
            {
                if (paint[ours[c]] != theirPaint[theirs[c]] || !weights[ours[c]].Equals(theirWeights[theirs[c]]))
                {
                    Assert.Fail($"corner {c % 3} of triangle {c / 3} has another place in the paint, or other bones");
                }
            }
            CollectionAssert.AreEqual(body.bindposes, skin.bindposes);
        }

        [Test]
        public void TheLizardsFingertipsAreDrawnOutAndItsTailHasEightBones()
        {
            SpeciesBodyData data = DataOf("Lizard");
            Mesh body = Body;
            Assert.Greater(data.BodyFrom(body).bounds.size.y, 0.0f);
            Assert.Greater(Reach(data.BodyFrom(body)), Reach(body) + 0.01f, "its fingers are no longer than a human's");
            Assert.AreEqual(8, data.TailBones);
            Assert.IsEmpty(data.PartsLieBy, "clothes would hide pieces of the tail");
            Mesh tail = data.Parts(NoBinds(data));
            Assert.Less(tail.bounds.min.z, -0.8f, "the tail does not reach behind it");
        }

        /// <summary>How far down the lowest point of a hand hangs: the body is modelled with its arms down.</summary>
        private static float Reach(Mesh body)
        {
            float lowest = float.MaxValue;
            foreach (Vector3 point in body.vertices)
            {
                if (Mathf.Abs(point.x) > 0.36f) lowest = Mathf.Min(lowest, point.y);
            }
            return -lowest;
        }

        [Test]
        public void TheRobotsShellsEachLieByATriangleOfTheBodyAndKeepItsShape()
        {
            SpeciesBodyData data = DataOf("Robot");
            Mesh body = Body, parts = data.Parts(NoBinds(data));
            Assert.AreEqual(0, data.TailBones);
            Assert.AreEqual(parts.triangles.Length / 3, data.PartsLieBy.Length);
            Assert.That(data.PartsLieBy.Min(), Is.GreaterThanOrEqualTo(0));
            Assert.That(data.PartsLieBy.Max(), Is.LessThan(data.TriangleCount));
            Assert.IsTrue(parts.vertices.All(p => p.x > body.bounds.min.x - 0.08f && p.x < body.bounds.max.x + 0.08f
                && p.y > body.bounds.min.y - 0.02f && p.y < body.bounds.max.y + 0.08f), "a piece of it stands well outside our own body's shape");
            CollectionAssert.IsSubsetOf(data.BodyBones, SharedBones(), "it is skinned to a bone the body has not got");
        }

        private static IEnumerable<string> SharedBones()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab");
            return BodySurface.Skin(player.transform).bones.Select(b => b.name);
        }

        [Test]
        public void ARobotStartsShinyMetalAndALizardGreen()
        {
            SpeciesPaint robot = SpeciesPaint.Of(Species.Robot), lizard = SpeciesPaint.Of(Species.Lizard);
            Assert.IsNotNull(robot.Finish, "the robot's paint has no finish");
            Assert.Greater(robot.Finish.Count(t => t.r > 200), robot.Finish.Length / 10, "hardly any of the robot is bare metal");
            Assert.Greater(lizard.Texels.Count(t => t.g > t.r && t.g > t.b), lizard.Texels.Length / 4, "the lizard is not green");
            Assert.AreSame(SpeciesPaint.Of(Species.Human), SpeciesPaint.Of("nobody knows this one"));
        }

        /// <summary>The built game keeps only the versions of the body's shader some material asks for: this one asks for the player's with scales.</summary>
        [Test]
        public void TheBuiltGameKeepsThePlayersShaderWithScales()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab");
            Material skin = BodySurface.Skin(player.transform).sharedMaterial;
            var scales = Resources.Load<Material>("Species/LizardScales");
            Assert.IsNotNull(scales);
            Assert.AreSame(skin.shader, scales.shader);
            CollectionAssert.AreEquivalent(skin.shaderKeywords.Append(SpeciesBody.ScalesKeyword), scales.shaderKeywords,
                "give LizardScales.mat the keywords of the player's skin, and the scales");
            Assert.IsNotNull(Resources.Load<Texture2D>("Species/LizardScales"), "the scales picture is not in the game's resources");
        }

        [Test]
        public void AFileThatIsNotOneIsRefused()
        {
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("not in a form this game reads"));
            Assert.IsNull(SpeciesBodyData.Read(File.ReadAllBytes("Assets/CityX/Character/Resources/Species/LizardPaint.bytes")));
        }
    }
}
