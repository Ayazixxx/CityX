using FishNet.Serializing;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// One word of a body's movement as it travels (<see cref="NetworkedBodyMotion"/>): 29 bytes, where the four parts whole were 48. It is sent
    /// sixty times a second for everybody who moves to everybody who sees them, the most of all that is sent.
    /// </summary>
    public struct BodyWord
    {
        public double Time;
        public Vector3 Position;

        /// <summary>In 64 bits, some 20 for each part: steps of a ten-thousandth of a degree. (FishNet's own choice, 32 bits, shows as steps in a fast spin.)</summary>
        public Quaternion Rotation;

        /// <summary>Sent only for a body that is not its own size (grown or shrunk by a spell).</summary>
        public Vector3 Scale;
    }

    /// <summary>How a <see cref="BodyWord"/> is written and read (found by FishNet by their names and shapes).</summary>
    public static class BodyWordSerializer
    {
        private const byte OwnSize = 0, OtherSize = 1;

        public static void WriteBodyWord(this Writer writer, BodyWord word)
        {
            writer.WriteDouble(word.Time);
            writer.WriteVector3(word.Position);
            writer.WriteQuaternion64(word.Rotation);
            bool ownSize = word.Scale == Vector3.one;
            writer.WriteUInt8Unpacked(ownSize ? OwnSize : OtherSize);
            if (!ownSize)
            {
                writer.WriteVector3(word.Scale);
            }
        }

        public static BodyWord ReadBodyWord(this Reader reader)
        {
            return new BodyWord
            {
                Time = reader.ReadDouble(),
                Position = reader.ReadVector3(),
                Rotation = reader.ReadQuaternion64(),
                Scale = reader.ReadUInt8Unpacked() == OwnSize ? Vector3.one : reader.ReadVector3(),
            };
        }
    }
}
