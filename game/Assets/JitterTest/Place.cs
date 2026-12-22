using System;
using SpaceRace.Flight;

namespace SpaceRace.JitterTest
{
    /// <summary>Somewhere to look for shaking, with the engine running in all but the first.</summary>
    public sealed class Place
    {
        public const double MoonDistance = 38_440_000;

        public readonly string Name;
        public readonly bool OnPad;
        public readonly Func<Rocket, Flight.Flight> Start;

        private Place(string name, bool onPad, Func<Rocket, Flight.Flight> start) { Name = name; OnPad = onPad; Start = start; }

        private static readonly CelestialBody Earth = CelestialBody.Earth;

        public static readonly Place[] All =
        {
            new Place("On the pad", true, rocket => new Flight.Flight(rocket, Earth, GroundSite.Homebase)),
            new Place("Lifting off", true, rocket => Burning(new Flight.Flight(rocket, Earth, GroundSite.Homebase))),
            new Place("At 100 km, falling", false, rocket => Burning(InSpace(rocket, 100_000, Earth.GroundVelocity))),
            new Place("In orbit at 100 km", false, rocket => Burning(InSpace(rocket, 100_000, Circling))),
            new Place("At Moon distance", false, rocket => Burning(InSpace(rocket, MoonDistance - Earth.Radius, Circling))),
        };

        private static Flight.Flight Burning(Flight.Flight flight)
        {
            flight.Ignite();
            return flight;
        }

        private static Vec3d Circling(Vec3d position) =>
            CelestialBody.East(position) * Earth.CircularSpeed(Earth.Altitude(position));

        /// <summary>High over the launch site and turning slowly, so every part keeps moving.</summary>
        private static Flight.Flight InSpace(Rocket rocket, double altitude, Func<Vec3d, Vec3d> velocity)
        {
            Vec3d position = Earth.PointAbove(GroundSite.Homebase, altitude, 0);
            return new Flight.Flight(rocket, Earth, new FlightState
            {
                Phase = FlightPhase.Flying,
                Propellant = rocket.FullTanks(),
                Fairing = rocket.HasFairing,
                Position = position,
                Velocity = velocity(position),
                Attitude = CelestialBody.Upright(position),
                TurnRate = new Vec3d(0.02, 0.01, 0.03),
            });
        }
    }
}
