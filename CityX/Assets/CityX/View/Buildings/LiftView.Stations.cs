using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// THE LIFTS OF THE MONORAIL'S STATIONS NEAR THE VIEWER (World.LiftPlan.ForStation; docs/LAYERED_CITY_PLAN.md, "A station's lifts"):
    /// the shaft is the chunk's (CitySurfaceBuilder.BuildStationLift); what moves is made here as a station comes near and dropped as it
    /// is left behind: the cabin, and the doors of its two landings, the street's and the platform's.
    /// </summary>
    public sealed partial class LiftView
    {
        /// <summary>A station has its lifts' moving parts when its middle comes this near the viewer, metres, and loses them beyond the second.</summary>
        public const float StationWithin = 160.0f, StationBeyond = 210.0f;

        private const float StationLookSeconds = 0.5f;

        private readonly Dictionary<int, GameObject> _stationLifts = new Dictionary<int, GameObject>();
        private readonly List<int> _stationGone = new List<int>();
        private Transform _stationRoot;
        private float _stationLookAt;

        private void LookForStations()
        {
            if (Time.unscaledTime < _stationLookAt)
            {
                return;
            }
            _stationLookAt = Time.unscaledTime + StationLookSeconds;
            Transform viewer = _city.Viewer != null ? _city.Viewer : (Camera.main != null ? Camera.main.transform : null);
            if (viewer != null && _city.World != null)
            {
                LookForStations(viewer.position);
            }
        }

        /// <summary>
        /// Gives the stations near <paramref name="viewer"/> their lifts' cabins and doors and takes them from those left behind.
        /// Public so a test can say where.
        /// </summary>
        public void LookForStations(Vector3 viewer)
        {
            if (_city == null)
            {
                _city = GetComponent<CityStreamer>();
            }
            PlanWorld plan = _city.World.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            _stationGone.Clear();
            foreach (int id in _stationLifts.Keys)
            {
                _stationGone.Add(id);
            }
            foreach (MonorailStation station in monorail.Stations)
            {
                float away = Vector3.Distance(viewer, new Vector3((float)station.P.X, (float)station.Top, (float)station.P.Y));
                for (int side = 0; side < 2; side++)
                {
                    int id = LiftPlan.StationId(station.Id, side);
                    bool has = _stationLifts.ContainsKey(id);
                    if (away > (has ? StationBeyond : StationWithin))
                    {
                        continue;
                    }
                    if (!has)
                    {
                        LiftPlan lift = LiftPlan.ForStation(plan, station.Id, side);
                        if (lift == null)
                        {
                            continue;
                        }
                        _stationLifts[id] = MakeStationLift(lift);
                    }
                    _stationGone.Remove(id);
                }
            }
            foreach (int id in _stationGone)
            {
                Destroy(_stationLifts[id]);
                _stationLifts.Remove(id);
                BuildingDropped(id);   // (its cabin's mesh; the cabin itself went with its root)
            }
        }

        /// <summary>A station lift's moving parts, under a root that stands in the lift's own frame at height 0.</summary>
        private GameObject MakeStationLift(LiftPlan lift)
        {
            if (_stationRoot == null)
            {
                _stationRoot = new GameObject("Monorail station lifts").transform;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_stationRoot.gameObject, gameObject.scene);
            }
            var root = new GameObject($"Lift of station {lift.Station}, platform {lift.Platform}");
            root.layer = gameObject.layer;
            root.transform.SetParent(_stationRoot, false);
            lift.LocalToWorld(0.0, 0.0, out double x, out double z);
            // (The frame's +Z is its +X turned a quarter counter-clockwise.)
            var forward = new Vector3((float)-lift.AxisZ, 0.0f, (float)lift.AxisX);
            root.transform.SetPositionAndRotation(new Vector3((float)x, 0.0f, (float)z), Quaternion.LookRotation(forward, Vector3.up));
            for (int floor = 0; floor < lift.Floors; floor++)
            {
                LiftDoors.Make(root.transform, lift, floor, 0.0f, lift.FloorY(floor), LeafOf(lift), _city.StructureMaterial);
            }
            _cabins[lift.Id] = MakeCabin(lift, root.transform, root.transform);
            return root;
        }
    }
}
