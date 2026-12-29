using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// The places where a heat shield is weakest. They're somewhere else on every flight, and each wears away with the heat that really gets to it.
    /// Once it has taken enough, that piece of the shield flies off.
    /// </summary>
    public static class HeatShield
    {
        public const int Weak = 12;
        /// <summary>The heating a spot wears at a steady rate at, in W/m^2. Twice as much wears it four times as fast.</summary>
        private const double Wears = 300_000;
        /// <summary>Seconds of that the weakest spot takes, and the strongest. Very strong ones are as common as weak ones.</summary>
        private const double LeastSeconds = 18, MostSeconds = 3_000;
        /// <summary>A capsule's shield is much thicker than tiles, and made to burn away.</summary>
        private const double ThickTakes = 5;
        /// <summary>How far round the hull tiles go to each side, and between which shares of its height they're watched.</summary>
        private const double Round = 55 * Constants.Degree, From = 0.1, To = 0.68;

        public readonly struct Spot
        {
            /// <summary>On the shield, in the rocket's own axes, and the way straight out from there.</summary>
            public readonly Vec3d At, Out;
            /// <summary>How far the hole reaches from its middle, in meters.</summary>
            public readonly double Size;
            internal readonly double Takes;

            internal Spot(Vec3d at, Vec3d way, double size, double takes) { At = at; Out = way; Size = size; Takes = takes; }
        }

        /// <param name="faces">The way the shield points, in the rocket's own axes: out of its side or its end.</param>
        /// <param name="low">Its lowest and highest points along its length.</param>
        public static Spot Of(ulong mark, int which, Vec3d faces, double width, double low, double high)
        {
            double One(int k) => Marks.Share(mark, which * 8 + k);
            double takes = LeastSeconds * Math.Pow(MostSeconds / LeastSeconds, One(0)), size = width * (0.035 + 0.05 * One(1) * One(1));
            if (Math.Abs(faces.Y) > 0.7)
            {
                // Spread evenly over a round end that bulges a little.
                double away = 0.8 * Math.Sqrt(One(2)), turn = 2 * Math.PI * One(3);
                Vec3d side = new Vec3d(Math.Cos(turn), 0, Math.Sin(turn)) * away;
                return new Spot(side * (width / 2) + Vec3d.UnitY * (faces.Y < 0 ? low : high), (faces + side * 0.4).Normalized, size, takes * ThickTakes);
            }
            Vec3d way = Quatd.FromAxisAngle(Vec3d.UnitY, (2 * One(2) - 1) * Round).Rotate(faces.Without(Vec3d.UnitY).Normalized);
            return new Spot(way * (width / 2) + Vec3d.UnitY * (low + (high - low) * (From + (To - From) * One(3))), way, size, takes);
        }

        /// <param name="wind">Where the air comes from, in the rocket's own axes.</param>
        /// <param name="heat">What its front gets, in W/m^2.</param>
        /// <returns>The share of it that wears off in a second.</returns>
        public static double Wear(Spot spot, Vec3d wind, double heat)
        {
            double here = heat * Math.Max(Vec3d.Dot(spot.Out, wind), 0) / Wears;
            return here * here / spot.Takes;
        }
    }
}
