using System;

namespace SpaceRace.Flight
{
    /// <summary>What a player holds. The game sets these every frame, and each hand pilot decides what they mean.</summary>
    public abstract class HandControls : IPilot
    {
        /// <summary>Seconds for the throttle to go from bottom to top.</summary>
        private const double ThrottleTime = 1.5;
        /// <summary>How fast the stick swings the nose, in radians per second.</summary>
        private const double SwingRate = 10 * Constants.Degree;

        private Vec3d _held;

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

        /// <summary>The stick swings the nose, and it stays where it's left.</summary>
        /// <param name="limit">Brings back a direction that's too far for the rocket. Null leaves it all to the player.</param>
        protected void SwingNose(Flight flight, Func<Vec3d, Vec3d>? limit = null)
        {
            FlightState s = flight.State;
            if (_held.LengthSquared == 0) _held = flight.Nose;
            Vec3d stick = Stick(flight);
            // Pushed straight back over the nose, it goes up and over.
            if (Vec3d.Dot(stick, _held) < 0) stick += CelestialBody.Up(s.Position) * (stick.Length * 0.1);
            Vec3d way = stick.Without(_held);
            if (way.Length > 0.02) _held = (_held + way.Normalized * (SwingRate * Math.Min(stick.Length, 1) * Flight.StepLength)).Normalized;
            if (limit != null) _held = limit(_held);
            s.NoseTarget = _held;
        }

        /// <summary>Next time the stick swings the nose, it starts from wherever that is by then.</summary>
        protected void LetGoOfNose() => _held = Vec3d.Zero;

        /// <summary>Moves the throttle. It runs from the least the engine can do to full, and below the bottom is off.</summary>
        /// <param name="stop">What to do instead of stopping the engine at once.</param>
        protected void MoveThrottle(Flight flight, Action? stop = null)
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
            if (throttle < least)
            {
                if (stop == null) flight.CutOff();
                else stop();
            }
            s.Throttle = Math.Clamp(throttle, least, 1);
        }
    }
}
