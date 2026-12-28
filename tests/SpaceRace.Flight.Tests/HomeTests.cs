using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The large ship on its way back from orbit, held belly first by its wings.</summary>
public class HomeTests
{
    private static readonly GroundSite Spot = GroundSite.LandingPad;

    /// <summary>The heavy lifter's ship in orbit, a minute after it got there. Every test flies on from a copy.</summary>
    private static readonly Lazy<BuiltFlight> InOrbit = new(() =>
    {
        var flight = new BuiltFlight(new BuiltRocket(CraftFile.FromDesign(Stock.Design(RocketPlan.Heavy), Stock, 3)), CelestialBody.Earth, LaunchPad.Raised.Site);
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
    });

    private static BuiltFlight Ship(double later = 60)
    {
        BuiltFlight orbiting = InOrbit.Value;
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

    /// <summary>The first is the next pass. The others have missed that one, and have to turn further.</summary>
    [Theory]
    [InlineData(60)]
    [InlineData(1_500)]
    [InlineData(3_500)]
    public void Comes_down_over_the_spot_from_orbit(double later)
    {
        BuiltFlight ship = Ship(later);
        var pilot = new HomePilot(Spot);
        double load = 0, off = 0, start = ship.State.Time;
        while (ship.State.Phase == FlightPhase.Flying && ship.Altitude > 700)
        {
            Skip(ship, pilot);
            Assert.True(ship.State.Time < start + 3_600, "It takes more than an hour.");
            if (pilot.Now != HomePilot.Step.Fall) continue;
            load = Math.Max(load, ship.Read().AirAcceleration.Length / Constants.StandardGravity);
            off = Math.Max(off, Vec3d.Angle(ship.State.Attitude.Rotate(BuiltFlight.Belly), ship.SurfaceVelocity) / Deg);
        }
        Assert.InRange(pilot.Miss, 0, 60);
        Assert.InRange(From(ship, Spot), 0, 500);
        Assert.InRange(ship.SurfaceVelocity.Length, 20, 60);
        Assert.InRange(load, 1, 4);
        Assert.InRange(off, 0, 35);
        Assert.True(ship.Supply.left > 10_000, $"Only {ship.Supply.left:F0} kg left to land with.");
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

    [Fact]
    public void With_the_stick_let_go_the_assist_heads_home()
    {
        BuiltFlight ship = Falling();
        var hands = new BuiltHandPilot { Home = new HomePilot(Spot) };
        while (ship.Altitude > 700) ship.Step(hands);
        Assert.InRange(From(ship, Spot), 0, 500);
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
