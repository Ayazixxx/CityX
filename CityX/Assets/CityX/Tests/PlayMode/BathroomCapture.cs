using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Kind = CityX.World.OldGuysHouse.FurnitureKind;

namespace CityX.Tests
{
    /// <summary>
    /// Renders a bathroom's pieces as the city stands them (docs/BATHROOMS.md): the bath with its shower and curtain, the walk-in shower,
    /// the toilet and the basin against a tiled wall, a body beside them for size and one under each shower, dry and with the water
    /// running. Explicit, <c>-Graphics</c>.
    /// </summary>
    [Explicit("Renders pictures of the bathroom's pieces; needs -Graphics.")]
    public sealed class BathroomCapture
    {
        [UnityTest]
        public IEnumerator RenderTheBathroom()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var made = new List<GameObject>();
            Material walls = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CityX/View/Materials/CityConcrete.mat");
            ShowerSpray.DropMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CityX/View/Materials/Splash.mat");
            GameObject Slab(Vector3 at, Vector3 size, Color colour)
            {
                var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.transform.position = at;
                slab.transform.localScale = size;
                slab.GetComponent<Renderer>().material.color = colour;
                made.Add(slab);
                return slab;
            }
            Slab(new Vector3(0.0f, -0.5f, 0.0f), new Vector3(30.0f, 1.0f, 30.0f), new Color(0.55f, 0.56f, 0.58f));
            Slab(new Vector3(0.0f, 3.0f, 0.25f), new Vector3(30.0f, 6.0f, 0.5f), new Color(0.78f, 0.80f, 0.78f));   // the wall their backs are to
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(38.0f, 160.0f, 0.0f);
            made.Add(sun.gameObject);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 32.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            made.Add(camera.gameObject);

            camera.gameObject.tag = "MainCamera";   // the mirror shows what the game's camera would see in it
            camera.aspect = (float)BuildingShapeCapture.ShotWidth / BuildingShapeCapture.ShotHeight;
            var mirrors = new GameObject("Mirrors").AddComponent<MirrorView>();
            mirrors.MirrorMaterial = new Material(Shader.Find("CityX/Mirror"));
            made.Add(mirrors.gameObject);

            // The pieces in a row, their backs to the wall, facing the camera (-z).
            var sprays = new List<ShowerSpray>();
            var root = new GameObject("Pieces");
            made.Add(root);
            GameObject Stand(Kind kind, float x)
            {
                HomeFurniture what = HomeFurniture.Find(HomeFurniture.IdOf(kind));
                GameObject piece = FurnitureModel.Build(root.transform, what, walls, true);
                piece.transform.SetPositionAndRotation(new Vector3(x, 0.0f, 0.0f), Quaternion.Euler(0.0f, 180.0f, 0.0f));
                if (ShowerFittings.TryGet(kind, out ShowerFitting fitting)) sprays.Add(ShowerSpray.On(piece, fitting, null));
                return piece;
            }
            GameObject bath = Stand(Kind.Bathtub, -3.6f);
            GameObject shower = Stand(Kind.Shower, 0.0f);
            Stand(Kind.Toilet, 2.2f);
            Stand(Kind.Basin, 3.6f);

            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab");
            GameObject Body(Vector3 at)
            {
                GameObject body = Object.Instantiate(prefab, at, Quaternion.Euler(0.0f, 180.0f, 0.0f));
                body.GetComponent<PlayerInputReader>().enabled = false;
                made.Add(body);
                return body;
            }
            Body(new Vector3(5.4f, 0.05f, -0.8f));
            ShowerFittings.TryGet(Kind.Shower, out ShowerFitting walkIn);
            Body(shower.transform.TransformPoint(new Vector3(walkIn.Rose.x, walkIn.Floor + 0.05f, walkIn.Rose.z)));
            ShowerFittings.TryGet(Kind.Bathtub, out ShowerFitting overBath);
            // In the bath the body rests on its rims, a little under their tops (its footing is wider than the bath's inside).
            Body(bath.transform.TransformPoint(new Vector3(overBath.Rose.x, ShowerFittings.BathRim - 0.18f, overBath.Rose.z)));
            for (int i = 0; i < 60; i++) yield return null;

            void Shoot(string name, Vector3 from, Vector3 at) => BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, name, from, at);
            Shoot("bathroom-row-dry", new Vector3(0.6f, 2.6f, -15.0f), new Vector3(0.6f, 1.7f, 0.0f));
            foreach (ShowerSpray spray in sprays) spray.Run(true);
            for (int i = 0; i < 90; i++) yield return null;
            Shoot("bathroom-row-wet", new Vector3(0.6f, 2.6f, -15.0f), new Vector3(0.6f, 1.7f, 0.0f));
            Shoot("bathroom-bath", new Vector3(-6.4f, 2.6f, -6.5f), new Vector3(-3.6f, 1.7f, -0.4f));
            Shoot("bathroom-shower", new Vector3(2.6f, 2.6f, -6.5f), new Vector3(0.0f, 1.7f, -0.6f));
            Shoot("bathroom-shower-top", new Vector3(-1.8f, 6.5f, -4.8f), new Vector3(-1.8f, 0.6f, -0.7f));

            // At the mirror: a body before the basin, seen over its shoulder, from nearer, and from the side. The mirror's own camera
            // draws in the frames between, so each view is held a few frames before it is shot.
            GameObject atBasin = Body(new Vector3(3.6f, 0.05f, -1.7f));
            atBasin.transform.rotation = Quaternion.identity;
            (string, Vector3, Vector3)[] views =
            {
                ("bathroom-mirror", new Vector3(4.5f, 2.9f, -4.6f), new Vector3(3.6f, 2.15f, -0.2f)),
                ("bathroom-mirror-near", new Vector3(3.2f, 2.5f, -2.9f), new Vector3(3.6f, 2.15f, -0.2f)),
                ("bathroom-mirror-side", new Vector3(6.6f, 2.6f, -3.2f), new Vector3(3.6f, 2.1f, -0.3f)),
                ("bathroom-mirror-far", new Vector3(3.0f, 2.8f, -12.0f), new Vector3(3.2f, 1.9f, 0.0f)),
            };
            foreach ((string name, Vector3 from, Vector3 at) in views)
            {
                camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from, Vector3.up));
                for (int i = 0; i < 6; i++) yield return null;
                Shoot(name, from, at);
            }

            foreach (GameObject thing in made) Object.Destroy(thing);
            ShowerSpray.DropMaterial = null;
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#endif
            yield return null;
        }
    }
}
