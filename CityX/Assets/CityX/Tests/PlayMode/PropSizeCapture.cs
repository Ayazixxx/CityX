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
    /// What stands out of doors beside the player's own body, at life size and at the player's (OpenPropSizes; owner, 2026-12-10: "make
    /// it all proportionately sized compaired to our playermodel's size. right now a lot of these objects im encountering feel a bit
    /// small"): the cafe set, a chair, a picnic table, a cube seat, a seat block and a park bench in one row; a tent, a dumpster, a
    /// barrel, pallets, a round bench, a bike rack, a chess piece and a bollard light in the other. Explicit: run alone with -Graphics.
    /// </summary>
    [Explicit]
    public sealed class PropSizeCapture
    {
        private static readonly (OpenProp Kind, float X)[] Seats =
        {
            (OpenProp.UmbrellaTable, -6.5f), (OpenProp.Chair, -3.6f), (OpenProp.PicnicTable, 2.2f), (OpenProp.CubeSeat, 4.6f),
            (OpenProp.SeatBlock, 6.3f), (OpenProp.Bench, 9.3f),
        };

        private static readonly (OpenProp Kind, float X)[] Yard =
        {
            (OpenProp.Tent, -7.0f), (OpenProp.Dumpster, -2.8f), (OpenProp.Barrel, 2.0f), (OpenProp.Pallets, 4.0f), (OpenProp.RoundBench, 7.2f),
            (OpenProp.BikeRack, 10.4f), (OpenProp.ChessPiece, 12.4f), (OpenProp.BollardLight, 13.6f),
        };

        /// <summary>The promenades' and squares' bigger pieces (2026-12-10): made at the player's size, so one picture.</summary>
        private static readonly (OpenProp Kind, float X)[] Promenade =
        {
            (OpenProp.TreeBed, -8.0f), (OpenProp.BlockTable, -2.6f), (OpenProp.LoungeChair, 2.0f), (OpenProp.ArcBench, 5.6f),
        };

        [UnityTest]
        public IEnumerator RenderThePropsBesideThePlayer()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            var made = new List<GameObject>();
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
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
            GameObject body = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.Euler(0.0f, 180.0f, 0.0f));
            body.GetComponent<PlayerInputReader>().enabled = false;
            made.Add(body);
            for (int i = 0; i < 40; i++) yield return null;

            foreach ((string name, (OpenProp Kind, float X)[] row) in new[] { ("seats", Seats), ("yard", Yard), ("promenade", Promenade) })
            {
                foreach (bool grown in new[] { false, true })
                {
                    if (!grown && row == Promenade) continue;
                    GameObject things = Stand(row, grown);
                    yield return null;
                    yield return null;
                    float middle = (row[0].X + row[row.Length - 1].X) * 0.5f;
                    body.transform.position = new Vector3(name == "seats" ? -0.6f : 0.0f, 0.05f, 0.0f);
                    Physics.SyncTransforms();
                    for (int i = 0; i < 5; i++) yield return null;
                    BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, $"prop-sizes-{name}-{(grown ? "after" : "before")}",
                        new Vector3(middle, 3.2f, -26.0f), new Vector3(middle, 1.2f, 0.0f));
                    Object.Destroy(things);
                }
            }
            foreach (GameObject thing in made) Object.Destroy(thing);
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
#endif
            yield return null;
        }

#if UNITY_EDITOR
        /// <summary>A row of things as the city draws them (CitySurfaceBuilder.DrawPiece), at life size or grown to the player's.</summary>
        private static GameObject Stand((OpenProp Kind, float X)[] row, bool grown)
        {
            var buffer = new MeshBuffer();
            foreach ((OpenProp kind, float x) in row)
            {
                int from = buffer.Vertices.Count;
                const float y = 0.0f, z = 0.0f, cos = 1.0f, sin = 0.0f;
                int seed = 7 + (int)kind;
                switch (kind)
                {
                    case OpenProp.UmbrellaTable: CityProps.AddUmbrellaTable(buffer, x, z, y, cos, sin, seed, false); break;
                    case OpenProp.Chair: CityProps.AddChair(buffer, x, z, y, 0.0f, -1.0f, seed, false); break;
                    case OpenProp.PicnicTable: CityProps.AddPicnicTable(buffer, x, z, y, cos, sin); break;
                    case OpenProp.CubeSeat: CityProps.AddCubeSeat(buffer, x, z, y, cos, sin, seed); break;
                    case OpenProp.SeatBlock: CityProps.AddSeatBlock(buffer, x, z, y, cos, sin, seed); break;
                    case OpenProp.Bench: CityProps.AddBench(buffer, x, z, y, -1.0f, 0.0f); break;
                    case OpenProp.Tent: CityProps.AddTent(buffer, x, z, y, 0.0f, -1.0f, seed); break;
                    case OpenProp.Dumpster: CityProps.AddDumpster(buffer, x, z, y, -1.0f, 0.0f, seed); break;
                    case OpenProp.Barrel: CityProps.AddBarrel(buffer, x, z, y, seed); break;
                    case OpenProp.Pallets: CityProps.AddPallets(buffer, x, z, y, cos, sin, seed); break;
                    case OpenProp.RoundBench: CityProps.AddRoundBench(buffer, x, z, y, seed); break;
                    case OpenProp.BikeRack: CityProps.AddBikeRack(buffer, x, z, y, cos, sin); break;
                    case OpenProp.ChessPiece: CityProps.AddChessPiece(buffer, x, z, y, cos, sin, seed, false); break;
                    case OpenProp.BollardLight: CityProps.AddBollardLight(buffer, null, x, z, y, false); break;
                    case OpenProp.TreeBed: CityProps.AddTreeBed(buffer, x, z, y, cos, sin, 2.8f, 1.1f, seed); break;
                    case OpenProp.BlockTable: CityProps.AddBlockTable(buffer, x, z, y, cos, sin); break;
                    case OpenProp.LoungeChair: CityProps.AddLoungeChair(buffer, x, z, y, 0.0f, -1.0f, seed); break;
                    case OpenProp.ArcBench: CityProps.AddArcBench(buffer, x, z, y, -1.0f, 0.0f); break;
                }
                if (grown)
                {
                    CityProps.Grow(buffer, from, new Vector3(x, y, z), (float)OpenPropSizes.Of(kind));
                }
            }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(buffer.Vertices);
            mesh.SetNormals(buffer.Normals);
            mesh.SetUVs(0, buffer.Uvs);
            mesh.SetColors(buffer.Colors);
            mesh.SetTriangles(buffer.Triangles, 0);
            mesh.RecalculateBounds();
            var things = new GameObject("Things");
            things.AddComponent<MeshFilter>().sharedMesh = mesh;
            things.AddComponent<MeshRenderer>().sharedMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CityX/View/Materials/CityConcrete.mat");
            return things;
        }
#endif
    }
}
