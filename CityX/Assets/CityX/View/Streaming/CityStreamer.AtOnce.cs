using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// MANY CHUNKS AT ONCE, ON EVERY CORE (docs/PERFORMANCE.md, 2026-12-02; owner: "see what you can do about loading freezes"). The game's start builds
    /// the 49 chunks round the player before the first picture, and did it a chunk at a time on the main thread. Generating a chunk and cooking its
    /// collider touch no scene object, so both are done for a batch of chunks on all the cores; only making the objects is left for the main thread.
    /// </summary>
    public sealed partial class CityStreamer
    {
        /// <summary>Chunks generated together, at most: what they hold between them while they wait to be made.</summary>
        private const int AtOnceBatch = 32;

        /// <summary>Builds the first <paramref name="count"/> of the wanted chunks, solid and whole when this returns.</summary>
        private void BuildAtOnce(List<Vector2Int> wanted, int count, int centreX, int centreY)
        {
            bool greenery = GrassMaterial != null && BarkMaterial != null;   // read here: not for a worker to touch
            for (int from = 0; from < count; from += AtOnceBatch)
            {
                int n = Mathf.Min(AtOnceBatch, count - from);
                var keys = new Vector2Int[n];
                var far = new bool[n];
                var payloads = new ChunkPayload[n];
                for (int i = 0; i < n; i++)
                {
                    keys[i] = wanted[from + i];
                    far[i] = WantsFar(Mathf.Max(Mathf.Abs(keys[i].x - centreX), Mathf.Abs(keys[i].y - centreY)), true);
                }
                Parallel.For(0, n, i =>
                {
                    try
                    {
                        payloads[i] = GenerateChunk(keys[i], greenery && !far[i], far[i]);
                    }
                    catch (System.Exception exception)
                    {
                        Debug.LogException(exception);   // generated again below, on the main thread, as a streamed one is
                    }
                });

                var made = new GameObject[n];
                var colliders = new MeshCollider[n];
                var meshes = new Mesh[n];
                var cooks = new ColliderCook[n];
                for (int i = 0; i < n; i++)
                {
                    ChunkPayload payload = payloads[i] ?? GenerateChunk(keys[i], greenery && !far[i], far[i]);
                    made[i] = AssembleChunk(payload, deferCollider: true);
                    Recycle(payload);
                    colliders[i] = made[i].GetComponent<MeshCollider>();
                    meshes[i] = made[i].GetComponent<MeshFilter>().sharedMesh;
                    cooks[i] = new ColliderCook { MeshId = meshes[i].GetEntityId(), Options = colliders[i].cookingOptions };
                }
                Parallel.For(0, n, i => cooks[i].Run());
                for (int i = 0; i < n; i++)
                {
                    colliders[i].sharedMesh = meshes[i];
                    made[i].SetActive(true);
                    _loaded[keys[i]] = made[i];
                    if (far[i])
                    {
                        _far.Add(keys[i]);
                    }
                    else
                    {
                        _far.Remove(keys[i]);
                    }
                }
            }
        }

        /// <summary>Whether every chunk within <paramref name="radius"/> chunks of a point is on screen.</summary>
        public bool IsLoadedAround(Vector3 position, int radius)
        {
            int centreX = Mathf.FloorToInt(position.x / CityX.World.CityLayout.ChunkSize), centreY = Mathf.FloorToInt(position.z / CityX.World.CityLayout.ChunkSize);
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (!_loaded.ContainsKey(new Vector2Int(centreX + dx, centreY + dy)))
                    {
                        return false;
                    }
                }
            }
            return true;
        }
    }
}
