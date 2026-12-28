using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Brings a ship with wings back from orbit: waits for the right moment, burns against the way it's going, falls into the air
    /// belly first, and leans until it comes down over a spot.
    /// </summary>
    public sealed class HomePilot : IPilot
    {
        /// <summary>How low the burn brings the bottom of the orbit, in meters. Steeper is a shorter, hotter and harder way down.</summary>
        private const double AimsFor = 15_000;
        /// <summary>The push up it plans on, so it can come down sooner or later than that by leaning less or more.</summary>
        private const double PlannedLift = 0.15;
        /// <summary>Seconds it takes to turn round before the burn.</summary>
        private const double TurnsIn = 50;
        /// <summary>Kilograms it doesn't touch on the way down, for landing.</summary>
        private const double KeptForLanding = 12_000;
        private const int MostLaps = 14;
        /// <summary>Seconds between looking again at where it's going to come down.</summary>
        private const double LooksEvery = 0.5;
        /// <summary>Lower than this it only flattens out.</summary>
        private const double TooLow = 600;

        public enum Step { Wait, Burn, Coast, Fall, Done }

        private readonly GroundSite _spot;
        private readonly BellyFall _belly = new BellyFall();
        private bool _planned;
        /// <summary>The change in speed still to make.</summary>
        private Vec3d _burn;
        private double _lift = PlannedLift, _side, _looksAt;

        public HomePilot(GroundSite spot) { _spot = spot; }

        public Step Now { get; private set; } = Step.Wait;
        /// <summary>When the burn starts, by the flight's clock. Null until that's been worked out.</summary>
        public double? BurnsAt { get; private set; }
        /// <summary>How far from the spot it would come down now, in meters.</summary>
        public double Miss { get; private set; } = double.PositiveInfinity;

        public void Fly(Flight flight)
        {
            var ship = (BuiltFlight)flight;
            FlightState s = ship.State;
            if (s.Phase != FlightPhase.Flying) { Now = Step.Done; return; }
            _belly.Follow(ship);
            switch (Now)
            {
                case Step.Wait: Wait(ship); break;
                case Step.Burn: Burn(ship); break;
                case Step.Coast:
                    _belly.Lean(ship, _lift, 0);
                    if (ship.Altitude < ship.Body.Air.Top) Now = Step.Fall;
                    break;
                case Step.Fall: Fall(ship); break;
            }
        }

        /// <summary>The player steers it with its belly to the wind. The stick leans it that way, as far as it goes.</summary>
        /// <param name="stick">Which way along the ground it points, up to 1 long.</param>
        /// <param name="assist">With the stick let go, it heads for the spot by itself. Without this it falls straight.</param>
        internal void FlyByHand(BuiltFlight ship, Vec3d stick, bool assist)
        {
            if (ship.State.Phase != FlightPhase.Flying) return;
            _belly.Follow(ship);
            if (stick.Length < 0.05 && assist && ship.Altitude < ship.Body.Air.Top)
            {
                Fall(ship);
                return;
            }
            _looksAt = 0;
            Vec3d left = Vec3d.Cross(CelestialBody.Up(ship.State.Position), _belly.Heading);
            (_lift, _side) = (Vec3d.Dot(stick, _belly.Heading) * BellyFall.MostPush, Vec3d.Dot(stick, left) * BellyFall.MostPush);
            _belly.Lean(ship, _lift, _side);
        }

        private void Wait(BuiltFlight ship)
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
            if (s.Time < BurnsAt - TurnsIn) return;
            s.BellyFirst = false;
            s.SideTarget = Vec3d.Zero;
            s.NoseTarget = _burn;
            if (s.Time < BurnsAt) return;
            s.LandingEngines = true;
            Now = Step.Burn;
        }

        private void Burn(BuiltFlight ship)
        {
            FlightState s = ship.State;
            s.NoseTarget = _burn.Length > 3 ? _burn : ship.Nose;
            double push = ship.FullThrust / ship.Mass.Mass;
            if (s.EngineOn) _burn -= ship.Read().ThrustAcceleration * Flight.StepLength;
            s.Throttle = push > 0 ? Math.Clamp(_burn.Length / push, 0, 1) : 0;
            if (!s.EngineOn && Vec3d.Angle(ship.Nose, _burn) < 2 * Constants.Degree) ship.Ignite();
            if (Vec3d.Dot(_burn, ship.Nose) > 0 && ship.Supply.left > 0) return;
            ship.CutOff();
            Now = Step.Coast;
        }

        private void Fall(BuiltFlight ship)
        {
            FlightState s = ship.State;
            if (ship.Altitude < TooLow)
            {
                _belly.Lean(ship, 0, 0);
                return;
            }
            if (s.Time >= _looksAt)
            {
                _looksAt = s.Time + LooksEvery;
                const double small = 0.02;
                double drag = ship.BellyDragArea / (2 * ship.Mass.Mass);
                var now = At(_lift, _side);
                Miss = Math.Sqrt(now.ahead * now.ahead + now.left * now.left);
                var (up, across) = Correct(now, At(_lift + small, _side), At(_lift, _side + small), small);
                double all = Math.Sqrt(Math.Pow(_lift + up, 2) + Math.Pow(_side + across, 2)), fits = Math.Min(BellyFall.MostPush / Math.Max(all, 1e-9), 1);
                (_lift, _side) = ((_lift + up) * fits, (_side + across) * fits);

                (double ahead, double left) At(double lift, double side) =>
                    BellyFall.Miss(ship.Body, BellyFall.Predict(ship.Body, s.Position, s.Velocity, s.Time, drag, lift, side), _spot, _belly.Heading);
            }
            _belly.Lean(ship, _lift, _side);
        }

        /// <summary>The changes to two numbers that bring a miss to nothing, going by what a small change to each one does.</summary>
        private static (double one, double two) Correct((double ahead, double left) now, (double ahead, double left) one, (double ahead, double left) two, double small)
        {
            double a = (one.ahead - now.ahead) / small, b = (two.ahead - now.ahead) / small, c = (one.left - now.left) / small, d = (two.left - now.left) / small, all = a * d - b * c;
            return Math.Abs(all) < 1e-9 ? (0, 0) : ((b * now.left - d * now.ahead) / all, (c * now.ahead - a * now.left) / all);
        }

        /// <summary>Finds the next pass that it can come home from, and when and how to burn for that.</summary>
        private void Plan(BuiltFlight ship)
        {
            CelestialBody body = ship.Body;
            FlightState s = ship.State;
            double drag = ship.BellyDragArea / (2 * ship.Mass.Mass), lap = ship.Orbit.Period;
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
                BurnsAt = s.Time + wait - burn.Length / (ship.ThrustIn(0, true) / ship.Mass.Mass) / 2;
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

        /// <summary>How much it can change its speed by and still have enough to land with, in m/s.</summary>
        private static double Spare(BuiltFlight ship)
        {
            double mass = ship.Mass.Mass, spare = Math.Max(ship.Supply.left - KeptForLanding, 0);
            return ship.Engine == null ? 0 : ship.Engine.IspVacuum * Constants.StandardGravity * Math.Log(mass / (mass - spare));
        }
    }
}
