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

        public static Exhaust Of(Flight flight, Placement now)
        {
            FlightState state = flight.State;
            double bottom = flight.Rocket.Stages[state.Stage].Bottom;
            foreach (Rocket.PlacedPart part in flight.Rocket.Parts)
                if (part.Stage == state.Stage && part.Spec.Engine != null) bottom = part.Bottom;
            Vec3d nozzle = now.PointAt(new Vec3d(0, bottom, 0)), down = -now.Attitude.Rotate(Vec3d.UnitY);
            double height = flight.Body.Altitude(nozzle), air = flight.Body.Air.Density(height) / ThickAir;
            EngineSpec? engine = flight.Engine;
            if (engine == null || !state.EngineOn) return new Exhaust(0, 0, nozzle, down, height, air, 0);
            int lit = state.LandingEngines ? engine.LandingEngines : engine.Engines;
            double throttle = Math.Clamp(state.Throttle, engine.MinThrottle, 1);
            return new Exhaust(lit, throttle, nozzle, down, height, air, Math.Pow(engine.Thrust * lit / engine.Engines * throttle / FullPower, 1.0 / 3));
        }
    }
}
