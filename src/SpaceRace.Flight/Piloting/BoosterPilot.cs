using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Brings a first stage home: turns round, burns back toward the pad on every engine, falls engines first
    /// steering on its fins, and lands on the few engines meant for it.
    /// </summary>
    public sealed class BoosterPilot : IPilot
    {
        private const double MaxLean = 12 * Constants.Degree, LandingLean = 10 * Constants.Degree;
        /// <summary>Below this many meters for each second of turn time, it only closes in on the pad as fast as it can still stop.</summary>
        private const double SettleHeight = 15;
        /// <summary>Burns this much early, so there's time to correct.</summary>
        private const double BurnMargin = 1.1;

        public enum Step { TurnRound, BurnBack, Fall, Land, Done }

        private readonly GroundSite _pad;
        private readonly LandingBurn _burn = new LandingBurn();
        private Vec3d _home;

        public BoosterPilot(GroundSite pad) { _pad = pad; }

        public Step Now { get; private set; } = Step.TurnRound;

        public void Fly(Flight flight)
        {
            FlightState s = flight.State;
            if (s.Phase != FlightPhase.Flying) { Now = Step.Done; return; }
            switch (Now)
            {
                case Step.TurnRound:
                    // Turning while the upper stage is still in the nose would hit it.
                    if (flight.JawsOpen)
                    {
                        s.NoseTarget = flight.Nose;
                        break;
                    }
                    flight.PutGridFinsOut();
                    // It can be handed over at any point.
                    if (Falling.PastTurningBack(flight))
                    {
                        StartFalling(flight);
                        Fall(flight);
                        break;
                    }
                    _home = Home(flight, _pad);
                    s.NoseTarget = _home;
                    if (Vec3d.Angle(flight.Nose, _home) > 10 * Constants.Degree) break;
                    s.LandingEngines = false;
                    s.Throttle = 1;
                    flight.Ignite();
                    Now = Step.BurnBack;
                    break;
                case Step.BurnBack: BurnBack(flight); break;
                case Step.Fall: Fall(flight); break;
                case Step.Land: Land(flight, ToPad(flight)); break;
            }
        }

        /// <summary>The way to burn to land at a spot: level, from where it would come down now toward there.</summary>
        internal static Vec3d Home(Flight flight, GroundSite pad)
        {
            Vec3d up = CelestialBody.Up(flight.State.Position);
            return Touchdown.Predict(flight).MissTo(pad, flight).Without(up).Normalized;
        }

        private void BurnBack(Flight flight)
        {
            FlightState s = flight.State;
            Vec3d miss = Touchdown.Predict(flight).MissTo(_pad, flight);
            double left = Vec3d.Dot(miss, _home);
            // Follow the way home until it's close, where the direction starts to swing.
            if (left > 5_000) _home = miss.Without(CelestialBody.Up(s.Position)).Normalized;
            s.NoseTarget = _home;
            s.Throttle = Math.Clamp(left / 20_000, 0, 1);
            if (left < 3_000) s.LandingEngines = true;
            if (left > 0 && s.EngineOn) return;
            StartFalling(flight);
        }

        private void StartFalling(Flight flight)
        {
            flight.CutOff();
            flight.State.LandingEngines = true;
            Now = Step.Fall;
        }

        private void Fall(Flight flight)
        {
            Touchdown hit = Touchdown.Predict(flight);
            // Whatever it's going to miss by, made up evenly over the time that's left.
            double seconds = Math.Max(hit.Seconds, 5);
            Falling.Push(flight, hit.MissTo(_pad, flight) * (8 / (seconds * seconds)), MaxLean);
            if (flight.Altitude > 20_000 || flight.FootAltitude > _burn.Height(flight) * BurnMargin) return;
            flight.UnfoldLegs();
            flight.State.LandingEngines = !_burn.AllFirst;
            flight.Ignite();
            Now = Step.Land;
        }

        private Vec3d ToPad(Flight flight) =>
            (flight.Body.PointAbove(_pad, 0, flight.State.Time) - flight.State.Position).Without(CelestialBody.Up(flight.State.Position));

        private static void Land(Flight flight, Vec3d toPad)
        {
            double turn = Falling.TurnTime(flight);
            Vec3d drift = Falling.DriftSoon(flight);
            // Get to the pad with no sideways speed left, both at touchdown.
            double seconds = Math.Max(Falling.SecondsLeft(flight), 5.6 * turn);
            Vec3d across = toPad * (6 / (seconds * seconds)) - drift * (4 / seconds);
            // For the last few meters, standing still matters more than the middle of the pad.
            double foot = Math.Max(flight.FootAltitude, 0);
            if (foot < SettleHeight * turn) across = ((toPad * (0.24 / turn)).ClampedTo(foot * 0.2 / turn) - drift) * (0.64 / turn);
            Falling.Accelerate(flight, across, LandingLean);
            Falling.Brake(flight);
        }
    }
}
