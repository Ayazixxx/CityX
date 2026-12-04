using System.Collections.Generic;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// A ROOM DOOR MOVING (World.RoomDoors): the doors stand in their storey's own mesh, open or shut, so one that somebody moves is
    /// taken out of that mesh for the quarter second it swings, shown as a leaf of its own turning on its hinge, and built back in the
    /// other way when it gets there. A door moved on a storey that is not built swings nowhere: its storey is built with it as it is.
    ///
    /// On the city's streamer, with what a player's hand does (RoomDoorInteractor) and what keeps a session's machines the same
    /// (Character.RoomDoorsNetwork).
    /// </summary>
    [RequireComponent(typeof(CityStreamer))]
    public sealed class RoomDoorSwings : MonoBehaviour
    {
        public const float SwingSeconds = 0.28f;

        private sealed class Swing
        {
            public int Building, Floor, Door;
            public Transform Leaf;
            public Quaternion Shut;
            public float OpenDegrees, From, To, Elapsed;
        }

        private CityStreamer _city;
        private readonly List<Swing> _swings = new List<Swing>();
        private readonly List<int> _scratch = new List<int>();
        private readonly MeshBuffer _buffer = new MeshBuffer();

        /// <summary>How many doors are swinging now (for tests).</summary>
        public int Swinging => _swings.Count;

        public static RoomDoorSwings Of(CityStreamer city)
        {
            if (city.TryGetComponent(out RoomDoorSwings swings))
            {
                return swings;
            }
            swings = city.gameObject.AddComponent<RoomDoorSwings>();
            if (!city.TryGetComponent(out RoomDoorInteractor _)) city.gameObject.AddComponent<RoomDoorInteractor>();
            if (!city.TryGetComponent(out CityX.Character.RoomDoorsNetwork _)) city.gameObject.AddComponent<CityX.Character.RoomDoorsNetwork>();
            return swings;
        }

        private void Awake()
        {
            _city = GetComponent<CityStreamer>();
        }

        private void OnEnable()
        {
            RoomDoorState.Shared.Changed += OnMoved;
        }

        private void OnDisable()
        {
            RoomDoorState.Shared.Changed -= OnMoved;
            foreach (Swing swing in _swings)
            {
                Drop(swing);
            }
            _swings.Clear();
        }

        /// <summary>The doors of a storey that are swinging now, which its mesh leaves out. The list is this object's own: read it at once.</summary>
        internal List<int> SwingingOn(int building, int floor)
        {
            _scratch.Clear();
            foreach (Swing swing in _swings)
            {
                if (swing.Building == building && swing.Floor == floor)
                {
                    _scratch.Add(swing.Door);
                }
            }
            return _scratch;
        }

        private void OnMoved(int building, int floor, int index)
        {
            CityWorld world = _city != null ? _city.World : null;
            StoreyDetailStreamer storeys = _city != null ? StoreyDetailStreamer.Of(_city) : null;
            if (world == null || building < 0 || building >= world.BuildingCount || !storeys.IsBuilt(building, floor))
            {
                return;
            }
            BuildingSite site = world.Building(building);
            if (!RoomDoors.TryFind(site, floor, index, out RoomDoor door))
            {
                return;
            }
            bool open = RoomDoors.IsOpen(site, floor, door);
            Swing swing = _swings.Find(s => s.Building == building && s.Floor == floor && s.Door == index);
            if (swing == null)
            {
                swing = Begin(site, floor, door, storeys.StoreyOf(building, floor));
                swing.From = open ? 0.0f : 1.0f;
                _swings.Add(swing);
            }
            else
            {
                swing.From = Mathf.Lerp(swing.From, swing.To, Mathf.Clamp01(swing.Elapsed / SwingSeconds));   // turned back half way
            }
            swing.To = open ? 1.0f : 0.0f;
            swing.Elapsed = 0.0f;
            Turn(swing);
            storeys.Remesh(building, floor);   // without it, while it swings
        }

        private Swing Begin(BuildingSite site, int floor, in RoomDoor door, Transform storey)
        {
            InteriorPlan interior = InteriorPlan.For(site);
            float floorY = site.BaseHeight + floor * interior.Storey;
            PlannedSpan span = door.Span;
            // In the storey's frame (the building's): from the hinge along the wall to the other jamb when shut, into the room when open.
            Vector3 shut = span.AlongX ? new Vector3(door.HingeLow ? 1.0f : -1.0f, 0.0f, 0.0f) : new Vector3(0.0f, 0.0f, door.HingeLow ? 1.0f : -1.0f);
            Vector3 opened = span.AlongX ? new Vector3(0.0f, 0.0f, door.Swing) : new Vector3(door.Swing, 0.0f, 0.0f);
            var go = new GameObject("Swinging door");
            go.layer = gameObject.layer;
            go.transform.SetParent(storey, false);
            go.transform.localPosition = span.AlongX ? new Vector3(door.Hinge, floorY, span.At) : new Vector3(span.At, floorY, door.Hinge);
            _buffer.Clear();
            CityMeshBuilder.BuildRoomDoorLeaf(site, door, _buffer);
            go.AddComponent<MeshFilter>().sharedMesh = StoreyDetailStreamer.MeshOf(_buffer, go.name);
            go.AddComponent<MeshRenderer>().sharedMaterial = _city.StructureMaterial;
            return new Swing
            {
                Building = site.Id, Floor = floor, Door = door.Index, Leaf = go.transform,
                Shut = Quaternion.LookRotation(shut, Vector3.up), OpenDegrees = Vector3.SignedAngle(shut, opened, Vector3.up),
            };
        }

        private static void Turn(Swing swing)
        {
            float u = Mathf.SmoothStep(0.0f, 1.0f, Mathf.Clamp01(swing.Elapsed / SwingSeconds));
            swing.Leaf.localRotation = Quaternion.AngleAxis(swing.OpenDegrees * Mathf.Lerp(swing.From, swing.To, u), Vector3.up) * swing.Shut;
        }

        private void Update()
        {
            for (int i = _swings.Count - 1; i >= 0; i--)
            {
                Swing swing = _swings[i];
                swing.Elapsed += Time.deltaTime;
                if (swing.Leaf == null || swing.Elapsed >= SwingSeconds)
                {
                    // There (or its storey went): into the storey's mesh as it stands now.
                    _swings.RemoveAt(i);
                    Drop(swing);
                    StoreyDetailStreamer.Of(_city).Remesh(swing.Building, swing.Floor);
                }
                else
                {
                    Turn(swing);
                }
            }
        }

        private static void Drop(Swing swing)
        {
            if (swing.Leaf != null)
            {
                Destroy(swing.Leaf.GetComponent<MeshFilter>().sharedMesh);
                Destroy(swing.Leaf.gameObject);
            }
        }
    }
}
