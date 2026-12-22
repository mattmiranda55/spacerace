using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Flies a hopper by hand. With <see cref="HoverAssist"/> on, the sticks ask for speed and letting go stops and hovers. With it
    /// off, they lean the rocket and move the throttle, and letting go only stands it up.
    /// </summary>
    public sealed class HandPilot : HandControls
    {
        private const double ClimbSpeed = 12, SinkSpeed = 10, CrossSpeed = 15;
        private const double AssistLean = 15 * Constants.Degree, HandLean = 20 * Constants.Degree;

        public bool HoverAssist = true;

        public override void Fly(Flight flight)
        {
            FlightState s = flight.State;
            if (s.Phase == FlightPhase.Crashed) return;
            if (HoverAssist)
            {
                Assisted(flight, Stick(flight), Math.Clamp(Climb, -1, 1));
                return;
            }
            s.NoseTarget = CelestialBody.Up(s.Position) + Stick(flight) * Math.Tan(HandLean);
            MoveThrottle(flight);
        }

        private static void Assisted(Flight flight, Vec3d stick, double climb)
        {
            if (flight.State.Phase == FlightPhase.Grounded && climb <= 0)
            {
                flight.CutOff();
                return;
            }
            double foot = Math.Max(flight.FootAltitude, 0);
            var (up, brake) = climb < 0 ? Hover.Descent(foot, SinkSpeed * -climb) : (ClimbSpeed * climb, 0);
            // Slower near the ground, so it's within what the legs can take by the time it gets there.
            double fastest = Math.Min(CrossSpeed, foot * 0.5);
            Hover.Hold(flight, up, brake, stick * fastest, AssistLean);
        }
    }
}
