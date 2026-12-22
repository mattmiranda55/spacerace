using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Flies a two-stage rocket east into a circular orbit and lets its payload go: straight up, a turn that
    /// keeps the nose close to the airflow, a coast to the top, then a burn to round the orbit out.
    /// </summary>
    public sealed class OrbitPilot : IPilot
    {
        private const double TurnStart = 400;
        private const double MaxPressure = 35_000;
        private const double MaxLeanInAir = 3 * Constants.Degree;
        private const double PayloadWait = 10;

        public enum Step { Climb, Coast, Trim, Circularize, Orbit, Done }

        private readonly double _altitude, _boosterReserve, _handover, _turnEnd, _turnShape, _stagingPressure;
        private bool _staging;
        private double _orbitAt;
        private Vec3d _lastNose;

        /// <param name="altitude">Height of the orbit in meters.</param>
        /// <param name="boosterReserve">Share of the first stage's propellant kept for landing it.</param>
        /// <param name="handover">
        /// The first stage cuts off once its path would top out this high, then stays on until the air has thinned
        /// to <paramref name="stagingPressure"/> (dynamic pressure, Pa).
        /// </param>
        /// <param name="turnEnd">Height where the nose reaches the horizon.</param>
        /// <param name="turnShape">Below 1 leans over early, above 1 stays steep for longer.</param>
        public OrbitPilot(double altitude, double boosterReserve, double handover = 60_000,
            double turnEnd = 55_000, double turnShape = 0.6, double stagingPressure = 800)
        {
            _handover = handover;
            _turnEnd = turnEnd;
            _turnShape = turnShape;
            _stagingPressure = stagingPressure;
            _altitude = altitude;
            _boosterReserve = boosterReserve;
        }

        /// <summary>The first stage once it's been let go, waiting for someone to fly it.</summary>
        public Flight? Booster { get; private set; }

        public Step Now { get; private set; } = Step.Climb;

        public void Fly(Flight flight)
        {
            FlightState s = flight.State;
            if (s.Phase == FlightPhase.Crashed) return;
            if (s.Fairing && flight.Altitude > flight.Body.Air.Top) flight.DropFairing();
            switch (Now)
            {
                case Step.Climb: Climb(flight); break;
                case Step.Coast: Coast(flight); break;
                case Step.Trim: Trim(flight); break;
                case Step.Circularize: Circularize(flight); break;
                case Step.Orbit:
                    if (s.Time - _orbitAt < PayloadWait) break;
                    flight.Separate();
                    s.NoseTarget = Vec3d.Zero;
                    Now = Step.Done;
                    break;
            }
        }

        private void Climb(Flight flight)
        {
            FlightState s = flight.State;
            Rocket.Stage stage = flight.Rocket.Stages[s.Stage];
            double apoapsis = flight.Orbit.ApoapsisRadius - flight.Body.Radius;
            if (s.Stage == 0 && (_staging || apoapsis >= _handover || s.Propellant[0] <= stage.Propellant * _boosterReserve))
            {
                // Coast nose first until the air is too thin to turn over either half, then let go.
                _staging = true;
                flight.CutOff();
                s.NoseTarget = flight.SurfaceVelocity;
                if (flight.Read().DynamicPressure > _stagingPressure && flight.Altitude < apoapsis - 1_000) return;
                Booster = flight.Separate();
            }
            if (apoapsis >= _altitude)
            {
                flight.CutOff();
                Now = Step.Coast;
                return;
            }
            flight.Ignite();

            double altitude = flight.Altitude;
            double turned = Math.Clamp((altitude - TurnStart) / (_turnEnd - TurnStart), 0, 1);
            double pitch = Math.PI / 2 * (1 - Math.Pow(turned, _turnShape));
            Vec3d up = CelestialBody.Up(s.Position);
            Vec3d nose = up * Math.Sin(pitch) + Ahead(s) * Math.Cos(pitch);

            Readings now = flight.Read();
            if (now.DynamicPressure > 100)
            {
                Vec3d flow = flight.SurfaceVelocity.Normalized;
                double lean = Vec3d.Angle(flow, nose);
                if (lean > MaxLeanInAir)
                    nose = Quatd.FromAxisAngle(Vec3d.Cross(flow, nose), MaxLeanInAir).Rotate(flow);
            }
            // Straight into the airflow before the engine stops, or the thrusters alone can't hold it.
            if (apoapsis > (s.Stage == 0 ? _handover : _altitude) * 0.85) nose = flight.SurfaceVelocity;
            s.NoseTarget = nose;

            double full = flight.Engine!.FullThrust(flight.Body.Air.Pressure(altitude));
            double limit = MaxAcceleration(altitude) * now.Mass / full;
            double ease = 1 - (now.DynamicPressure - MaxPressure * 0.9) / (MaxPressure * 0.2);
            s.Throttle = Math.Clamp(Math.Min(limit, ease), 0, 1);
        }

        /// <summary>A stately liftoff, building to 4 g once it's high.</summary>
        private static double MaxAcceleration(double altitude) =>
            Constants.StandardGravity * Math.Min(1.7 + altitude / 10_000, 4);

        private void Coast(Flight flight)
        {
            FlightState s = flight.State;
            if (flight.Altitude < flight.Body.Air.Top)
            {
                // Nose into the airflow, or what's left of the air turns it over.
                s.NoseTarget = flight.SurfaceVelocity;
                return;
            }
            s.NoseTarget = Ahead(s);
            Orbit orbit = flight.Orbit;
            // Air on the way up takes a little off the top. Put it back once there's no more air to take it.
            if (orbit.ApoapsisRadius - flight.Body.Radius < _altitude - 300) { Now = Step.Trim; return; }
            double atTop = orbit.AngularMomentum / orbit.ApoapsisRadius;
            double needed = Math.Sqrt(flight.Body.Mu / orbit.ApoapsisRadius) - atTop;
            double push = flight.Engine!.FullThrust(0) / flight.Mass.Mass;
            double left = orbit.TimeToApoapsis;
            if (left > needed / push / 2 && left < orbit.Period / 2) return;
            _lastNose = Missing(flight);
            Now = Step.Circularize;
        }

        private void Trim(Flight flight)
        {
            FlightState s = flight.State;
            s.NoseTarget = Ahead(s);
            s.Throttle = 0;
            if (Vec3d.Angle(flight.Nose, s.NoseTarget) < 3 * Constants.Degree) flight.Ignite();
            if (flight.Orbit.ApoapsisRadius - flight.Body.Radius < _altitude) return;
            flight.CutOff();
            Now = Step.Coast;
        }

        private void Circularize(Flight flight)
        {
            FlightState s = flight.State;
            Vec3d missing = Missing(flight);
            double push = flight.Engine!.FullThrust(0) / flight.Mass.Mass;
            // The direction swings wildly over the last few m/s, so it stays where it was.
            if (missing.Length > 5) _lastNose = missing;
            s.NoseTarget = _lastNose;
            s.Throttle = Math.Clamp(missing.Length / push, 0, 1);
            flight.Ignite();
            double perStep = push * Math.Max(s.Throttle, flight.Engine.MinThrottle) * Flight.StepLength;
            if (s.EngineOn && Vec3d.Dot(missing, flight.Nose) > perStep / 2) return;
            flight.CutOff();
            _orbitAt = s.Time;
            Now = Step.Orbit;
        }

        /// <summary>The change in speed that would make the orbit round right here.</summary>
        private static Vec3d Missing(Flight flight)
        {
            FlightState s = flight.State;
            return Ahead(s) * Math.Sqrt(flight.Body.Mu / s.Position.Length) - s.Velocity;
        }

        /// <summary>Level with the horizon, the way it's going.</summary>
        private static Vec3d Ahead(FlightState s) => s.Velocity.Without(CelestialBody.Up(s.Position)).Normalized;
    }
}
