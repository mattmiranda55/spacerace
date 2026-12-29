using System;

namespace SpaceRace.Flight
{
    /// <summary>How big a blast is, from what was measured when real rockets blew up. Only for looks.</summary>
    public readonly struct Fireball
    {
        private const double Pound = 0.45359237, Foot = 0.3048, SeaAir = 1.225;
        /// <summary>What's always left in an empty tank, in kilograms.</summary>
        private const double AtLeast = 400;
        /// <summary>In thin air it swells, up to this many times as wide.</summary>
        private const double SwellsAtMost = 3;

        /// <summary>How wide it gets, in meters, and how long it glows, in seconds.</summary>
        public readonly double Width, Lasts;

        private Fireball(double width, double lasts) { Width = width; Lasts = lasts; }

        /// <param name="propellant">Kilograms of it.</param>
        /// <param name="density">The air's, in kg/m^3.</param>
        public static Fireball Of(double propellant, double density)
        {
            // Gayle and Bransford, "Size and duration of fireballs from propellant explosions", NASA TM X-53314.
            double pounds = Math.Max(propellant, AtLeast) / Pound;
            double wide = 9.56 * Math.Pow(pounds, 0.325) * Foot, lasts = 0.196 * Math.Pow(pounds, 0.349);
            double swells = Math.Min(Math.Pow(SeaAir / Math.Max(density, 1e-9), 1 / 3.0), SwellsAtMost);
            return new Fireball(wide * swells, lasts);
        }
    }
}
