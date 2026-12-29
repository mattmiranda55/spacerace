using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Flies a two-stage rocket east into a circular orbit and lets its payload go: straight up, a turn that
    /// keeps the nose close to the airflow, a coast to the top, then a burn to round the orbit out.
    /// </summary>
    public sealed class OrbitPilot : IPilot
    {
        private const double PayloadWait = 10;

        public enum Step { Climb, Coast, Trim, Circularize, Orbit, Done }

        private readonly double _altitude, _boosterReserve, _handover, _stagingPressure;
        private readonly Ascent _ascent;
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
        public OrbitPilot(double altitude, double boosterReserve, double handover = Ascent.StagingApoapsis,
            double turnEnd = 55_000, double turnShape = 0.6, double stagingPressure = Ascent.ThinAir)
        {
            _handover = handover;
            _ascent = new Ascent(turnEnd, turnShape);
            _stagingPressure = stagingPressure;
            _altitude = altitude;
            _boosterReserve = boosterReserve;
        }

        /// <summary>Takes what's left of a rocket from the VAB the rest of the way up. Its stages, fairing and payload stay with the player.</summary>
        internal static OrbitPilot ForBuilt(double altitude) => new OrbitPilot(altitude, 0);

        public Step Now { get; private set; } = Step.Climb;

        public void Fly(Flight flight)
        {
            FlightState s = flight.State;
            if (s.Phase == FlightPhase.Crashed) return;
            if (flight.Engine == null) Now = Step.Done;
            if (s.Fairing && flight.Altitude > flight.Body.Air.Top) flight.DropFairing();
            switch (Now)
            {
                case Step.Climb: Climb(flight); break;
                case Step.Coast: Coast(flight); break;
                case Step.Trim: Trim(flight); break;
                case Step.Circularize: Circularize(flight); break;
                case Step.Orbit:
                    if (s.Time - _orbitAt < PayloadWait) break;
                    if (flight is BuiltFlight) { Now = Step.Done; break; }
                    // Out of propellant too soon. There's no point letting the satellite go.
                    if (!Ascent.InOrbit(flight)) { Now = Step.Done; break; }
                    flight.Separate();
                    s.NoseTarget = Vec3d.Zero;
                    Now = Step.Done;
                    break;
            }
        }

        private void Climb(Flight flight)
        {
            FlightState s = flight.State;
            if (flight.Parting)
            {
                s.NoseTarget = flight.SurfaceVelocity;
                return;
            }
            double apoapsis = Ascent.Apoapsis(flight);
            bool drops = s.Stage == 0 && !(flight is BuiltFlight);
            if (drops && (_staging || apoapsis >= _handover || s.Propellant[0] <= flight.Rocket.Stages[0].Propellant * _boosterReserve))
            {
                // Coast nose first until the air is too thin to turn over either half, then let go.
                _staging = true;
                if (Ascent.ReadyToStop(flight)) flight.CutOff();
                if (s.EngineOn) return;
                if (flight.Read().DynamicPressure > _stagingPressure && flight.Altitude < apoapsis - 1_000) return;
                flight.Separate();
                return;
            }
            if (apoapsis >= _altitude)
            {
                // Only the engine holds some rockets straight in thick air, so it stays on low until they can do without.
                if (flight is BuiltFlight { HoldsWithoutEngines: false } && s.EngineOn)
                {
                    s.NoseTarget = flight.SurfaceVelocity;
                    s.Throttle = 0;
                    return;
                }
                flight.CutOff();
                Now = Step.Coast;
                return;
            }
            // Straight into the airflow before the engine stops, or the thrusters alone can't hold it.
            bool stopping = apoapsis > (drops ? _handover : _altitude) * 0.85;
            s.NoseTarget = stopping ? flight.SurfaceVelocity : _ascent.Nose(flight);
            s.Throttle = Ascent.Throttle(flight);
            LightWhenLinedUp(flight);
        }

        /// <summary>
        /// Whoever flew it last may have left the nose pointing anywhere. In the air it can't wait for that, because
        /// swinging the engine is the only thing strong enough to turn it.
        /// </summary>
        private static bool LightWhenLinedUp(Flight flight)
        {
            FlightState s = flight.State;
            bool linedUp = s.EngineOn || s.Phase == FlightPhase.Grounded || flight.Read().DynamicPressure > 20 || Vec3d.Angle(flight.Nose, s.NoseTarget) < 20 * Constants.Degree;
            if (linedUp) flight.Ignite();
            return linedUp;
        }

        private void Coast(Flight flight)
        {
            FlightState s = flight.State;
            if (flight.Altitude < flight.Body.Air.Top)
            {
                // Nose into the airflow, or what's left of the air turns it over.
                s.NoseTarget = flight.SurfaceVelocity;
                return;
            }
            s.NoseTarget = Ascent.Ahead(s);
            // Air on the way up takes a little off the top. Put it back once there's no more air to take it.
            if (Ascent.Apoapsis(flight) < _altitude - 300) { Now = Step.Trim; return; }
            // Handed over in orbit at the right height, tidying up now beats waiting half a lap for the top.
            bool there = Ascent.InOrbit(flight) && Math.Abs(flight.Altitude - _altitude) < 2_000;
            if (!there && Ascent.SecondsToRounding(flight) > 0) return;
            _lastNose = Ascent.Missing(flight);
            Now = Step.Circularize;
        }

        private void Trim(Flight flight)
        {
            FlightState s = flight.State;
            s.NoseTarget = Ascent.Ahead(s);
            s.Throttle = 0;
            if (Vec3d.Angle(flight.Nose, s.NoseTarget) < 3 * Constants.Degree) flight.Ignite();
            if (Ascent.Apoapsis(flight) < _altitude) return;
            flight.CutOff();
            Now = Step.Coast;
        }

        private void Circularize(Flight flight)
        {
            FlightState s = flight.State;
            Vec3d missing = Ascent.Missing(flight);
            double push = flight.ThrustIn(0) / flight.Mass.Mass;
            // The direction swings wildly over the last few m/s, so it stays where it was.
            if (missing.Length > 5) _lastNose = missing;
            s.NoseTarget = _lastNose;
            s.Throttle = Math.Clamp(missing.Length / push, 0, 1);
            if (!LightWhenLinedUp(flight)) return;
            double perStep = push * Math.Max(s.Throttle, flight.Engine!.MinThrottle) * Flight.StepLength;
            if (s.EngineOn && Vec3d.Dot(missing, flight.Nose) > perStep / 2) return;
            flight.CutOff();
            _orbitAt = s.Time;
            Now = Step.Orbit;
        }
    }
}
