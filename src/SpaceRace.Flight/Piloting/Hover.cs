using System;

namespace SpaceRace.Flight
{
    /// <summary>Holds a rocket at a speed over the ground, standing on its engine. Autopilots and assists share it.</summary>
    internal static class Hover
    {
        private const double TouchdownSpeed = 1.5, Braking = 1.5;
        /// <summary>How far off the wanted climb speed can get before the engine is cut or relit.</summary>
        private const double PulseBand = 0.5;

        /// <param name="up">Wanted climb speed, m/s.</param>
        /// <param name="brake">Extra upward acceleration the plan already knows it needs.</param>
        /// <param name="across">Wanted speed along the ground, in world axes.</param>
        /// <param name="maxLean">The most it leans to get there, in radians.</param>
        public static void Hold(Flight flight, double up, double brake, Vec3d across, double maxLean)
        {
            FlightState s = flight.State;
            Vec3d skyward = CelestialBody.Up(s.Position);
            Vec3d speed = flight.SurfaceVelocity;
            double climbing = Vec3d.Dot(speed, skyward);
            double gravity = flight.Body.Gravity(s.Position).Length;
            double climb = gravity + brake + 1.2 * (up - climbing);
            Vec3d lean = ((across - speed.Without(skyward)) * 0.6).ClampedTo(gravity * Math.Tan(maxLean));
            s.NoseTarget = skyward * gravity + lean;
            if (flight.Engine == null) return;

            double full = flight.Engine.FullThrust(flight.Body.Air.Pressure(flight.Altitude));
            double mass = flight.Mass.Mass;
            s.Throttle = Math.Clamp(climb * mass / (full * Vec3d.Dot(flight.Nose, skyward)), 0, 1);

            // An engine only throttles down so far. Once the rocket is too light to sink on the least it can do,
            // the only way down is to cut it and light it again.
            bool tooLight = full * flight.Engine.MinThrottle / mass > gravity - 1;
            if (!tooLight || climbing < up - PulseBand) flight.Ignite();
            else if (climbing > up + PulseBand) flight.CutOff();
        }

        /// <summary>The fastest way down that still stops at the ground, and the braking that goes with it.</summary>
        public static (double speed, double brake) Descent(double foot, double fastest)
        {
            double speed = Math.Sqrt(TouchdownSpeed * TouchdownSpeed + 2 * Braking * Math.Max(foot - 1, 0));
            return speed > fastest ? (-fastest, 0) : (-speed, foot > 1 ? Braking : 0);
        }
    }
}
