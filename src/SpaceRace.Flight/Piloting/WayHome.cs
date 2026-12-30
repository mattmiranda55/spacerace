using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Brings something back from orbit to a spot: waits for the right pass, turns round, burns against the way it's going, and falls
    /// into the air. How it falls and steers from there is up to each kind of craft.
    /// </summary>
    public abstract class WayHome : IPilot
    {
        /// <summary>Seconds it takes to turn round before the burn.</summary>
        protected const double TurnsIn = 50;
        private const int MostLaps = 14;

        public enum Step { Wait, Burn, Coast, Fall, Done }

        private readonly GroundSite _spot;
        private bool _planned;
        /// <summary>The change in speed still to make.</summary>
        private Vec3d _burn;
        public Vec3d Change => _burn;
        /// <summary>About how long it takes to make it, in seconds.</summary>
        public double BurnTakes(Flight flight) => _burn.Length / Math.Max(Strength(flight), 1e-3);

        private protected WayHome(GroundSite spot) { _spot = spot; }

        private protected GroundSite Spot => _spot;
        public Step Now { get; private set; } = Step.Wait;
        /// <summary>When the burn starts, by the flight's clock. Null until that's been worked out.</summary>
        public double? BurnsAt { get; private set; }
        /// <summary>How far from the spot it would come down now, in meters.</summary>
        public double Miss { get; private protected set; } = double.PositiveInfinity;

        /// <summary>How low the burn brings the bottom of the orbit, in meters. Steeper is a shorter, hotter and harder way down.</summary>
        private protected abstract double AimsFor { get; }
        /// <summary>The push up it plans on, as a share of its drag, so it can come down sooner or later than that by using less or more.</summary>
        private protected abstract double PlannedLift { get; }
        /// <summary>How the air brakes it, as coefficient times area over twice the mass.</summary>
        private protected abstract double Drag(Flight flight);
        /// <summary>How much it can change its speed by and still have what it needs later, in m/s.</summary>
        private protected abstract double Spare(Flight flight);
        /// <summary>What its engines can do in the burn, in m/s^2.</summary>
        private protected virtual double Strength(Flight flight) => flight.ThrustIn(0, true) / flight.Mass.Mass;
        /// <summary>Follows the way it's going. Runs every step.</summary>
        private protected abstract void Follow(Flight flight);
        /// <summary>It's waiting, with the burn planned.</summary>
        private protected virtual void GetReady(Flight flight) { }
        /// <summary>After the burn, it turns toward the way it's going to fall.</summary>
        private protected abstract void Turn(Flight flight);
        private protected abstract void Fall(Flight flight);

        public void Fly(Flight flight)
        {
            if (flight.State.Phase != FlightPhase.Flying) { Now = Step.Done; return; }
            Follow(flight);
            switch (Now)
            {
                case Step.Wait: Wait(flight); break;
                case Step.Burn: Burn(flight); break;
                case Step.Coast:
                    Turn(flight);
                    if (flight.Altitude < flight.Body.Air.Top) Now = Step.Fall;
                    break;
                case Step.Fall: Fall(flight); break;
            }
        }

        private void Wait(Flight ship)
        {
            FlightState s = ship.State;
            if (!_planned)
            {
                _planned = true;
                ship.CutOff();
                // Taken over on the way down already, there's nothing to plan.
                if (!Ascent.InOrbit(ship)) { Now = Step.Coast; return; }
                Plan(ship);
            }
            GetReady(ship);
            if (s.Time < BurnsAt - TurnsIn) return;
            s.BellyFirst = false;
            s.SideTarget = Vec3d.Zero;
            s.NoseTarget = _burn;
            if (s.Time < BurnsAt) return;
            s.LandingEngines = true;
            Now = Step.Burn;
        }

        private void Burn(Flight ship)
        {
            FlightState s = ship.State;
            s.NoseTarget = _burn.Length > 3 ? _burn : ship.Nose;
            double push = ship.FullThrust / ship.Mass.Mass;
            if (s.EngineOn) _burn -= ship.Read().ThrustAcceleration * Flight.StepLength;
            s.Throttle = push > 0 ? Math.Clamp(_burn.Length / push, 0, 1) : 0;
            if (!s.EngineOn && Vec3d.Angle(ship.Nose, _burn) < 2 * Constants.Degree) ship.Ignite();
            if (Vec3d.Dot(_burn, ship.Nose) > 0 && Left(ship) > 0) return;
            ship.CutOff();
            Now = Step.Coast;
        }

        /// <summary>Kilograms its engine can still burn.</summary>
        private protected static double Left(Flight flight) => flight is BuiltFlight built ? built.Supply.left : flight.State.Propellant[flight.State.Stage];

        /// <summary>Finds the next pass that it can come home from, and when and how to burn for that.</summary>
        private void Plan(Flight ship)
        {
            CelestialBody body = ship.Body;
            FlightState s = ship.State;
            double drag = Drag(ship), lap = ship.Orbit.Period;
            double most = Spare(ship), best = double.PositiveInfinity;
            for (int pass = 0; pass < MostLaps; pass++)
            {
                double wait = TurnsIn + pass * lap, across = 0, off = 0;
                bool found = false;
                for (int i = 0; i < 12; i++)
                {
                    var now = Try(wait, across);
                    off = Math.Sqrt(now.ahead * now.ahead + now.left * now.left);
                    if (found = off < 50) break;
                    // Far off, first by the angle still to go round. After that both at once.
                    if (i < 2)
                    {
                        double round = -now.ahead / body.Radius / (2 * Math.PI) * lap;
                        wait += i == 0 && round < 0 ? round + lap : round;
                        continue;
                    }
                    const double seconds = 1, speed = 1;
                    var later = Try(wait + seconds, across);
                    var harder = Try(wait, across + speed);
                    double a = later.ahead - now.ahead, b = harder.ahead - now.ahead, c = later.left - now.left, d = harder.left - now.left, all = a * d - b * c;
                    if (Math.Abs(all) < 1e-9) break;
                    wait += Math.Clamp((b * now.left - d * now.ahead) / all, -200, 200);
                    across += Math.Clamp((c * now.ahead - a * now.left) / all, -150, 150);
                }
                if (!found || wait < TurnsIn) continue;
                Vec3d burn = BurnAt(wait, across, out _, out _);
                if (burn.Length >= best) continue;
                best = burn.Length;
                _burn = burn;
                // Half of it falls on either side of the moment it was worked out for.
                BurnsAt = s.Time + wait - burn.Length / Strength(ship) / 2;
                Miss = off;
                if (burn.Length < most) return;
            }
            if (BurnsAt != null) return;
            _burn = BurnAt(TurnsIn, 0, out _, out _);
            BurnsAt = s.Time + TurnsIn;

            Vec3d BurnAt(double wait, double across, out Vec3d r, out Vec3d v)
            {
                (r, v) = Kepler.Propagate(s.Position, s.Velocity, body.Mu, wait);
                Vec3d up = CelestialBody.Up(r), ahead = v.Without(up).Normalized;
                double low = body.Radius + AimsFor, slower = Math.Sqrt(2 * body.Mu * low / (r.Length * (r.Length + low)));
                // Turned to one side, but no faster for it, so it still comes down as steeply.
                return ahead * Math.Sqrt(Math.Max(slower * slower - across * across, 0)) + Vec3d.Cross(up, ahead) * across - v;
            }

            (double ahead, double left) Try(double wait, double across)
            {
                Vec3d burn = BurnAt(wait, across, out Vec3d r, out Vec3d v);
                var hit = BellyFall.Predict(body, r, v + burn, s.Time + wait, drag, PlannedLift, 0);
                Vec3d up = CelestialBody.Up(hit.position), spin = Vec3d.Cross(r, v).Normalized;
                // By the angle round the planet, so it works from the other side of it too.
                Vec3d spot = body.PointAbove(_spot, 0, hit.time).Normalized, along = Vec3d.Cross(spin, up);
                return (-Math.Atan2(Vec3d.Dot(spot, along), Vec3d.Dot(spot, up)) * body.Radius, -Math.Asin(Math.Clamp(Vec3d.Dot(spot, Vec3d.Cross(up, along)), -1, 1)) * body.Radius);
            }
        }

    }
}
