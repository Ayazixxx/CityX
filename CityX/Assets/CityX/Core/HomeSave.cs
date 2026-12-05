using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CityX.Core
{
    /// <summary>A piece of furniture put down in a claimed room, and what is kept in it (docs/HOMES.md).</summary>
    [Serializable]
    public sealed class HomePiece
    {
        /// <summary>Its number in its home, never used twice there.</summary>
        public int Id;

        public string ItemId = string.Empty;

        /// <summary>Where it stands in the building's frame (x, z from its centre), and how it is turned in it, degrees.</summary>
        public float X, Z, Yaw;

        public List<BagEntry> Stored = new List<BagEntry>();
    }

    /// <summary>A claimed room: which one, whose, and the furniture in it.</summary>
    [Serializable]
    public sealed class HomeSave
    {
        /// <summary>
        /// The world it is in, as World's CitySeed.SavedKey numbers it: the seed, with which laying-out of that seed's city (another seed
        /// is another city, and so is the same seed laid out anew: this room is not where it was).
        /// </summary>
        public int Seed;

        public int Building, Floor, Room;

        /// <summary>The character whose home it is (CharacterSave.Id), and their name for others to read.</summary>
        public string OwnerId = string.Empty;

        public string OwnerName = string.Empty;

        public int NextPiece = 1;

        public List<HomePiece> Pieces = new List<HomePiece>();
    }

    /// <summary>Every home on a server, in one file beside its characters. Homes of other world seeds are kept in it untouched.</summary>
    public sealed class HomeFile
    {
        public const string FileName = "homes.json";

        [Serializable]
        private sealed class Content
        {
            public List<HomeSave> Homes = new List<HomeSave>();
        }

        private readonly string _path;

        public HomeFile(string directory)
        {
            _path = Path.Combine(directory, FileName);
        }

        public List<HomeSave> Load()
        {
            if (!File.Exists(_path))
            {
                return new List<HomeSave>();
            }
            try
            {
                return JsonUtility.FromJson<Content>(File.ReadAllText(_path))?.Homes ?? new List<HomeSave>();
            }
            catch (Exception error)
            {
                // Set aside, not written over: what players kept is in it.
                string aside = _path + ".unreadable";
                Debug.LogError($"CityX: could not read {_path} -- {error.Message}. Kept as {aside}.");
                File.Copy(_path, aside, overwrite: true);
                return new List<HomeSave>();
            }
        }

        public void Save(List<HomeSave> homes)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                string fresh = _path + ".new";
                File.WriteAllText(fresh, JsonUtility.ToJson(new Content { Homes = homes }));
                if (File.Exists(_path))
                {
                    File.Replace(fresh, _path, _path + ".backup");
                }
                else
                {
                    File.Move(fresh, _path);
                }
            }
            catch (Exception error)
            {
                Debug.LogError($"CityX: could not save the homes to {_path} -- {error.Message}");
            }
        }
    }
}
