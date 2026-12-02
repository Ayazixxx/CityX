using System.Collections.Generic;
using CityX.Core;
using CityX.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CityX.Tests
{
    /// <summary>
    /// The screen's ambient occlusion is worked out only when something shows it (owner, 2026-12-02: "improve framerate ... ingame"): the cel look
    /// lights every surface without it (CityXToonLighting.hlsl, CityXOcclusion), so with the look on the pass cost 1.1 to 1.4 ms a frame of the
    /// graphics card for nothing; it runs again with the look off (/celshade off), where URP's own lighting darkens the corners with it.
    /// A box standing on a floor, on CityX/Lit, rendered with the effect on and off: the same picture to the pixel under the cel look, corners
    /// darkened without it. Needs a graphics device (-Graphics).
    /// </summary>
    public sealed class AmbientOcclusionUnderCelPlayTests
    {
        private const int Size = 256;

        /// <summary>A pixel this much darker (0..1, its brightest channel) with the effect than without has been darkened by it.</summary>
        private const float Darkened = 0.02f;

        private readonly List<Object> _made = new List<Object>();
        private readonly List<(ScriptableRendererFeature feature, bool was)> _features = new List<(ScriptableRendererFeature, bool)>();
        private bool _celWas;
        private Camera _camera;
        private RenderTexture _target;

        [SetUp]
        public void SetUp()
        {
            _celWas = CelShading.Enabled;
            foreach (ScriptableRendererFeature feature in Resources.FindObjectsOfTypeAll<ScriptableRendererFeature>())
            {
                if (feature.name == GraphicsQuality.AmbientOcclusionFeature)
                {
                    _features.Add((feature, feature.isActive));
                }
            }
        }

        [TearDown]
        public void TearDown()
        {
            CelShading.Set(_celWas);
            foreach ((ScriptableRendererFeature feature, bool was) in _features)
            {
                feature.SetActive(was);
            }
            _features.Clear();
            foreach (Object o in _made)
            {
                if (o != null) Object.Destroy(o);
            }
            _made.Clear();
            if (_target != null) _target.Release();
        }

        [Test]
        public void TheCelLookShowsNoneOfItSoItIsNotWorkedOut()
        {
            Build();
            CelShading.Set(true);
            Assert.IsFalse(AnyFeatureOn(), "the screen's ambient occlusion is worked out under the cel look, which shows none of it");
            Color[] without = Shoot();
            SetFeatures(true);
            Color[] with = Shoot();
            Assert.AreEqual(0, DarkenedPixels(with, without), "the cel look shows the screen's ambient occlusion after all: it must not be switched off");
        }

        [Test]
        public void WithoutTheCelLookItDarkensTheCornersAgain()
        {
            Build();
            CelShading.Set(false);
            Assert.IsTrue(AnyFeatureOn(), "the screen's ambient occlusion stays off with the cel look off");
            Color[] with = Shoot();
            SetFeatures(false);
            Color[] without = Shoot();
            Assert.Greater(DarkenedPixels(with, without), 100, "the box's corners are not darkened: this test cannot see the effect");
        }

        private bool AnyFeatureOn() => _features.Exists(f => f.feature.isActive);

        private void SetFeatures(bool on) => _features.ForEach(f => f.feature.SetActive(on));

        private void Build()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("rendering needs a graphics device -- run with -Graphics");
            }
            Assume.That(_features.Count, Is.GreaterThan(0), "no ambient occlusion feature in this pipeline");
            GraphicsQuality.Apply(new GraphicsOptions { AmbientOcclusion = true });
            Shader.SetGlobalVector("_CityXHazeParams", Vector4.zero);
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.5f);

            var light = new GameObject("AoTestSun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.None;
            light.intensity = 0.6f;
            light.transform.rotation = Quaternion.Euler(50.0f, 30.0f, 0.0f);
            _made.Add(light.gameObject);

            var material = new Material(Shader.Find("CityX/Lit"));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.0f);
            _made.Add(material);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.localScale = new Vector3(8.0f, 0.2f, 8.0f);
            floor.transform.position = new Vector3(0.0f, -0.1f, 0.0f);
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = new Vector3(0.0f, 0.5f, 0.0f);
            foreach (GameObject part in new[] { floor, box })
            {
                part.GetComponent<Renderer>().sharedMaterial = material;
                _made.Add(part);
            }

            _camera = new GameObject("AoTestCamera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.black;
            _camera.fieldOfView = 40.0f;
            _camera.transform.position = new Vector3(2.2f, 2.0f, -2.6f);
            _camera.transform.LookAt(new Vector3(0.0f, 0.3f, 0.0f));
            _target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32);
            _camera.targetTexture = _target;
            _camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            _made.Add(_camera.gameObject);
            _made.Add(_target);
        }

        private Color[] Shoot()
        {
            _camera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _target;
            var image = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            Color[] pixels = image.GetPixels();
            Object.Destroy(image);
            return pixels;
        }

        private static int DarkenedPixels(Color[] with, Color[] without)
        {
            int darkened = 0;
            for (int i = 0; i < with.Length; i++)
            {
                if (without[i].maxColorComponent - with[i].maxColorComponent > Darkened) darkened++;
            }
            return darkened;
        }
    }
}
