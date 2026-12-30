using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The large ship on its way back from orbit, held belly first by its wings.</summary>
public class HomeTests
{
    private static readonly GroundSite Spot = GroundSite.LandingPad;

    /// <summary>The heavy lifter's ship in orbit, a minute after it got there. Every test flies on from a copy.</summary>
    private static readonly Lazy<BuiltFlight> InOrbit = new(() => Up(RocketPlan.Heavy)), OnLegs = new(() => Up(RocketPlan.HeavyOnLegs));

    private static BuiltFlight Up(string design)
    {
        var flight = new BuiltFlight(new BuiltRocket(CraftFile.FromDesign(Stock.Design(design), Stock, 3)), CelestialBody.Earth, LaunchPad.Raised.Site);
        var pilot = new OrbitPilot(100_000, 0);
        double full = flight.State.Propellant[0];
        bool staged = false;
        flight.NextStage();
        while (pilot.Now != OrbitPilot.Step.Done)
        {
            flight.Step(pilot);
            Assert.All(flight.State.Folds, fold => Assert.Equal(0, fold));
            if (staged || flight.State.Propellant[0] > full * 0.25) continue;
            Assert.False(flight.HasWings);
            staged = true;
            flight.NextStage();
        }
        return flight;
    }

    private static BuiltFlight Ship(double later = 60, bool legs = false)
    {
        BuiltFlight orbiting = (legs ? OnLegs : InOrbit).Value;
        var ship = new BuiltFlight(orbiting.Built, orbiting.Body, orbiting.State);
        ship.State.NoseTarget = Vec3d.Zero;
        ship.State.TurnRate = Vec3d.Zero;
        ship.Coast(later);
        return ship;
    }

    /// <summary>In the air at the top of the way down, already belly first.</summary>
    private static BuiltFlight Falling()
    {
        BuiltFlight ship = Ship();
        var pilot = new HomePilot(Spot);
        while (pilot.Now != HomePilot.Step.Fall) Skip(ship, pilot);
        return ship;
    }

    private static void Skip(BuiltFlight ship, HomePilot pilot)
    {
        if (pilot.Now == HomePilot.Step.Wait && ship.State.Time < pilot.BurnsAt - 70 && ship.CanCoast(10)) ship.Coast(10);
        else ship.Step(pilot);
    }

    private static double From(BuiltFlight ship, GroundSite spot) => (ship.Body.PointAbove(spot, 0, ship.State.Time) - ship.State.Position).Without(CelestialBody.Up(ship.State.Position)).Length;

    /// <summary>The first is the next pass. The others have missed that one, and have to turn further, which leaves less to land with.</summary>
    [Theory]
    [InlineData(60)]
    [InlineData(1_500)]
    [InlineData(3_500)]
    public void Flips_and_lands_on_its_legs_from_orbit(double later)
    {
        BuiltFlight ship = Ship(later, legs: true);
        var pilot = new HomePilot(Spot);
        double load = 0, off = 0, atFlip = 0, start = ship.State.Time;
        while (ship.State.Phase == FlightPhase.Flying)
        {
            Skip(ship, pilot);
            Assert.True(ship.State.Time < start + 3_600, "It takes more than an hour.");
            if (pilot.Now != HomePilot.Step.Fall) continue;
            Readings now = ship.Read();
            load = Math.Max(load, (now.AirAcceleration + now.ThrustAcceleration).Length / Constants.StandardGravity);
            if (pilot.Landing)
            {
                if (atFlip == 0) atFlip = ship.HeightLeft;
                continue;
            }
            Assert.False(ship.State.EngineOn);
            if (ship.HeightLeft > 3_500) off = Math.Max(off, Vec3d.Angle(ship.State.Attitude.Rotate(BuiltFlight.Belly), ship.SurfaceVelocity) / Deg);
        }
        Assert.True(ship.State.Phase == FlightPhase.Grounded, ship.Events.Last().Detail);
        Assert.InRange(From(ship, Spot), 0, 5);
        Assert.InRange(ship.Touch.down, 0, 3);
        Assert.InRange(atFlip, 200, 500);
        Assert.InRange(load, 1, 4);
        Assert.InRange(off, 0, 35);
        Assert.True(ship.Supply.left > 500, $"Only {ship.Supply.left:F0} kg left.");
    }

    /// <summary>A whole flight: the tower catches the booster, and it's out of the way by the time the ship comes down.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_tower_catches_the_booster_and_then_the_ship(bool byHand)
    {
        BuiltLaunch launch = CatchTests.Parted(0.25);
        BuiltFlight ship = launch.Rocket, booster = launch.Pieces[0];
        // The player flies the booster with the assist while the ship goes on to orbit.
        launch.SwitchTo(1);
        while (booster.State.Phase == FlightPhase.Flying || !Ascent.InOrbit(ship))
        {
            var hands = launch.Hands as BoosterHandPilot;
            if (hands != null && booster.State.Phase == FlightPhase.Flying) hands.Climb = hands.ComingDown ? booster.HeightLeft < hands.BurnHeight(booster) || booster.State.EngineOn ? 1 : 0 : hands.Miss(booster).Length > 300 ? 1 : 0;
            launch.Step();
            StaysClear(booster);
            Assert.True(launch.Time < 1_000, $"{booster.State.Phase}, {ship.Altitude:F0} m");
        }
        launch.SwitchTo(0);
        launch.ComeHome(true);
        Assert.True(ship.ForTower);
        var screens = new CrewReadout(ship);
        while (ship.State.Phase == FlightPhase.Flying)
        {
            screens.Watch(new Aboard { Home = launch.Home, Seated = true, Stowed = true });
            if (byHand && launch.Home != null && ship.State.BellyFirst && ship.Altitude < 20_000) launch.ComeHome(false);
            if (launch.Home == null) launch.Hands.Climb = launch.ComesDown?.FlipHeight(ship) is double flip && ship.HeightLeft > flip ? 0 : ship.HeightLeft < 3_000 ? 1 : 0;
            launch.Step();
            StaysClear(ship);
            Assert.True(launch.Time < 30_000, "It never came home.");
        }
        Assert.True(ship.State.Caught, $"{ship.Events.Last().Kind}: {ship.Events.Last().Detail}, {From(ship, LaunchPad.Raised.Site):F1} m off");
        Assert.Same(ship, launch.Tower.Holds);
        screens.Watch(new Aboard { Seated = true, Stowed = true });
        Assert.All(screens.Checklist, step => Assert.True(step.Done, step.Name));
        Assert.Equal("Caught", screens.Phase);
        if (booster.State.Phase == FlightPhase.Grounded) Assert.InRange(From(booster, GroundSite.LandingPad), 0, 1);
        for (int i = 0; i < 50 * 60; i++) launch.Step();
        // It can't stand on the pad, so it stays on the arms.
        Assert.InRange(ship.FootAltitude, CatchTower.Hold - 1, CatchTower.Hold + 1);
        Assert.False(launch.Tower.SetDown);

        // Close to the tower it has to be over its top or beside it, with room for the wings.
        static void StaysClear(BuiltFlight rocket)
        {
            if (rocket.State.Phase != FlightPhase.Flying || rocket.Altitude > 1_500) return;
            double room = CatchTower.Room(rocket);
            Assert.True(room > 7, $"It's {room:F1} m from the tower, {rocket.HeightLeft:F0} m above the arms.");
        }
    }

    [Fact]
    public void Without_the_throttle_the_assist_never_flips()
    {
        BuiltFlight ship = Falling();
        var hands = new BuiltHandPilot { Home = new HomePilot(Spot) };
        while (ship.State.Phase == FlightPhase.Flying) ship.Step(hands);
        Assert.Equal(FlightPhase.Crashed, ship.State.Phase);
        Assert.InRange(From(ship, Spot), 0, 400);
    }

    [Fact]
    public void The_stick_leans_it_where_the_player_points()
    {
        double north = Drift(0, 1), south = Drift(0, -1), east = Drift(1, 0, true), west = Drift(-1, 0, true);
        Assert.True(north > south + 1_000, $"{north:F0} m north and {south:F0} m north.");
        Assert.True(east > west + 1_000, $"{east:F0} m east and {west:F0} m east.");

        static double Drift(double right, double forward, bool eastward = false)
        {
            BuiltFlight ship = Falling();
            var hands = new BuiltHandPilot { Home = new HomePilot(Spot) };
            while (ship.Altitude > 20_000) ship.Step(hands);
            Vec3d from = ship.State.Position;
            double at = ship.State.Time;
            hands.Right = right;
            hands.Forward = forward;
            while (ship.Altitude > 5_000) ship.Step(hands);
            // Where the ground under the start is by now.
            Vec3d moved = ship.State.Position - Quatd.FromAxisAngle(Vec3d.UnitZ, ship.Body.SpinRate * (ship.State.Time - at)).Rotate(from);
            return Vec3d.Dot(moved, eastward ? CelestialBody.East(from) : CelestialBody.North(from));
        }
    }

    [Theory]
    [InlineData(4_000)]
    [InlineData(12_000)]
    [InlineData(25_000)]
    public void Wings_have_room_to_fold_both_ways_with_any_propellant_left(double left)
    {
        BuiltFlight ship = Falling();
        ship.State.Propellant[^1] = left;
        var pilot = new HomePilot(Spot);
        while (ship.Altitude > 3_000)
        {
            ship.Step(pilot);
            if (ship.Altitude > 55_000) continue;
            for (int i = 0; i < ship.State.Folds.Length; i++)
                if (ship.Has(i) && ship.Built.Parts[i].Spec.Fin != null) Assert.InRange(ship.State.Folds[i] / Deg, 1, 69);
        }
    }

    [Fact]
    public void Only_a_ship_by_itself_can_come_home()
    {
        var launch = new BuiltLaunch(InOrbit.Value.Built, CelestialBody.Earth, Spot);
        Assert.False(launch.CanComeHome);
        launch.ComeHome(true);
        Assert.Null(launch.Home);
    }
}
