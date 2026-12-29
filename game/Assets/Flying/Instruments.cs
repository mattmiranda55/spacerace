using System;
using System.Linq;
using SpaceRace.Flight;

namespace SpaceRace.Flying
{
    /// <summary>How numbers and endings are written.</summary>
    public static class Instruments
    {
        public static string Distance(double meters) => meters < 10_000
            ? FormattableString.Invariant($"{meters:F1} m") : FormattableString.Invariant($"{meters / 1000:F1} km");

        public static string Dollars(double dollars) => (dollars < 0 ? "-$" : "$") + Math.Abs(dollars).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>How it landed or what broke it, or null if it hasn't come down yet.</summary>
        public static string? Outcome(Flight.Flight flight)
        {
            if (flight.State.Phase == FlightPhase.Flying) return null;
            FlightEvent last = flight.Events.LastOrDefault(e => e.Kind == FlightEventKind.Landed || e.Kind == FlightEventKind.Crashed);
            var (down, drift, tilt) = flight.Touch;
            if (last.Kind == FlightEventKind.Landed) return FormattableString.Invariant($"{(flight.State.Caught ? "Caught" : "Landed")} at {Hour(down)} km/h.");
            if (last.Kind != FlightEventKind.Crashed) return null;
            if (flight.Broke != null) return $"{flight.Broke}.";
            LegSpec? legs = flight.Legs;
            if (legs == null) return FormattableString.Invariant($"Crashed at {Hour(Math.Sqrt(down * down + drift * drift))} km/h.");
            if (!flight.LegsDown) return "Crashed: the legs weren't down.";
            if (down > legs.MaxDescentSpeed) return FormattableString.Invariant($"Crashed: {Hour(down)} km/h down. The legs take {Hour(legs.MaxDescentSpeed)}.");
            if (drift > SpaceRace.Flight.Flight.MaxLandingDrift) return FormattableString.Invariant($"Crashed: {Hour(drift)} km/h sideways. The legs take {Hour(SpaceRace.Flight.Flight.MaxLandingDrift)}.");
            return FormattableString.Invariant($"Crashed: leaning {tilt / Constants.Degree:F0} degrees. The legs take {SpaceRace.Flight.Flight.MaxLandingTilt / Constants.Degree:F0}.");
        }

        private static string Hour(double metersPerSecond) => (metersPerSecond * 3.6).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
