using System.Globalization;
using System.IO;
using System.Text;
using CityX.Character;
using UnityEditor;
using UnityEngine;

namespace CityX.UIEditor
{
    /// <summary>
    /// The hobos' hairstyles and the fitted cap as worn, for trimming by hand in Blender (owner, 2026-12-01: "I want to trim the hair poking
    /// through the cap hat can you set something up in blender where its in the position it is in ingame ... do each of the hairstyles the hobos
    /// have"). Each is written as an OBJ in the head bone's frame (the head's centre at the origin, its face to +Z), placed by its fit in force,
    /// with the head and the cap beside them, into SourceArt/HairUnderCap/. Blender's OBJ import (forward -Z, up Y) puts them as the game has them.
    /// </summary>
    public static class HairUnderCapExport
    {
        public const string Folder = "SourceArt/HairUnderCap";

        /// <summary>Every style a hobo wears (Character/NpcLooks), once each.</summary>
        public static readonly string[] HoboStyles =
        {
            CharacterHair.KickHair, CharacterHair.Dreads, CharacterHair.Hair1, CharacterHair.Hyde, CharacterHair.SpikeX, CharacterHair.IdkNeedsWork,
        };

        [MenuItem("CityX/Export Hobo Hair Under The Cap")]
        public static void Export()
        {
            Directory.CreateDirectory(Folder);
            Write("head", HeadMesh.Build(), Matrix4x4.identity);
            Write("fitted_cap", CityX.WearablesEditor.FittedCapBuilder.BuildMesh(), Matrix4x4.identity);
            foreach (string style in HoboStyles)
            {
                Mesh mesh = HairAssets.MeshFor(style);
                CharacterHair.Fit fit = CharacterHair.CurrentFit(style, mesh.bounds);
                Write("hair_" + style, mesh, Matrix4x4.TRS(fit.Position, Quaternion.Euler(fit.Euler), fit.Scale));
            }
            Debug.Log($"CityX: the head, the cap and {HoboStyles.Length} hairstyles written to {Folder}");
        }

        /// <summary>An OBJ of the mesh moved by <paramref name="place"/>, mirrored in x into the right-handed frame OBJ files use.</summary>
        private static void Write(string name, Mesh mesh, Matrix4x4 place)
        {
            var text = new StringBuilder();
            text.AppendLine("o " + name);
            foreach (Vector3 vertex in mesh.vertices)
            {
                Vector3 v = place.MultiplyPoint3x4(vertex);
                text.AppendLine(string.Format(CultureInfo.InvariantCulture, "v {0:0.######} {1:0.######} {2:0.######}", -v.x, v.y, v.z));
            }
            int[] triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                // Mirrored, so each triangle's corners go the other way round to keep it facing out.
                text.AppendLine($"f {triangles[i] + 1} {triangles[i + 2] + 1} {triangles[i + 1] + 1}");
            }
            File.WriteAllText(Path.Combine(Folder, name + ".obj"), text.ToString());
        }
    }
}
