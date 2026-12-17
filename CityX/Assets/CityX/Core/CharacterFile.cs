using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CityX.Core
{
    /// <summary>
    /// One list of saved characters in one folder: this PC's (<see cref="CharacterStore"/>), or one player's on a server
    /// (<see cref="CharacterDatabase"/>).
    ///
    /// ONE FILE, NOT ONE PER CHARACTER. The list is small and always loaded
    /// whole -- the select screen shows all of them at once -- and a single
    /// file cannot end up half-written across characters, which a directory of
    /// files can if the game dies mid-save.
    ///
    /// WRITTEN VIA A TEMPORARY AND THEN MOVED. A save is the one file whose
    /// loss the player actually feels, and writing in place means a crash
    /// during the write leaves a truncated file where their characters used to
    /// be. Writing beside it and replacing is atomic enough that the worst case
    /// is losing the newest session rather than everything.
    /// </summary>
    public sealed class CharacterFile
    {
        public const string FileName = "characters.json";

        public CharacterFile(string directory)
        {
            Directory = directory;
        }

        public string Directory { get; }

        public string Path => System.IO.Path.Combine(Directory, FileName);

        public bool Exists => File.Exists(Path);

        /// <summary>JsonUtility cannot serialize a bare list, so it gets a container.</summary>
        [Serializable]
        private sealed class Payload
        {
            public List<CharacterSave> Characters = new List<CharacterSave>();
        }

        /// <summary>
        /// Every saved character, newest-played first.
        ///
        /// NEVER THROWS AND NEVER RETURNS NULL. A missing file is a new player.
        /// One that cannot be read is kept aside (the next save writes over it)
        /// and the one before it is read in its place (<see cref="BeforePath"/>).
        /// </summary>
        public List<CharacterSave> Load()
        {
            string path = Path;
            if (!File.Exists(path))
            {
                return new List<CharacterSave>();
            }

            if (!TryRead(path, out Payload payload))
            {
                KeepAside(path);
                bool before = TryRead(BeforePath, out payload);
                Debug.LogError($"CityX: could not read {path}. " +
                               (before ? "The characters are as they were one save earlier." : "Starting with no characters."));
                if (!before)
                {
                    return new List<CharacterSave>();
                }
            }

            var characters = new List<CharacterSave>();
            foreach (CharacterSave character in payload.Characters)
            {
                if (character == null)
                {
                    continue;
                }
                character.Repair();
                characters.Add(character);
            }

            characters.Sort((a, b) => b.LastPlayedUnixSeconds.CompareTo(a.LastPlayedUnixSeconds));
            return characters;
        }

        /// <summary>The file as it was one save earlier, which a save leaves behind.</summary>
        public string BeforePath => Path + ".before";

        /// <summary>False for a file that is not there, or is not one of these (cut short, or left empty by a computer that went out as it was written).</summary>
        private static bool TryRead(string path, out Payload payload)
        {
            payload = null;
            try
            {
                payload = File.Exists(path) ? JsonUtility.FromJson<Payload>(File.ReadAllText(path)) : null;
            }
            catch (Exception error)
            {
                Debug.LogWarning($"CityX: {path} -- {error.Message}");
            }
            return payload?.Characters != null;
        }

        /// <summary>A copy of a file that cannot be read, named after when it was written, so that the same one is kept once.</summary>
        private static void KeepAside(string path)
        {
            try
            {
                File.Copy(path, $"{path}.unreadable-{File.GetLastWriteTimeUtc(path):yyyyMMdd-HHmmss}", overwrite: true);
            }
            catch (Exception error)
            {
                Debug.LogError($"CityX: could not keep a copy of {path} -- {error.Message}");
            }
        }

        /// <summary>Writes the whole list. Returns whether it got to disk.</summary>
        public bool Save(List<CharacterSave> characters)
        {
            if (characters == null)
            {
                return false;
            }

            string path = Path;
            string temporary = path + ".tmp";

            try
            {
                System.IO.Directory.CreateDirectory(Directory);
                var payload = new Payload { Characters = characters };
                File.WriteAllText(temporary, JsonUtility.ToJson(payload, prettyPrint: true));

                // Replace rather than Move: Move refuses to clobber on Windows,
                // so the first save would work and every one after it would
                // silently fail with the temporary file left behind.
                if (File.Exists(path))
                {
                    File.Replace(temporary, path, BeforePath);
                }
                else
                {
                    File.Move(temporary, path);
                }
                return true;
            }
            catch (Exception error)
            {
                Debug.LogError($"CityX: could not write {path} -- {error.Message}");
                return false;
            }
        }

        /// <summary>Adds a character and writes. Returns the saved list.</summary>
        public List<CharacterSave> Add(CharacterSave character)
        {
            List<CharacterSave> characters = Load();
            characters.Insert(0, character);
            Save(characters);
            return characters;
        }

        /// <summary>Removes by id and writes. Returns the saved list.</summary>
        public List<CharacterSave> Delete(string id)
        {
            List<CharacterSave> characters = Load();
            characters.RemoveAll(c => c.Id == id);
            Save(characters);
            return characters;
        }

        /// <summary>
        /// Writes one character back over its stored copy, matched by id.
        ///
        /// Reads the list fresh rather than trusting a copy the caller has been
        /// holding since the menu -- a session lasts as long as somebody plays,
        /// and rewriting a stale whole-list snapshot at the end of it would
        /// undo anything else that happened in between.
        /// </summary>
        public bool Update(CharacterSave character)
        {
            if (character == null || string.IsNullOrEmpty(character.Id))
            {
                return false;
            }

            return Update(Load(), character);
        }

        /// <summary>The same with the account's characters already read (<see cref="Load"/>): a server saving for many reads each file once.</summary>
        public bool Update(List<CharacterSave> characters, CharacterSave character)
        {
            int found = characters.FindIndex(c => c.Id == character.Id);
            if (found < 0)
            {
                characters.Insert(0, character);
            }
            else
            {
                characters[found] = character;
            }
            return Save(characters);
        }
    }
}
