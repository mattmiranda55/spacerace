using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Flying
{
    /// <summary>A station's robot arm for someone who's outside in a spacesuit. They call it to the airlock, get on with their boots in the foot plate, and steer it from there.</summary>
    public sealed class ArmRide
    {
        /// <summary>From how close to the plate they can call the arm or get on, in meters.</summary>
        private const float PlateReach = 3;
        /// <summary>Seconds that a reason for not doing something stays up.</summary>
        private const float SayFor = 5;
        private static readonly (Act act, string does)[] GetOnKey = { (Act.Engines, "Ride the arm") }, GetOffKey = { (Act.Engines, "Get off") }, CallKey = { (Act.Autopilot, "Bring the arm") }, BackKey = { (Act.Autopilot, "Back to the airlock") },
            StopKey = { (Act.Autopilot, "Stop") }, FasterKey = { (Act.Faster, "Faster") }, MoveKeys = { (Act.Up, "Up"), (Act.Down, "Down") }, Nothing = { };

        private readonly RobotArm _arm;
        private readonly FootPlate _plate;
        private readonly StationRooms _rooms;
        private bool _wasBusy, _moved;
        private string _said = "";
        private float _saidUntil;

        public ArmRide(RobotArm arm, FootPlate plate, StationRooms rooms) => (_arm, _plate, _rooms) = (arm, plate, rooms);

        /// <summary>The arm works by itself, so there's nothing to do but wait.</summary>
        public bool Waits => _arm.Busy;
        /// <summary>The plate is on its way to the arm's hand or back.</summary>
        public bool Moves => _plate.Moves;
        /// <summary>The plate is on the hand.</summary>
        public bool Held => _plate.Held;
        /// <summary>How fast the hand goes, in m/s, and how far it is from where the plate hangs, in meters.</summary>
        public double Speed => _arm.Speed;
        public double Away => (_plate.At(1).At - _plate.Stowed.At).Length;

        /// <summary>Where someone's soles are on the plate, which way is up for them, and which way their toes point, in the cabin's axes.</summary>
        /// <param name="part">How far from the last step but one to the last.</param>
        public (Vector3 at, Vector3 up, Vector3 ahead) Place(double part)
        {
            Pose at = _plate.At(part);
            return (_rooms.OnStation(at.Point(new Vec3d(0, -FootPlate.Thick, 0))), _rooms.FromStation(at.Turn.Rotate(-Vec3d.UnitY)), _rooms.FromStation(at.Turn.Rotate(Vec3d.UnitZ)));
        }

        /// <summary>The plate goes to the hand, and back to the hull.</summary>
        public void Take() => _arm.Take(_plate);
        public void GiveBack() => _arm.GiveBack();

        /// <summary>There's something to do with the arm from where they are.</summary>
        public bool InReach(Afloat me) => me.Ride != null || me.Out && me.Pack < 0 && !me.Gliding && (Waits || Vector3.Distance(me.At, Place(1).at) < PlateReach);

        /// <param name="looks">How their eyes are turned, in the world.</param>
        /// <param name="station">How the station is.</param>
        public void Press(Keyboard keys, Afloat me, Quatd looks, Quatd station)
        {
            bool aboard = me.Strapped;
            if (keys.Pressed(Act.Autopilot) && (aboard || me.Ride == null)) _arm.Fetch(_arm.Busy || !aboard && _arm.CanTake(_plate) ? null : _plate);
            if (keys.Pressed(Act.Engines) && !_arm.Busy)
            {
                if (aboard && _arm.CanGiveBack) me.GetOff();
                else if (me.Ride == null && _arm.CanTake(_plate)) me.GetOn(this);
            }
            Vec3d move = Vec3d.Zero;
            if (aboard && !_arm.Busy)
            {
                Vec3d up = _plate.At(1).Turn.Rotate(-Vec3d.UnitY), right = station.InverseRotate(looks.Rotate(Vec3d.UnitX)).Without(up).Normalized, ahead = Vec3d.Cross(up, right);
                move = up * keys.Between(Act.Down, Act.Up) + right * keys.Between(Act.Left, Act.Right) + ahead * keys.Between(Act.Back, Act.Forward);
            }
            _arm.Move(move);
            _moved |= _arm.Busy || _arm.Speed > 0;
            if (_wasBusy && !_arm.Busy && _arm.Stuck) (_said, _saidUntil) = ("The arm can't get there from here.", Time.unscaledTime + SayFor);
            _wasBusy = _arm.Busy;
        }

        /// <summary>It stands still again with nobody on it, so where it is can go on file. Only says so once.</summary>
        public bool CameToRest()
        {
            if (!_moved || _arm.Busy || _arm.Plate != null || _arm.Speed > 0) return false;
            _moved = false;
            return true;
        }

        public (string, string)[] Keys(Afloat me)
        {
            if (_arm.Busy) return Controls.Caps(new (string, string)[] { }, StopKey, me.Flies ? Nothing : FasterKey);
            if (me.Strapped) return Controls.Caps(new[] { (Controls.Lean, "Move") }, MoveKeys, _arm.CanGiveBack ? GetOffKey : Nothing, _arm.CanGiveBack ? Nothing : BackKey);
            return me.Ride != null ? new (string, string)[] { } : Controls.Caps(new (string, string)[] { }, _arm.CanTake(_plate) ? GetOnKey : CallKey);
        }

        public string Message => Time.unscaledTime < _saidUntil ? _said : "";
    }
}
