using System.Text;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>A body that says what it is called above its head (FocusNameplates), in place of the name its object goes by.</summary>
    public interface INamedBody
    {
        string ShownName { get; }
    }

    /// <summary>
    /// WHAT A BODY IS CALLED, as focus mode shows it over its head (owner, 2026-11-27: "a white text of the player name/npc name"): a player
    /// by their character's name (their copy too: NetworkedPlayerIdentity tells it), a story character by the name they speak under, anything
    /// that says (<see cref="INamedBody"/>), and every other body by its kind, read off the name its prefab gave it ("NetworkedCrazyGuy(Clone)"
    /// is "Crazy Guy", every hobo "Hobo").
    /// </summary>
    public static class BodyNames
    {
        public static string Of(Component body)
        {
            if (body == null)
            {
                return string.Empty;
            }
            if (body.TryGetComponent(out INamedBody named) && !string.IsNullOrEmpty(named.ShownName))
            {
                return named.ShownName;
            }
            if (body.TryGetComponent(out CharacterIdentity identity) && !string.IsNullOrEmpty(identity.ShownName))
            {
                return identity.ShownName;
            }
            if (body.TryGetComponent(out UniqueNpc npc))
            {
                return npc.SpeakerName();
            }
            return FromObjectName(body.gameObject.name);
        }

        /// <summary>A kind's name from the name of its object: "(Clone)", "Networked" and "Summon" off, the words split apart, every hobo "Hobo", the Wraith by the name the owner gave it since.</summary>
        public static string FromObjectName(string objectName)
        {
            string name = (objectName ?? string.Empty).Replace("(Clone)", string.Empty).Trim();
            if (name.StartsWith("Networked"))
            {
                name = name.Substring("Networked".Length);
            }
            if (name.EndsWith("Summon"))
            {
                name = name.Substring(0, name.Length - "Summon".Length);
            }
            if (name.StartsWith("Hobo", System.StringComparison.OrdinalIgnoreCase))
            {
                return "Hobo";
            }
            if (name == nameof(Wraith))
            {
                return "Phantom";   // owner, 2026-12-16: "lets just rename the wraiths to phantoms"; the code and the saves keep the old word
            }
            var words = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (c == '_' || c == '-' || c == ' ')
                {
                    if (words.Length > 0 && words[words.Length - 1] != ' ')
                    {
                        words.Append(' ');
                    }
                    continue;
                }
                if (char.IsDigit(c))
                {
                    continue;   // a variant's number is not part of what it is
                }
                if (char.IsUpper(c) && words.Length > 0 && words[words.Length - 1] != ' ')
                {
                    words.Append(' ');
                }
                words.Append(words.Length == 0 || words[words.Length - 1] == ' ' ? char.ToUpperInvariant(c) : c);
            }
            return words.ToString().Trim();
        }
    }
}
