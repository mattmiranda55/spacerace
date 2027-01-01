using System.Collections.Generic;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Flying
{
    /// <summary>The small capsule's cabin, and the way out through its nose: into space, or into the station it's docked to.</summary>
    public sealed class CapsuleRooms : Rooms
    {
        /// <summary>The way out is this big around, and from these heights on someone is outside, or in again.</summary>
        private const float WayRadius = 0.5f, OutFrom = 4.0f, InFrom = 3.75f, Top = 3.7f;
        /// <summary>The spacewalk suits hang by the side hatch, and are in reach from this close.</summary>
        private static readonly Vector3 Lockers = new Vector3(0, 1.0f, -1.15f);
        private const float LockersNear = 0.62f;
        /// <summary>Under the hatch in the ceiling nobody is in its way as long as their eyes are lower than this, and they wait here while it swings.</summary>
        private const float SwingsAbove = 1.38f, SwingsBelow = 2.7f;
        private static readonly Vector3 Waits = new Vector3(-0.35f, 1.25f, -0.75f);

        private readonly CapsuleModel _capsule;
        private readonly NoseHatch _nose;
        private readonly GameObject _hatch;
        private readonly Vector3 _hatchAt;

        /// <summary>A hatch of the station, as big as this. One that swings needs this much room, in meters from where it's shut.</summary>
        private static readonly Vector3 DoorSize = new Vector3(1.1f, 0.1f, 1.1f);
        private const float DoorSwings = 1.6f;
        private readonly Scenery _scenery;
        private readonly Dock? _dock;
        /// <summary>The station's hatches with what's solid of them, from when the way to it first opens. Without one a port is solid until there's a room behind it.</summary>
        private readonly List<(Doorway way, GameObject solid, Transform? drawn, Quaternion turn)> _doors = new List<(Doorway, GameObject, Transform?, Quaternion)>();
        private readonly Dictionary<StationPart, Quaternion> _upright = new Dictionary<StationPart, Quaternion>();
        private Matrix4x4 _toStation, _fromStation;
        private StationPart? _room;

        public CapsuleRooms(CapsuleModel capsule, Transform rocket, NoseHatch nose, Scenery scenery, Dock? dock) : base(capsule.Cabin, rocket)
        {
            (_capsule, _nose, _scenery, _dock) = (capsule, nose, scenery, dock);
            Add(capsule.Solid.GetComponent<MeshFilter>());
            _hatch = Add(capsule.HatchSolid.GetComponent<MeshFilter>());
            _hatchAt = capsule.HatchSolid.localPosition;
            Physics.SyncTransforms();
        }

        public override float SeatReach => 1.7f;
        /// <summary>Over the seats' feet, where there's room.</summary>
        public override Vector3 GetsUp(Vector3 eyes) => new Vector3(-0.2f, 1.5f, -0.6f);
        public override bool AtLockers(Vector3 at) => Vector3.Distance(at, Lockers) < LockersNear;
        /// <summary>The way through the nose is drawn a little narrower than it's solid.</summary>
        protected override bool IsWithin(Vector3 place) => new Vector2(place.x, place.z).magnitude < WayRadius && place.y > 1.5f;
        protected override IEnumerable<MeshFilter> Doors => new[] { _capsule.Cap };

        public override bool Leaves(Vector3 at) => !Docked && at.y > OutFrom;
        public override bool Returns(Vector3 at) => at.y < InFrom && at.y > 0 && new Vector2(at.x, at.z).magnitude < WayRadius;
        public override float Indoors(Vector3 at) => Docked ? 1 : new Vector2(at.x, at.z).magnitude > 2.3f ? 0 : Mathf.InverseLerp(Top, 2.4f, at.y);
        public override double ToDoor(Vector3 at) => Vector3.Distance(at, new Vector3(0, Top, 0));

        private bool Docked => _dock is { IsDocked: true };
        /// <summary>They're in one of the station's rooms.</summary>
        public bool InStation => _room != null;
        /// <summary>A place on the station, in its own axes.</summary>
        public Vector3 OnStation(Vec3d place) => _fromStation.MultiplyPoint3x4(ToUnity.Vector(place));
        public override Quaternion Upright(Vector3 at) => _room != null ? _upright[_room] : Quaternion.identity;

        /// <summary>Puts in the station's rooms. It stays where it is from the capsule for as long as they're out of their seat.</summary>
        private void AddStation(StationModel station)
        {
            _fromStation = Cabin.worldToLocalMatrix * station.Root.localToWorldMatrix;
            _toStation = _fromStation.inverse;
            foreach (StationRoomModel room in station.Rooms)
            {
                StationPart part = room.Part;
                if (!part.Livable) continue;
                Add(room.Solid);
                Quaternion turned = _fromStation.rotation * ToUnity.Rotation(part.Pose.Turn);
                _upright[part] = turned * Quaternion.LookRotation(Vector3.up, room.Up);
                foreach (Doorway way in _dock!.Station.Doorways)
                {
                    if (way.Part != part) continue;
                    Pose port = part.Module.PortIn(way.Port);
                    Quaternion turn = ToUnity.Rotation(port.Turn);
                    GameObject solid = Block("Station hatch", OnStation(part.Pose.Point(port.At)), DoorSize);
                    solid.transform.rotation = turned * turn;
                    _doors.Add((way, solid, room.Hatch(way.Port), turn));
                }
            }
        }

        private void FollowStation(Vector3 at)
        {
            bool open = Docked && _nose.Hatch > 0;
            if (open && _doors.Count == 0 && _scenery.Station is StationModel station) AddStation(station);
            if (_dock == null) return;
            open &= _doors.Count > 0;
            Vec3d place = ToUnity.Back(_toStation.MultiplyPoint3x4(at));
            _dock.Station.Someone = open ? place : (Vec3d?)null;
            _room = open ? _dock.Station.RoomAt(place, _room) : null;
            foreach (var (way, solid, drawn, turn) in _doors)
            {
                // On its way it pushes nobody around, and one that slides is in the wall once it's open.
                solid.SetActive(way.Open < 0.05 || way.Open == 1 && way.Hatch is { Swings: true });
                if (drawn == null || !solid.activeSelf) continue;
                Matrix4x4 now = Cabin.worldToLocalMatrix * drawn.localToWorldMatrix;
                solid.transform.SetPositionAndRotation(now.GetPosition(), now.rotation * turn);
            }
        }

        public override void Follow(Afloat who, bool mayLeave)
        {
            _nose.Clear = !InTheSwing(who.At);
            FollowStation(who.At);
            // On its way it pushes nobody around.
            _hatch.SetActive(_nose.Hatch < 0.05 || _nose.IsOpen);
            Transform drawn = _capsule.CeilingHatch;
            // The two hang from the same place.
            _hatch.transform.SetPositionAndRotation(_nose.IsOpen ? drawn.localPosition : _hatchAt, _nose.IsOpen ? drawn.localRotation : Quaternion.identity);
            Sync();
        }

        private static bool InTheSwing(Vector3 at) => at.y > SwingsAbove && at.y < SwingsBelow;
        public override Vector3 OutOfTheWay(Vector3 at)
        {
            if (_nose.Moves && InTheSwing(at)) return (Waits - at).normalized;
            foreach (var (way, _, _, _) in _doors)
            {
                if (way.Part != _room || !(way.Hatch is { Swings: true } hatch) || way.Open == 0 || way.Open == 1) continue;
                Pose port = way.Part.Pose * way.Part.Module.PortIn(way.Port);
                double into = port.Own(ToUnity.Back(_toStation.MultiplyPoint3x4(at))).Y - hatch.In;
                if (into > 0 && into < DoorSwings) return _fromStation.MultiplyVector(ToUnity.Vector(port.Turn.Rotate(Vec3d.UnitY))).normalized;
            }
            return Vector3.zero;
        }

        public override void Dispose()
        {
            _nose.Clear = true;
            if (_dock != null) _dock.Station.Someone = null;
            base.Dispose();
        }
    }
}
