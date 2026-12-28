using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

public class EffectsTests
{
    private static readonly CelestialBody Earth = CelestialBody.Earth;

    private static (Flight flight, Smoke smoke) Burning(double seconds)
    {
        var flight = new Flight(Stock.Build("OR-1"), Earth, GroundSite.Homebase);
        var smoke = new Smoke(Earth, 1);
        flight.Ignite();
        for (double t = 0; t < seconds; t += Flight.StepLength) Frame(flight, smoke);
        return (flight, smoke);
    }

    private static void Frame(Flight flight, Smoke smoke)
    {
        flight.Step();
        smoke.Advance(Flight.StepLength);
        smoke.Burn(0, Exhaust.Of(flight, Placement.Of(flight)), flight.State.Time, Flight.StepLength);
    }

    [Fact]
    public void SmokeHangsInTheAirAsThePlanetTurns()
    {
        // The ground goes 128 m/s here. Smoke only drifts with the wind once the exhaust's push is spent.
        var (flight, smoke) = Burning(3);
        for (int i = 0; i < 20; i++) smoke.Advance(0.1);
        Vec3d before = smoke.Puffs[smoke.Count - 1].At;
        smoke.Advance(0.5);
        Assert.InRange((smoke.Puffs[smoke.Count - 1].At - before).Length, 0.5, 3);
        double high = Earth.Altitude(before);
        Assert.InRange(high, 0, flight.Altitude + 20);
    }

    [Fact]
    public void NoPuffIsUnderground()
    {
        var (_, smoke) = Burning(4);
        Assert.Contains(smoke.Puffs.Take(smoke.Count), p => p.Dust);
        smoke.Advance(0.5);
        Assert.All(smoke.Puffs.Take(smoke.Count), p => Assert.True(Earth.Altitude(p.At) > 0));
    }

    [Fact]
    public void ALongBurnNeverRunsOutOfRoom()
    {
        var (flight, smoke) = Burning(0);
        int most = 0;
        for (int i = 0; i < 50 * 40; i++)
        {
            Frame(flight, smoke);
            most = Math.Max(most, smoke.Count);
        }
        Assert.InRange(most, 100, Smoke.Most - 71);
    }

    [Fact]
    public void TheTrenchCarriesTheExhaustAwayAsSteam()
    {
        var flight = new Flight(Stock.Build("OR-1"), Earth, GroundSite.Homebase);
        var smoke = new Smoke(Earth, 1);
        flight.Ignite();
        for (int i = 0; i < 20; i++)
        {
            flight.Step();
            Exhaust exhaust = Exhaust.Of(flight, Placement.Of(flight));
            Assert.True(Deluge.OverHole(exhaust, LaunchPad.Trench, Earth.PointAbove(GroundSite.Homebase, 0, flight.State.Time)));
            smoke.Burn(0, exhaust, flight.State.Time, Flight.StepLength, LaunchPad.Trench, true);
        }
        Vec3d pad = Earth.PointAbove(GroundSite.Homebase, 0, 0);
        double turn = 150 * Constants.Degree, open = 9;
        Vec3d way = CelestialBody.East(pad) * Math.Cos(turn) + CelestialBody.North(pad) * Math.Sin(turn);
        Assert.NotEqual(0, smoke.Count);
        Assert.All(smoke.Puffs.Take(smoke.Count), p =>
        {
            Assert.True(p.Steam);
            Assert.True(Vec3d.Dot(p.At - pad, way) > open);
        });
    }

    [Fact]
    public void TheDelugeStartsWithTheCountdownAndStopsAfterTheRocketIsGone()
    {
        var flight = new Flight(Stock.Build("OR-1"), Earth, GroundSite.Homebase);
        var deluge = new Deluge();
        var countdown = new Countdown();
        countdown.Start();
        while (!countdown.Advance(Flight.StepLength)) deluge.Advance(countdown.Running, Flight.StepLength);
        Assert.True(deluge.Landing);
        flight.Ignite();
        while (flight.State.Time < 40)
        {
            flight.Step();
            deluge.Advance(Deluge.Needs(Exhaust.Of(flight, Placement.Of(flight)), Earth.PointAbove(GroundSite.Homebase, 0, flight.State.Time)), Flight.StepLength);
            if (flight.State.Time < 3) Assert.True(deluge.Landing);
        }
        Assert.False(deluge.Falling);
    }

    [Fact]
    public void AStoppedCountdownStartsFromTheTopAgain()
    {
        var countdown = new Countdown();
        Assert.False(countdown.Advance(10));
        countdown.Start();
        Assert.False(countdown.Advance(1));
        Assert.Equal(countdown.Length - 1, countdown.Left);
        countdown.Stop();
        Assert.False(countdown.Advance(10));
        Assert.Equal(countdown.Length, countdown.Left);
        countdown.Start();
        Assert.True(countdown.Advance(countdown.Length));
        Assert.False(countdown.Advance(1));
    }

    [Fact]
    public void AnEngineFarFromThePadGetsNoWater()
    {
        Flight flight = Hovering("OR-1", Bare, 300);
        flight.Ignite();
        flight.Step();
        Assert.False(Deluge.Needs(Exhaust.Of(flight, Placement.Of(flight)), Earth.PointAbove(GroundSite.Homebase, 0, flight.State.Time)));
    }

    [Fact]
    public void ThereIsNoSmokeInSpace()
    {
        Flight flight = Hovering("OR-1", Bare, 100_000);
        flight.Ignite();
        var smoke = new Smoke(Earth, 1);
        for (int i = 0; i < 50; i++) Frame(flight, smoke);
        Assert.Equal(0, smoke.Count);
    }

    [Fact]
    public void SmokeClearsAndDiesAway()
    {
        var (_, smoke) = Burning(2);
        for (int i = 0; i < 100; i++) smoke.Advance(0.1);
        Assert.Equal(0, smoke.Count);
        smoke.Burst(Earth.PointAbove(GroundSite.Homebase, 1, 0), 0);
        Assert.Equal(70, smoke.Count);
        smoke.Clear();
        Assert.Equal(0, smoke.Count);
    }

    [Fact]
    public void ExhaustKnowsWhatIsLit()
    {
        var flight = new Flight(Stock.Build("OR-1"), Earth, GroundSite.Homebase);
        Assert.Equal(0, Exhaust.Of(flight, Placement.Of(flight)).Power);
        flight.Ignite();
        Exhaust all = Exhaust.Of(flight, Placement.Of(flight));
        flight.State.LandingEngines = true;
        Exhaust landing = Exhaust.Of(flight, Placement.Of(flight));
        Assert.Equal((9, 1), (all.Lit, landing.Lit));
        Near(1, all.Power, 1e-9);
        Near(Math.Pow(1 / 9.0, 1 / 3.0), landing.Power, 1e-9);
        Near(1, all.Air, 0.01);
        // It stands on its engine, with the legs folded.
        Near(0, all.Height, 0.01);
    }

    [Fact]
    public void ShakeStaysSmallAndStops()
    {
        var shake = new CameraShake();
        for (int i = 0; i < 20; i++) shake.Kick(1);
        double most = 0;
        for (int i = 0; i < 200; i++)
        {
            shake.Advance(1, 0.01);
            most = Math.Max(most, Turned(shake));
        }
        Assert.InRange(most, 0.3, CameraShake.Most * 2);
        for (int i = 0; i < 500; i++) shake.Advance(0, 0.01);
        Assert.True(Turned(shake) < 0.001);
    }

    private static double Turned(CameraShake shake) =>
        2 * Math.Acos(Math.Min(Math.Abs(shake.Turn.W), 1)) / Constants.Degree;
}
