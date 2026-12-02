using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace CityX.ViewEditor
{
    /// <summary>
    /// SHADER VARIANTS THE GAME NEVER DRAWS WITH, LEFT OUT OF THE BUILD (owner, 2026-12-01: "see if you can eliminate some amount of the thousands of
    /// shaders without affecting how good the ingame graphics look"). URP's own stripping keeps every post-processing keyword some volume profile
    /// or camera could switch on; these two nothing in the game switches on, so their variants are dead weight:
    /// - <c>_DITHERING</c>: a camera's Dithering box; no camera of ours has it (UnusedShaderVariantsTests checks every scene and prefab).
    /// - <c>_DISTORTION</c>: Lens Distortion; only URP's default profile carries it, at intensity 0, which leaves it off.
    /// (The LOD cross-fade variants are gone by the pipeline asset itself: the city has no LOD groups.)
    /// </summary>
    public sealed class UnusedShaderVariants : IPreprocessShaders
    {
        public const string UberPost = "Hidden/Universal Render Pipeline/UberPost";

        public static readonly string[] NeverOn = { "_DITHERING", "_DISTORTION" };

        public int callbackOrder => 100;   // after URP's own stripping

        /// <summary>Whether a variant of <paramref name="shaderName"/> with <paramref name="keywords"/> is never drawn with.</summary>
        public static bool IsUnused(string shaderName, IEnumerable<string> keywords)
        {
            if (shaderName != UberPost)
            {
                return false;
            }
            foreach (string keyword in keywords)
            {
                if (System.Array.IndexOf(NeverOn, keyword) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (shader.name != UberPost)
            {
                return;
            }
            for (int i = data.Count - 1; i >= 0; i--)
            {
                var names = new List<string>();
                foreach (ShaderKeyword keyword in data[i].shaderKeywordSet.GetShaderKeywords())
                {
                    names.Add(keyword.name);
                }
                if (IsUnused(shader.name, names))
                {
                    data.RemoveAt(i);
                }
            }
        }
    }
}
