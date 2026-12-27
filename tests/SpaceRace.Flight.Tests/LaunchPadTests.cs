using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The heavy lifter's raised pad, and which rockets start from it.</summary>
public class LaunchPadTests
{
    private static readonly CelestialBody Earth = CelestialBody.Earth;
    private static BuiltRocket Built(string design) => new(CraftFile.FromDesign(Stock.Design(design), Stock, 3));
    private static BuiltFlight Heavy => new(Built(RocketPlan.Heavy), Earth, LaunchPad.Raised.Site);

    [Fact]
    public void Only_the_heavy_lifter_starts_from_the_raised_pad()
    {
        Assert.Same(LaunchPad.Raised, LaunchPad.For(Built(RocketPlan.Heavy)));
        Assert.Same(LaunchPad.Trench, LaunchPad.For(Built("OR-1")));
        Assert.Same(LaunchPad.Trench, LaunchPad.For(Built("OR-2")));
    }

    [Fact]
    public void It_rests_in_the_hole_well_above_the_ground()
    {
        BuiltFlight flight = Heavy;
        for (int i = 0; i < 100; i++) flight.Step();
        Assert.Equal(0, flight.FootAltitude, 3);
        Assert.Equal(LaunchPad.Raised.Site.Height, Earth.Altitude(flight.PointAt(0)), 3);
        Assert.Equal(0, Exhaust.Of(flight, 0, Placement.Of(flight)).Height, 3);
    }

    [Fact]
    public void It_goes_straight_up_out_of_the_hole()
    {
        BuiltFlight flight = Heavy;
        flight.NextStage();
        while (flight.FootAltitude < 20 && flight.State.Time < 20) flight.Step();
        Assert.Equal(FlightPhase.Flying, flight.State.Phase);
        Assert.True(flight.FootAltitude >= 20);
    }

    [Fact]
    public void Falling_back_ends_on_the_pad_and_not_on_the_ground_below()
    {
        BuiltFlight flight = Heavy;
        flight.NextStage();
        while (flight.FootAltitude < 6) flight.Step();
        flight.State.EngineOn = false;
        while (flight.State.Phase == FlightPhase.Flying && flight.State.Time < 60) flight.Step();
        Assert.Equal(FlightPhase.Crashed, flight.State.Phase);
        Assert.InRange(Earth.Altitude(flight.PointAt(0)), LaunchPad.Raised.Site.Height - 1, LaunchPad.Raised.Site.Height + 4);
    }

    [Theory]
    [InlineData(0, 12.6)]
    [InlineData(10, 15.4)]
    [InlineData(17.55, 7.7)]
    [InlineData(23.2, 0)]
    [InlineData(260, 0)]
    public void The_ground_rises_only_on_the_raised_pad(double north, double high)
    {
        GroundSite site = GroundSite.HeavyPad;
        foreach (double time in new[] { 0.0, 5000 })
        {
            Vec3d spot = Earth.PointAbove(new GroundSite(site.Latitude + north / Earth.Radius, site.Longitude), 300, time);
            Assert.Equal(high, LaunchPad.GroundUnder(Earth, spot, time), 1);
            Assert.Equal(0, LaunchPad.GroundUnder(Earth, -spot, time));
        }
    }

    [Fact]
    public void The_fire_comes_out_of_both_ends_of_the_tunnel_and_there_is_always_room_for_more_smoke()
    {
        BuiltFlight flight = Heavy;
        var smoke = new Smoke(Earth, 1);
        LaunchPad pad = LaunchPad.Raised;
        Vec3d middle = pad.Middle(Earth, 0), east = CelestialBody.East(middle);
        flight.NextStage();
        int most = 0;
        while (flight.State.Time < 25)
        {
            flight.Step();
            Exhaust exhaust = Exhaust.Of(flight, 0, Placement.Of(flight));
            smoke.Advance(Flight.StepLength);
            smoke.Burn(0, exhaust, flight.State.Time, Flight.StepLength, Deluge.OverHole(exhaust, pad, pad.Middle(Earth, flight.State.Time)) ? pad : null, true);
            smoke.Splash(pad, Flight.StepLength);
            most = Math.Max(most, smoke.Count);
            if (Math.Abs(flight.State.Time - 1.5) > Flight.StepLength / 2) continue;
            var steam = smoke.Puffs.Take(smoke.Count).Where(puff => puff.Steam).Select(puff => Vec3d.Dot(puff.At - middle, east)).ToList();
            Assert.All(steam, along => Assert.True(Math.Abs(along) > 20));
            Assert.InRange(steam.Count(along => along > 0), steam.Count * 0.3, steam.Count * 0.7);
        }
        Assert.InRange(most, 200, Smoke.Most - 71);
    }
}
