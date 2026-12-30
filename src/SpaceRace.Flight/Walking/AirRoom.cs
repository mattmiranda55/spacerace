using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// A room that air is let into and out of. Air leaves through a hole as fast as sound at most, so it goes quickly at first and ever slower after that.
    /// The walls keep it as warm as they are.
    /// </summary>
    public sealed class AirRoom
    {
        /// <summary>The pressure people breathe at in a cabin, and the least that's safe without a sealed suit, in pascals.</summary>
        public const double Full = 101_325, Breathable = 90_000;
        /// <summary>Air's heat capacity ratio and gas constant, how warm the walls are, and the share of a round hole that a stream of air fills.</summary>
        private const double Gamma = 1.4, GasConstant = 287.05, Warmth = 293, Fills = 0.8;
        /// <summary>Under this share of the pressure behind it, the pressure ahead makes no difference: the air is already as fast as sound.</summary>
        private static readonly double Choked = Math.Pow(2 / (Gamma + 1), Gamma / (Gamma - 1));
        /// <summary>The hardest a hatch can be pulled open against the air, in newtons.</summary>
        private const double Pull = 400;

        /// <summary>In cubic meters.</summary>
        public readonly double Volume;
        /// <summary>In pascals.</summary>
        public double Pressure { get; private set; }

        public AirRoom(double volume, double pressure = Full) { (Volume, Pressure) = (volume, pressure); }

        /// <summary>The area of some round holes, in square meters.</summary>
        public static double Holes(int count, double diameter) => count * Math.PI * diameter * diameter / 4;

        /// <summary>How much air goes through a hole from one pressure to a lower one, in kg/s.</summary>
        public static double Flow(double from, double to, double area)
        {
            if (from <= to) return 0;
            double ratio = Math.Max(to / from, Choked);
            return Fills * area * from / Math.Sqrt(GasConstant * Warmth)
                * Math.Sqrt(2 * Gamma / (Gamma - 1) * (Math.Pow(ratio, 2 / Gamma) - Math.Pow(ratio, (Gamma + 1) / Gamma)));
        }

        /// <summary>Lets air through a hole to or from a place that stays at its own pressure.</summary>
        public void Through(double area, double beyond, double seconds)
        {
            double flow = Flow(beyond, Pressure, area) - Flow(Pressure, beyond, area), after = Pressure + flow * seconds * GasConstant * Warmth / Volume;
            // It never swings past the pressure on the other side.
            Pressure = flow > 0 ? Math.Min(after, beyond) : Math.Max(after, beyond);
        }

        /// <summary>Lets in air from tanks at a high pressure, up to a full cabin.</summary>
        /// <param name="flow">In kg/s.</param>
        public void Fill(double flow, double seconds) => Pressure = Math.Min(Pressure + flow * seconds * GasConstant * Warmth / Volume, Full);

        /// <summary>Whether someone can open a hatch that the air holds shut.</summary>
        public static bool CanOpen(double pressure, double beyond, double radius) => Math.Abs(pressure - beyond) * Math.PI * radius * radius < Pull;
    }
}
