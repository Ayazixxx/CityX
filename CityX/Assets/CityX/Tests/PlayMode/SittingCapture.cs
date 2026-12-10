using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Renders bodies seated on the city's seats (docs/SITTING.md): a row of the street's furniture drawn as the chunks draw it, a body
    /// sat on a place of each by the seats they note, from the front and from the side. Explicit, <c>-Graphics</c>.
    /// </summary>
    [Explicit("Renders pictures of bodies seated; needs -Graphics.")]
    public sealed class SittingCapture
    {
        /// <summary>The middle of the row: all of it inside chunk (0, 0), which is 24 m across.</summary>
        private static readonly Vector3 Row = new Vector3(12.0f, 0.0f, 12.0f);

        [UnityTest]
        public IEnumerator RenderBodiesSeated()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var made = new List<GameObject>();
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = Row + new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(80.0f, 1.0f, 80.0f);
            made.Add(ground);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40.0f, 150.0f, 0.0f);
            made.Add(sun.gameObject);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.fieldOfView = 30.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
            made.Add(camera.gameObject);

            // The street's seats in a row, facing the camera (-z), drawn and noted as a chunk's are: chunk (0, 0)'s, which the whole
            // studio therefore stands in (a seat is looked up by the chunk it is in), in a frame at the row's middle.
            var buffer = new MeshBuffer();
            SeatSites.Clear();
            SeatSites.Begin(Vector3.zero, true);
            buffer.SetFrame(Row, 1.0, 0.0);
            float[] xs = { -9.0f, -6.0f, -3.6f, -1.2f, 1.6f, 4.6f, 8.2f };
            CityProps.AddBench(buffer, xs[0], 0.0f, 0.0f, -1.0f, 0.0f);
            Grown(buffer, OpenProp.Chair, xs[1], () => CityProps.AddChair(buffer, xs[1], 0.0f, 0.0f, 0.0f, -1.0f, 3, false));
            Grown(buffer, OpenProp.SeatBlock, xs[2], () => CityProps.AddSeatBlock(buffer, xs[2], 0.0f, 0.0f, 1.0f, 0.0f, 5));
            CityProps.AddLoungeChair(buffer, xs[3], 0.0f, 0.0f, 0.0f, -1.0f, 4);
            CityProps.AddSofa(buffer, xs[4], 0.0f, 0.0f, 0.0f, -1.0f, CityProps.Cushion(RoofTerraceKind.Garden));
            Grown(buffer, OpenProp.PicnicTable, xs[5], () => CityProps.AddPicnicTable(buffer, xs[5], 0.0f, 0.0f, 1.0f, 0.0f));
            CityProps.AddBlockTable(buffer, xs[6], 0.0f, 0.0f, 1.0f, 0.0f);
            buffer.ClearFrame();
            SeatSites.End(0, 0);
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(buffer.Vertices);
            mesh.SetNormals(buffer.Normals);
            mesh.SetUVs(0, buffer.Uvs);
            mesh.SetColors(buffer.Colors);
            mesh.SetTriangles(buffer.Triangles, 0);
            mesh.RecalculateBounds();
            var things = new GameObject("Seats");
            things.AddComponent<MeshFilter>().sharedMesh = mesh;
            things.AddComponent<MeshRenderer>().sharedMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CityX/View/Materials/CityConcrete.mat");
            made.Add(things);

            // A body on the seat of each piece nearest the camera's side of it, and one standing for size.
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab");
            var near = new List<SeatSite>();
            foreach (float x in xs)
            {
                near.Clear();
                SeatSites.Near(Row + new Vector3(x, 0.5f, -0.4f), 1.4f, near);
                Assert.Greater(near.Count, 0, $"the piece at {x} noted no seat");
                Vector3 wanted = Row + new Vector3(x - 0.4f, 0.5f, -0.6f);
                near.Sort((a, b) => (a.At - wanted).sqrMagnitude.CompareTo((b.At - wanted).sqrMagnitude));
                GameObject body = Object.Instantiate(prefab, new Vector3(near[0].At.x, 0.02f, near[0].At.z - 1.2f), Quaternion.identity);
                body.GetComponent<PlayerInputReader>().enabled = false;
                made.Add(body);
                yield return null;
                Assert.IsTrue(body.AddComponent<PlayerSitting>().Sit(near[0].At, near[0].Facing), $"nobody could sit on the {near[0].Name} at {x}");
            }
            GameObject standing = Object.Instantiate(prefab, Row + new Vector3(11.0f, 0.02f, 0.0f), Quaternion.Euler(0.0f, 180.0f, 0.0f));
            standing.GetComponent<PlayerInputReader>().enabled = false;
            made.Add(standing);
            for (int i = 0; i < 40; i++) yield return null;

            void Shoot(string name, Vector3 from, Vector3 at) => BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, name, Row + from, Row + at);
            Shoot("sitting-row-front", new Vector3(0.5f, 3.0f, -34.0f), new Vector3(0.5f, 1.0f, 0.0f));
            Shoot("sitting-left", new Vector3(-12.0f, 2.2f, -9.0f), new Vector3(-6.0f, 0.9f, 0.0f));
            Shoot("sitting-middle", new Vector3(-6.0f, 2.2f, -9.0f), new Vector3(0.0f, 0.9f, 0.0f));
            Shoot("sitting-right", new Vector3(12.0f, 2.4f, -10.0f), new Vector3(6.0f, 0.9f, 0.0f));
            Shoot("sitting-side", new Vector3(-15.0f, 1.4f, -0.3f), new Vector3(-9.0f, 1.0f, -0.3f));
            Shoot("sitting-front", new Vector3(-8.0f, 1.6f, -7.5f), new Vector3(-8.0f, 1.0f, 0.0f));
            Shoot("sitting-above", new Vector3(-7.0f, 4.5f, -4.5f), new Vector3(-8.2f, 0.9f, -0.2f));

            foreach (GameObject thing in made) Object.Destroy(thing);
            SeatSites.Clear();
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#endif
            yield return null;
        }

#if UNITY_EDITOR
        /// <summary>Draws a piece and grows it and its seats to the player's size, as the chunks do (CitySurfaceBuilder.DrawPiece).</summary>
        private static void Grown(MeshBuffer buffer, OpenProp kind, float x, System.Action draw)
        {
            int from = buffer.Vertices.Count, seatsFrom = SeatSites.Noted;
            draw();
            Vector3 foot = buffer.FramePoint(new Vector3(x, 0.0f, 0.0f));
            CityProps.Grow(buffer, from, foot, (float)OpenPropSizes.Of(kind));
            SeatSites.Grow(seatsFrom, foot, (float)OpenPropSizes.Of(kind));
        }
#endif
    }
}
