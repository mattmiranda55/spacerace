using SpaceRace.Flight;
using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The medium launcher from the VAB: the nose opens, throws the upper stage out, and that lights once it's clear.</summary>
public class JawsStagingTests
{
    private static readonly JawsSpec Jaws = Stock.Part("jaws_46").Shell!.Jaws!;

    /// <summary>In space with the first stage burning.</summary>
    private static BuiltLaunch Climbing()
    {
        var launch = new BuiltLaunch(new BuiltRocket(CraftFile.FromDesign(Stock.Design("OR-2"), Stock, 3)), Bare, GroundSite.Homebase, GroundSite.LandingPad, assist: false);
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

    /// <summary>Meters the upper stage has come out of the booster.</summary>
    private static double Out(BuiltFlight rocket, BuiltFlight booster)
    {
        Vec3d Place(BuiltFlight f, Vec3d at) => f.State.Position + f.State.Attitude.Rotate(at - f.Mass.Balance);
        Vec3d joint = rocket.Built.Parts.Single(part => part.Spec.Id == "jaws_46").Split.At;
        return Vec3d.Dot(Place(rocket, joint) - Place(booster, joint), booster.Nose);
    }

    [Fact]
    public void TheNoseIsOpenBeforeTheStageGoes()
    {
        BuiltLaunch launch = Climbing();
        BuiltFlight f = launch.Rocket;
        f.NextStage();
        Assert.False(f.Burning);
        Assert.Empty(f.Pieces);
        Fly(launch, JawsSpec.Opens - 0.05);
        Assert.Empty(f.Pieces);
        Fly(launch, 0.1);
        BuiltFlight booster = f.Pieces.Single();
        Assert.True(JawsSpec.Openness(booster.State.Time - booster.State.JawsOpenedAt) > 0.99);
        Assert.False(f.Burning || booster.Burning);
    }

    [Fact]
    public void TheEngineLightsOnceTheBellIsOut()
    {
        BuiltLaunch launch = Climbing();
        BuiltFlight f = launch.Rocket;
        f.NextStage();
        for (int i = 0; i < 1000 && !f.Burning; i++) launch.Step();
        Assert.True(f.Burning);
        BuiltFlight booster = f.Pieces.Single();
        Assert.InRange(Out(f, booster), Jaws.Hinge - 0.1, Jaws.Hinge + 0.5);
        Assert.True(JawsSpec.Openness(booster.State.Time - booster.State.JawsOpenedAt) > 0.99);
        Near(JawsSpec.Opens + Jaws.ClearAfter, f.State.Time - f.StagesFiredAt[^1], 0.02);
        Assert.False(f.LeavingJaws);
        // Straight out, without turning either of them.
        Assert.True(Vec3d.Angle(f.Nose, booster.Nose) < 1 * Deg);
        Fly(launch, 0.1);
        Assert.False(booster.Burning);
    }

    [Fact]
    public void TheUpperStageIsLongGoneWhenTheNoseShuts()
    {
        BuiltLaunch launch = Climbing();
        BuiltFlight f = launch.Rocket;
        f.NextStage();
        Fly(launch, JawsSpec.ShutAfter - 2.5);
        Assert.True(Out(f, f.Pieces.Single()) > Stock.Part("jaws_46").Shell!.Length);
    }

    [Fact]
    public void ThrowingTheStageKeepsMomentum()
    {
        BuiltLaunch launch = Climbing(), alone = Climbing();
        BuiltFlight f = launch.Rocket, whole = alone.Rocket;
        f.NextStage();
        whole.CutOff();
        double time = JawsSpec.Opens + 1;
        Fly(launch, time);
        Fly(alone, time);
        BuiltFlight booster = f.Pieces.Single();
        Vec3d both = (f.State.Velocity * f.Mass.Mass + booster.State.Velocity * booster.Mass.Mass) / whole.Mass.Mass;
        Near(whole.State.Velocity, both, 1e-2);
        Near(6, Vec3d.Dot(f.State.Velocity - booster.State.Velocity, booster.Nose), 0.05);
    }

    [Fact]
    public void NothingThePlayerDoesLightsItInside()
    {
        BuiltLaunch launch = Climbing();
        BuiltFlight f = launch.Rocket;
        f.NextStage();
        int next = f.State.NextStage;
        for (int i = 0; i < Math.Round((JawsSpec.Opens + Jaws.ClearAfter - 0.1) / Flight.StepLength); i++)
        {
            f.Ignite();
            f.NextStage();
            launch.Step();
            Assert.False(f.Burning);
            Assert.Equal(next, f.State.NextStage);
        }
        Assert.Single(f.Pieces);
    }

    [Theory]
    [InlineData(0.4)]
    [InlineData(1.1)]
    [InlineData(2)]
    public void ItCarriesOnFromASavedMomentInTheMiddle(double at)
    {
        BuiltLaunch launch = Climbing();
        BuiltFlight f = launch.Rocket;
        f.NextStage();
        for (int i = 0; i < at / Flight.StepLength; i++) f.Step();
        var again = new BuiltFlight(f.Built, f.Body, f.State);
        for (int i = 0; i < 300; i++)
        {
            f.Step();
            again.Step();
        }
        Assert.True(again.Burning);
        Assert.Equal(f.State.Position, again.State.Position);
        Assert.Equal(f.State.TurnRate, again.State.TurnRate);
    }

    [Fact]
    public void ARingFurtherUpDoesNotMixItUp()
    {
        Craft craft = BuiltAssistTests.Stack("cluster_sl_46", "tank_long_46", "jaws_46", "engine_vac_46", "tank_short_46", "hot_ring_16", "engine_vac_16", "tank_short_16", "guidance_16");
        BuiltFlight f = new(new BuiltRocket(craft), Bare, GroundSite.Homebase);
        f.State.Phase = FlightPhase.Flying;
        f.State.Position *= (Bare.Radius + 200_000) / f.State.Position.Length;
        f.NextStage();
        f.NextStage();
        Assert.True(f.LeavingJaws);
        Assert.False(f.HotStaging);
        for (int i = 0; i < 1000 && !f.Burning; i++) f.Step();
        Assert.Single(f.Pieces);
        Assert.False(f.LeavingJaws);
        f.NextStage();
        Assert.True(f.HotStaging);
        Assert.False(f.LeavingJaws);
        for (int i = 0; i < BuiltFlight.HotFor / Flight.StepLength + 2; i++) f.Step();
        Assert.Equal(2, f.Pieces.Count);
        Assert.Equal(1, f.EnginesLit);
    }
}
