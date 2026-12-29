using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// The red tower's two arms. They wait high up and wide open, close under the pins of a booster that comes down between them,
    /// and lower it onto the raised pad. A ship stays hanging, because it can't stand there. art/outer-banks/heavy_pad.py and HeavyPadModel.cs have the same sizes.
    /// </summary>
    public sealed class CatchTower
    {
        /// <summary>Where the arms are: how high their rails are above the flat ground, and how far each is swung out, in degrees.</summary>
        public readonly struct Pose
        {
            public readonly double Rail, East, West;
            public Pose(double rail, double east, double west) { Rail = rail; East = east; West = west; }

            public static Pose Blend(Pose a, Pose b, double part) =>
                new Pose(a.Rail + (b.Rail - a.Rail) * part, a.East + (b.East - a.East) * part, a.West + (b.West - a.West) * part);
        }

        /// <summary>The tower itself: how high its top is above the flat ground, how far north of the pad its middle is, and from there to its walkways.</summary>
        private const double Top = 118, North = 23.5, HalfWidth = 6.4;

        /// <summary>How they stand during a launch.</summary>
        public static readonly Pose Waiting = new Pose(WaitsAt, SwungOut, SwungOut);

        /// <summary>The arms hinge this many meters north of the middle of the pad.</summary>
        public const double Hinge = 16;
        /// <summary>How high the rails wait during a launch, and how far the arms are swung out then, in degrees.</summary>
        private const double WaitsAt = 88, SwungOut = 66;
        /// <summary>A booster is caught this many meters above where it rests on the pad.</summary>
        public const double Hold = 22;
        /// <summary>The highest the carriage goes.</summary>
        private const double Highest = 108;
        /// <summary>Meters a second.</summary>
        private const double ClimbSpeed = 1.5, LowerSpeed = 0.9;
        /// <summary>Seconds.</summary>
        private const double CloseTime = 3, CloseEarly = 1.5, SettleTime = 5;
        /// <summary>The arms swing to follow a booster this many meters to either side, and their rails reach this far along it.</summary>
        private const double MostAside = 2.5, MostAlong = 4;
        /// <summary>They open again for one that goes this far from where they can reach it.</summary>
        private const double GivesUp = 3, GivesUpAbove = 30;
        /// <summary>What the pins and rails take: meters a second, and radians.</summary>
        public const double MostDown = 4, MostDrift = 1.5;
        private const double MostLean = 5 * Constants.Degree, MostTurn = 10 * Constants.Degree;
        /// <summary>How the springs under the rails and a swinging booster settle, per second.</summary>
        private const double SpringRate = 4, SwingRate = 1.2, SwingFade = 0.6, DriftFade = 3, TurnFade = 0.5;

        private readonly CelestialBody _body;
        private double _rail = WaitsAt, _closed, _east, _west, _above = double.PositiveInfinity;
        private double _heldFor, _heldAt, _sinks, _aside, _along, _turn;
        private Vec3d _drift, _lean, _swing;

        public CatchTower(CelestialBody body)
        {
            _body = body;
            Follow(0, 0);
        }

        /// <summary>The booster that hangs from the arms or that they've set down.</summary>
        public BuiltFlight? Holds { get; private set; }
        /// <summary>It stands on the pad again.</summary>
        public bool SetDown { get; private set; }
        public Pose Now => new Pose(_rail, _east, _west);

        /// <summary>How high the rails have to be to catch a booster, above the flat ground.</summary>
        /// <param name="pins">How high its pins are above its bottom.</param>
        public static double RailFor(double pins) => Math.Min(LaunchPad.Raised.Site.Height + Hold + pins, Highest);

        /// <summary>How high something has to be above where it's caught for its bottom to be over the tower's top.</summary>
        internal static double ClearsTopAt(double pins) => Top + pins - RailFor(pins);

        /// <summary>Meters between a rocket's hull and the tower. Below 0 it's inside it.</summary>
        public static double Room(BuiltFlight rocket)
        {
            Vec3d middle = LaunchPad.Raised.Middle(rocket.Body, rocket.State.Time), up = CelestialBody.Up(middle), east = CelestialBody.East(middle), north = CelestialBody.North(middle);
            double least = double.PositiveInfinity;
            for (double at = rocket.Low; at <= rocket.High; at += 1)
            {
                Vec3d from = rocket.PointAt(at) - middle;
                double x = Math.Abs(Vec3d.Dot(from, east)) - HalfWidth, y = Math.Abs(Vec3d.Dot(from, north) - North) - HalfWidth, z = Vec3d.Dot(from, up) - Top;
                double beside = Math.Sqrt(Math.Pow(Math.Max(x, 0), 2) + Math.Pow(Math.Max(y, 0), 2)) - rocket.HullRadius;
                least = Math.Min(least, z > 0 ? Math.Sqrt(z * z + Math.Pow(Math.Max(beside, 0), 2)) : x < 0 && y < 0 ? Math.Max(x, y) - rocket.HullRadius : beside);
            }
            return least;
        }

        /// <summary>Close enough that it's worth working out the room there is.</summary>
        internal static bool Near(BuiltFlight rocket)
        {
            if (rocket.Altitude > Top + 200 || !ReferenceEquals(rocket.Body, CelestialBody.Earth)) return false;
            return (rocket.State.Position - LaunchPad.Raised.Middle(rocket.Body, rocket.State.Time)).LengthSquared < 400 * 400;
        }

        /// <summary>One step of time.</summary>
        /// <param name="booster">The one that's on its way here, if there is one.</param>
        public void Step(BuiltFlight? booster)
        {
            if (Holds != null) Lower(Holds);
            else if (booster?.Pins is double pins && booster.State.Phase == FlightPhase.Flying) Meet(booster, pins);
            else Close(false, 0, 0);
        }

        /// <summary>Lets go of what it holds, so it can catch something else.</summary>
        internal void Release()
        {
            Holds = null;
            SetDown = false;
            _above = double.PositiveInfinity;
        }

        private (Vec3d middle, Vec3d up, Vec3d east, Vec3d north) Axes(double time)
        {
            Vec3d middle = LaunchPad.Raised.Middle(_body, time);
            return (middle, CelestialBody.Up(middle), CelestialBody.East(middle), CelestialBody.North(middle));
        }

        private void Meet(BuiltFlight booster, double pins)
        {
            double rail = RailFor(pins), move = ClimbSpeed * Flight.StepLength;
            _rail += Math.Clamp(rail - _rail, -move, move);
            var (middle, up, east, north) = Axes(booster.State.Time);
            Vec3d from = booster.PinsAt - middle;
            double aside = Vec3d.Dot(from, east), along = Vec3d.Dot(from, north), above = Vec3d.Dot(from, up) - _rail, before = _above;
            _above = above;
            bool started = _closed > 0;
            double spare = started ? GivesUp : 0;
            bool close = Math.Abs(aside) < MostAside + spare && Math.Abs(along) < MostAlong + spare && above > -1
                && (started ? above < GivesUpAbove : Falling.SecondsLeft(booster) < CloseTime + CloseEarly);
            // Open, the brake panels nearly touch the arms.
            booster.KeepFinsIn(close);
            Close(close, aside, along);
            if (_closed < 1 || above > 0 || before <= 0) return;

            Vec3d speed = booster.SpeedAt(pins);
            double down = -Vec3d.Dot(speed, up), lean = Vec3d.Angle(booster.Nose, up);
            Vec3d drift = speed.Without(up);
            double turn = TurnFrom(booster, up, east);
            if (Math.Abs(aside) > MostAside || Math.Abs(along) > MostAlong || down > MostDown || drift.Length > MostDrift || lean > MostLean || Math.Abs(turn) > MostTurn) return;

            Holds = booster;
            _heldFor = 0;
            (_heldAt, _sinks, _aside, _along, _turn) = (_rail, down, aside, along, turn);
            _drift = new Vec3d(Vec3d.Dot(drift, east), 0, -Vec3d.Dot(drift, north));
            Quatd upright = CelestialBody.Upright(middle);
            Vec3d nose = upright.InverseRotate(booster.Nose);
            _lean = Vec3d.Cross(Vec3d.UnitY, nose);
            _swing = upright.InverseRotate(booster.State.Attitude.Rotate(booster.State.TurnRate)).Without(Vec3d.UnitY);
            booster.Catch(down, drift.Length, lean);
            Lower(booster);
        }

        /// <summary>How far its pins are turned from pointing east and west. Either end can go either way.</summary>
        private static double TurnFrom(BuiltFlight booster, Vec3d up, Vec3d east)
        {
            Vec3d pin = booster.State.Attitude.Rotate(Vec3d.UnitX).Without(up);
            if (Vec3d.Dot(pin, east) < 0) pin = -pin;
            return Math.Atan2(Vec3d.Dot(Vec3d.Cross(east, pin), up), Vec3d.Dot(pin, east));
        }

        /// <summary>Swings the arms shut or open, a step further.</summary>
        private void Close(bool close, double aside, double along)
        {
            _closed = Math.Clamp(_closed + (close ? 1 : -1) * Flight.StepLength / CloseTime, 0, 1);
            Follow(aside, along);
        }

        /// <summary>Closed, both arms lie along the booster's sides wherever it is.</summary>
        private void Follow(double aside, double along)
        {
            double most = Math.Clamp(aside, -MostAside, MostAside), shut = Math.Atan2(most, Hinge - Math.Clamp(along, -MostAlong, MostAlong)) / Constants.Degree;
            double open = 1 - _closed * _closed * (3 - 2 * _closed);
            _east = shut + (SwungOut - shut) * open;
            _west = -shut + (SwungOut + shut) * open;
        }

        /// <summary>Holds a booster until it hangs still, then brings it over the middle and down.</summary>
        private void Lower(BuiltFlight booster)
        {
            double pins = booster.Pins!.Value, t = _heldFor;
            _heldFor += Flight.StepLength;
            double lowest = LaunchPad.Raised.Site.Height + pins, high = _heldAt - lowest, takes = 1.5 * high / LowerSpeed;
            double part = booster.FitsPad ? Math.Clamp((t - SettleTime) / takes, 0, 1) : 0, eased = part * part * (3 - 2 * part);
            // It goes over the middle first, because the hole it stands in is hardly wider than it is.
            double centered = Math.Clamp(part * 2, 0, 1), left = 1 - centered * centered * (3 - 2 * centered);
            SetDown = part >= 1;
            _rail = _heldAt - high * eased - _sinks * t * Math.Exp(-SpringRate * t) * (1 - eased);
            Vec3d slid = _drift * ((1 - Math.Exp(-DriftFade * t)) / DriftFade);
            double aside = (_aside + slid.X) * left, along = (_along - slid.Z) * left;
            Follow(aside, along);

            Vec3d lean = (_lean * Math.Cos(SwingRate * t) + (_swing + _lean * SwingFade) * (Math.Sin(SwingRate * t) / SwingRate)) * (Math.Exp(-SwingFade * t) * (1 - eased));
            var (middle, up, east, north) = Axes(booster.State.Time);
            bool faces = Vec3d.Dot(booster.State.Attitude.Rotate(Vec3d.UnitX), east) > 0;
            booster.Hang(middle + up * _rail + east * aside + north * along, (faces ? 0 : Math.PI) + _turn * Math.Exp(-TurnFade * t), lean);
        }
    }
}
