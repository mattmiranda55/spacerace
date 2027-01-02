using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Flying
{
    /// <summary>A small capsule next to the station. Once it's docked the way through its nose goes on into the station's rooms, and from an airlock out into space.</summary>
    public sealed class StationRooms : CapsuleRooms
    {
        /// <summary>A hatch of the station, as big as this. One that swings needs this much room, in meters from where it's shut.</summary>
        private static readonly Vector3 DoorSize = new Vector3(1.1f, 0.1f, 1.1f);
        private const float DoorSwings = 1.6f;
        /// <summary>How far past an airlock's hatch someone is outside, and from where they're back in, in meters. The hull ends at 0.43.</summary>
        private const float OutFrom = 0.55f, InFrom = 0.35f;
        /// <summary>From how close that hatch opens, and how much room it needs around and along the way out to shut.</summary>
        private const float LidNear = 2.4f, LidAround = 1, LidAlong = 1, LidThick = 0.12f;
        /// <summary>From how close someone can get into a suit or a jet pack that hangs in an airlock.</summary>
        private const float SuitReach = 1.25f, PackReach = 1.1f;

        /// <summary>A room with a way out into space.</summary>
        private sealed class WayOut
        {
            public StationRoomModel Room = null!;
            public StationAirlock Airlock = null!;
            /// <summary>From the room's own axes to the cabin's, and back.</summary>
            public Matrix4x4 To, From;
            /// <summary>The middle of the hatch when it's shut, and the way out, in the room's axes.</summary>
            public Vector3 At, Out;
            public GameObject Lid = null!;

            /// <summary>How far someone is past the hatch, and how far to the side of its middle.</summary>
            public (float past, float aside) Of(Vector3 at)
            {
                Vector3 from = From.MultiplyPoint3x4(at) - At;
                float past = Vector3.Dot(from, Out);
                return (past, (from - Out * past).magnitude);
            }
        }

        private readonly Scenery _scenery;
        private readonly Dock _dock;
        /// <summary>The station's hatches with what's solid of them, from when the way to it first opens. Without one a port is solid until there's a room behind it.</summary>
        private readonly List<(Doorway way, GameObject solid, Transform? drawn, Quaternion turn)> _doors = new List<(Doorway, GameObject, Transform?, Quaternion)>();
        private readonly List<WayOut> _waysOut = new List<WayOut>();
        /// <summary>The robot arm's controls, with the room that each are in, and the working screens there once someone has been in.</summary>
        private readonly List<(StationRoomModel room, Console console)> _consoles = new List<(StationRoomModel, Console)>();
        private readonly Dictionary<StationRoomModel, ArmScreens> _screens = new Dictionary<StationRoomModel, ArmScreens>();
        /// <summary>From how close those are in reach, in meters.</summary>
        private const float ControlsReach = 0.9f;
        /// <summary>What the player does with the arm, while they do.</summary>
        public ArmControls? Works;
        /// <summary>What's solid inside the rooms, and the hulls. The rooms have thicker walls than the hulls, so it's always one or the other.</summary>
        private readonly List<GameObject> _walls = new List<GameObject>(), _hulls = new List<GameObject>();
        private readonly Dictionary<StationPart, Quaternion> _upright = new Dictionary<StationPart, Quaternion>();
        private Matrix4x4 _toStation, _fromStation;
        private StationPart? _room;
        /// <summary>The airlock they were in last.</summary>
        private WayOut? _last;
        private bool _out, _needsHulls;

        public StationRooms(CapsuleModel capsule, Transform rocket, NoseHatch nose, Scenery scenery, Dock dock) : base(capsule, rocket, nose) => (_scenery, _dock) = (scenery, dock);

        private bool Docked => _dock.IsDocked;
        /// <summary>They're in one of the station's rooms.</summary>
        public bool InStation => _room != null;
        /// <summary>The airlock they're in, or null.</summary>
        public StationAirlock? Airlock => _room?.Airlock;
        /// <summary>The jet packs of all its airlocks.</summary>
        public JetPack[] Packs => _waysOut.SelectMany(way => way.Airlock.Packs).ToArray();
        /// <summary>A place on the station, in its own axes.</summary>
        public Vector3 OnStation(Vec3d place) => _fromStation.MultiplyPoint3x4(ToUnity.Vector(place));
        /// <summary>A way in the cabin, along the station's axes.</summary>
        public Vec3d AlongStation(Vector3 way) => ToUnity.Back(_toStation.MultiplyVector(way));
        /// <summary>And a way along the station's axes, in the cabin's.</summary>
        public Vector3 FromStation(Vec3d way) => _fromStation.MultiplyVector(ToUnity.Vector(way));
        private Vec3d Place(Vector3 at) => ToUnity.Back(_toStation.MultiplyPoint3x4(at));

        /// <summary>Outside they keep the airlock's up.</summary>
        public override Quaternion Upright(Vector3 at) => (_out ? _last?.Room.Part : _room) is StationPart part ? _upright[part] : Quaternion.identity;
        public override bool HasHandholds => Docked;
        public override bool Leaves(Vector3 at) => Docked ? _waysOut.Any(way => way.Airlock.Open > 0 && way.Of(at) is var (past, aside) && past > OutFrom && past < OutFrom + 1 && aside < (float)Hole(way)) : base.Leaves(at);
        public override bool Returns(Vector3 at) => Docked ? _waysOut.Any(way => way.Of(at) is var (past, aside) && past < InFrom && past > -1 && aside < (float)Hole(way)) : base.Returns(at);
        private static double Hole(WayOut way) => way.Room.Part.Module.Room!.Out!.Radius;

        public override float Indoors(Vector3 at)
        {
            if (!Docked) return base.Indoors(at);
            foreach (WayOut way in _waysOut)
                if (way.Of(at) is var (past, aside) && past > 0 && past < 1 && aside < Hole(way)) return Mathf.InverseLerp(0.8f, 0, past);
            return _out ? 0 : 1;
        }

        public override double ToDoor(Vector3 at) => Docked && _waysOut.Count > 0 ? _waysOut.Min(way => Vector3.Distance(at, way.To.MultiplyPoint3x4(way.At + way.Out * OutFrom))) : base.ToDoor(at);

        /// <summary>The robot arm that can be worked from in here. Null without one.</summary>
        public RobotArm? Arm => _dock.Station.Arms.FirstOrDefault(arm => arm.Ready);
        private ArmRide? _ride;
        /// <summary>What someone outside can do with the arm. Null without one, or without the plate to ride it on.</summary>
        public ArmRide? Ride => _ride ??= Docked && _doors.Count > 0 && Arm is RobotArm arm && _dock.Station.Plate is FootPlate plate ? new ArmRide(arm, plate, this) : null;
        public override Console? ControlsNear(Vector3 at) => Arm == null ? null : _consoles.Where(one => one.room.Part == _room && Vector3.Distance(at, one.console.Eyes) < ControlsReach).Select(one => one.console).FirstOrDefault();

        /// <summary>Draws the arm's screens for whoever is in the room with them.</summary>
        private void ShowScreens()
        {
            foreach (var (room, _) in _consoles)
            {
                bool seen = room.Part == _room && Arm != null;
                if (seen && !_screens.ContainsKey(room)) _screens[room] = new ArmScreens(room.ArmScreens!, _scenery);
                if (!_screens.TryGetValue(room, out ArmScreens screens)) continue;
                screens.On = seen;
                if (seen) screens.Show(_dock.Station, Arm!, Works?.Target);
            }
        }

        /// <summary>The suit that hangs closest in the airlock they're in, and how far it is.</summary>
        private (int suit, float far) NearestSuit(Vector3 at)
        {
            (int, float far) best = (-1, SuitReach);
            if (Here is WayOut way)
                for (int i = 0; i < StationRoomModel.Hangers; i++)
                {
                    float far = Vector3.Distance(at, way.To.MultiplyPoint3x4(way.Room.SuitAt(i)));
                    if (far < best.far) best = (i, far);
                }
            return best;
        }

        private WayOut? Here => _room?.Airlock != null ? _waysOut.Find(way => way.Room.Part == _room) : null;
        public override bool AtLockers(Vector3 at) => _room == null ? base.AtLockers(at) : NearestSuit(at).suit >= 0;

        public override int PackNear(Vector3 at)
        {
            if (!(Here is WayOut way)) return -1;
            var (near, best) = (-1, PackReach);
            for (int i = 0; i < way.Airlock.Packs.Length; i++)
            {
                float far = Vector3.Distance(at, way.To.MultiplyPoint3x4(way.Room.InPack(i).eyes));
                if (far < best) (near, best) = (i, far);
            }
            return near < 0 || NearestSuit(at).far < best ? -1 : First(way) + near;
        }

        /// <summary>The first of an airlock's jet packs among all of them.</summary>
        private int First(WayOut way) => _waysOut.TakeWhile(other => other != way).Sum(other => other.Airlock.Packs.Length);

        public override (Vector3 at, Vector3 ahead) Hanger(int pack)
        {
            WayOut way = _waysOut.Last(one => First(one) <= pack);
            var (eyes, ahead) = way.Room.InPack(pack - First(way));
            return (way.To.MultiplyPoint3x4(eyes), way.To.MultiplyVector(ahead));
        }

        /// <summary>Puts in the station's rooms. It stays where it is from the capsule for as long as they're out of their seat.</summary>
        private void AddStation(StationModel station)
        {
            _fromStation = Cabin.worldToLocalMatrix * station.Root.localToWorldMatrix;
            _toStation = _fromStation.inverse;
            foreach (StationRoomModel room in station.Rooms)
            {
                StationPart part = room.Part;
                if (!part.Livable) continue;
                _walls.Add(Add(room.Solid));
                Quaternion turned = _fromStation.rotation * ToUnity.Rotation(part.Pose.Turn);
                _upright[part] = turned * Quaternion.LookRotation(Vector3.up, room.Up);
                foreach (Doorway way in _dock.Station.Doorways)
                {
                    if (way.Part != part) continue;
                    Pose port = part.Module.PortIn(way.Port);
                    Quaternion turn = ToUnity.Rotation(port.Turn);
                    GameObject solid = Block("Station hatch", OnStation(part.Pose.Point(port.At)), DoorSize);
                    solid.transform.rotation = turned * turn;
                    _doors.Add((way, solid, room.Hatch(way.Port), turn));
                }
                if (room.ArmScreens != null)
                {
                    var (eyes, ahead, up, left, right) = room.Controls;
                    Vector3 Here(Vector3 own) => OnStation(part.Pose.Point(ToUnity.Back(own)));
                    _consoles.Add((room, new Console { Eyes = Here(eyes), Left = Here(left), Right = Here(right), Stands = turned * Quaternion.LookRotation(ahead, up) }));
                }
                if (part.Airlock == null) continue;
                double[] at = part.Module.Room!.Out!.At;
                Matrix4x4 to = _fromStation * Matrix4x4.TRS(ToUnity.Vector(part.Pose.At), ToUnity.Rotation(part.Pose.Turn), Vector3.one);
                var wayOut = new WayOut { Room = room, Airlock = part.Airlock, To = to, From = to.inverse, At = ToUnity.Vector(new Vec3d(at[0], at[1], at[2])), Out = -room.Up };
                float wide = 2 * (float)Hole(wayOut) + 0.1f;
                wayOut.Lid = Block("Hatch to space", to.MultiplyPoint3x4(wayOut.At), new Vector3(wide, LidThick, wide));
                wayOut.Lid.transform.rotation = _upright[part];
                _waysOut.Add(wayOut);
            }
            if (_needsHulls) AddHulls(station);
        }

        /// <summary>For whoever can go outside the capsule's hull and the station's are solid too.</summary>
        public override void AddOutside(IEnumerable<MeshFilter> outside)
        {
            base.AddOutside(outside);
            _needsHulls = true;
            if (_doors.Count > 0 && _hulls.Count == 0) AddHulls(_scenery.Station!);
        }

        private void AddHulls(StationModel station)
        {
            foreach (MeshFilter piece in station.Outside) _hulls.Add(Add(piece));
            foreach (GameObject hull in _hulls) hull.SetActive(_out);
        }

        private void FollowStation(Afloat who)
        {
            Vector3 at = who.At;
            bool open = Docked && Nose.Hatch > 0;
            if (open && _doors.Count == 0 && _scenery.Station is StationModel station) AddStation(station);
            open &= _doors.Count > 0;
            if (_out != who.Out)
            {
                _out = who.Out;
                foreach (GameObject wall in _walls) wall.SetActive(!_out);
                foreach (GameObject hull in _hulls) hull.SetActive(_out);
            }
            Vec3d place = Place(at);
            _dock.Station.Someone = open ? new Guest(place, _out, who.Pack >= 0) : (Guest?)null;
            _room = open && !_out ? _dock.Station.RoomAt(place, _room) : null;
            if (Here is WayOut here) _last = here;
            ShowScreens();
            foreach (WayOut way in _waysOut) Work(way, who);
            foreach (var (way, solid, drawn, turn) in _doors)
            {
                // On its way it pushes nobody around, and one that slides is in the wall once it's open.
                solid.SetActive(!_out && (way.Open < 0.05 || way.Open == 1 && way.Hatch is { Swings: true }));
                if (drawn == null || !solid.activeSelf) continue;
                Matrix4x4 now = Cabin.worldToLocalMatrix * drawn.localToWorldMatrix;
                solid.transform.SetPositionAndRotation(now.GetPosition(), now.rotation * turn);
            }
        }

        /// <summary>The air goes back in once they're in another room. One that they come up to from outside lets it out, so they can get in.</summary>
        private void Work(WayOut way, Afloat who)
        {
            bool within = way == Here;
            var (past, aside) = way.Of(who.At);
            StationAirlock room = way.Airlock;
            room.Near = (within || _out) && new Vector2(past, aside).magnitude < LidNear;
            if (_out && room.Near) room.Empties = true;
            else if (!_out && !within) room.Empties = false;
            room.Clear = aside > LidAround || Mathf.Abs(past) > LidAlong;
            way.Lid.SetActive(room.Open < 0.05);
            way.Room.PackTaken = who.Pack >= First(way) && who.Pack < First(way) + room.Packs.Length ? who.Pack - First(way) : -1;
            if (!who.Suited) way.Room.SuitTaken = -1;
        }

        public override void ChangesSuit(Vector3 at)
        {
            if (Here is WayOut way) way.Room.SuitTaken = NearestSuit(at).suit;
        }

        public override void Follow(Afloat who, bool mayLeave)
        {
            FollowStation(who);
            base.Follow(who, mayLeave);
        }

        public override Vector3 OutOfTheWay(Vector3 at)
        {
            if (Here is WayOut lock_ && !lock_.Airlock.Empties && lock_.Airlock.Open > 0 && !lock_.Airlock.Clear) return lock_.To.MultiplyVector(-lock_.Out);
            foreach (var (way, _, _, _) in _doors)
            {
                if (way.Part != _room || !(way.Hatch is { Swings: true } hatch) || way.Open == 0 || way.Open == 1) continue;
                Pose port = way.Part.Pose * way.Part.Module.PortIn(way.Port);
                double into = port.Own(Place(at)).Y - hatch.In;
                if (into > 0 && into < DoorSwings) return _fromStation.MultiplyVector(ToUnity.Vector(port.Turn.Rotate(Vec3d.UnitY))).normalized;
            }
            return base.OutOfTheWay(at);
        }

        /// <summary>The airlocks shut behind them.</summary>
        public override void Dispose()
        {
            _dock.Station.Someone = null;
            foreach (ArmScreens screens in _screens.Values) screens.Dispose();
            foreach (WayOut way in _waysOut)
            {
                (way.Airlock.Empties, way.Airlock.Near, way.Airlock.Clear) = (false, false, true);
                (way.Room.SuitTaken, way.Room.PackTaken) = (-1, -1);
            }
            base.Dispose();
        }
    }
}
