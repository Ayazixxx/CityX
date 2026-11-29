using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CityX.UI
{
    /// <summary>
    /// A camera's picture as pixel art (the creator's hair tiles, the bag's item icons; owner, 2026-11-05: "make the icons pixelated"): rendered at
    /// eight times the art's size with MSAA, then halved three times (each bilinear blit averaging 2x2 blocks) down to <see cref="Pixels"/> across,
    /// so the small picture's edges are smooth before they are made hard blocks.
    /// </summary>
    public sealed class PixelShot : IDisposable
    {
        private const int Supersample = 8;
        private const int MsaaSamples = 4;

        public readonly int Pixels;

        private readonly RenderTexture _shot;
        private readonly RenderTexture _half;
        private readonly RenderTexture _quarter;
        private readonly RenderTexture _small;
        private readonly Texture2D _read;

        public PixelShot(int pixels)
        {
            Pixels = pixels;
            int size = pixels * Supersample;
            _shot = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                antiAliasing = MsaaSamples,
                filterMode = FilterMode.Bilinear,
            };
            _half = new RenderTexture(size / 2, size / 2, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _quarter = new RenderTexture(size / 4, size / 4, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _small = new RenderTexture(pixels, pixels, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _read = new Texture2D(pixels, pixels, TextureFormat.RGBA32, false);
        }

        /// <summary><paramref name="camera"/>'s picture, <see cref="Pixels"/> square, bottom row first.</summary>
        public Color[] Shoot(Camera camera)
        {
            RenderTexture target = camera.targetTexture;
            RenderTexture active = RenderTexture.active;
            camera.targetTexture = _shot;
            camera.Render();
            camera.targetTexture = target;
            Graphics.Blit(_shot, _half);
            Graphics.Blit(_half, _quarter);
            Graphics.Blit(_quarter, _small);
            RenderTexture.active = _small;
            _read.ReadPixels(new Rect(0, 0, Pixels, Pixels), 0, 0);
            RenderTexture.active = active;
            return _read.GetPixels();
        }

        /// <summary>Each of <paramref name="pixels"/> as a square block of <paramref name="picture"/>, unblended.</summary>
        public static void Blocky(Texture2D pixels, Texture2D picture)
        {
            int block = picture.width / pixels.width;
            for (int y = 0; y < picture.height; y++)
            {
                for (int x = 0; x < picture.width; x++)
                {
                    picture.SetPixel(x, y, pixels.GetPixel(x / block, y / block));
                }
            }
            picture.Apply();
        }

        public void Dispose()
        {
            foreach (RenderTexture texture in new[] { _shot, _half, _quarter, _small })
            {
                texture.Release();
                Object.DestroyImmediate(texture);
            }
            Object.DestroyImmediate(_read);
        }
    }
}
