using System.Threading;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// Starts growing the city on a worker thread as soon as the game's code is there, while the engine is still opening its window and the
    /// title's scene: the title opens on black until the plan is done, so what is done before it is a wait nobody sees.
    ///
    /// The plan (roads, blocks, lots, thirty-seven thousand buildings) takes about three seconds (docs/PERFORMANCE.md, 2026-12-17).
    /// <see cref="PlanWorld.For"/> is cached per seed and takes a lock, so if a scene asks while this is still running it simply waits for it
    /// -- the work is never done twice -- and if it asks for a different seed it generates that one itself.
    /// </summary>
    public static class PlanPrewarm
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Start()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    PlanWorld.For(CitySeed.Default);
                }
                catch (System.Exception exception)
                {
                    Debug.LogException(exception);
                }
            });
        }
    }
}
