using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// How hot the air in front gets when something falls into it from orbit. Our small Earth makes an orbit much slower than
    /// the real one, so speeds count as they would on an Earth of the real size. Then coming home heats as much as it really does.
    /// </summary>
    public readonly struct Reentry
    {
        private const double RealEarth = 6_371_000;
        /// <summary>From Sutton and Graves, for Earth's air.</summary>
        private const double SuttonGraves = 1.74e-4;
        /// <summary>Air only shines when it's hot enough, which takes speed: none at the first, all of it at the second, in real m/s. A launch or a falling booster stays below, though it heats up just as much.</summary>
        private const double ShinesFrom = 4_750, ShinesFully = 5_800;
        /// <summary>The heating at about two thirds of the brightest glow, in W/m^2. A big light ship with its belly to the wind slows down high up and gets a bit past this, and a capsule three times that far.</summary>
        private const double Bright = 300_000;

        /// <summary>The heating at the very front, in W/m^2.</summary>
        public readonly double Heat;
        /// <summary>How brightly the air shines, from 0 to 1.</summary>
        public readonly double Glow;

        /// <summary>How fast it would go on an Earth of the real size, in m/s.</summary>
        public readonly double Speed;

        /// <summary>The share of the heating that air hot enough to shine gives, in W/m^2. The rest is over too soon to burn anything.</summary>
        public readonly double Burns;

        private Reentry(double heat, double glow, double speed, double burns) { Heat = heat; Glow = glow; Speed = speed; Burns = burns; }

        /// <summary>Slower than this it never burns, in m/s round our small Earth.</summary>
        public static readonly double SafeSpeed = ShinesFrom * Math.Sqrt(CelestialBody.Earth.Radius / RealEarth);

        /// <param name="width">How wide the thing is. A blunt front pushes the hot air farther ahead, and heats up less.</param>
        public static Reentry Of(Flight flight, double width) =>
            Of(flight.Body, flight.Body.Air.Density(flight.Altitude), flight.SurfaceVelocity.Length, width);

        /// <param name="density">The air's, in kg/m^3.</param>
        /// <param name="speed">Through the air, in m/s.</param>
        public static Reentry Of(CelestialBody body, double density, double speed, double width)
        {
            // With the same gravity, orbits are faster by the square root of the size.
            double real = speed * Math.Sqrt(RealEarth / body.Radius);
            double heat = SuttonGraves * Math.Sqrt(density / (width / 2)) * real * real * real;
            double hot = Math.Clamp((real - ShinesFrom) / (ShinesFully - ShinesFrom), 0, 1);
            // Our air ends all at once, so the glow starts from nothing there.
            double top = body.Air.Density(body.Air.Top * 0.999999), thick = density > top ? 1 - Math.Sqrt(top / density) : 0;
            return new Reentry(heat, (1 - Math.Exp(-heat / Bright)) * hot * hot * (3 - 2 * hot) * thick, real, heat * hot);
        }
    }
}
