using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

public class WholeFlightTests
{
    private static Flight Launch(string design) => new(Stock.Build(design), CelestialBody.Earth, GroundSite.Homebase);

    private static GroundSite Mark => new(GroundSite.Homebase.Latitude,
        GroundSite.Homebase.Longitude + 35 / (637_100 * Math.Cos(GroundSite.Homebase.Latitude)));

    [Fact]
    public void HopperLandsOnTheMark()
    {
        Flight f = Launch("HP-1");
        var pilot = new HopPilot(150, Mark);
        double top = 0;
        while (f.State.Time < 200 && f.Events.All(e => e.Kind != FlightEventKind.Landed) && f.State.Phase != FlightPhase.Crashed)
        {
            f.Step(pilot);
            top = Math.Max(top, f.FootAltitude);
        }
        Assert.Contains(f.Events, e => e.Kind == FlightEventKind.Landed);
        Near(150, top, 3);
        Near(0, pilot.Miss(f), 1);
        // And it stays there, turning with the planet.
        for (int i = 0; i < 500; i++) f.Step(pilot);
        Near(0, f.FootAltitude, 1e-6);
        Near(0, f.SurfaceVelocity.Length, 1e-9);
    }

    [Fact]
    public void LauncherPutsItsSatelliteInOrbit()
    {
        Flight f = Launch("OR-1");
        var pilot = new OrbitPilot(100_000, 0.15);
        double lean = 0;
        while (f.State.Time < 1500 && pilot.Now != OrbitPilot.Step.Done && f.State.Phase != FlightPhase.Crashed)
        {
            f.Step(pilot);
            Readings now = f.Read();
            if (now.DynamicPressure > 100) lean = Math.Max(lean, now.AngleOfAttack);
        }
        Assert.Equal(OrbitPilot.Step.Done, pilot.Now);
        Assert.Equal(2, f.State.Stage);
        Near(100_000, f.Orbit.PeriapsisRadius - 637_100, 1500);
        Near(100_000, f.Orbit.ApoapsisRadius - 637_100, 1500);
        Assert.True(lean < 10 * Deg, $"leaned {lean / Deg:F1} degrees off the airflow");
        Assert.True(f.CanCoast(1e6));
    }

    [Fact]
    public void AnUnpilotedRocketSitsOnThePad()
    {
        Flight f = Launch("OR-1");
        for (int i = 0; i < 1000; i++) f.Step();
        Assert.Equal(FlightPhase.Grounded, f.State.Phase);
        Near(0, f.FootAltitude, 1e-6);
    }

    [Fact]
    public void FallingOntoThePadIsACrash()
    {
        Flight f = Hovering("HP-1", CelestialBody.Earth, 60);
        while (f.State.Phase == FlightPhase.Flying) f.Step();
        Assert.Equal(FlightPhase.Crashed, f.State.Phase);
    }

    [Fact]
    public void TheSameFlightTwiceIsIdentical()
    {
        Assert.Equal(Fingerprint(null), Fingerprint(null));
        // Saving partway and carrying on from the copy changes nothing either.
        Assert.Equal(Fingerprint(null), Fingerprint(1500));

        static (Vec3d, Vec3d, Quatd, double) Fingerprint(int? saveAt)
        {
            Flight f = Launch("OR-1");
            var pilot = new OrbitPilot(100_000, 0.15);
            for (int i = 0; i < 4000; i++)
            {
                if (i == saveAt) f = new Flight(f.Rocket, f.Body, f.State);
                f.Step(pilot);
            }
            return (f.State.Position, f.State.Velocity, f.State.Attitude, f.State.Propellant[0]);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CoastingIsRefusedInAirOrWithTheEngineOn(bool engine)
    {
        Flight f = Hovering("HP-1", CelestialBody.Earth, engine ? 200_000 : 50_000);
        if (engine) f.Ignite();
        Assert.False(f.CanCoast(1));
        Assert.Throws<InvalidOperationException>(() => f.Coast(1));
    }

    [Fact]
    public void CoastingStopsShortOfTheAir()
    {
        // Dropped from 100 km: 30 km down to the air takes about sqrt(2 * 30000 / 7.7) = 88 s.
        Flight f = Hovering("HP-1", CelestialBody.Earth, 100_000);
        f.State.Velocity = new Vec3d(0, 10, 0);
        Assert.True(f.CanCoast(80));
        Assert.False(f.CanCoast(100));
    }
}
