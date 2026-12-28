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
        private const double HomeLean = 20 * Constants.Degree, FallLean = 12 * Constants.Degree, LandingLean = 10 * Constants.Degree;
        /// <summary>Close enough to the pad that the way home stops being a clear direction, in meters.</summary>
        private const double Close = 5_000;
        private const double DriftSpeed = 15;
        /// <summary>Meters from a tower that it lines itself up from.</summary>
        private const double HelpsWithin = 40;
        /// <summary>Meters from the middle and meters a second. Further off or faster than this it needs a firm push, or the arms don't have time to close.</summary>
        private const double NearlyThere = 2.5, NearlyStill = 0.8;

        private readonly GroundSite _pad;
        private readonly LandingBurn _burn = new LandingBurn();
        private Vec3d _home;

        public BoosterHandPilot(GroundSite pad) { _pad = pad; }

        public bool LandingAssist = true;
        /// <summary>Turning back is over and it's coming down engines first.</summary>
        public bool ComingDown { get; private set; }

        /// <summary>From where it would come down now to the pad, along the ground. This is what a player steers by.</summary>
        public Vec3d Miss(Flight flight) => Touchdown.Predict(flight).MissTo(_pad, flight);

        /// <summary>Height at which the landing burn has to start.</summary>
        public double BurnHeight(Flight flight) => _burn.Height(flight);

        public override void Fly(Flight flight)
        {
            FlightState s = flight.State;
            if (s.Phase != FlightPhase.Flying) return;
            // Kept up to date with the assist off too, or switching it on low down would turn it back for home.
            bool startsDown = !ComingDown && Falling.PastTurningBack(flight);
            ComingDown |= startsDown;
            if (!LandingAssist)
            {
                SwingNose(flight);
                MoveThrottle(flight);
                return;
            }
            LetGoOfNose();
            // Brake panels are in the way while it burns.
            if (Falling.ForTower(flight) && flight.State.EngineOn) flight.FoldGridFins();
            else flight.PutGridFinsOut();
            if (startsDown) flight.CutOff();
            if (!ComingDown) TurnBack(flight);
            else if (Climb > 0) Land(flight);
            else Fall(flight);
        }

        private void TurnBack(Flight flight)
        {
            FlightState s = flight.State;
            // Turning while the upper stage is still in the nose would hit it.
            if (flight.JawsOpen)
            {
                s.NoseTarget = flight.Nose;
                return;
            }
            Vec3d miss = Miss(flight);
            if (miss.Length > Close || _home.LengthSquared == 0) _home = miss.Without(CelestialBody.Up(s.Position)).Normalized;
            Falling.BurnTo(flight, _home + Stick(flight) * Math.Tan(HomeLean));
            if (Climb <= 0)
            {
                flight.CutOff();
                return;
            }
            // Gentler as the pad gets close, so there's time to let go.
            s.LandingEngines = miss.Length < Close;
            s.Throttle = miss.Length / Falling.EasesFrom(flight);
            // Lit only once it's pointing the right way.
            if (s.EngineOn || Vec3d.Angle(flight.Nose, s.NoseTarget) < 15 * Constants.Degree) flight.Ignite();
        }

        private void Fall(Flight flight)
        {
            flight.CutOff();
            flight.State.LandingEngines = true;
            Vec3d stick = Stick(flight);
            // Far more than it can do, so it leans as far as the stick is pushed.
            Falling.Push(flight, stick * 1000, (Falling.ForTower(flight) ? Falling.TowerLean : FallLean) * stick.Length);
            if (flight.HeightLeft < BurnHeight(flight)) flight.UnfoldLegs();
        }

        private void Land(Flight flight)
        {
            if (!flight.State.EngineOn) flight.State.LandingEngines = !_burn.AllFirst;
            flight.Ignite();
            flight.UnfoldLegs();
            double foot = Math.Max(flight.HeightLeft, 0), turn = Falling.TurnTime(flight);
            // Squared, because a stick that is all or nothing sets a long rocket swaying.
            Vec3d wanted = Stick(flight) * Math.Min(DriftSpeed / turn, foot * 0.2 / (turn * turn));
            Vec3d drift = Falling.DriftSoon(flight), toPad = Falling.ToPad(flight, _pad);
            // A tower's arms only reach a little way, so close to them it lines itself up while the stick is let go.
            bool helps = Falling.ForTower(flight) && wanted.LengthSquared == 0 && toPad.Length < HelpsWithin;
            Falling.Accelerate(flight, helps ? Falling.Settle(toPad, drift, foot, turn, toPad.Length < NearlyThere && drift.Length < NearlyStill) : (wanted - drift) * (0.7 / (turn * turn)), LandingLean);
            Falling.Brake(flight);
        }
    }
}
