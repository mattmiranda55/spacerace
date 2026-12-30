using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The large ship's cargo bay in orbit, and floating around in it.</summary>
public class CargoTests
{
    /// <summary>The ship by itself, going round 100 km up with its engines off.</summary>
    private static BuiltLaunch InOrbit(double speed = 1)
    {
        var launch = new BuiltLaunch(new BuiltRocket(CraftFile.FromDesign(Stock.Design(RocketPlan.Heavy), Stock, 3)), CelestialBody.Earth, GroundSite.LandingPad);
        FlightState state = launch.Rocket.State;
        Vec3d up = state.Position.Normalized;
        state.Phase = FlightPhase.Flying;
        state.Position = up * (CelestialBody.Earth.Radius + 100_000);
        state.Velocity = CelestialBody.East(state.Position) * CelestialBody.Earth.CircularSpeed(100_000) * speed;
        state.NoseTarget = state.Velocity.Normalized;
        state.Attitude = Quatd.Between(Vec3d.UnitY, state.NoseTarget);
        return launch;
    }

    private static void Fly(BuiltLaunch launch, double seconds)
    {
        for (int i = 0; i < seconds / Flight.StepLength; i++) launch.Step();
    }

    private static BuiltLaunch Open()
    {
        BuiltLaunch launch = InOrbit();
        launch.Cargo!.OpenDoor(true);
        Fly(launch, CargoBay.DoorTakes + 0.1);
        return launch;
    }

    [Fact]
    public void The_door_stays_shut_on_the_ground_and_takes_its_time_in_orbit()
    {
        var onPad = new BuiltLaunch(InOrbit().Rocket.Built, CelestialBody.Earth, GroundSite.LandingPad);
        onPad.Cargo!.OpenDoor(true);
        Fly(onPad, 1);
        Assert.False(onPad.Cargo.Opens);
        Assert.Equal(0, onPad.Cargo.Door(onPad.Time));

        BuiltLaunch launch = InOrbit();
        CargoBay bay = launch.Cargo!;
        bay.OpenDoor(true);
        Fly(launch, CargoBay.DoorTakes / 2);
        Near(0.5, bay.Door(launch.Rocket.State.Time), 0.01);
        Assert.Equal(CargoStep.None, bay.Next);
        Fly(launch, CargoBay.DoorTakes / 2 + 0.1);
        Assert.Equal(1, bay.Door(launch.Rocket.State.Time));
        Assert.Equal(CargoStep.SlideTray, bay.Next);
    }

    [Fact]
    public void Letting_go_pushes_the_ship_back_and_makes_it_lighter()
    {
        BuiltLaunch launch = Open();
        BuiltFlight ship = launch.Rocket;
        CargoBay bay = launch.Cargo!;
        // The first tray has a stack on it. Its first plate leaves once the rods are down.
        bay.Go();
        Fly(launch, CargoBay.TrayTakes + 0.1);
        Assert.Equal(CargoStep.LetGo, bay.Next);
        bay.Go();
        while (bay.Free.Count == 0)
        {
            double before = ship.Mass.Mass;
            Vec3d position = ship.State.Position, velocity = ship.State.Velocity;
            launch.Step();
            if (bay.Free.Count == 0) continue;
            FreeSatellite plate = bay.Free[0];
            double its = SatelliteSpec.Of(plate.Kind).Mass, after = ship.Mass.Mass, time = plate.LetGoAt, tiny = 0.001;
            Near(before, after + its, 1e-6);
            Vec3d speed = (plate.At(time + tiny).at - plate.At(time).at) / tiny;
            // The step before the push only fell a little further round the planet.
            Vec3d fell = CelestialBody.Earth.Gravity(position) * Flight.StepLength;
            Near(velocity + fell, (ship.State.Velocity * after + speed * its) / (after + its), 0.01);
            Near(0.95, (speed - ship.State.Velocity).Length, 0.05);
        }
        Fly(launch, 2 * CargoHold.Plates);
        Assert.Equal(CargoHold.Plates, bay.Free.Count);
        Assert.Equal(CargoStep.SlideTray, bay.Next);
    }

    [Fact]
    public void Everything_leaves_without_touching_and_stays_up()
    {
        BuiltLaunch launch = Open();
        CargoBay bay = launch.Cargo!;
        for (int i = 0; i < 100 * 50 && bay.Free.Count < CargoHold.Load.Count; i++)
        {
            bay.Go();
            launch.Step();
        }
        Assert.Equal(CargoHold.Load.Count, bay.Free.Count);
        Assert.Equal(CargoStep.None, bay.Next);
        Assert.All(Enumerable.Range(0, CargoHold.Load.Count), item => Assert.False(bay.Has(item)));
        Fly(launch, 60);
        double now = launch.Rocket.State.Time;
        Vec3d ship = launch.Rocket.State.Position;
        var places = bay.Free.Select(free => free.At(now).at).ToList();
        for (int i = 0; i < places.Count; i++)
        {
            Assert.True(double.IsInfinity(bay.Free[i].GoneAt));
            Assert.InRange((places[i] - ship).Length, 15, 300);
            for (int j = 0; j < i; j++) Assert.True((places[i] - places[j]).Length > 1.8, $"{i} and {j} are {(places[i] - places[j]).Length:F1} m apart");
        }
    }

    [Fact]
    public void Heading_home_shuts_it_with_the_tray_first()
    {
        BuiltLaunch launch = Open();
        CargoBay bay = launch.Cargo!;
        bay.Go();
        Fly(launch, CargoBay.TrayTakes + 0.1);
        launch.Rocket.State.BellyFirst = true;
        Fly(launch, CargoBay.TrayTakes / 2);
        double now = launch.Rocket.State.Time;
        Assert.False(bay.Opens);
        Near(0.5, bay.Tray(0, now), 0.01);
        Assert.Equal(1, bay.Door(now));
        Fly(launch, CargoBay.TrayTakes / 2 + CargoBay.DoorTakes + 0.2);
        Assert.Equal(0, bay.Door(launch.Rocket.State.Time));
    }

    [Fact]
    public void It_shuts_before_the_ship_falls_into_the_air()
    {
        BuiltLaunch launch = InOrbit(0.9);
        CargoBay bay = launch.Cargo!;
        bay.OpenDoor(true);
        Assert.True(bay.Opens);
        while (launch.Rocket.Altitude > CelestialBody.Earth.Air.Top) launch.Step();
        Assert.False(bay.Opens);
        Assert.Equal(0, bay.Door(launch.Rocket.State.Time));
    }

    /// <summary>A round room without anything in it.</summary>
    private sealed class Ball : IRoom
    {
        private readonly double _radius;
        public Ball(double radius) { _radius = radius - Floater.Radius; }

        public Touch? Sweep(Vec3d middle, Vec3d direction, double distance)
        {
            double b = Vec3d.Dot(middle, direction), far = -b + Math.Sqrt(Math.Max(b * b - middle.LengthSquared + _radius * _radius, 0));
            return far > distance ? null : new Touch(far, -(middle + direction * far).Normalized);
        }

        public Vec3d WayOut(Vec3d middle) => middle.Length > _radius ? middle.Normalized * (_radius - middle.Length) : Vec3d.Zero;
        public bool InReach(Vec3d middle, double reach) => middle.Length + reach > _radius + Floater.Radius;
    }

    [Fact]
    public void Someone_floats_on_until_they_can_hold_something()
    {
        var floater = new Floater(new Ball(5), new Vec3d(-4.4, 0, 0));
        for (int i = 0; i < 40; i++) floater.Advance(0.05, Vec3d.UnitX);
        double speed = floater.Velocity.X;
        Assert.InRange(speed, 0.8, Floater.Speed + 0.01);
        // In the middle nothing stops them, whatever they do with their hands.
        for (int i = 0; i < 10; i++) floater.Advance(0.05, Vec3d.Zero);
        Assert.False(floater.Holds);
        Assert.Equal(speed, floater.Velocity.X, 9);
        for (int i = 0; i < 400; i++) floater.Advance(0.05, Vec3d.Zero);
        Assert.True(floater.Holds);
        Near(0, floater.Velocity.Length, 1e-6);
        Assert.True(floater.Middle.X < 5 - Floater.Radius);
    }

    /// <summary>Nothing anywhere near.</summary>
    private sealed class Space : IRoom
    {
        public Touch? Sweep(Vec3d middle, Vec3d direction, double distance) => null;
        public Vec3d WayOut(Vec3d middle) => Vec3d.Zero;
        public bool InReach(Vec3d middle, double reach) => false;
    }

    /// <summary>A flat hull at X = 0 with everything behind it solid.</summary>
    private sealed class Wall : IRoom
    {
        public Touch? Sweep(Vec3d middle, Vec3d direction, double distance)
        {
            double far = direction.X < 0 ? (middle.X - Floater.Radius) / -direction.X : double.PositiveInfinity;
            return far > distance ? null : new Touch(Math.Max(far, 0), Vec3d.UnitX);
        }

        public Vec3d WayOut(Vec3d middle) => Vec3d.UnitX * Math.Max(Floater.Radius - middle.X, 0);
        public bool InReach(Vec3d middle, double reach) => middle.X < reach;
    }

    private static Spacewalker GoOut(BuiltLaunch launch, IRoom room, Vec3d place, Vec3d drift) => launch.Outside = new Spacewalker(launch.Rocket, room, place, drift);

    [Fact]
    public void Someone_outside_goes_round_on_an_orbit_of_their_own()
    {
        BuiltLaunch launch = InOrbit();
        Spacewalker walker = GoOut(launch, new Space(), new Vec3d(30, 20, 5), new Vec3d(0.4, 0, 0));
        walker.Assist = false;
        var (from, velocity, start) = (walker.Position, walker.Velocity, walker.Place);
        Fly(launch, 600);
        Near(0, (walker.Position - Kepler.Propagate(from, velocity, CelestialBody.Earth.Mu, 600).position).Length, 0.01);
        Assert.Equal(Spacewalker.FullTank, walker.Gas);
        // In a straight line it would be 240 m. A quarter of the way round the planet that's no longer what orbits do.
        Assert.True(Math.Abs((walker.Place - start).Length - 240) > 10);
    }

    [Fact]
    public void The_jet_pack_stops_them_next_to_the_ship_and_keeps_them_there()
    {
        BuiltLaunch launch = InOrbit();
        Spacewalker walker = GoOut(launch, new Space(), new Vec3d(30, 20, 5), new Vec3d(1, -0.5, 0.3));
        Fly(launch, 5);
        Near(0, walker.Drift.Length, 1e-3);
        Vec3d stopped = walker.Place;
        double gas = walker.Gas;
        Fly(launch, 300);
        Near(0, (walker.Place - stopped).Length, 0.05);
        Assert.InRange(gas - walker.Gas, 0, 0.2);
    }

    [Fact]
    public void All_the_gas_gives_the_speed_the_rocket_equation_says()
    {
        BuiltLaunch launch = InOrbit();
        Spacewalker walker = GoOut(launch, new Space(), new Vec3d(30, 20, 5), Vec3d.Zero);
        walker.Assist = false;
        walker.Wanted = Vec3d.UnitX;
        Vec3d axis = launch.Rocket.State.Attitude.Rotate(Vec3d.UnitX);
        double before = Vec3d.Dot(walker.Velocity - launch.Rocket.State.Velocity, axis);
        Fly(launch, 95);
        Assert.Equal(0, walker.Gas);
        double gained = Vec3d.Dot(walker.Velocity - launch.Rocket.State.Velocity, axis) - before;
        Near(Spacewalker.ExhaustSpeed * Math.Log(1 + Spacewalker.FullTank / Spacewalker.Mass), gained, 0.6);
    }

    [Fact]
    public void They_bump_into_the_hull_and_go_no_farther()
    {
        BuiltLaunch launch = InOrbit();
        Spacewalker walker = GoOut(launch, new Wall(), new Vec3d(3, 20, 0), new Vec3d(-2, 0.5, 0));
        walker.Assist = false;
        for (int i = 0; i < 200; i++)
        {
            launch.Step();
            Assert.True(walker.Place.X >= Floater.Radius);
        }
        Assert.InRange(walker.Drift.X, 0.1, 0.4);
        Near(0.5, walker.Drift.Y, 0.05);
    }
}
