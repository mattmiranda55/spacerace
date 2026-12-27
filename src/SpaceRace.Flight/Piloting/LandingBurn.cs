namespace SpaceRace.Flight
{
    /// <summary>
    /// When a falling booster has to start its landing burn. Heavy with propellant, the few engines meant for landing would have to
    /// start so high that it drifts off. Then all of them brake first, lower down.
    /// </summary>
    internal sealed class LandingBurn
    {
        /// <summary>Meters. On the few engines, a burn from higher than this takes too long.</summary>
        private const double Long = 2_500;
        /// <summary>Meters earlier that all of the engines start, to leave the few some of the way.</summary>
        private const double ToSpare = 300;
        /// <summary>Meters up where the air is thick enough to go by.</summary>
        private const double Low = 20_000;

        /// <summary>Decided once on the way down, so it can't change its mind halfway.</summary>
        public bool AllFirst { get; private set; }

        /// <summary>Meters above the ground that it has to start by.</summary>
        public double Height(Flight flight)
        {
            double few = Falling.BurnHeight(flight);
            AllFirst |= flight.Engine != null && flight.Altitude < Low && few > Long && flight.FootAltitude < few * 1.1;
            return AllFirst ? Falling.BurnHeight(flight, false) + ToSpare : few;
        }
    }
}
