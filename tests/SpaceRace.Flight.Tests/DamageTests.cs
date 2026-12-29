using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

public class DamageTests
{
    private static BuiltFlight Ship(string design = "OR-3")
    {
        var flight = new BuiltFlight(new BuiltRocket(CraftFile.FromDesign(Stock.Design(design), Stock, 3)), CelestialBody.Earth, LaunchPad.Raised.Site);
        for (int i = 0; i < 2; i++)
        {
            flight.NextStage();
            for (int k = 0; k < 50 * 8; k++) flight.Step();
        }
        flight.CutOff();
        return flight;
    }

    /// <summary>Puts it somewhere over the ground, moving and turned some way.</summary>
    private static void Put(BuiltFlight flight, GroundSite over, double altitude, Vec3d speed, Func<Vec3d, Quatd> turned)
    {
        FlightState state = flight.State;
        state.Phase = FlightPhase.Flying;
        state.Position = flight.Body.PointAbove(over, altitude, state.Time);
        Vec3d up = CelestialBody.Up(state.Position);
        Quatd level = CelestialBody.Upright(state.Position);
        state.Velocity = flight.Body.GroundVelocity(state.Position) + level.Rotate(speed);
        state.Attitude = turned(up);
        state.TurnRate = Vec3d.Zero;
    }

    /// <summary>Holds one side to the wind through the hottest part.</summary>
    private static BuiltFlight Through(Vec3d side, double steep = 0)
    {
        BuiltFlight ship = Ship();
        Put(ship, GroundSite.Homebase, 60_000, new Vec3d(2_200, -steep, 0), _ => Quatd.Identity);
        for (int i = 0; i < 50 * 300 && ship.State.Phase == FlightPhase.Flying; i++)
        {
            ship.State.Attitude = Quatd.Between(side, ship.SurfaceVelocity.Normalized);
            ship.State.TurnRate = Vec3d.Zero;
            ship.Step();
        }
        return ship;
    }

    [Fact]
    public void Tiles_on_the_belly_keep_the_heat_out()
    {
        BuiltFlight ship = Through(BuiltFlight.Belly);
        Assert.Equal(FlightPhase.Flying, ship.State.Phase);
        Assert.Equal(0, ship.State.BurntThrough);
        Assert.InRange(ship.State.Heated, 10e6, 100e6);
        // All of it came from the belly's side.
        Assert.InRange(Vec3d.Dot(ship.State.HeatedFrom, BuiltFlight.Belly) / ship.State.Heated, 0.95, 1.0001);
    }

    [Fact]
    public void No_two_flights_burn_the_same_but_a_flight_can_be_repeated()
    {
        FlightState one = Through(BuiltFlight.Belly).State, again = Through(BuiltFlight.Belly).State, other = Through(BuiltFlight.Belly, 0.001).State;
        Assert.NotEqual(0ul, one.BurnMark);
        Assert.Equal(one.BurnMark, again.BurnMark);
        Assert.Equal(one.Worn, again.Worn);
        Assert.NotEqual(one.BurnMark, other.BurnMark);
    }

    /// <summary>The same way to go, at a heat that a wide hull gets on a calm way down and one it gets on a hard one.</summary>
    [Fact]
    public void A_hotter_way_down_costs_more_of_the_shield()
    {
        int Lost(double heat, double seconds)
        {
            int lost = 0;
            for (ulong mark = 1; mark <= 40; mark++)
                for (int i = 0; i < HeatShield.Weak; i++)
                    if (HeatShield.Wear(HeatShield.Of(mark, i, BuiltFlight.Belly, 9.6, 0, 40), BuiltFlight.Belly, heat) * seconds >= 1) lost++;
            return lost;
        }
        // The same heat in all, but twice as fast.
        int calm = Lost(150_000, 200), hard = Lost(300_000, 100), hardest = Lost(600_000, 50);
        Assert.True(calm < hard && hard < hardest && hardest < 40 * HeatShield.Weak, $"{calm}, {hard} and {hardest} pieces");
    }

    [Fact]
    public void Pieces_come_off_the_shield_and_nowhere_else()
    {
        BuiltFlight ship = Through(BuiltFlight.Belly, 3);
        for (int i = 0; i < HeatShield.Weak; i++)
        {
            HeatShield.Spot spot = ship.WeakSpot(i)!.Value;
            Assert.InRange(Vec3d.Angle(spot.Out, BuiltFlight.Belly), 0, 56 * Constants.Degree);
            Near(ship.Width / 2, spot.At.Without(Vec3d.UnitY).Length, 1e-6);
            Assert.InRange(spot.At.Y, ship.StandsAt, ship.StandsAt + 60);
        }
    }

    [Fact]
    public void Back_first_it_burns_up_and_the_pieces_fall_on()
    {
        BuiltFlight ship = Through(-BuiltFlight.Belly);
        Assert.Equal(FlightPhase.Crashed, ship.State.Phase);
        Assert.Equal("Burned up", ship.Broke);
        Assert.True(ship.State.Exploded);
        double broke = ship.Altitude;
        Assert.InRange(broke, 20_000, 60_000);
        for (int i = 0; i < 50 * 600 && ship.State.Ruin == Ruin.Falls; i++) ship.Step();
        Assert.Equal(FlightEventKind.WreckDown, ship.Events.Last().Kind);
        Assert.InRange(ship.Altitude, -0.01, 0.01);
        // It lands at the speed the air lets it fall.
        Assert.InRange(ship.SurfaceVelocity.Length, 40, 90);
    }

    /// <summary>Its nose takes a climb, but not a fall from orbit.</summary>
    [Fact]
    public void Nose_first_it_burns_up_too() => Assert.Equal("Burned up", Through(Vec3d.UnitY).Broke);

    [Fact]
    public void A_climb_leaves_the_paint_clean()
    {
        var flight = new BuiltFlight(new BuiltRocket(CraftFile.FromDesign(Stock.Design("OR-1"), Stock, 3)), CelestialBody.Earth, GroundSite.Homebase);
        Put(flight, GroundSite.Homebase, 55_000, new Vec3d(2_300, 200, 0), up => Quatd.Between(Vec3d.UnitY, CelestialBody.East(flight.State.Position)));
        for (int i = 0; i < 50; i++) flight.Step();
        Assert.Equal(0, flight.State.Heated);
    }

    [Fact]
    public void Flying_into_the_tower_breaks_it()
    {
        BuiltFlight ship = Ship();
        Put(ship, LaunchPad.Raised.Site, 90, new Vec3d(0, 0, -20), CelestialBody.Upright);
        for (int i = 0; i < 50 * 5 && ship.State.Phase == FlightPhase.Flying; i++) ship.Step();
        Assert.Equal("Hit the tower", ship.Broke);
        Assert.InRange(CatchTower.Room(ship), -1, 0.5);
    }

    [Theory]
    [InlineData(3, 5, true)]
    [InlineData(40, 0, false)]
    public void Coming_down_slowly_it_falls_over_before_it_blows_up(double down, double sideways, bool topples)
    {
        BuiltFlight ship = Ship();
        Put(ship, GroundSite.LandingPad, 40, new Vec3d(sideways, -down, 0), CelestialBody.Upright);
        ship.State.Position -= CelestialBody.Up(ship.State.Position) * (ship.FootAltitude - 0.05);
        while (ship.State.Phase == FlightPhase.Flying) ship.Step();
        Assert.Equal(FlightPhase.Crashed, ship.State.Phase);
        Assert.Equal(topples, ship.State.Ruin == Ruin.Topples);
        Assert.Equal(!topples, ship.State.Exploded);
        if (!topples) return;
        double from = ship.State.Time;
        Vec3d east = CelestialBody.East(ship.State.Position);
        while (!ship.State.Exploded) ship.Step();
        // A pole of this height takes a few seconds, and it goes over the way it was sliding.
        Assert.InRange(ship.State.Time - from, 2, 12);
        Assert.InRange(Vec3d.Dot(ship.Nose, east), 0.98, 1);
        Assert.InRange(ship.Altitude, 3, 7);
    }

    private static BuiltFlight Smashed(double down, double fuel, double sideways = 0, GroundSite? over = null)
    {
        BuiltFlight ship = Ship();
        ship.State.Propellant[^1] = fuel;
        Put(ship, over ?? Sand, 100, new Vec3d(sideways, -down, 0), CelestialBody.Upright);
        while (ship.State.Phase == FlightPhase.Flying) ship.Step();
        while (ship.State.Ruin != Ruin.None) ship.Step();
        return ship;
    }

    private static readonly GroundSite Sand = new(GroundSite.LandingPad.Latitude + 1_000 / CelestialBody.Earth.Radius, GroundSite.LandingPad.Longitude - 0.001);

    [Fact]
    public void A_crash_makes_its_own_crater()
    {
        Crater one = Smashed(80, 25_000).State.Crater!.Value, again = Smashed(80, 25_000).State.Crater!.Value, other = Smashed(80.001, 25_000).State.Crater!.Value;
        Assert.Equal((one.Mark, one.At, one.HalfLong, one.HeightAt(1, 2)), (again.Mark, again.At, again.HalfLong, again.HeightAt(1, 2)));
        Assert.NotEqual(one.Mark, other.Mark);
        Crater faster = Smashed(200, 25_000).State.Crater!.Value, fuller = Smashed(80, 200_000).State.Crater!.Value, slanted = Smashed(80, 25_000, 200).State.Crater!.Value;
        Assert.True(faster.Depth > one.Depth && fuller.Depth > one.Depth);
        Near(1, one.HalfLong / one.HalfWide, 0.05);
        Assert.True(slanted.HalfLong / slanted.HalfWide > 1.2);
        // Deepest near the middle, higher than before at the rim, and flat again past the end.
        Assert.InRange(one.HeightAt(0, 0) / one.Depth, -1.3, -0.7);
        double highest = 0;
        for (int i = 0; i < 100; i++) highest = Math.Max(highest, one.HeightAt(0, one.HalfWide * i / 50));
        Assert.InRange(highest / one.Depth, 0.1, 0.4);
        Assert.Equal(0, one.HeightAt(one.HalfLong * Crater.Ends, 0));
    }

    [Fact]
    public void The_sea_and_the_raised_pad_keep_no_crater()
    {
        Assert.Null(Smashed(80, 25_000, 0, new GroundSite(GroundSite.Homebase.Latitude, GroundSite.Homebase.Longitude + 0.002)).State.Crater);
        Assert.Null(Smashed(80, 25_000, 0, LaunchPad.Raised.Site).State.Crater);
    }

    [Fact]
    public void Concrete_takes_much_less_and_stops_a_hole_beside_it()
    {
        Crater sand = Smashed(80, 25_000).State.Crater!.Value, pad = Smashed(80, 25_000, 0, GroundSite.LandingPad).State.Crater!.Value;
        Assert.InRange(pad.Depth / sand.Depth, 0.3, 0.5);
        // Its middle is 30 m from the landing pad's, so it would reach under the edge.
        Crater beside = Smashed(80, 200_000, 0, new GroundSite(GroundSite.LandingPad.Latitude - 32 / CelestialBody.Earth.Radius, GroundSite.LandingPad.Longitude)).State.Crater!.Value;
        Vec3d Spot(double north) => CelestialBody.Earth.PointAbove(new GroundSite(GroundSite.LandingPad.Latitude + north / CelestialBody.Earth.Radius, GroundSite.LandingPad.Longitude), 0, 0);
        Assert.True(beside.HeightAt(Spot(-32)) < -1);
        for (double north = -25.5; north < 0; north++) Assert.Equal(0, beside.HeightAt(Spot(north)));
    }

    /// <summary>Kinney and Graham's rule is that a ton of TNT on the ground leaves a hole about 8 m wide.</summary>
    [Fact]
    public void Craters_go_from_a_dent_to_a_giant_hole()
    {
        Crater Hole(double mass, double fuel, double width, double length, double speed) =>
            Crater.Of(new Crater.Hit(mass, fuel, width, length, CelestialBody.Up(Vec3d.UnitX) * -speed, Vec3d.UnitX), Vec3d.UnitX * CelestialBody.Earth.Radius, 9.8, 7)!.Value;
        Crater capsule = Hole(8_000, 300, 4.6, 5, 90), ship = Hole(150_000, 25_000, 9.6, 50, 80), full = Hole(1_300_000, 1_100_000, 9.6, 70, 150);
        Assert.InRange(capsule.HalfWide, 1.5, 4);
        Assert.InRange(ship.HalfWide, 5, 12);
        Assert.InRange(full.HalfWide, 15, 35);
    }

    [Theory]
    // 9.56 and 0.196 times the pounds of propellant to the powers 0.325 and 0.349.
    [InlineData(3_000, 50.7, 4.23)]
    [InlineData(1_000_000, 335, 32.1)]
    public void Fireballs_are_as_big_and_last_as_long_as_measured_ones(double propellant, double wide, double seconds)
    {
        Fireball ball = Fireball.Of(propellant, 1.225);
        Near(wide, ball.Width, wide * 0.02);
        Near(seconds, ball.Lasts, seconds * 0.02);
    }
}
