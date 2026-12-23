using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Flies a launcher to orbit by hand. With <see cref="AscentAssist"/> on, it points itself up the usual path and
    /// works the throttle; the player lights and stops the engine and lets the stages go, and can steer off the path.
    /// With it off, the stick swings the nose, which stays where it's put, and the throttle is up to the player.
    /// </summary>
    public sealed class LaunchHandPilot : HandControls
    {
        private const double SteerLean = 10 * Constants.Degree;
        /// <summary>Speed left to gain below which the direction swings too wildly to follow, in m/s.</summary>
        private const double Nearly = 5;
        /// <summary>Speed left to gain below which the burn stops itself once it can't get any closer, in m/s.</summary>
        private const double CloseToRound = 150;
        /// <summary>Share of the wanted height that's worth rounding out at, instead of climbing on.</summary>
        private const double HighEnough = 0.85;

        /// <summary>Seconds before the best moment that a burn already going counts as rounding out.</summary>
        private const double NearlyTime = 20;

        private readonly Ascent _ascent = new Ascent();
        private readonly double _altitude, _boosterReserve;
        private Vec3d _toRound;
        // As if already held, so a key that was down for the other half doesn't light this one.
        private bool _keyDown = true;

        /// <param name="altitude">Height of the orbit to help with, in meters.</param>
        /// <param name="boosterReserve">Share of the first stage's propellant to leave in it.</param>
        public LaunchHandPilot(double altitude, double boosterReserve)
        {
            _altitude = altitude;
            _boosterReserve = boosterReserve;
        }

        public bool AscentAssist = true;

        /// <summary>
        /// Told to stop the engine, but waiting until that won't tumble the rocket. Lighting it again calls it off, and
        /// without the assist it stops at once.
        /// </summary>
        public bool Stopping { get; private set; }

        /// <summary>High enough at the top, and out of the air. All that's left is to round out the orbit.</summary>
        public bool Rounding { get; private set; }

        /// <summary>A burn that started on the way up is still a climb out of the air, until it's nearly time to round out.</summary>
        private bool IsRounding(Flight flight) =>
            flight.Altitude > flight.Body.Air.Top && Ascent.Apoapsis(flight) > _altitude * HighEnough
            && (Rounding || !flight.State.EngineOn || Ascent.InOrbit(flight) || Ascent.SecondsToRounding(flight) < NearlyTime);

        public override void Fly(Flight flight)
        {
            FlightState s = flight.State;
            bool pressed = Climb > 0 && !_keyDown;
            _keyDown = Climb > 0;
            if (s.Phase == FlightPhase.Crashed) return;
            if (flight.Engine == null)
            {
                s.NoseTarget = Vec3d.Zero;
                return;
            }
            if (!AscentAssist)
            {
                if (Stopping) flight.CutOff();
                Stopping = false;
                SwingNose(flight);
                MoveThrottle(flight);
                return;
            }
            LetGoOfNose();
            if (flight.Altitude > flight.Body.Air.Top) flight.DropFairing();
            Rounding = IsRounding(flight);
            // Pressed once, not held: these burns are long.
            if (pressed) flight.Ignite();
            Stopping = s.EngineOn && !pressed && (Stopping || Climb < 0);
            if (Rounding) RoundOut(flight);
            else GoUp(flight);
            // It keeps to its path until the air has nearly thinned enough.
            if (!Stopping || flight.Read().DynamicPressure > Ascent.ThickAir * 1.2) return;
            if (s.Phase == FlightPhase.Grounded || Ascent.ReadyToStop(flight)) flight.CutOff();
        }

        /// <summary>Nearly high enough for the first stage, or nearly out of propellant for it.</summary>
        private bool StopsSoon(Flight flight) => flight.State.Stage == 0
            && (Ascent.Apoapsis(flight) > Ascent.StagingApoapsis * 0.85
                || flight.State.Propellant[0] < flight.Rocket.Stages[0].Propellant * (_boosterReserve + 0.05));

        private void GoUp(Flight flight)
        {
            FlightState s = flight.State;
            bool coastingInAir = !s.EngineOn && s.Phase == FlightPhase.Flying && flight.Altitude < flight.Body.Air.Top;
            s.NoseTarget = coastingInAir || StopsSoon(flight) ? flight.SurfaceVelocity : _ascent.Nose(flight, Steering(flight));
            s.Throttle = Ascent.Throttle(flight);
            // Gentler as the top of the path gets to the right height, so there's time to stop.
            if (s.Stage > 0) s.Throttle = Math.Min(s.Throttle, Math.Max(_altitude - Ascent.Apoapsis(flight), 0) / 10_000);
        }

        private void RoundOut(Flight flight)
        {
            FlightState s = flight.State;
            Vec3d missing = Ascent.Missing(flight);
            if (missing.Length > Nearly || _toRound.LengthSquared == 0) _toRound = missing.Normalized;
            s.NoseTarget = _toRound + Steering(flight);
            double push = flight.Engine!.FullThrust(0) / flight.Mass.Mass;
            s.Throttle = Math.Clamp(missing.Length / push, 0, 1);
            double perStep = push * Math.Max(s.Throttle, flight.Engine.MinThrottle) * Flight.StepLength;
            // As round as it gets with the nose this way. Burning on would only spoil it.
            if (missing.Length < CloseToRound && Vec3d.Dot(missing, flight.Nose) < perStep / 2) flight.CutOff();
        }

        private Vec3d Steering(Flight flight) => Stick(flight) * Math.Tan(SteerLean);
    }
}
