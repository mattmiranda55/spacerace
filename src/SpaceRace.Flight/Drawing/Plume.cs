using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// The shape of one engine's exhaust, in widths of its bell. Gas that leaves at another pressure than the air's is squeezed and
    /// let out again and again on its way down, and glows each time it's squeezed: mach diamonds.
    /// </summary>
    public readonly struct Plume
    {
        /// <summary>How rocket exhaust heats up when it's squeezed (its heat capacity ratio).</summary>
        private const double Gamma = 1.2;
        /// <summary>How many times the speed of sound the gas leaves a bell made for the ground, and one made for space.</summary>
        private const double GroundMach = 3.2, SpaceMach = 4.5;
        /// <summary>In space the gas would spread without end. This is as fast as it's followed.</summary>
        private const double FastestMach = 6;
        /// <summary>The share of the ground's air pressure where diamonds begin to fade, and where they're gone.</summary>
        private const double FadesFrom = 0.25, GoneBy = 0.01;

        /// <summary>How wide it gets once its pressure matches the air's.</summary>
        public readonly double Spread;
        /// <summary>How far below the bell the first diamond is, and how far each one is from the next.</summary>
        public readonly double First, Apart;
        /// <summary>How clear the diamonds are, from 0 to 1.</summary>
        public readonly double Clear;

        private Plume(double spread, double first, double apart, double clear)
        {
            Spread = spread; First = first; Apart = apart; Clear = clear;
        }

        /// <param name="throttle">The pressure in the chamber as a share of the most there is. It starts at 0 when an engine lights.</param>
        /// <param name="air">The air's pressure as a share of the ground's.</param>
        public static Plume Of(EngineSpec engine, double throttle, double air)
        {
            double exit = engine.RatedAt == RatedAt.Vacuum ? SpaceMach : GroundMach;
            // The air holds an engine back by its pressure on the bell's mouth, so the two ratings give away the pressure of the gas there.
            double pressure = engine.IspVacuum / (1 + Gamma * exit * exit) / (engine.IspVacuum - engine.IspSeaLevel) * throttle;
            // The pressure in the chamber, in times the air's.
            double squeeze = pressure / Math.Max(air, 1e-6) * Math.Pow(Heating(exit), Gamma / (Gamma - 1));
            // How far a jet gets before its first shock: x = 0.67 D sqrt(P0 / P1), with D the width of the narrowest place in the engine.
            double first = 0.67 / Math.Sqrt(Widening(exit)) * Math.Sqrt(squeeze);
            double mach = Math.Clamp(Math.Sqrt(Math.Max(Math.Pow(squeeze, (Gamma - 1) / Gamma) - 1, 0) * 2 / (Gamma - 1)), 1.3, FastestMach);
            double spread = Math.Sqrt(Widening(mach) / Widening(exit));
            // The distance between diamonds in a round jet, from Prandtl's and Pack's work.
            double apart = 1.306 * Math.Sqrt(mach * mach - 1) * spread;
            double thin = Math.Clamp((air - GoneBy) / (FadesFrom - GoneBy), 0, 1);
            double clear = (0.7 + 0.3 * Math.Min(Math.Abs(Math.Log(pressure / Math.Max(air, 1e-6))), 1)) * thin * thin * (3 - 2 * thin);
            return new Plume(spread, first, apart, clear);
        }

        private static double Heating(double mach) => 1 + (Gamma - 1) / 2 * mach * mach;

        /// <summary>How much more room gas needs at a speed than at the speed of sound.</summary>
        private static double Widening(double mach) =>
            Math.Pow(2 / (Gamma + 1) * Heating(mach), (Gamma + 1) / (2 * (Gamma - 1))) / mach;
    }
}
