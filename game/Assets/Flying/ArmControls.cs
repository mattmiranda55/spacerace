using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Flying
{
    /// <summary>The player's hands on a station's robot arm, from a ship next to it or from the station's big window.</summary>
    public sealed class ArmControls
    {
        /// <summary>How much faster time can go while it works by itself.</summary>
        public const double Pace = 20;
        /// <summary>How far away the camera starts, in meters, and where from, in radians.</summary>
        private const double SeenFromAway = 17, SeenFromUp = 0.35;
        /// <summary>A sign marks what the hand is for until it's this near, in meters.</summary>
        private const double MarksTo = 1.5;
        /// <summary>Seconds that a reason for not doing something stays up.</summary>
        private const float SayFor = 5;
        /// <summary>The station's axes for a camera: it thinks that Z is up, and looks along Y at first.</summary>
        private static readonly Quatd Upright = Pose.Facing(Vec3d.UnitZ, Vec3d.UnitX);

        private static readonly (Act act, string does)[] MoveKeys = { (Act.Up, "Up"), (Act.Down, "Down") }, GrabKey = { (Act.LetGo, "Grab") }, LetGoKey = { (Act.LetGo, "Let go") }, PortKey = { (Act.Engines, "Next port") }, PostKey = { (Act.Engines, "Next post") },
            TurnKey = { (Act.Fins, "Turn") }, PlaceKey = { (Act.Autopilot, "Dock it") }, WalkKey = { (Act.Autopilot, "Walk there") }, TakeOver = { (Act.Autopilot, "Take over") }, FasterKey = { (Act.Faster, "Faster") }, Nothing = { };

        public readonly RobotArm Arm;
        private readonly Station _station;
        /// <summary>What there is to dock. Null when there's nothing but the station.</summary>
        private readonly Func<Dock?> _dock;
        /// <summary>Turns that a quarter round for its port.</summary>
        private readonly Action? _turn;
        /// <summary>The post it would walk to, by its number on the station.</summary>
        private int _post = -1;
        private bool _wasBusy, _moved;
        private string _said = "";
        private float _saidUntil;

        public ArmControls(Station station, RobotArm arm, Func<Dock?> dock, Action? turn = null)
        {
            (_station, Arm, _dock, _turn) = (station, arm, dock, turn);
            NextPost();
        }

        /// <summary>Parts that still have to get to their port.</summary>
        private Dock? Dock => _dock() is { IsDocked: false, Broken: false } dock && (dock.Free || Arm.Load != null || Arm.Busy) ? dock : null;

        /// <summary>It works by itself, so there's nothing to do but wait.</summary>
        public bool Waits => Arm.Busy;

        /// <summary>Goes round the posts it can walk to, starting with the nearest.</summary>
        private void NextPost()
        {
            List<int> all = Enumerable.Range(0, _station.Posts.Count).Where(i => Far(i) > 0.1).OrderBy(Far).ToList();
            _post = all.Count == 0 ? -1 : all[(all.IndexOf(_post) + 1) % all.Count];

            double Far(int post) => (_station.Posts[post].At - Arm.Foot.At).Length;
        }

        /// <param name="looks">How the player's eyes or the camera are turned, in the world.</param>
        /// <param name="up">Which way is up for them, in the station's axes.</param>
        public void Press(Keyboard keys, Quatd looks, Vec3d up)
        {
            Dock? dock = Dock;
            if (keys.Pressed(Act.Autopilot))
            {
                if (Arm.Busy) Arm.Place(null);
                else if (dock != null) Arm.Place(dock);
                else if (_post >= 0) Arm.WalkTo(_station.Posts[_post]);
            }
            if (!Arm.Busy)
            {
                if (keys.Pressed(Act.LetGo) && (Arm.Load != null || Arm.CanGrab(dock?.Visitor))) Arm.Grab(dock?.Visitor);
                if (keys.Pressed(Act.Engines))
                {
                    if (dock != null) dock.NextPort();
                    else NextPost();
                }
                if (dock != null && keys.Pressed(Act.Fins)) _turn?.Invoke();
            }
            Vec3d Own(Vec3d way) => _station.Attitude.InverseRotate(looks.Rotate(way));
            Vec3d right = Own(Vec3d.UnitX).Without(up).Normalized, ahead = Vec3d.Cross(up, right);
            Arm.Move(up * keys.Between(Act.Down, Act.Up) + right * keys.Between(Act.Left, Act.Right) + ahead * keys.Between(Act.Back, Act.Forward));
            _moved |= Arm.Busy || Arm.Speed > 0;

            if (_wasBusy && !Arm.Busy)
            {
                if (Arm.Stuck) Say("The arm can't get there from here.");
                // It has walked there.
                else if (_post >= 0 && (_station.Posts[_post].At - Arm.Foot.At).Length < 0.1) NextPost();
            }
            _wasBusy = Arm.Busy;
        }

        private void Say(string what) => (_said, _saidUntil) = (what, Time.unscaledTime + SayFor);

        /// <summary>It has moved and stands still again, so where it is can go on file. Only says so once.</summary>
        public bool CameToRest()
        {
            if (!_moved || Arm.Busy || Arm.Load != null || Arm.Speed > 0) return false;
            _moved = false;
            return true;
        }

        public (string, string)[] Keys
        {
            get
            {
                Dock? dock = Dock;
                if (Arm.Busy) return Controls.Caps(new (string, string)[] { }, TakeOver, FasterKey);
                return Controls.Caps(new[] { (Controls.Lean, "Move") }, MoveKeys, Arm.Load != null ? LetGoKey : Arm.CanGrab(dock?.Visitor) ? GrabKey : Nothing,
                    dock != null ? _station.Ports.Count > 1 ? PortKey : Nothing : _station.Posts.Count > 2 ? PostKey : Nothing, dock != null ? TurnKey : Nothing, dock != null ? PlaceKey : _post >= 0 ? WalkKey : Nothing);
            }
        }

        public string Message => Time.unscaledTime < _saidUntil ? _said : "";

        /// <summary>What the free hand is on its way to, in the station's axes, and how far that is. With a load that's the port.</summary>
        public (Vec3d at, double far)? Target
        {
            get
            {
                Dock? dock = Dock;
                if (Arm.Load != null && dock != null) return (dock.Port.At, Math.Max(dock.Distance, 0));
                if (dock == null && _post >= 0) return (_station.Posts[_post].At, (_station.Posts[_post].At - Arm.Shape.Hand.At).Length);
                return Arm.Nearest(dock?.Visitor) is var (post, far) ? (post.At, far) : ((Vec3d, double)?)null;
            }
        }

        /// <param name="view">The way that's up in the picture, in the world.</param>
        public void Write(FlightOverlay overlay, Vec3d view)
        {
            Dock? dock = Dock;
            string tag = Arm.Busy ? "AUTO" : "";
            bool carries = Arm.Load != null && dock != null;
            if (carries)
            {
                overlay.Arm.Hide();
                Vec3d up = dock!.Visitor.Ship.State.Attitude.InverseRotate(view).Without(Vec3d.UnitY);
                overlay.Docking.Show(dock, dock.Visitor.Ship, "ROBOT ARM", tag, up.Length < 1e-3 ? Vec3d.UnitZ : up.Normalized);
            }
            else
            {
                overlay.Docking.Hide();
                overlay.Arm.Show(Arm.Speed, Target?.far ?? 0, "ROBOT ARM", tag);
            }
        }

        public void DrawMark(Marks marks, Placement station, FlightView view)
        {
            if (Target is var (at, far) && far > MarksTo) marks.Spot(station.PointAt(at), view);
        }

        /// <summary>Turns the camera to the free hand, and keeps it there.</summary>
        /// <param name="now">Where the station is drawn, and how far that is from the last step but one to the last.</param>
        public void Watch(ChaseCamera chase, Func<(Placement station, double part)> now)
        {
            (chase.Yaw, chase.Pitch, chase.Distance) = (Math.PI / 5, SeenFromUp, SeenFromAway);
            chase.Other = () =>
            {
                var (station, part) = now();
                return (station.PointAt(ArmJoints.At(Arm.Foot, Arm.At(part)).Hand.At), (station.Attitude * Upright).Normalized);
            };
        }
    }
}
