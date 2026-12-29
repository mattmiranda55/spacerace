using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    public enum SatelliteKind
    {
        /// <summary>Looks down at the planet. It has a wing on each side.</summary>
        Survey,
        /// <summary>One of a stack of flat ones, with a single long wing.</summary>
        Plate
    }

    /// <summary>What one kind of satellite weighs, and how it behaves once it's free.</summary>
    public sealed class SatelliteSpec
    {
        /// <summary>In kilograms.</summary>
        public readonly double Mass;
        /// <summary>How high its center of mass is above its bottom, and how big around that is as a cylinder, in meters.</summary>
        public readonly double Center, Radius, Tall;
        /// <summary>Seconds after it's let go that its wings start to unfold.</summary>
        public readonly double UnfoldsAfter;
        /// <summary>How long that takes.</summary>
        public const double UnfoldTime = 20;

        private SatelliteSpec(double mass, double center, double radius, double tall, double unfoldsAfter)
        {
            Mass = mass; Center = center; Radius = radius; Tall = tall; UnfoldsAfter = unfoldsAfter;
        }

        private static readonly SatelliteSpec Survey = new SatelliteSpec(450, 1.15, 0.7, 2.1, 25), Plate = new SatelliteSpec(130, 0.05, 1.1, 0.1, 45);
        public static SatelliteSpec Of(SatelliteKind kind) => kind == SatelliteKind.Survey ? Survey : Plate;
    }

    /// <summary>
    /// What's in a cargo bay when it leaves the ground: three trays, one above the other. Places are in the part's own axes, whose front is where the door is.
    /// art/rockets/large/bay.py has the same places, 5.8 m higher.
    /// </summary>
    public static class CargoHold
    {
        public const string Part = "cargo_bay_96";
        public const int Trays = 3;
        /// <summary>How high the lowest tray is, how far apart they are, and how far their middle is from the ship's, toward the door.</summary>
        public const double LowestTray = 0.35, TraysApart = 3.95, TrayMiddle = 2.10;
        /// <summary>The bottom of a stack's lowest plate above the tray, and the next one's above that.</summary>
        public const double StackBase = 0.56, PlateStep = 0.222;
        public const int Plates = 10;
        private const double SurveyAside = 1.12;

        public readonly struct Item
        {
            public readonly SatelliteKind Kind;
            public readonly int Tray;
            /// <summary>Its bottom, with the tray in. A satellite stands upright on it, facing the door.</summary>
            public readonly Vec3d Place;

            public Item(SatelliteKind kind, int tray, double x, double up)
            {
                Kind = kind; Tray = tray;
                Place = new Vec3d(x, LowestTray + TraysApart * tray + up, 0) + Fit.Front * TrayMiddle;
            }
        }

        /// <summary>In the order they leave each tray, which for a stack is from the top.</summary>
        public static readonly IReadOnlyList<Item> Load = Enumerable.Range(0, Trays).SelectMany(tray => tray == 1
            ? new[] { -SurveyAside, SurveyAside }.Select(x => new Item(SatelliteKind.Survey, tray, x, 0))
            : Enumerable.Range(0, Plates).Select(k => new Item(SatelliteKind.Plate, tray, 0, StackBase + PlateStep * (Plates - 1 - k)))).ToArray();
    }

    /// <summary>A satellite on its own way round the planet. Nothing pushes it anymore, so where it is follows from how it was let go.</summary>
    public sealed class FreeSatellite
    {
        /// <summary>Lower than this the air takes it, in meters.</summary>
        private const double BurnsUpAt = 80_000;

        /// <summary>Which one of <see cref="CargoHold.Load"/> it was.</summary>
        public readonly int Item;
        public readonly SatelliteKind Kind;
        public readonly double LetGoAt;
        /// <summary>When it falls into the air. Infinite for one that stays up.</summary>
        public readonly double GoneAt;
        private readonly CelestialBody _body;
        private readonly Vec3d _position, _velocity, _spin;
        private readonly Quatd _attitude;

        /// <param name="position">Of its center of mass.</param>
        /// <param name="spin">In world axes.</param>
        internal FreeSatellite(int item, SatelliteKind kind, CelestialBody body, double time, Vec3d position, Vec3d velocity, Quatd attitude, Vec3d spin)
        {
            Item = item; Kind = kind; LetGoAt = time;
            (_body, _position, _velocity, _attitude, _spin) = (body, position, velocity, attitude, spin);
            GoneAt = time + Orbit.FromState(position, velocity, body.Mu).TimeToFallBelow(body.Radius + BurnsUpAt);
        }

        /// <summary>Its center of mass, and which way it's turned.</summary>
        public (Vec3d at, Quatd attitude) At(double time)
        {
            double since = time - LetGoAt, rate = _spin.Length;
            Vec3d at = Math.Abs(since) < 1e-9 ? _position : Kepler.Propagate(_position, _velocity, _body.Mu, since).position;
            return (at, rate < 1e-9 ? _attitude : (Quatd.FromAxisAngle(_spin / rate, rate * since) * _attitude).Normalized);
        }

        /// <summary>How far its wings are open, from 0 to 1.</summary>
        public double Unfolded(double time) => Math.Clamp((time - LetGoAt - SatelliteSpec.Of(Kind).UnfoldsAfter) / SatelliteSpec.UnfoldTime, 0, 1);
    }

    /// <summary>What the player can do next in an open cargo bay.</summary>
    public enum CargoStep { None, SlideTray, LetGo }

    /// <summary>
    /// The large ship's cargo bay: a door in two halves that slide round the hull, and trays that slide out of it with satellites on them.
    /// It's only open while the ship coasts in space.
    /// </summary>
    public sealed class CargoBay
    {
        /// <summary>Seconds the door, a tray and a stack's rods take, and how far a tray slides, in meters.</summary>
        public const double DoorTakes = 14, TrayTakes = 8, RodsTake = 2.5, TrayReach = 3.1;
        /// <summary>It starts to shut this many seconds before the ship falls into the air.</summary>
        private const double ShutsBefore = 90;
        /// <summary>How fast springs push a satellite away, in m/s. The plates of a stack leave one after another, each a bit slower than the one before, so they drift apart.</summary>
        private const double SurveySpeed = 0.4, FastestPlate = 0.95, SlowerEach = 0.06, PlatesApart = 2;

        /// <summary>Something that goes back and forth at a steady speed.</summary>
        private struct Slider
        {
            private double _from, _since;
            public bool Out { get; private set; }

            public readonly double At(double time, double takes) => Math.Clamp(_from + (Out ? 1 : -1) * (time - _since) / takes, 0, 1);

            public void Go(bool out_, double time, double takes)
            {
                if (Out == out_) return;
                (_from, _since) = (At(time, takes), time);
                Out = out_;
            }
        }

        private readonly BuiltFlight _ship;
        private readonly Pose _pose;
        private readonly List<FreeSatellite> _free = new List<FreeSatellite>();
        private readonly Slider[] _trays = new Slider[CargoHold.Trays], _rods = new Slider[CargoHold.Trays];
        private Slider _door;
        private bool _wanted;
        /// <summary>The tray whose stack is on its way out, and when its next plate goes.</summary>
        private int? _leaving;
        private double _nextAt;

        /// <summary>Which of the rocket's parts it is.</summary>
        public int Part { get; }
        /// <summary>What it has let go of.</summary>
        public IReadOnlyList<FreeSatellite> Free => _free;

        private CargoBay(BuiltFlight ship, int part)
        {
            (_ship, Part, _pose) = (ship, part, ship.Built.Parts[part].Pose);
        }

        /// <summary>Null for a rocket without one.</summary>
        internal static CargoBay? Of(BuiltFlight ship) => ship.Built.CargoPart is int part ? new CargoBay(ship, part) : null;

        /// <summary>0 is shut and 1 is open.</summary>
        public double Door(double time) => _door.At(time, DoorTakes);
        /// <summary>How far a tray is out, from 0 to 1.</summary>
        public double Tray(int tray, double time) => _trays[tray].At(time, TrayTakes);
        /// <summary>How far the rods in front of a stack have swung down.</summary>
        public double Rods(int tray, double time) => _rods[tray].At(time, RodsTake);
        public bool Has(int item) => !_ship.State.Unloaded[item];

        private double Now => _ship.State.Time;
        /// <summary>Wanted open, whether it's there yet or not.</summary>
        public bool Opens => _wanted;

        /// <summary>The ship coasts in space and stays there for a while.</summary>
        public bool CanOpen => _ship.Has(Part) && _ship.Coasts && _ship.Orbit.TimeToFallBelow(_ship.Body.Radius + _ship.Body.Air.Top) > ShutsBefore;

        public void OpenDoor(bool open)
        {
            if (open && !CanOpen) return;
            _wanted = open;
            if (open) _door.Go(true, Now, DoorTakes);
            else _leaving = null;
        }

        private int? TrayOut => Enumerable.Range(0, CargoHold.Trays).Where(tray => _trays[tray].Out).Select(tray => (int?)tray).FirstOrDefault();
        private int? NextOn(int tray) => Enumerable.Range(0, CargoHold.Load.Count).Where(item => CargoHold.Load[item].Tray == tray && Has(item)).Select(item => (int?)item).FirstOrDefault();
        private int? NextTray => Enumerable.Range(0, CargoHold.Trays).Where(tray => NextOn(tray) != null).Select(tray => (int?)tray).FirstOrDefault();

        public CargoStep Next
        {
            get
            {
                if (!_wanted || _leaving != null || Door(Now) < 1) return CargoStep.None;
                if (TrayOut is int tray && NextOn(tray) != null) return Tray(tray, Now) < 1 ? CargoStep.None : CargoStep.LetGo;
                return NextTray == null ? CargoStep.None : CargoStep.SlideTray;
            }
        }

        /// <summary>Slides out the next tray, or lets go of what's on the one that's out: one satellite, or a whole stack.</summary>
        public void Go()
        {
            switch (Next)
            {
                case CargoStep.SlideTray:
                    int next = NextTray!.Value;
                    for (int tray = 0; tray < _trays.Length; tray++) Slide(tray, tray == next);
                    break;
                case CargoStep.LetGo:
                    int out_ = TrayOut!.Value, item = NextOn(out_)!.Value;
                    if (CargoHold.Load[item].Kind == SatelliteKind.Survey) LetGo(item, SurveySpeed);
                    else
                    {
                        _rods[out_].Go(true, Now, RodsTake);
                        (_leaving, _nextAt) = (out_, Now + RodsTake);
                    }
                    break;
            }
        }

        /// <param name="mayBeOpen">False once something else needs it shut.</param>
        internal void Step(bool mayBeOpen)
        {
            if (_wanted && !(mayBeOpen && CanOpen)) OpenDoor(false);
            // Half a step early or late, whichever is nearer.
            if (_leaving is int stack && Now + Flight.StepLength / 2 >= _nextAt)
            {
                int item = NextOn(stack)!.Value, before = CargoHold.Load.Take(item).Count(other => other.Tray == stack);
                LetGo(item, FastestPlate - SlowerEach * before);
                _nextAt += PlatesApart;
                if (NextOn(stack) == null) _leaving = null;
            }
            if (_wanted || !_door.Out) return;
            for (int tray = 0; tray < _trays.Length; tray++) Slide(tray, false);
            // The door waits until nothing sticks out of it.
            if (Enumerable.Range(0, _trays.Length).All(tray => Tray(tray, Now) == 0)) _door.Go(false, Now, DoorTakes);
        }

        /// <summary>The rods would stick out of the door, so they come up again before a tray goes in.</summary>
        private void Slide(int tray, bool out_)
        {
            _trays[tray].Go(out_, Now, TrayTakes);
            if (!out_) _rods[tray].Go(false, Now, RodsTake);
        }

        private void LetGo(int item, double speed)
        {
            CargoHold.Item own = CargoHold.Load[item];
            SatelliteSpec spec = SatelliteSpec.Of(own.Kind);
            Vec3d at = _pose.Point(own.Place + Fit.Front * TrayReach + Vec3d.UnitY * spec.Center);
            Quatd attitude = (_ship.State.Attitude * _pose.Turn).Normalized;
            var (position, velocity, spin) = _ship.Unload(item, at, _pose.Turn.Rotate(Fit.Front) * speed);
            _free.Add(new FreeSatellite(item, own.Kind, _ship.Body, Now, position, velocity, attitude, spin));
        }
    }
}
