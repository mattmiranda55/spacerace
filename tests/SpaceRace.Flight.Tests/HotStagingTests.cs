using SpaceRace.Flight;
using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The engine above lights while the booster is still on, and pushes it away.</summary>
public class HotStagingTests
{
    private const int Ring = 2, Upper = 3;

    private static readonly string[] Small = { "cluster_sl_16", "tank_long_16", "hot_ring_16", "engine_vac_16", "tank_medium_16", "guidance_16", "nose_blunt_16" };

    /// <summary>In space with the first stage burning.</summary>
    private static BuiltLaunch Climbing(params string[] parts)
    {
        var launch = new BuiltLaunch(new BuiltRocket(BuiltAssistTests.Stack(parts)), Bare, GroundSite.Homebase, GroundSite.LandingPad, assist: false);
        FlightState s = launch.Rocket.State;
        s.Phase = FlightPhase.Flying;
        s.Position *= (Bare.Radius + 200_000) / s.Position.Length;
        s.TurnRate = Vec3d.Zero;
        launch.Rocket.NextStage();
        Fly(launch, 1);
        return launch;
    }

    private static void Fly(BuiltLaunch launch, double seconds)
    {
        for (int i = 0; i < Math.Round(seconds / Flight.StepLength); i++) launch.Step();
    }

    /// <summary>Meters between the ring and the bell that was in it.</summary>
    private static double Gap(BuiltFlight rocket, BuiltFlight booster)
    {
        Vec3d Place(BuiltFlight f, Vec3d at) => f.State.Position + f.State.Attitude.Rotate(at - f.Mass.Balance);
        Vec3d joint = rocket.Built.Parts[Ring].Split.At;
        return Vec3d.Dot(Place(rocket, joint) - Place(booster, joint), rocket.Nose);
    }

    [Fact]
    public void TheUpperEngineLightsASecondBeforeTheRingLetsGo()
    {
        BuiltLaunch launch = Climbing(Small);
        BuiltFlight f = launch.Rocket;
        f.NextStage();
        double fired = f.State.Time;
        Assert.True(f.Burns(0));
        Assert.True(f.BurnsInRing(Upper));
        Assert.Empty(f.Pieces);
        Fly(launch, BuiltFlight.HotFor - 0.1);
        Assert.Empty(f.Pieces);
        Fly(launch, 0.2);
        Assert.Single(f.Pieces);
        Near(BuiltFlight.HotFor, f.Events.Last(e => e.Kind == FlightEventKind.StageSeparation).Time - fired, 0.011);
        Assert.True(f.Burns(Upper));
        Assert.False(f.BurnsInRing(Upper));
        Assert.False(f.Pieces[0].Burning);
        Assert.False(f.HotStaging || f.Pieces[0].HotStaging);
    }

    [Fact]
    public void TheBoosterHoldsBackWhileTheRingIsHot()
    {
        BuiltFlight f = Climbing(Small).Rocket;
        Assert.Equal((9, 1.0), f.Running(0));
        f.NextStage();
        EngineSpec cluster = Stock.Part("cluster_sl_16").Engine!;
        Assert.Equal((cluster.LandingEngines, cluster.MinThrottle), f.Running(0));
        Assert.Equal((1, 1.0), f.Running(Upper));
        // All of the push is the booster's, because the exhaust in the ring pushes both ways.
        Near(cluster.FullThrust(0) * cluster.LandingEngines / cluster.Engines * cluster.MinThrottle, f.Read().Thrust, 1);
    }

    [Fact]
    public void TheRocketNeverStopsSpeedingUp()
    {
        BuiltLaunch launch = Climbing(Small);
        launch.Rocket.NextStage();
        for (int i = 0; i < 150; i++)
        {
            launch.Step();
            Assert.True(launch.Rocket.Read().Thrust > 0);
        }
    }

    [Fact]
    public void TheExhaustPushesTheBoosterAway()
    {
        BuiltLaunch launch = Climbing(Small), without = Climbing(Small);
        launch.Rocket.NextStage();
        without.Rocket.NextStage();
        Fly(launch, BuiltFlight.HotFor + 0.02);
        Fly(without, BuiltFlight.HotFor + 0.02);
        BuiltFlight rocket = launch.Rocket, booster = rocket.Pieces.Single(), left = without.Rocket.Pieces.Single();
        double last = Gap(rocket, booster);
        for (int i = 0; i < 100; i++)
        {
            launch.Step();
            without.Rocket.Step();
            left.Step();
            Assert.True(Gap(rocket, booster) > last);
            last = Gap(rocket, booster);
        }
        Assert.True(last > Stock.Part(Small[Ring]).Diameter);
        // It's slower than the same one with nothing blowing on it, and doesn't tumble.
        Assert.True(Vec3d.Dot(left.State.Velocity - booster.State.Velocity, rocket.Nose) > 0.5);
        Assert.True(Vec3d.Angle(booster.Nose, rocket.Nose) < 2 * Deg);
    }

    [Fact]
    public void TheExhaustStopsPushingOnceItIsFarAway()
    {
        BuiltLaunch launch = Climbing(Small);
        launch.Rocket.NextStage();
        Fly(launch, 12);
        BuiltFlight booster = launch.Rocket.Pieces.Single();
        Vec3d before = booster.State.Velocity;
        booster.FeelExhaust(launch.Rocket);
        Near(before, booster.State.Velocity, 1e-3);
    }

    [Fact]
    public void ASecondPressLetsGoAtOnceAndNothingMore()
    {
        BuiltLaunch launch = Climbing(Small);
        BuiltFlight f = launch.Rocket;
        f.NextStage();
        Fly(launch, 0.2);
        int next = f.State.NextStage;
        f.NextStage();
        Assert.Single(f.Pieces);
        Assert.Equal(next, f.State.NextStage);
        Fly(launch, 2);
        Assert.Single(f.Pieces);
    }

    [Fact]
    public void AnEngineThatIsAlreadyBurningInTheRingLeavesRightAway()
    {
        Craft craft = BuiltAssistTests.Stack(Small);
        var staging = new Staging(craft);
        craft.Arrange(staging.WithItemAlone(staging.Stages[1].Single(item => item.Spec.Engine != null), 1));
        BuiltLaunch launch = new(new BuiltRocket(craft), Bare, GroundSite.Homebase, GroundSite.LandingPad, assist: false);
        BuiltFlight f = launch.Rocket;
        f.State.Phase = FlightPhase.Flying;
        f.State.Position *= (Bare.Radius + 200_000) / f.State.Position.Length;
        f.NextStage();
        f.NextStage();
        Assert.True(f.BurnsInRing(Upper));
        Assert.False(f.HotStaging);
        Fly(launch, 3);
        Assert.Empty(f.Pieces);
        f.NextStage();
        Assert.Single(f.Pieces);
    }

    [Fact]
    public void WithoutPropellantAboveItPartsLikeAnyOther()
    {
        BuiltFlight f = Climbing("cluster_sl_16", "tank_long_16", "hot_ring_16", "engine_vac_16", "guidance_16").Rocket;
        f.NextStage();
        Assert.Single(f.Pieces);
        Assert.False(f.HotStaging);
        Assert.True(Vec3d.Dot(f.State.Velocity - f.Pieces[0].State.Velocity, f.Nose) > 0.9);
    }

    [Fact]
    public void ItCarriesOnFromASavedMomentInTheMiddle()
    {
        BuiltLaunch launch = Climbing(Small);
        BuiltFlight f = launch.Rocket;
        f.NextStage();
        for (int i = 0; i < 20; i++) f.Step();
        var again = new BuiltFlight(f.Built, f.Body, f.State);
        for (int i = 0; i < 100; i++)
        {
            f.Step();
            again.Step();
        }
        Assert.Single(again.Pieces);
        Assert.Equal(f.State.Position, again.State.Position);
        Assert.Equal(f.State.TurnRate, again.State.TurnRate);
    }
}
