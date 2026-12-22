using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Flies by hand. The game sets the sticks every frame and this turns them into the same controls an autopilot
    /// uses. With <see cref="HoverAssist"/> on, the sticks ask for speed and letting go stops and hovers. With it
    /// off, they lean the rocket and move the throttle, and letting go only stands it up.
    /// </summary>
    public sealed class HandPilot : IPilot
    {
        private const double ClimbSpeed = 12, SinkSpeed = 10, CrossSpeed = 15;
        private const double AssistLean = 15 * Constants.Degree, HandLean = 20 * Constants.Degree;
        /// <summary>Seconds for the throttle to go from bottom to top.</summary>
        private const double ThrottleTime = 1.5;

        /// <summary>-1 to 1, seen from the camera.</summary>
        public double Right, Forward;
        /// <summary>-1 to 1. Climb speed with the assist on, otherwise which way the throttle moves.</summary>
        public double Climb;
        /// <summary>The camera's yaw round the rocket, so forward is away from the viewer. 0 looks north, and it grows to the west.</summary>
        public double Yaw;
        public bool HoverAssist = true;

        public void Fly(Flight flight)
        {
            FlightState s = flight.State;
            if (s.Phase == FlightPhase.Crashed) return;

            Quatd view = CelestialBody.Upright(s.Position) * Quatd.FromAxisAngle(Vec3d.UnitY, Yaw);
            Vec3d stick = view.Rotate(new Vec3d(Right, 0, -Forward)).ClampedTo(1);
            double climb = Math.Clamp(Climb, -1, 1);
            if (HoverAssist) Assisted(flight, stick, climb);
            else ByHand(flight, stick, climb);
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

        private static void ByHand(Flight flight, Vec3d stick, double climb)
        {
            FlightState s = flight.State;
            s.NoseTarget = CelestialBody.Up(s.Position) + stick * Math.Tan(HandLean);
            if (flight.Engine == null) return;

            // The throttle runs from the least the engine can do to full. Below the bottom is off.
            double least = flight.Engine.MinThrottle;
            if (!s.EngineOn)
            {
                if (climb <= 0) return;
                s.Throttle = least;
                flight.Ignite();
                return;
            }
            double throttle = Math.Max(s.Throttle, least) + climb * (1 - least) / ThrottleTime * Flight.StepLength;
            if (throttle < least) flight.CutOff();
            s.Throttle = Math.Clamp(throttle, least, 1);
        }
    }
}
