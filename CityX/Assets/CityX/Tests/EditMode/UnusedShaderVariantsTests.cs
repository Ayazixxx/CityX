using System.IO;
using CityX.ViewEditor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CityX.Tests
{
    /// <summary>
    /// The shader variants left out of the build (UnusedShaderVariants, and the pipeline asset's LOD cross-fade off: owner, 2026-12-01, "see if you
    /// can eliminate some amount of the thousands of shaders without affecting how good the ingame graphics look") stay ones nothing draws with:
    /// should a camera dither, a profile distort or a LOD group appear, these fail before the build loses what it needs.
    /// </summary>
    public sealed class UnusedShaderVariantsTests
    {
        [Test]
        public void OnlyThePostShadersDitheringAndDistortionVariantsAreLeftOut()
        {
            Assert.IsTrue(UnusedShaderVariants.IsUnused(UnusedShaderVariants.UberPost, new[] { "_BLOOM_HQ", "_DITHERING" }));
            Assert.IsTrue(UnusedShaderVariants.IsUnused(UnusedShaderVariants.UberPost, new[] { "_DISTORTION" }));
            Assert.IsFalse(UnusedShaderVariants.IsUnused(UnusedShaderVariants.UberPost, new[] { "_BLOOM_HQ", "_FILM_GRAIN", "_CHROMATIC_ABERRATION" }));
            Assert.IsFalse(UnusedShaderVariants.IsUnused("CityX/Lit", new[] { "_DITHERING" }), "another shader's variants are touched");
        }

        [Test]
        public void NoCameraDithers()
        {
            foreach (string file in GameAssetFiles("*.unity", "*.prefab"))
            {
                StringAssert.DoesNotContain("m_Dithering: 1", File.ReadAllText(file), $"{file} has a dithering camera: its variants are stripped (UnusedShaderVariants)");
            }
            foreach (string file in GameAssetFiles("*.cs"))
            {
                StringAssert.DoesNotContain(".dithering = true", File.ReadAllText(file), $"{file} turns a camera's dithering on: its variants are stripped");
            }
        }

        [Test]
        public void NoProfileDistortsTheLens()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:VolumeProfile", new[] { "Assets" }))
            {
                var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(AssetDatabase.GUIDToAssetPath(guid));
                if (profile != null && profile.TryGet(out LensDistortion distortion) && distortion.active)
                {
                    Assert.AreEqual(0.0f, distortion.intensity.value, $"{profile.name} distorts the lens: its variants are stripped (UnusedShaderVariants)");
                }
            }
        }

        [Test]
        public void NothingCrossFadesBetweenLevelsOfDetail()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            Assert.IsFalse(pipeline.enableLODCrossFade, "the LOD cross-fade variants are back in every lit shader");
            foreach (string file in GameAssetFiles("*.unity", "*.prefab"))
            {
                StringAssert.DoesNotContain("LODGroup:", File.ReadAllText(file), $"{file} has a LOD group: turn the pipeline's LOD cross-fade back on");
            }
            foreach (string file in GameAssetFiles("*.cs"))
            {
                StringAssert.DoesNotContain("AddComponent<LODGroup>", File.ReadAllText(file), $"{file} makes a LOD group: turn the pipeline's LOD cross-fade back on");
            }
        }

        private static string[] GameAssetFiles(params string[] patterns)
        {
            var files = new System.Collections.Generic.List<string>();
            foreach (string pattern in patterns)
            {
                foreach (string file in Directory.GetFiles(Path.Combine(Application.dataPath, "CityX"), pattern, SearchOption.AllDirectories))
                {
                    if (!file.Replace('\\', '/').Contains("/Tests/"))   // (this file names what it looks for)
                    {
                        files.Add(file);
                    }
                }
            }
            return files.ToArray();
        }
    }
}
