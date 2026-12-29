using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Nothing in a flight is drawn by chance. Where something has to look irregular, its shape comes from a number made out of the flight itself:
    /// the same flight always gives the same one, and the smallest difference gives another.
    /// </summary>
    public static class Marks
    {
        /// <summary>Made from where it is, how fast it goes, how it's turned and what's left in it. Never 0.</summary>
        internal static ulong Of(FlightState state)
        {
            ulong mark = 1;
            foreach (double value in new[] { state.Time, state.Position.X, state.Position.Y, state.Position.Z, state.Velocity.X, state.Velocity.Y, state.Velocity.Z, state.Attitude.W, state.Attitude.X, state.Attitude.Y, state.Attitude.Z })
                Add(value);
            foreach (double left in state.Propellant) Add(left);
            return mark | 1;

            void Add(double value) => mark = Mixed(mark ^ (ulong)BitConverter.DoubleToInt64Bits(value));
        }

        /// <summary>One of many numbers from 0 to 1 that belong to a mark.</summary>
        public static double Share(ulong mark, int which) => (Mixed(mark + (ulong)(which + 1) * 0x9E3779B97F4A7C15UL) >> 11) * (1.0 / (1UL << 53));

        // SplitMix64.
        private static ulong Mixed(ulong x)
        {
            x += 0x9E3779B97F4A7C15UL;
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
            return x ^ (x >> 31);
        }
    }
}
