using System;

namespace SpaceRace.Flight
{
    /// <summary>Steers and brakes a rocket falling engines first. Autopilots and assists share it.</summary>
    internal static class Falling
    {
        private const double TouchdownSpeed = 2;
        private const double FallSpeed = 200, RiseSpeed = 50, TooLowToTurnBack = 20_000;
        /// <summary>The share of full thrust a landing burn plans on, leaving some to correct with.</summary>
        private const double PlannedThrust = 0.8;
        /// <summary>Height at which it should already be down to touchdown speed, leaving time to stop drifting.</summary>
        private const double SlowBy = 8;
        /// <summary>The most it's ever told to tilt at the ground, and how much more is fine for every meter above it.</summary>
        private const double LandingTilt = 2 * Constants.Degree, TiltPerMeter = 1.2 * Constants.Degree;

        /// <summary>
        /// Points the nose so the rocket is pushed sideways by an acceleration, on top of how it would fall anyway.
        /// In fast air, leaning one way makes the air push the other way. On a strong engine at low speed it goes the
        /// way it leans. This allows for both.
        /// </summary>
        public static void Push(Flight flight, Vec3d extra, double maxLean) => Lean(flight, extra, maxLean, false);

        /// <summary>
        /// The same with the engine running, but for all the sideways acceleration it should have. Close to the ground
        /// it leans no further than it can straighten up from before it lands.
        /// </summary>
        public static void Accelerate(Flight flight, Vec3d total, double maxLean) => Lean(flight, total, maxLean, true);

        private static void Lean(Flight flight, Vec3d across, double maxLean, bool total)
        {
            FlightState s = flight.State;
            Vec3d up = CelestialBody.Up(s.Position), speed = flight.SurfaceVelocity;
            // Straight into the airflow while falling fast, and upright when slow. This is how far that leans from upright.
            Vec3d rest = speed.Without(up) * (-1 / Math.Max(20, -Vec3d.Dot(speed, up)));
            Readings now = flight.Read();
            const double small = 0.1;
            double air = -flight.Shape.Push(new Vec3d(Math.Sin(small), -Math.Cos(small), 0) * speed.Length, Vec3d.Zero, now.Density,
                Atmosphere.SpeedOfSound(now.Altitude), flight.Mass.Center, s.GridFinsOut).force.X / small;
            double thrust = s.EngineOn ? now.Thrust : 0;
            // Even at rest the engine pushes along that lean, and the air slows it down.
            if (total) across -= rest * (thrust / now.Mass) + now.AirAcceleration.Without(up);
            // Where the two cancel out, leaning does nothing, so it doesn't try.
            double grip = thrust - air, weak = 0.2 * (thrust + air) + 1;
            Vec3d lean = across.Without(up) * (now.Mass * grip / (grip * grip + weak * weak));
            Vec3d tilt = rest + lean.ClampedTo(Math.Tan(maxLean));
            if (total) tilt = tilt.ClampedTo(LandingTilt + TiltPerMeter * Math.Max(flight.FootAltitude, 0));
            s.NoseTarget = up + tilt;
        }

        /// <summary>It's on the way down, or so low that heading home first would fly it into the ground.</summary>
        public static bool PastTurningBack(Flight flight)
        {
            double sinking = -Vec3d.Dot(flight.SurfaceVelocity, CelestialBody.Up(flight.State.Position));
            return sinking > FallSpeed || sinking > -RiseSpeed && flight.Altitude < TooLowToTurnBack;
        }

        /// <summary>Height at which a landing burn has to start, for the feet to arrive at touchdown speed.</summary>
        public static double BurnHeight(Flight flight)
        {
            if (flight.Engine == null) return 0;
            Vec3d up = CelestialBody.Up(flight.State.Position);
            double down = -Vec3d.Dot(flight.SurfaceVelocity, up);
            double mass = flight.Mass.Mass, gravity = flight.Body.Gravity(flight.State.Position).Length;
            double thrust = LandingThrust(flight) * PlannedThrust;
            double drag = flight.Shape.FallingDragArea(flight.State.GridFinsOut) / 2;
            double foot = flight.FootAltitude, fallen = 0;
            const double dt = 0.1;
            while (down > TouchdownSpeed)
            {
                double density = flight.Body.Air.Density(Math.Max(foot - fallen, 0));
                double braking = (thrust + drag * density * down * down) / mass - gravity;
                if (braking <= 0.5) return double.PositiveInfinity;
                fallen += down * dt;
                down -= braking * dt;
            }
            return fallen + SlowBy;
        }

        /// <summary>Seconds to the ground when braking evenly to that height and settling from there.</summary>
        public static double SecondsLeft(Flight flight)
        {
            double foot = Math.Max(flight.FootAltitude, 0);
            double down = Math.Max(-Vec3d.Dot(flight.SurfaceVelocity, CelestialBody.Up(flight.State.Position)), TouchdownSpeed);
            return 2 * Math.Max(foot - SlowBy, 0) / (down + TouchdownSpeed) + Math.Min(foot, SlowBy) / TouchdownSpeed;
        }

        /// <summary>Sets the throttle so it reaches the ground at touchdown speed.</summary>
        public static void Brake(Flight flight)
        {
            FlightState s = flight.State;
            Vec3d up = CelestialBody.Up(s.Position);
            double down = -Vec3d.Dot(flight.SurfaceVelocity, up);
            double mass = flight.Mass.Mass, gravity = flight.Body.Gravity(s.Position).Length;
            double left = flight.FootAltitude - SlowBy;
            double braking = left > 0.5 && down > TouchdownSpeed
                ? (down * down - TouchdownSpeed * TouchdownSpeed) / (2 * left)
                : 1.5 * (down - TouchdownSpeed);
            double drag = Vec3d.Dot(flight.Read().AirAcceleration, up);
            s.Throttle = Math.Clamp((gravity + braking - drag) * mass / (flight.FullThrust * Math.Max(Vec3d.Dot(flight.Nose, up), 0.5)), 0, 1);
        }

        private static double LandingThrust(Flight flight) =>
            flight.Engine!.FullThrust(flight.Body.Air.Pressure(0)) * flight.Engine.LandingEngines / flight.Engine.Engines;
    }
}
