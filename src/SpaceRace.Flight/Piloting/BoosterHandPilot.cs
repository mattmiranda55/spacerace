using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Flies a first stage home by hand. With <see cref="LandingAssist"/> on, it points itself and manages the
    /// throttle; the player decides when to burn and when to stop, and steers. With it off, the stick swings the nose,
    /// which stays where it's put, and the throttle, engines and legs are all up to the player.
    /// </summary>
    public sealed class BoosterHandPilot : HandControls
    {
        private const double SwingRate = 10 * Constants.Degree;
        private const double HomeLean = 20 * Constants.Degree, FallLean = 12 * Constants.Degree, LandingLean = 10 * Constants.Degree;
        /// <summary>Close enough to the pad that the way home stops being a clear direction, in meters.</summary>
        private const double Close = 5_000;
        /// <summary>Sinking this fast, it's done turning back and gets ready to land.</summary>
        private const double FallSpeed = 200;
        private const double TooLowToTurnBack = 20_000;
        private const double DriftSpeed = 15;

        private readonly GroundSite _pad;
        private Vec3d _home, _held;

        public BoosterHandPilot(GroundSite pad) { _pad = pad; }

        public bool LandingAssist = true;
        /// <summary>Turning back is over and it's coming down engines first.</summary>
        public bool ComingDown { get; private set; }

        /// <summary>From where it would come down now to the pad, along the ground. This is what a player steers by.</summary>
        public Vec3d Miss(Flight flight) => Touchdown.Predict(flight).MissTo(_pad, flight);

        /// <summary>Height at which the landing burn has to start.</summary>
        public static double BurnHeight(Flight flight) => Falling.BurnHeight(flight);

        public override void Fly(Flight flight)
        {
            FlightState s = flight.State;
            if (s.Phase != FlightPhase.Flying) return;
            // Kept up to date with the assist off too, or switching it on low down would turn it back for home.
            double sinking = -Vec3d.Dot(flight.SurfaceVelocity, CelestialBody.Up(s.Position));
            bool startsDown = !ComingDown && (sinking > FallSpeed || sinking > 0 && flight.Altitude < TooLowToTurnBack);
            ComingDown |= startsDown;
            if (!LandingAssist)
            {
                ByHand(flight);
                return;
            }
            _held = Vec3d.Zero;
            flight.PutGridFinsOut();
            if (startsDown) flight.CutOff();
            if (!ComingDown) TurnBack(flight);
            else if (Climb > 0) Land(flight);
            else Fall(flight);
        }

        private void TurnBack(Flight flight)
        {
            FlightState s = flight.State;
            Vec3d miss = Miss(flight);
            if (miss.Length > Close || _home.LengthSquared == 0) _home = miss.Without(CelestialBody.Up(s.Position)).Normalized;
            s.NoseTarget = _home + Stick(flight) * Math.Tan(HomeLean);
            if (Climb <= 0)
            {
                flight.CutOff();
                return;
            }
            // Gentler as the pad gets close, so there's time to let go.
            s.LandingEngines = miss.Length < Close;
            s.Throttle = miss.Length / 20_000;
            // Lit only once it's pointing the right way.
            if (s.EngineOn || Vec3d.Angle(flight.Nose, s.NoseTarget) < 15 * Constants.Degree) flight.Ignite();
        }

        private void Fall(Flight flight)
        {
            flight.CutOff();
            flight.State.LandingEngines = true;
            Vec3d stick = Stick(flight);
            // Far more than it can do, so it leans as far as the stick is pushed.
            Falling.Push(flight, stick * 1000, FallLean * stick.Length);
            if (flight.FootAltitude < Falling.BurnHeight(flight)) flight.UnfoldLegs();
        }

        private void Land(Flight flight)
        {
            flight.State.LandingEngines = true;
            flight.Ignite();
            flight.UnfoldLegs();
            Vec3d drift = flight.SurfaceVelocity.Without(CelestialBody.Up(flight.State.Position));
            double foot = Math.Max(flight.FootAltitude, 0);
            Vec3d wanted = Stick(flight) * Math.Min(DriftSpeed, foot * 0.25);
            Falling.Accelerate(flight, (wanted - drift) * 0.8, LandingLean);
            Falling.Brake(flight);
        }

        private void ByHand(Flight flight)
        {
            FlightState s = flight.State;
            if (_held.LengthSquared == 0) _held = flight.Nose;
            Vec3d stick = Stick(flight);
            // Pushed straight back over the nose, it goes up and over.
            if (Vec3d.Dot(stick, _held) < 0) stick += CelestialBody.Up(s.Position) * (stick.Length * 0.1);
            Vec3d way = stick.Without(_held);
            if (way.Length > 0.02) _held = (_held + way.Normalized * (SwingRate * Math.Min(stick.Length, 1) * Flight.StepLength)).Normalized;
            s.NoseTarget = _held;
            MoveThrottle(flight);
        }
    }
}
