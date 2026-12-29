using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

public class ReentryTests
{
    [Fact]
    public void Heats_like_the_real_thing_on_an_earth_of_the_real_size()
    {
        var real = new CelestialBody("Real", 6_371_000, Constants.StandardGravity, 86_164, CelestialBody.Earth.Air);
        // 1.74e-4 * sqrt(1e-4 / 1) * 7000^3
        Near(596_820, Reentry.Of(real, 1e-4, 7_000, 2).Heat, 1);
        // Ours is a tenth as big, so its orbits are slower by the square root of ten.
        Near(596_820, Reentry.Of(CelestialBody.Earth, 1e-4, 7_000 / Math.Sqrt(10), 2).Heat, 100);
    }

    [Fact]
    public void A_blunter_front_heats_up_less()
    {
        double sharp = Reentry.Of(CelestialBody.Earth, 1e-4, 2_200, 1.6).Heat, blunt = Reentry.Of(CelestialBody.Earth, 1e-4, 2_200, 6.4).Heat;
        Near(2, sharp / blunt, 1e-9);
    }

    [Fact]
    public void Nothing_glows_without_air() => Assert.Equal(0, Reentry.Of(CelestialBody.Earth, 0, 2_300, 4.6).Glow);

    /// <summary>Goes to orbit, lets its booster fall, slows down a little and falls back.</summary>
    [Theory]
    [InlineData("OR-1", 1.6)]
    [InlineData("OR-2", 4.6)]
    [InlineData("OR-3", 9.6)]
    [InlineData("OR-4", 4.6)]
    public void Only_coming_back_from_orbit_glows(string design, double width)
    {
        var flight = new BuiltFlight(new BuiltRocket(CraftFile.FromDesign(Stock.Design(design), Stock, 3)), CelestialBody.Earth, GroundSite.Homebase);
        var pilot = new OrbitPilot(100_000, 0);
        double full = flight.State.Propellant[0], up = 0, booster = 0, heat = 0, down = 0, last = 1;
        bool staged = false;
        flight.NextStage();
        while (pilot.Now != OrbitPilot.Step.Done && flight.State.Time < 900)
        {
            flight.Step(pilot);
            if (!staged && flight.State.Propellant[0] < full * 0.2)
            {
                staged = true;
                flight.NextStage();
            }
            up = Math.Max(up, Reentry.Of(flight, width).Glow);
        }
        Assert.Equal(OrbitPilot.Step.Done, pilot.Now);
        BuiltFlight dropped = flight.Pieces[0];
        while (dropped.State.Phase == FlightPhase.Flying)
        {
            dropped.Step();
            booster = Math.Max(booster, Reentry.Of(dropped, width).Glow);
        }
        flight.CutOff();
        flight.State.Velocity *= 1 - 110 / flight.State.Velocity.Length;
        while (flight.State.Phase == FlightPhase.Flying && flight.State.Time < 4_000)
        {
            flight.Step();
            // Without a shield to the wind it would burn up on the way.
            flight.State.BurntThrough = 0;
            Reentry now = Reentry.Of(flight, width);
            heat = Math.Max(heat, now.Heat);
            down = Math.Max(down, now.Glow);
            last = now.Glow;
        }
        Assert.InRange(up, 0, 0.03);
        Assert.InRange(booster, 0, 0.03);
        Assert.InRange(heat, 500_000, 2_000_000);
        Assert.InRange(down, 0.5, 1);
        Assert.Equal(0, last);
    }
}
