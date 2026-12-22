using System;

namespace SpaceRace.Flight
{
    /// <summary>What a player holds. The game sets these every frame, and each hand pilot decides what they mean.</summary>
    public abstract class HandControls : IPilot
    {
        /// <summary>Seconds for the throttle to go from bottom to top.</summary>
        private const double ThrottleTime = 1.5;

        /// <summary>-1 to 1, seen from the camera.</summary>
        public double Right, Forward;
        /// <summary>-1 to 1. Up and down, or more and less.</summary>
        public double Climb;
        /// <summary>The camera's yaw round the rocket, so forward is away from the viewer. 0 looks north, and it grows to the west.</summary>
        public double Yaw;

        public abstract void Fly(Flight flight);

        /// <summary>Which way along the ground the stick points, in world axes, up to 1 long.</summary>
        protected Vec3d Stick(Flight flight)
        {
            Quatd view = CelestialBody.Upright(flight.State.Position) * Quatd.FromAxisAngle(Vec3d.UnitY, Yaw);
            return view.Rotate(new Vec3d(Right, 0, -Forward)).ClampedTo(1);
        }

        /// <summary>Moves the throttle. It runs from the least the engine can do to full, and below the bottom is off.</summary>
        protected void MoveThrottle(Flight flight)
        {
            FlightState s = flight.State;
            if (flight.Engine == null) return;
            double climb = Math.Clamp(Climb, -1, 1);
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
