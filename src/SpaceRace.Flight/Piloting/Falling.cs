using System;

namespace SpaceRace.Flight
{
    /// <summary>Steers and brakes a rocket falling engines first. Autopilots and assists share it.</summary>
    internal static class Falling
    {
        private const double TouchdownSpeed = 2, FastFall = 20;
        private const double FallSpeed = 200, RiseSpeed = 50, TooLowToTurnBack = 20_000, TooLowForTower = 10_000;
        /// <summary>The share of full thrust a landing burn plans on, leaving some to correct with.</summary>
        private const double PlannedThrust = 0.8;
        /// <summary>Meters above the ground by which it should be down to touchdown speed, for each second of turn time. That leaves time to stop drifting.</summary>
        private const double SlowByPerSecond = 10;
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

        /// <summary>Meters from home that the burn back starts to ease off. A big booster parts low, and would sink too far first.</summary>
        public static double EasesFrom(Flight flight) => ForTower(flight) ? 6_000 : 20_000;

        /// <summary>From over where it is to over a spot.</summary>
        public static Vec3d ToPad(Flight flight, GroundSite pad) =>
            (flight.Body.PointAbove(pad, 0, flight.State.Time) - flight.State.Position).Without(CelestialBody.Up(flight.State.Position));

        /// <summary>Glides until it's right over a spot and falls straight down from there.</summary>
        public static void LineUp(Flight flight, Vec3d across, double maxLean)
        {
            const double rate = 0.2;
            Vec3d drift = flight.SurfaceVelocity.Without(CelestialBody.Up(flight.State.Position));
            Push(flight, across * (rate * rate) - drift * (2 * rate), maxLean);
        }

        /// <summary>Seconds a rocket takes to answer when it leans on its engine. The longer the rocket, the slower.</summary>
        public static double TurnTime(Flight flight)
        {
            MassProperties mass = flight.Mass;
            double arm = mass.Center - flight.EnginePivot;
            return Math.Sqrt(mass.PitchInertia / (mass.Mass * arm * Constants.StandardGravity));
        }

        /// <summary>Sideways speed by the time a new lean takes hold. Steering a long rocket by its speed right now makes it sway.</summary>
        public static Vec3d DriftSoon(Flight flight)
        {
            Readings now = flight.Read();
            Vec3d push = flight.Nose * (now.Thrust / now.Mass) + now.AirAcceleration;
            return (flight.SurfaceVelocity + push * (TurnTime(flight) / 2)).Without(CelestialBody.Up(flight.State.Position));
        }

        /// <summary>
        /// Meters above a tower's arms by which it should be down to touchdown speed. They only reach a little way to each side, so it
        /// takes its time to line up.
        /// </summary>
        public const double SlowForTower = 28;

        /// <summary>
        /// Points a booster toward home while it burns back. For a tower it points a little up as well, and never further than its
        /// engines can hold it against the air.
        /// </summary>
        public static void BurnTo(Flight flight, Vec3d home)
        {
            FlightState s = flight.State;
            s.NoseTarget = home;
            if (!(flight is BuiltFlight { ForTower: true } built)) return;
            s.NoseTarget = home.Normalized + CelestialBody.Up(s.Position) * Loft(flight);
            // Once it's moving that way, the air can turn it over like any rocket.
            if (Vec3d.Dot(flight.SurfaceVelocity.Normalized, home.Normalized) > 0.3) s.NoseTarget = built.WithinReach(s.NoseTarget);
        }

        /// <summary>Sideways acceleration that puts it over the middle and stops it there, for the last few meters.</summary>
        /// <param name="gently">For a booster that comes down to a tower. Asked for more than this, one that heavy can't lean fast enough, and its engines swing round and round at their limit.</param>
        public static Vec3d Settle(Vec3d toPad, Vec3d drift, double foot, double turn, bool gently) =>
            ((toPad * ((gently ? 0.16 : 0.24) / turn)).ClampedTo(foot * 0.2 / turn) - drift) * ((gently ? 0.28 : 0.64) / turn);

        /// <summary>A tower is going to catch it.</summary>
        public static bool ForTower(Flight flight) => flight is BuiltFlight { ForTower: true };

        /// <summary>
        /// How far up to point while burning back to a tower, for each meter toward home. A booster that parted low would
        /// otherwise fall into thick air on the way, which its open brake panels make a lot of.
        /// </summary>
        private static double Loft(Flight flight) => ForTower(flight) ? Math.Clamp((LoftBelow - flight.Altitude) / LoftOver, 0, MostLoft) : 0;
        private const double LoftBelow = 38_000, LoftOver = 25_000, MostLoft = 0.5;
        /// <summary>How far it leans on its brake panels to reach a tower.</summary>
        public const double TowerLean = 18 * Constants.Degree;

        private static double SlowBy(Flight flight) => ForTower(flight) ? SlowForTower : SlowByPerSecond * TurnTime(flight);

        private static void Lean(Flight flight, Vec3d across, double maxLean, bool total)
        {
            FlightState s = flight.State;
            Vec3d up = CelestialBody.Up(s.Position), speed = flight.SurfaceVelocity;
            // Straight into the airflow while falling fast, and upright when slow. This is how far that leans from upright.
            Vec3d rest = speed.Without(up) * (-1 / Math.Max(20, -Vec3d.Dot(speed, up)));
            Readings now = flight.Read();
            const double small = 0.1;
            double air = -flight.AirForce(new Vec3d(Math.Sin(small), -Math.Cos(small), 0) * speed.Length).X / small;
            double thrust = s.EngineOn ? now.Thrust : 0;
            // Even at rest the engine pushes along that lean, and the air slows it down.
            if (total) across -= rest * (thrust / now.Mass) + now.AirAcceleration.Without(up);
            // Where the two cancel out, leaning does nothing, so it doesn't try.
            double grip = thrust - air, weak = 0.2 * (thrust + air) + 1;
            Vec3d lean = across.Without(up) * (now.Mass * grip / (grip * grip + weak * weak));
            Vec3d tilt = rest + lean.ClampedTo(Math.Tan(maxLean));
            if (total) tilt = tilt.ClampedTo(LandingTilt + TiltPerMeter * Math.Max(flight.HeightLeft, 0));
            s.NoseTarget = up + tilt;
        }

        /// <summary>It's on the way down, or so low that heading home first would fly it into the ground.</summary>
        public static bool PastTurningBack(Flight flight)
        {
            double sinking = -Vec3d.Dot(flight.SurfaceVelocity, CelestialBody.Up(flight.State.Position));
            return sinking > FallSpeed || sinking > -RiseSpeed && flight.Altitude < (ForTower(flight) ? TooLowForTower : TooLowToTurnBack);
        }

        /// <summary>Height at which a landing burn has to start, for the feet to arrive at touchdown speed.</summary>
        /// <param name="few">On the engines meant for landing. Otherwise on all of them.</param>
        public static double BurnHeight(Flight flight, bool few = true)
        {
            if (flight.Engine == null) return 0;
            Vec3d up = CelestialBody.Up(flight.State.Position);
            double down = -Vec3d.Dot(flight.SurfaceVelocity, up);
            double mass = flight.Mass.Mass, gravity = flight.Body.Gravity(flight.State.Position).Length;
            double thrust = flight.ThrustIn(flight.Body.Air.Pressure(0), few) * PlannedThrust;
            double drag = flight.FallingDragArea(flight.State.GridFinsOut) / 2;
            double foot = flight.HeightLeft, fallen = 0;
            const double dt = 0.1;
            while (down > TouchdownSpeed)
            {
                double density = flight.Body.Air.Density(Math.Max(foot - fallen, 0));
                double braking = (thrust + drag * density * down * down) / mass - gravity;
                if (braking <= 0.5) return double.PositiveInfinity;
                fallen += down * dt;
                down -= braking * dt;
            }
            return fallen + SlowBy(flight);
        }

        /// <summary>Goes over to the few engines once they can do the rest.</summary>
        private static void PickEngines(Flight flight, double down)
        {
            if (flight.State.LandingEngines) return;
            flight.State.LandingEngines = BurnHeight(flight) < flight.HeightLeft
                || down < FastFall && flight.ThrustIn(flight.Body.Air.Pressure(0), true) > flight.Mass.Mass * Constants.StandardGravity * 1.1;
        }

        /// <summary>Seconds to the ground when braking evenly to that height and settling from there.</summary>
        public static double SecondsLeft(Flight flight)
        {
            double slowBy = SlowBy(flight), foot = Math.Max(flight.HeightLeft, 0);
            double down = Math.Max(-Vec3d.Dot(flight.SurfaceVelocity, CelestialBody.Up(flight.State.Position)), TouchdownSpeed);
            return 2 * Math.Max(foot - slowBy, 0) / (down + TouchdownSpeed) + Math.Min(foot, slowBy) / TouchdownSpeed;
        }

        /// <summary>Sets the throttle so it gains this much speed upward every second.</summary>
        /// <param name="least">The least it carries of its own weight, as a share. It can't steer without thrust.</param>
        public static void Carry(Flight flight, double faster, double least)
        {
            Vec3d up = CelestialBody.Up(flight.State.Position);
            double mass = flight.Mass.Mass, gravity = flight.Body.Gravity(flight.State.Position).Length, drag = Vec3d.Dot(flight.Read().AirAcceleration, up);
            flight.State.Throttle = Math.Clamp(Math.Max(gravity + faster - drag, gravity * least) * mass / (flight.FullThrust * Math.Max(Vec3d.Dot(flight.Nose, up), 0.5)), 0, 1);
        }

        /// <summary>Sets the throttle so it reaches the ground at touchdown speed.</summary>
        /// <param name="mayPick">False keeps all the engines on that are burning now.</param>
        /// <param name="slowest">How fast it still sinks once it's nearly there, in m/s.</param>
        public static void Brake(Flight flight, bool mayPick = true, double slowest = TouchdownSpeed)
        {
            FlightState s = flight.State;
            Vec3d up = CelestialBody.Up(s.Position);
            double down = -Vec3d.Dot(flight.SurfaceVelocity, up);
            if (mayPick) PickEngines(flight, down);
            double mass = flight.Mass.Mass, gravity = flight.Body.Gravity(s.Position).Length;
            double left = flight.HeightLeft - SlowBy(flight);
            double braking = left > 0.5 && down > TouchdownSpeed
                ? (down * down - TouchdownSpeed * TouchdownSpeed) / (2 * left)
                : 1.5 * (down - slowest);
            double drag = Vec3d.Dot(flight.Read().AirAcceleration, up);
            s.Throttle = Math.Clamp((gravity + braking - drag) * mass / (flight.FullThrust * Math.Max(Vec3d.Dot(flight.Nose, up), 0.5)), 0, 1);
        }
    }
}
