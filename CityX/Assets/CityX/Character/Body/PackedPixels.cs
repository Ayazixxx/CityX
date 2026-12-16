using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A small picture's pixels as bytes to save and to send: raw RGBA, gzipped, as the body paint is (no image module, which a build might strip).
    /// A drawing is mostly flat colour, so it comes to a few kilobytes.
    /// </summary>
    public static class PackedPixels
    {
        public static byte[] Pack(Color32[] pixels)
        {
            var raw = new byte[pixels.Length * 4];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 c = pixels[i];
                raw[i * 4] = c.r;
                raw[i * 4 + 1] = c.g;
                raw[i * 4 + 2] = c.b;
                raw[i * 4 + 3] = c.a;
            }
            using (var output = new MemoryStream())
            {
                using (var zip = new GZipStream(output, System.IO.Compression.CompressionLevel.Optimal))
                {
                    zip.Write(raw, 0, raw.Length);
                }
                return output.ToArray();
            }
        }

        /// <summary>
        /// Packed pixels back into <paramref name="into"/>; false, and nothing changed, when they are not a picture of just its size. No more is
        /// unpacked than that, whatever the bytes hold: they can come from another player.
        /// </summary>
        public static bool TryUnpack(byte[] bytes, Color32[] into)
        {
            var raw = new byte[into.Length * 4];
            try
            {
                using (var input = new MemoryStream(bytes))
                using (var zip = new GZipStream(input, CompressionMode.Decompress))
                {
                    int read = 0;
                    while (read < raw.Length)
                    {
                        int n = zip.Read(raw, read, raw.Length - read);
                        if (n <= 0)
                        {
                            break;
                        }
                        read += n;
                    }
                    if (read != raw.Length || zip.ReadByte() != -1)
                    {
                        return false;
                    }
                }
            }
            catch (System.Exception)
            {
                return false;
            }
            for (int i = 0; i < into.Length; i++)
            {
                into[i] = new Color32(raw[i * 4], raw[i * 4 + 1], raw[i * 4 + 2], raw[i * 4 + 3]);
            }
            return true;
        }
    }
}
