using System;

namespace SpaceRace.Flight
{
    /// <summary>The way up to orbit: where to point, how hard to burn, and when. Autopilots and assists share it.</summary>
    public sealed class Ascent
    {
        /// <summary>Dynamic pressure (Pa) low enough to let a stage go without either half being turned over.</summary>
        public const double ThinAir = 800;

        /// <summary>
        /// The most dynamic pressure (Pa) the thrusters can hold the whole rocket straight in. In thicker air it
        /// tumbles as soon as the engine stops, however well it's lined up.
        /// </summary>
        public const double ThickAir = 9_000;
        /// <summary>How high the path should top out when the first stage stops. The booster can get home from there.</summary>
        public const double StagingApoapsis = 60_000;

        private const double TurnStart = 400;
        private const double MaxPressure = 35_000;
        private const double MaxLeanInAir = 3 * Constants.Degree, MaxLeanToStop = 0.3 * Constants.Degree;
        /// <summary>Radians per second. The path itself turns at about half this.</summary>
        private const double MaxTurnToStop = 0.6 * Constants.Degree;

        private readonly double _turnEnd, _turnShape;

        /// <param name="turnEnd">Height where the nose reaches the horizon.</param>
        /// <param name="turnShape">Below 1 leans over early, above 1 stays steep for longer.</param>
        public Ascent(double turnEnd = 55_000, double turnShape = 0.6)
        {
            _turnEnd = turnEnd;
            _turnShape = turnShape;
        }

        /// <summary>Straight up, then over toward the horizon, close to the airflow for as long as there is any.</summary>
        /// <param name="steer">A push off that path, across the ground.</param>
        public Vec3d Nose(Flight flight, Vec3d steer = default)
        {
            FlightState s = flight.State;
            double turned = Math.Clamp((flight.Altitude - TurnStart) / (_turnEnd - TurnStart), 0, 1);
            double pitch = Math.PI / 2 * (1 - Math.Pow(turned, _turnShape));
            Vec3d nose = CelestialBody.Up(s.Position) * Math.Sin(pitch) + Ahead(s) * Math.Cos(pitch) + steer;
            if (flight.Read().DynamicPressure <= 100) return nose;
            Vec3d flow = flight.SurfaceVelocity.Normalized;
            if (Vec3d.Angle(flow, nose) <= MaxLeanInAir) return nose;
            return Quatd.FromAxisAngle(Vec3d.Cross(flow, nose), MaxLeanInAir).Rotate(flow);
        }

        /// <summary>
        /// Points straight into the airflow, and says when the engine can stop without the rocket tumbling. That
        /// takes air that's thin enough and a nose that's lined up and holding still.
        /// </summary>
        public static bool ReadyToStop(Flight flight)
        {
            Vec3d flow = flight.SurfaceVelocity;
            flight.State.NoseTarget = flow;
            double pressure = flight.Read().DynamicPressure;
            return pressure < ThinAir || pressure < ThickAir
                && Vec3d.Angle(flight.Nose, flow) < MaxLeanToStop && flight.State.TurnRate.Length < MaxTurnToStop;
        }

        /// <summary>A stately liftoff, building to 4 g once it's high, and less where the air pushes hardest.</summary>
        public static double Throttle(Flight flight)
        {
            double altitude = flight.Altitude;
            Readings now = flight.Read();
            double most = Constants.StandardGravity * Math.Min(1.7 + altitude / 10_000, 4);
            double limit = most * now.Mass / flight.Engine!.FullThrust(flight.Body.Air.Pressure(altitude));
            double ease = 1 - (now.DynamicPressure - MaxPressure * 0.9) / (MaxPressure * 0.2);
            return Math.Clamp(Math.Min(limit, ease), 0, 1);
        }

        /// <summary>How high it would get with the engine off, in meters above the ground.</summary>
        public static double Apoapsis(Flight flight) => flight.Orbit.ApoapsisRadius - flight.Body.Radius;

        /// <summary>How low it would get, in meters above the ground. Below zero, it would hit it.</summary>
        public static double Periapsis(Flight flight) => flight.Orbit.PeriapsisRadius - flight.Body.Radius;

        /// <summary>Goes all the way round without touching the air.</summary>
        public static bool InOrbit(Flight flight) => flight.Orbit.IsClosed && Periapsis(flight) > flight.Body.Air.Top;

        /// <summary>
        /// Seconds until the burn that rounds out the orbit should start, for half of it to fall on either side of the
        /// top. Zero once it's time, and on the way down.
        /// </summary>
        public static double SecondsToRounding(Flight flight)
        {
            Orbit orbit = flight.Orbit;
            if (flight.Engine == null || !orbit.IsClosed) return 0;
            double atTop = orbit.AngularMomentum / orbit.ApoapsisRadius;
            double needed = Math.Sqrt(flight.Body.Mu / orbit.ApoapsisRadius) - atTop;
            double push = flight.Engine.FullThrust(0) / flight.Mass.Mass;
            double left = orbit.TimeToApoapsis;
            return left < orbit.Period / 2 ? Math.Max(left - needed / push / 2, 0) : 0;
        }

        /// <summary>The change in speed that would make the orbit round right here.</summary>
        public static Vec3d Missing(Flight flight)
        {
            FlightState s = flight.State;
            return Ahead(s) * Math.Sqrt(flight.Body.Mu / s.Position.Length) - s.Velocity;
        }

        /// <summary>Level with the horizon, the way it's going.</summary>
        public static Vec3d Ahead(FlightState s) => s.Velocity.Without(CelestialBody.Up(s.Position)).Normalized;
    }
}
