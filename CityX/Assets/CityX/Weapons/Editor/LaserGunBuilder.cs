using System.Collections.Generic;
using CityX.CharacterEditor;
using CityX.Weapons;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>
    /// Builds the laser pistol's and the laser rifle's prefabs (owner, 2026-12-14: "make a basic laser pistol and then laser rifle that is like an
    /// automatic rifle"). The models are our own designs, made in Blender about the Glock's and the AK-47's holds (CityX/SourceArt/Laser/
    /// laser_model.py), so those guns' reloads play on them; the shot is made by laser_sound.py beside it. See FirearmBuilder for how a model
    /// becomes a prefab and FirearmProfile.LaserPistol and LaserRifle for how they fire.
    /// </summary>
    public static class LaserGunBuilder
    {
        public const string PistolPath = "Assets/CityX/Weapons/LaserPistol.prefab";
        public const string RiflePath = "Assets/CityX/Weapons/LaserRifle.prefab";
        public const string ShotSoundPath = "Assets/CityX/Weapons/Audio/laser_shot.wav";

        /// <summary>The Blender materials' looks: a pale shell, dark workings, steel, and the light in its seams, its cell and its lens.</summary>
        public static readonly Dictionary<string, FirearmBuilder.Finish> Finishes = new Dictionary<string, FirearmBuilder.Finish>
        {
            ["LaserShell"] = new FirearmBuilder.Finish(new Color(0.66f, 0.68f, 0.71f), 0.1f, 0.5f),
            ["LaserDark"] = new FirearmBuilder.Finish(new Color(0.09f, 0.095f, 0.11f), 0.3f, 0.45f),
            ["LaserMetal"] = new FirearmBuilder.Finish(new Color(0.34f, 0.36f, 0.40f), 0.45f, 0.55f),
            ["LaserGlow"] = new FirearmBuilder.Finish(new Color(0.8f, 0.02f, 0.015f), 0.0f, 0.5f, glow: 1.1f),
        };

        [MenuItem("CityX/Rebuild Laser Pistol")]
        public static GameObject BuildPistol()
        {
            return FirearmBuilder.Build("Assets/CityX/Weapons/LaserPistol.glb", PistolPath, "Assets/CityX/Weapons/LaserPistolMeshes", "LaserPistol", "LaserPistol",
                FirearmProfile.LaserPistol(), Finishes, ShotSoundPath);
        }

        [MenuItem("CityX/Rebuild Laser Rifle")]
        public static GameObject BuildRifle()
        {
            return FirearmBuilder.Build("Assets/CityX/Weapons/LaserRifle.glb", RiflePath, "Assets/CityX/Weapons/LaserRifleMeshes", "LaserRifle", "LaserRifle",
                FirearmProfile.LaserRifle(), Finishes, ShotSoundPath);
        }

        /// <summary>One of the guns' materials, for what goes with them (their cells on the ground: AmmoBuilder).</summary>
        public static Material Material(string name) => FirearmBuilder.MaterialFor(name, Finishes);
    }
}
