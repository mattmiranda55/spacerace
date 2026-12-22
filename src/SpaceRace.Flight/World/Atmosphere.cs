using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Air that thins exponentially and ends at a fixed height. The scale height is squeezed to suit a
    /// 1/10-scale planet, so it isn't tied to the temperature, which only sets the speed of sound.
    /// </summary>
    public sealed class Atmosphere
    {
        public readonly double SeaLevelPressure;
        public readonly double SeaLevelDensity;
        public readonly double ScaleHeight;
        public readonly double Top;

        public Atmosphere(double seaLevelPressure, double seaLevelDensity, double scaleHeight, double top)
        {
            SeaLevelPressure = seaLevelPressure;
            SeaLevelDensity = seaLevelDensity;
            ScaleHeight = scaleHeight;
            Top = top;
        }

        private double Fraction(double altitude) =>
            altitude >= Top ? 0 : Math.Exp(-Math.Max(altitude, 0) / ScaleHeight);

        public double Pressure(double altitude) => SeaLevelPressure * Fraction(altitude);
        public double Density(double altitude) => SeaLevelDensity * Fraction(altitude);

        /// <summary>Standard-atmosphere temperature: 6.5 K colder per km up to 11 km, then steady.</summary>
        public static double Temperature(double altitude) =>
            288.15 - 0.0065 * Math.Min(Math.Max(altitude, 0), 11000);

        public static double SpeedOfSound(double altitude) =>
            Math.Sqrt(1.4 * 287.053 * Temperature(altitude));
    }
}
