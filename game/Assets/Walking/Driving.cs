using System;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Walking
{
    /// <summary>Getting into the kei truck, driving it through the driver's eyes, and getting out again.</summary>
    public sealed class Driving
    {
        /// <summary>How long it takes to get in or out, in seconds, and which part of that the door moves.</summary>
        private const float Takes = 0.95f, DoorMoves = 0.35f;
        /// <summary>How close to a door someone has to be, in meters.</summary>
        private const double Reach = 1.25;
        /// <summary>Nobody gets out of a truck that goes faster, in m/s.</summary>
        private const double SlowEnough = 0.5;
        private const double MostAside = 125 * Constants.Degree, MostUp = 60 * Constants.Degree, MostDown = 65 * Constants.Degree;
        /// <summary>How far the head gives way, in meters for each m/s², and how quickly.</summary>
        private const float Gives = 0.0035f, GivesAtMost = 0.04f, GivesIn = 7;
        /// <summary>How far up they look when they sit down. The hands just show.</summary>
        private const double LooksDown = -9 * Constants.Degree;
        /// <summary>The eyes are this far ahead of the body's, or the suit's collar would fill the view of whoever looks down.</summary>
        private static readonly Vector3 LeansIn = new Vector3(0, 0, 0.05f);
        private const double Fell = -30;

        /// <summary>Where someone can get out, seen from the truck: beside the doors, beside the bed, behind it and in front.</summary>
        private static readonly Vec3d[] Spots = { new Vec3d(1.2, 0, -0.15), new Vec3d(-1.2, 0, -0.15), new Vec3d(1.2, 0, -1.8), new Vec3d(-1.2, 0, -1.8), new Vec3d(0, 0, -3.4), new Vec3d(0, 0, 1.2) };

        private readonly SiteSolids _solids;
        private readonly TruckModel _model;
        private readonly TruckSounds _sounds;
        private readonly SeatedDriver _driver;
        private bool _in, _wantsOut, _byRight = true;
        private float _part, _time, _open;
        private double _pedal, _aside, _up;
        private Vec3d _before;
        private Vector3 _head;

        public readonly Truck Truck;

        public Driving(Site site, AstronautMover body, TruckSounds sounds)
        {
            (_solids, _model, _sounds) = (site.Solids, site.Truck, sounds);
            _driver = new SeatedDriver(body);
            Truck = new Truck(_solids, Home, TruckModel.ParkedTurn * Constants.Degree);
            // Onto its wheels before anyone sees it.
            for (int i = 0; i < 90; i++) Truck.Advance(1 / 60.0, 0, 0, true);
            _solids.Stand(Truck.Place, Truck.Turn);
        }

        private static Vec3d Home => new Vec3d(TruckModel.Parked.x, TruckModel.Parked.y + 0.1, TruckModel.Parked.z);

        /// <summary>From getting in until they're out again.</summary>
        public bool Busy => _in || _part > 0;
        public bool Seated => _in && _part == 1;
        /// <summary>How far up they look in the seat, and how far to the right, in radians.</summary>
        public (double up, double aside) Looks { get => (_up, _aside); set => (_up, _aside) = value; }

        /// <summary>Whether someone on foot stands at one of the doors.</summary>
        public bool InReach(Walker walker)
        {
            if (Busy) return false;
            Vec3d from = Truck.Turn.InverseRotate(walker.Feet - Truck.Place);
            // On its side any way in will do.
            if (Truck.Tipped) return from.Length < 2.5;
            Vec3d door = new Vec3d(from.X < 0 ? -1 : 1, 0, -0.1), apart = from - door;
            return new Vec3d(apart.X, 0, apart.Z).Length < Reach && Math.Abs(from.Y) < 0.8 && Math.Abs(from.X) > 0.7;
        }

        public void GetIn(Walker walker)
        {
            _in = true;
            _wantsOut = false;
            _byRight = Truck.Turn.InverseRotate(walker.Feet - Truck.Place).X > 0;
            (_aside, _up) = (0, LooksDown);
            _head = Vector3.zero;
            _before = Truck.Velocity;
        }

        /// <param name="looked">How far they looked to the right and up since the last frame, in radians.</param>
        /// <returns>Where they get out, when they do.</returns>
        public (Vec3d feet, double turn)? Advance(float seconds, Keyboard keys, Vector2 looked)
        {
            _time += seconds;
            _part = Move(_part, _in ? 1 : 0, seconds / Takes);
            (Vec3d, double)? out_ = null;
            double steer = 0;
            _pedal = 0;
            bool stop = !Seated;
            if (Seated)
            {
                _aside = Math.Clamp(_aside + looked.x, -MostAside, MostAside);
                _up = Math.Clamp(_up + looked.y, -MostDown, MostUp);
                _pedal = keys.Between(Act.Back, Act.Forward);
                steer = keys.Between(Act.Left, Act.Right);
                if (keys.Pressed(Act.TryAgain)) SetRight();
                // Pressed at speed, it stops first.
                if (keys.Pressed(Act.Engines)) _wantsOut = true;
                else if (_pedal != 0) _wantsOut = false;
                stop = _wantsOut || keys.Held(Act.Up);
                if (_wantsOut && Truck.Velocity.Length < SlowEnough) out_ = GetOut();
            }
            // Someone who left it rolling keeps it from getting away.
            if (_wantsOut && Truck.Speed > SlowEnough) _pedal = -1;
            if (Busy || !Truck.Parked)
            {
                Truck.Advance(seconds, _pedal, steer, stop);
                if (Truck.Place.Y < Fell) Truck.Put(Home, TruckModel.ParkedTurn * Constants.Degree);
                _solids.Stand(Truck.Place, Truck.Turn);
            }
            Sway(seconds);
            _sounds.Follow(Truck, _wantsOut ? 0 : _pedal, _part);
            return out_;
        }

        private static float Move(float from, float to, float by) => Mathf.MoveTowards(from, to, by);

        /// <summary>Back on its wheels, or back where it was parked.</summary>
        private void SetRight()
        {
            if (Truck.Up.Y < 0.8) Truck.SetUpright();
            else Truck.Put(Home, TruckModel.ParkedTurn * Constants.Degree);
        }

        private (Vec3d, double) GetOut()
        {
            _in = _wantsOut = false;
            foreach (Vec3d spot in Spots)
            {
                Vec3d at = Truck.Place + Truck.Turn.Rotate(spot) + Vec3d.UnitY * 0.9;
                if (!(_solids.Under(at, 2.5) is Flight.Touch ground)) continue;
                Vec3d feet = at + Vec3d.UnitY * (0.02 - ground.Distance);
                if (!_solids.Allows(feet) || _solids.WayOut(feet).Length > 0.05) continue;
                _byRight = spot.X >= 0;
                return (feet, Truck.Heading + _aside);
            }
            // Walled in, so out through the roof.
            return (Truck.Place + Vec3d.UnitY * 2.1, Truck.Heading + _aside);
        }

        private void Sway(float seconds)
        {
            if (seconds <= 0) return;
            Vec3d pushed = Truck.Turn.InverseRotate((Truck.Velocity - _before) / seconds);
            _before = Truck.Velocity;
            Vector3 goal = Vector3.ClampMagnitude(new Vector3((float)pushed.X, 0.6f * (float)pushed.Y, (float)pushed.Z) * -Gives, GivesAtMost);
            _head = Vector3.Lerp(_head, goal, 1 - Mathf.Exp(-GivesIn * seconds));
        }

        /// <summary>The camera, on its way from someone standing to the seat or back.</summary>
        public (Vec3d camera, Quaternion look) Eyes((Vec3d camera, Quaternion look) standing)
        {
            Quaternion truck = SiteSolids.Of(Truck.Turn), turn = Quaternion.Euler(0, (float)(_aside / Constants.Degree), 0);
            Vector3 eyes = truck * (SeatedDriver.Neck + LeansIn + _head + turn * AstronautMover.EyesFromNeck((float)_up));
            Vec3d seat = Truck.Place + new Vec3d(eyes.x, eyes.y, eyes.z);
            float part = Mathf.SmoothStep(0, 1, _part);
            return (standing.camera + (seat - standing.camera) * part, Quaternion.Slerp(standing.look, truck * turn * Quaternion.Euler((float)(-_up / Constants.Degree), 0, 0), part));
        }

        /// <summary>Draws the truck as seen from a camera.</summary>
        public void Draw(Site site, Vec3d camera)
        {
            _model.Root.SetPositionAndRotation(site.Drawn(Truck.Place, camera), site.Turned(SiteSolids.Of(Truck.Turn)));
            _model.Show(Truck, Busy, _time);
            // Open while they climb through it.
            float open = Mathf.SmoothStep(0, 1, Mathf.Min(_part, 1 - _part) / DoorMoves);
            bool wasOpen = _open > 0;
            _open = open;
            _model.Door(_byRight, open);
            if (wasOpen && open == 0) _sounds.Door();
        }

        /// <summary>Whether the astronaut's body is in the seat. If so it's posed there.</summary>
        public bool Sits()
        {
            if (_part < 0.9f) return false;
            _driver.Sit(_model.Root, _model.Steered, (float)Math.Abs(_pedal));
            return true;
        }
    }
}
