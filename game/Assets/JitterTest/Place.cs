using System;
using SpaceRace.Flight;

namespace SpaceRace.JitterTest
{
    /// <summary>Somewhere to look for shaking.</summary>
    public sealed class Place
    {
        public const double MoonDistance = 38_440_000;

        public readonly string Name;
        /// <summary>The pad and the ground are drawn.</summary>
        public readonly bool ShowsGround;
        /// <summary>How many uneven frames to look for shaking in.</summary>
        public readonly int Frames;
        private readonly Func<Catalog, (Flight.Flight, IPilot?)> _start;
        private (Flight.Flight flight, IPilot? pilot)? _started;

        private Place(string name, bool showsGround, Func<Catalog, (Flight.Flight, IPilot?)> start, int frames = 300)
        {
            Name = name; ShowsGround = showsGround; _start = start; Frames = frames;
        }

        private Place(string name, bool showsGround, Func<Rocket, Flight.Flight> start)
            : this(name, showsGround, parts => (start(parts.Build("OR-1")), null)) { }

        /// <summary>The same start every time. Getting there is only flown once.</summary>
        public FlightClock Start(Catalog parts)
        {
            _started ??= _start(parts);
            var (flight, pilot) = _started.Value;
            return new FlightClock(new Flight.Flight(flight.Rocket, flight.Body, flight.State), pilot);
        }

        private static readonly CelestialBody Earth = CelestialBody.Earth;

        public static readonly Place[] All =
        {
            new Place("On the pad", true, rocket => new Flight.Flight(rocket, Earth, GroundSite.Homebase)),
            new Place("Lifting off", true, rocket => Burning(new Flight.Flight(rocket, Earth, GroundSite.Homebase))),
            new Place("At 100 km, falling", false, rocket => Burning(InSpace(rocket, 100_000, Earth.GroundVelocity))),
            new Place("In orbit at 100 km", false, rocket => Burning(InSpace(rocket, 100_000, Circling))),
            new Place("At Moon distance", false, rocket => Burning(InSpace(rocket, MoonDistance - Earth.Radius, Circling))),
            new Place("Booster at full speed", true, FullSpeed),
            // Enough frames to go from lighting the engine to standing on the pad.
            new Place("Booster landing burn", true, LandingBurn, 1500),
        };

        /// <summary>The booster falling at its fastest, with nobody touching the stick.</summary>
        private static (Flight.Flight, IPilot?) FullSpeed(Catalog parts)
        {
            Flight.Flight booster = Practice.BoosterReturn(parts);
            var pilot = new BoosterPilot(GroundSite.Homebase);
            for (double before = 0; booster.Altitude > 30_000 || booster.SurfaceVelocity.Length > before; booster.Step(pilot))
                before = booster.SurfaceVelocity.Length;
            return (booster, new BoosterHandPilot(GroundSite.Homebase));
        }

        /// <summary>The same fall just as the engine should light, held down until it stands on the ground.</summary>
        private static (Flight.Flight, IPilot?) LandingBurn(Catalog parts)
        {
            var (booster, pilot) = FullSpeed(parts);
            var hand = (BoosterHandPilot)pilot!;
            while (booster.Altitude > 10_000 || booster.FootAltitude > BoosterHandPilot.BurnHeight(booster) * 1.1) booster.Step(hand);
            hand.Climb = 1;
            return (booster, hand);
        }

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
