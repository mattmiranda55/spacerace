using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>What's true aboard that the flight itself doesn't know.</summary>
    public struct Aboard
    {
        /// <summary>What's bringing them home, if anything is.</summary>
        public WayHome? Home;
        /// <summary>The pilot is strapped into the seat, and the cargo bay is shut.</summary>
        public bool Seated, Stowed;
        /// <summary>Nobody is steering by hand.</summary>
        public bool Alone;
        /// <summary>Seconds to go before the engines light, or null when nothing counts down.</summary>
        public double? Countdown;
        /// <summary>Seconds since the engines first lit. Below zero, or null, before that.</summary>
        public double? Clock;
        /// <summary>The share of propellant that's left where the engines take it from, or below 0 without any.</summary>
        public double Propellant;
    }

    /// <summary>One line of a checklist or a card.</summary>
    public readonly struct Line
    {
        public readonly string Name;
        /// <summary>What it says at the other end.</summary>
        public readonly string Says;
        public readonly bool Done;
        public Line(string name, bool done, string says = "") { Name = name; Done = done; Says = done ? "Done" : says; }
    }

    /// <summary>
    /// Everything the screens in front of a crew say. It follows the flight and never makes anything up: a step is done once the flight has done it,
    /// and a number that nobody can know yet is left out. A new flight needs a new one.
    /// </summary>
    public sealed class CrewReadout
    {
        /// <summary>For what isn't known.</summary>
        public const string Unknown = "-";
        /// <summary>The air pushed hardest once it's down to this share of the most so far, and never on a hop that stays under this many pascals.</summary>
        private const double PastPeak = 0.97, LeastPeak = 5_000;
        private const double FacesWell = 40 * Constants.Degree, Upright = 25 * Constants.Degree, PointsWell = 6 * Constants.Degree;

        private readonly Flight _flight;
        /// <summary>It comes down on parachutes, and not on its engines.</summary>
        private readonly bool _capsule;
        private double _peak;
        private bool _peaked, _orbited, _pointed, _faced, _wasHot, _cooled, _stood, _relit;
        /// <summary>When the engines last lit, and for how long they burned.</summary>
        private double _litAt = double.NaN, _burned;

        public Aboard Now { get; private set; }
        public NextBurn? Burn { get; private set; }

        public CrewReadout(Flight flight)
        {
            _flight = flight;
            _capsule = !(flight is BuiltFlight);
        }

        private FlightState State => _flight.State;
        private bool Flying => State.Phase == FlightPhase.Flying;
        private bool Has(FlightEventKind kind) => _flight.Events.Any(what => what.Kind == kind);
        private bool Lifted => Has(FlightEventKind.Liftoff);
        /// <summary>It was in orbit and has burned its way out of it.</summary>
        private bool Falling => _orbited && !(Flying && Ascent.InOrbit(_flight));
        /// <summary>The trunk is the last thing to come off a capsule.</summary>
        private bool TrunkGone => _capsule && State.Stage == _flight.Rocket.Stages.Count - 1;

        /// <summary>Notices what flights don't record. Call it often.</summary>
        public void Watch(Aboard now)
        {
            Now = now;
            Burn = NextBurn.Of(_flight, now.Home);
            if (_flight.Burning)
            {
                if (double.IsNaN(_litAt)) _litAt = State.Time;
                _burned = State.Time - _litAt;
            }
            else _litAt = double.NaN;
            if (!Flying) return;
            Vec3d wind = _flight.SurfaceVelocity;
            double fast = wind.Length;
            if (!_peaked)
            {
                double pressure = _flight.Read().DynamicPressure;
                _peak = Math.Max(_peak, pressure);
                _peaked = _peak > LeastPeak && pressure < _peak * PastPeak;
            }
            _orbited |= Ascent.InOrbit(_flight);
            _pointed |= Falling || now.Home != null && Vec3d.Angle(_flight.Nose, -State.Velocity) < PointsWell;
            if (!Falling) return;
            _faced |= _capsule ? Vec3d.Angle(-_flight.Nose, wind) < FacesWell : State.BellyFirst;
            bool hot = _flight.Altitude < _flight.Body.Air.Top && fast > Reentry.SafeSpeed;
            _wasHot |= hot;
            _cooled |= _wasHot && !hot;
            _stood |= _cooled && !State.BellyFirst && Vec3d.Angle(_flight.Nose, CelestialBody.Up(State.Position)) < Upright;
            _relit |= _cooled && _flight.Burning;
        }

        /// <summary>Seconds of the burn that goes on, or of the last one.</summary>
        public double Burned => _burned;
        public bool Burning => _flight.Burning;

        /// <summary>Where they are on the way there and back.</summary>
        public string Phase => State.Phase == FlightPhase.Crashed ? "Lost"
            : !Flying ? !Lifted ? Now.Countdown == null ? "On the pad" : "Countdown" : State.Caught ? "Caught" : State.AfloatSince <= State.Time ? "Splashdown" : "Landed"
            : _flight.UnderParachutes ? "Parachutes"
            : Falling ? _flight.Altitude > _flight.Body.Air.Top ? "Falling" : _cooled ? "Landing" : "Entry"
            : _flight.Burning ? _orbited ? "Burn" : "Climb" : Ascent.InOrbit(_flight) ? "Orbit" : "Coast";

        public string Doing => State.Phase == FlightPhase.Crashed ? "Lost" : !Flying ? State.AfloatSince <= State.Time ? "Afloat" : "Standing" : _flight.Burning ? "Burning" : "Coasting";

        public string Program => _orbited ? "Return to Earth" : "Climb to orbit";

        /// <summary>Whether the pilot is ready for engines or air to push on them.</summary>
        private Line[] Ready => new[] { new Line("Visors down", true), new Line("Straps tight", Now.Seated, "Open"), new Line(_capsule ? "Cargo tied down" : "Cargo door shut", Now.Stowed, "Open") };

        public IReadOnlyList<Line> Before => Ready;

        /// <summary>The next burn, or nothing.</summary>
        public IReadOnlyList<Line> TheBurn => new[]
        {
            new Line("Point", false, Burn == null ? Unknown : Burn.Value.Home ? "Retrograde" : "Prograde"),
            new Line("Length", false, Burn == null ? Unknown : Short(Burn.Value.Takes)),
            new Line(Burn is { Home: true } ? "Slow by" : "Speed up by", false, Burn == null ? Unknown : FormattableString.Invariant($"{Burn.Value.By.Length:N0} m/s")),
        };

        public string WayTitle => _orbited ? "On the way down" : "On the way up";

        /// <param name="entersAt">When it falls into the air, by the flight's clock, if it does.</param>
        public IReadOnlyList<Line> TheWay(double? entersAt)
        {
            double now = State.Time;
            string enters = entersAt is double at ? Long(at - now) : Unknown;
            if (!_orbited) return new[]
            {
                new Line("Lift-off", Lifted, Now.Countdown is double left ? Long(left) : Unknown), new Line("Drop the booster", Parted, Unknown), new Line("In orbit", false, Unknown),
            };
            if (_capsule) return new[]
            {
                new Line("Drop the trunk", TrunkGone, Burn is { Home: true } burn ? Long(burn.At - CapsulePilot.TrunkGoes - now) : Unknown),
                new Line("Heat shield first", _faced, enters), new Line("Parachutes", _flight.UnderParachutes, High(CapsulePilot.DroguesAt)),
            };
            double? flip = Now.Home is HomePilot pilot ? pilot.FlipHeight((BuiltFlight)_flight) : null;
            return new[] { new Line("Belly first", _faced, enters), new Line("Swing upright", _stood, flip is double high ? High(high) : Unknown), new Line(Ends, Down, Unknown) };
        }

        private bool Parted => Has(FlightEventKind.StageSeparation);
        private bool Down => Falling && State.Phase == FlightPhase.Grounded;
        private string Ends => _flight is BuiltFlight { ForTower: true } ? "Caught" : "Landed";

        public string ListTitle => _orbited ? "Going home" : "Going up";

        /// <summary>Every step of the way up, or of the way home once they're in orbit.</summary>
        public IReadOnlyList<Line> Checklist
        {
            get
            {
                var all = new List<Line>(Ready);
                void Add(string name, bool done) => all.Add(new Line(name, done));
                if (!_orbited)
                {
                    Add("Countdown", Now.Countdown != null || Lifted || _flight.Burning);
                    Add("Engines lit", Has(FlightEventKind.Ignition));
                    Add("Lift-off", Lifted);
                    Add("Thickest air", _peaked);
                    Add("Drop the booster", Parted);
                    Add("Reach space", Has(FlightEventKind.ReachedSpace));
                    Add("In orbit", false);
                    return all;
                }
                Add("Point retrograde", _pointed);
                if (_capsule) Add("Drop the trunk", TrunkGone);
                Add("Burn", Falling);
                Add(_capsule ? "Heat shield first" : "Belly first", _faced);
                Add("Through the heat", _cooled);
                if (_capsule)
                {
                    Add("Small parachutes", State.DroguesOutAt <= State.Time);
                    Add("Main parachutes", State.MainsOutAt <= State.Time);
                    Add("Splashdown", Down);
                    return all;
                }
                Add("Swing upright", _stood);
                Add("Engines lit", _relit);
                Add(Ends, Down);
                return all;
            }
        }

        /// <summary>How much of its heat shield is left, and how much of its hull the heat hasn't eaten.</summary>
        public (double shield, double hull) Skin => (1 - State.Worn.Count(worn => worn >= 1) / (double)HeatShield.Weak, 1 - Math.Min(State.BurntThrough, 1));

        /// <summary>What pushes on them, in g. In orbit it's nothing, and on the ground it's 1.</summary>
        public double Felt
        {
            get
            {
                if (!Flying) return 1;
                Readings read = _flight.Read();
                return (read.ThrustAcceleration + read.AirAcceleration).Length / Constants.StandardGravity;
            }
        }

        /// <summary>The flight's events in plain words. A time is null when nobody knows it.</summary>
        /// <param name="entersAt">When it falls into the air, by the flight's clock, if it does.</param>
        public List<(double? time, string name, bool done)> Today(IEnumerable<Milestone> milestones, double? entersAt)
        {
            var all = new List<(double? time, string name, bool done)>();
            foreach (Milestone one in milestones)
            {
                if (one.Half != MissionHalf.Upper) continue;
                // A stage that waits for the player only has a place on the overlay, and no time.
                bool waits = !one.Done && _flight is BuiltFlight;
                all.Add((waits ? (double?)null : one.Time, Plain(one.Name), one.Done));
            }
            double ahead = (Now.Clock ?? 0) - State.Time;
            if (Burn is { } burn && !all.Any(row => !row.done && row.name == "Burn")) all.Add((burn.At + ahead, "Burn", false));
            if (_orbited && entersAt is double at && at > State.Time) all.Add((at + ahead, "Entry", false));
            return all.OrderBy(row => row.done ? 0 : 1).ThenBy(row => row.time ?? double.PositiveInfinity).ToList();
        }

        private static string Plain(string name) => name switch
        {
            Timeline.Liftoff => "Lift-off", Timeline.MaxQ => "Thickest air", Timeline.Meco => "Engines off", Timeline.Parted => "Booster away", Timeline.Fairing => "Fairing away",
            Timeline.Deploy => "Stage 2 away", Timeline.SecondBurn => "Burn", Timeline.HomeBurn => "Burn home", Timeline.TrunkGone => "Trunk away", Timeline.BurnedOut => "Tanks empty",
            Timeline.Drogues => "Small parachutes", Timeline.Mains => "Main parachutes", Timeline.Landing => "Landed",
            _ when name.StartsWith("SES", StringComparison.Ordinal) => "Engines on", _ when name.StartsWith("SECO", StringComparison.Ordinal) => "Engines off",
            _ when int.TryParse(name, out int stage) => $"Stage {stage}",
            _ => name[..1] + name[1..].ToLowerInvariant(),
        };

        private static string High(double meters) => FormattableString.Invariant($"{meters / 1000:F1} km");
        /// <summary>Minutes and seconds.</summary>
        private static string Short(double seconds) => FormattableString.Invariant($"{(int)seconds / 60}:{(int)seconds % 60:00}");
        private static string Long(double seconds)
        {
            int left = (int)Math.Max(seconds, 0);
            return FormattableString.Invariant($"{left / 3600:00}:{left / 60 % 60:00}:{left % 60:00}");
        }

        /// <summary>A time on the flight's clock.</summary>
        public static string Clock(double seconds)
        {
            int whole = (int)Math.Floor(Math.Abs(seconds));
            string far = whole < 3600 ? FormattableString.Invariant($"{whole / 60:00}:{whole % 60:00}") : FormattableString.Invariant($"{whole / 3600}:{whole / 60 % 60:00}:{whole % 60:00}");
            return seconds <= -1 ? "-" + far : far;
        }

        /// <summary>The countdown to the next burn, or to the engines on the pad.</summary>
        public string ToBurn => (Now.Countdown ?? (Burn is { } burn ? burn.At - State.Time : (double?)null)) is double left ? left > 0 ? "T-" + Long(left) : "Now" : Unknown;
    }
}
