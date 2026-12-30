using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Takes a capsule from its own orbit to a station and docks. It looks for the cheapest moment to leave and time to take, keeps correcting on the way, slows down
    /// behind the station and comes in along the line of the port. Or it takes a capsule that has just undocked away.
    /// </summary>
    public sealed class StationPilot : IPilot
    {
        public enum Leg { Plans, Waits, Crosses, ComesIn, BacksOff, Done }

        /// <summary>Where a capsule that crosses over is headed: this far behind the port, in meters.</summary>
        private const double Behind = 300;
        /// <summary>It never plans on more than this many laps, or on using the last of this much change in speed, in m/s, which gets it home.</summary>
        private const double MostLaps = 40, KeepsForHome = 100;
        /// <summary>What a second of waiting is worth, in m/s, so it doesn't wait half a day to save a little gas.</summary>
        private const double WaitCosts = 0.004;
        /// <summary>The shortest and longest way over, in laps. Exactly half a lap would leave no way to steer sideways.</summary>
        private const double Shortest = 0.16, Longest = 0.44;
        private const int Ways = 15;
        private const double LooksEvery = 60, LowestPass = 5_000;
        /// <summary>From here on it's all about lining up, and it's this fast at most, in m/s.</summary>
        private const double NearEnough = 600, TopSpeed = 12;
        /// <summary>It stops this far out until it's lined up, and docks at this speed.</summary>
        private const double Stops = 4, DocksAt = 0.1;

        private readonly Dock _dock;
        private readonly double _backs;
        private readonly Thrusting _jets = new Thrusting();
        private double _looked, _best = double.PositiveInfinity, _leaves, _arrives;
        private Vec3d _speed;
        private int _count;

        public StationPilot(Dock dock) { _dock = dock; Now = dock.Distance < NearEnough ? Leg.ComesIn : Leg.Plans; }

        /// <summary>One that only backs off, until the capsule is this many meters away.</summary>
        internal StationPilot(Dock dock, double backs) { _dock = dock; _backs = backs; Now = Leg.BacksOff; }

        public Leg Now { get; private set; }
        /// <summary>When it leaves for the station, and when it gets there, by the flight's clock. Null until it knows.</summary>
        public double? LeavesAt => Now == Leg.Waits ? _leaves : (double?)null;
        public double? ArrivesAt => Now == Leg.Waits || Now == Leg.Crosses ? _arrives : (double?)null;
        /// <summary>There's nothing to see to for a while.</summary>
        public bool Quiet { get; private set; }

        public void Fly(Flight flight)
        {
            if (flight.State.Phase != FlightPhase.Flying) { Now = Leg.Done; return; }
            flight.State.BellyFirst = false;
            Thrusting.Face(flight, _dock);
            Quiet = Now == Leg.Waits && _leaves - flight.State.Time > 15;
            switch (Now)
            {
                case Leg.Plans: Plan(flight); break;
                case Leg.Waits: if (flight.State.Time >= _leaves) Now = Leg.Crosses; break;
                case Leg.Crosses: Cross(flight); break;
                case Leg.ComesIn: ComeIn(flight); break;
                case Leg.BacksOff:
                    if (_dock.Distance > _backs) Now = Leg.Done;
                    else _jets.Glide(flight, _dock, -Vec3d.UnitY * Math.Min(0.15 + _dock.Distance / 15, 2) - Sideways(_dock.Place) / 6);
                    break;
            }
        }

        private static Vec3d Sideways(Vec3d v) => v.Without(Vec3d.UnitY);

        /// <summary>Where it's headed at some time, and how fast that place moves by then.</summary>
        private (Vec3d position, Vec3d velocity) Goal(double after)
        {
            Station station = _dock.Station;
            var (r, v) = Kepler.Propagate(station.Position, station.Velocity, station.Body.Mu, after);
            Vec3d arm = Station.Level(r, v).Rotate(new Vec3d(0, -Behind, 0) - station.Mass.Balance);
            return (r + arm, v + Vec3d.Cross(Station.Turning(r, v), arm));
        }

        /// <summary>Tries leaving a minute later every step, until waiting longer can't be worth it any more.</summary>
        private void Plan(Flight flight)
        {
            FlightState s = flight.State;
            CelestialBody body = flight.Body;
            double lap = _dock.Station.Body.CircularSpeed(Station.Height), start = 30 + _looked - _count * Flight.StepLength;
            lap = 2 * Math.PI * (body.Radius + Station.Height) / lap;
            JetSpec jets = flight.Jets!;
            double mass = flight.Mass.Mass, spare = jets.Isp * Constants.StandardGravity * Math.Log(mass / (mass - s.Propellant[^1])) - KeepsForHome;
            var (r, v) = Kepler.Propagate(s.Position, s.Velocity, body.Mu, start);
            Vec3d guess = v;
            for (int i = 0; i < Ways; i++)
            {
                double takes = lap * (Shortest + (Longest - Shortest) * i / (Ways - 1));
                var goal = Goal(start + takes);
                // Far from the right side of the planet there's no cheap way over, and no need to look for one.
                double round = Vec3d.Angle(r, goal.position) / (2 * Math.PI) * lap;
                if (Math.Abs(round - takes) > 0.05 * lap) continue;
                if (!(Intercept.Find(r, guess, goal.position, takes, body.Mu) is var (leaves, arrives))) continue;
                guess = leaves;
                double uses = (leaves - v).Length + (arrives - goal.velocity).Length, costs = uses + (start + takes) * WaitCosts;
                if (uses > spare || costs >= _best || Lowest(r, leaves, takes) < body.Radius + body.Air.Top + LowestPass) continue;
                _best = costs;
                _speed = leaves;
                _leaves = s.Time + start - (leaves - v).Length / (jets.Push / mass) / 2;
                _arrives = s.Time + start + takes;
            }
            _looked += LooksEvery;
            _count++;
            if (start * WaitCosts < _best && start < MostLaps * lap) return;
            // Without the gas for it, the player has to work something out.
            Now = double.IsInfinity(_best) ? Leg.Done : Leg.Waits;

            double Lowest(Vec3d from, Vec3d speed, double seconds)
            {
                double lowest = double.PositiveInfinity;
                for (int k = 1; k < 5; k++) lowest = Math.Min(lowest, Kepler.Propagate(from, speed, body.Mu, seconds * k / 5).position.Length);
                return lowest;
            }
        }

        private void Cross(Flight flight)
        {
            FlightState s = flight.State;
            double left = _arrives - s.Time;
            Vec3d hold = new Vec3d(0, -Behind, 0) - _dock.Place;
            if (left < 20 || _dock.Distance < NearEnough || hold.Length < 2_000 && _dock.Glide.Length > Thrusting.StopsWithin(flight, hold.Length)) { Now = Leg.ComesIn; return; }
            if (_count++ % 10 == 0 && Intercept.Find(s.Position, _speed, Goal(left).position, left, flight.Body.Mu) is var (now, _)) _speed = now;
            else _speed += flight.Body.Gravity(s.Position) * Flight.StepLength;
            double missing = (_speed - s.Velocity).Length;
            // Halfway there a small error still has time to be put right for next to nothing.
            _jets.Fire(flight, _speed - s.Velocity, 0.05);
            Quiet = missing < 0.1 && left > 100;
        }

        private void ComeIn(Flight flight)
        {
            if (_dock.Broken) { Now = Leg.Done; return; }
            _jets.Glide(flight, _dock, Speed(flight));
        }

        /// <summary>How it should be moving past the station from here.</summary>
        private Vec3d Speed(Flight flight)
        {
            Vec3d at = _dock.Place, side = Sideways(at);
            double off = side.Length, back = -at.Y;
            // In front of the port or next to the station, it first goes out to the side, and then round behind it.
            if (back < 20 && back > -40 && off > 0.3 + back * 0.3)
            {
                if (off < 25) return (off > 0.1 ? side / off : Vec3d.UnitZ) * 1.5;
                if (off < 60) return new Vec3d(0, -Math.Min(1.5, 0.3 + Math.Abs(30 - back) / 10), 0);
            }
            if (at.Length > 100)
            {
                Vec3d to = new Vec3d(0, -60, 0) - at;
                return to.Normalized * Math.Min(Math.Min(to.Length / 20 + 0.5, TopSpeed), Thrusting.StopsWithin(flight, to.Length));
            }
            Vec3d across = off > 0 ? -side / off * Math.Min(off / 6, Thrusting.StopsWithin(flight, off)) : Vec3d.Zero;
            bool lined = off < 0.05 && _dock.Tilt < 1 * Constants.Degree && Math.Abs(_dock.Rolled) < 1.5 * Constants.Degree && Sideways(_dock.Drift).Length < 0.03;
            if (back <= Stops + 0.5 && !_final) _final = lined;
            double left = _final ? back : back - Stops, slowest = _final ? DocksAt : 0;
            double ahead = off < 0.3 + back * 0.1 ? Math.Min(Math.Max(left / 25, slowest), 2) : 0;
            return across + Vec3d.UnitY * ahead;
        }

        private bool _final;
    }
}
