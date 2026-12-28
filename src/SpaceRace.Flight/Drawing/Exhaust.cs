using System;

namespace SpaceRace.Flight
{
    /// <summary>What a rocket's engines put out at one moment. Flame, smoke, sound and camera shake all work from this.</summary>
    public readonly struct Exhaust
    {
        /// <summary>The thrust that counts as a power of 1: all nine engines of the cluster.</summary>
        private const double FullPower = 270_000;
        /// <summary>Air at Earth's surface, in kg/m^3.</summary>
        private const double ThickAir = 1.225;

        /// <summary>How many engines are lit.</summary>
        public readonly int Lit;
        public readonly double Throttle;
        /// <summary>The bottom of the engine, in the world.</summary>
        public readonly Vec3d Nozzle;
        /// <summary>The way the exhaust goes.</summary>
        public readonly Vec3d Down;
        /// <summary>Meters from the nozzle to the ground.</summary>
        public readonly double Height;
        /// <summary>How thick the air is: 1 at Earth's surface, 0 in space.</summary>
        public readonly double Air;
        /// <summary>How big it looks and sounds. A ninth of the thrust is about half the power.</summary>
        public readonly double Power;

        private Exhaust(int lit, double throttle, Vec3d nozzle, Vec3d down, double height, double air, double power)
        {
            Lit = lit; Throttle = throttle; Nozzle = nozzle; Down = down; Height = height; Air = air; Power = power;
        }

        /// <summary>One engine of a rocket from the VAB, by its number in the rocket's parts.</summary>
        public static Exhaust Of(BuiltFlight flight, int part, Placement now)
        {
            CraftPart own = flight.Built.Parts[part];
            EngineSpec engine = own.Spec.Engine!;
            Vec3d nozzle = now.PointAt(own.Pose.At), down = -now.Attitude.Rotate(own.Up);
            double altitude = flight.Body.Altitude(nozzle), air = flight.Body.Air.Density(altitude) / ThickAir, height = altitude - LaunchPad.GroundUnder(flight.Body, nozzle, now.Time);
            var (lit, throttle) = flight.Running(part);
            if (lit == 0) return new Exhaust(0, 0, nozzle, down, height, air, 0);
            return new Exhaust(lit, throttle, nozzle, down, height, air, Math.Pow(engine.Thrust * lit / engine.Engines * throttle / FullPower, 1.0 / 3));
        }

        /// <summary>All the engines of a rocket together.</summary>
        public static Exhaust Of(Flight flight, Placement now)
        {
            Vec3d swing = flight.Swing, nozzle = now.PointAt(flight.Nozzle), down = -now.Attitude.Rotate(swing + Vec3d.UnitY * Math.Sqrt(1 - swing.LengthSquared));
            double altitude = flight.Body.Altitude(nozzle), air = flight.Body.Air.Density(altitude) / ThickAir, height = altitude - LaunchPad.GroundUnder(flight.Body, nozzle, now.Time);
            if (flight.EnginesLit == 0) return new Exhaust(0, 0, nozzle, down, height, air, 0);
            double throttle = Math.Clamp(flight.State.Throttle, flight.Engine!.MinThrottle, 1);
            return new Exhaust(flight.EnginesLit, throttle, nozzle, down, height, air, Math.Pow(flight.RatedPush / FullPower, 1.0 / 3));
        }
    }
}
