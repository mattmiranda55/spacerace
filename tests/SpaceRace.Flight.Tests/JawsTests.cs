using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The medium launcher, whose nose opens for the upper stage and stays on the booster.</summary>
public class JawsTests
{
    private const string Medium = "OR-2";
    private static readonly Flight Start = Practice.BoosterReturn(Stock, Medium);

    [Fact]
    public void TheNoseStaysOnTheBooster()
    {
        Flight whole = Hovering(Medium, Bare, 90_000);
        Assert.False(whole.State.Fairing);
        double before = whole.Mass.Mass;
        Assert.Null(whole.Separate());
        while (whole.Dropped == null) whole.Step();
        Flight booster = whole.Dropped;
        Near(before, whole.Mass.Mass + booster.Mass.Mass, 1e-6);
        double nose = Stock.Part("jaws_46").Shell!.Mass, parts = booster.Rocket.Parts.Sum(part => part.Count * part.Spec.Mass);
        Near(parts + nose + booster.State.Propellant[0], booster.Mass.Mass, 1e-6);
        Assert.True(booster.JawsOpen);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0.8, 1)]
    [InlineData(5, 1)]
    [InlineData(JawsSpec.ShutAfter, 0)]
    [InlineData(double.NegativeInfinity, 0)]
    public void TheJawsOpenAndShutAgain(double since, double open) => Near(open, JawsSpec.Openness(since), 1e-9);

    [Fact]
    public void TheBoosterWaitsForTheUpperStageToLeave()
    {
        Flight f = new(Start.Rocket, Start.Body, Start.State);
        Vec3d nose = f.Nose;
        var pilot = new BoosterPilot(GroundSite.LandingPad);
        while (f.JawsOpen)
        {
            f.Step(pilot);
            Assert.True(Vec3d.Angle(nose, f.Nose) < 2 * Deg, $"turned {Vec3d.Angle(nose, f.Nose) / Deg:F1} degrees");
        }
        Near(JawsSpec.ShutAfter, f.State.Time - Start.State.JawsOpenedAt, 0.03);
    }

    [Fact]
    public void AWideNosePushesBackHarderFalling()
    {
        AeroShape shape = Start.Shape;
        Near(Math.PI * 5.9 * 5.9 / 4, shape.Area, 1e-9);
        // The same small lean both ways. Going up, the air mostly turns it at the nose, and falling it holds the nose up.
        const double lean = 0.05, middle = 20;
        double Turn(double along) => shape.Push(new Vec3d(Math.Sin(lean), along * Math.Cos(lean), 0) * 200, Vec3d.Zero, 1, 340, middle).torque.Z;
        Assert.True(Turn(-1) > 0, $"{Turn(-1)}");
        Assert.True(Turn(1) > 0, $"{Turn(1)}");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void TheAutopilotLandsItFromMessyStarts(int seed)
    {
        var random = new Random(seed);
        double Up(double most) => (random.NextDouble() * 2 - 1) * most;
        FlightState s = Start.State.Copy();
        s.Velocity += new Vec3d(Up(30), Up(30), Up(30));
        s.TurnRate = new Vec3d(Up(0.1), Up(0.05), Up(0.1));
        s.Propellant[0] *= 0.9 + 0.2 * random.NextDouble();
        Flight f = new(Start.Rocket, Start.Body, s);
        var pilot = new BoosterPilot(GroundSite.LandingPad);
        while (f.State.Phase == FlightPhase.Flying) f.Step(pilot);
        BoosterTests.Landed(f);
        Assert.True(BoosterTests.FromPad(f) < 7, $"{BoosterTests.FromPad(f)} m from the pad");
        Assert.True(f.Touch.tilt < 5 * Deg && f.Touch.drift < 1.5, f.Events[^1].Detail);
        Assert.True(f.State.Propellant[0] > 500, $"{f.State.Propellant[0]:F0} kg left");
    }

    [Fact]
    public void FromTheVabItPartsAndKeepsItsNoseToo()
    {
        var f = new BuiltFlight(new BuiltRocket(CraftFile.FromDesign(Stock.Design(Medium), Stock, 3)), CelestialBody.Earth, GroundSite.Homebase);
        Near(Stock.Build(Medium).Mass(0, false, Stock.Build(Medium).FullTanks()).Mass, f.Mass.Mass, 1e-6);
        // Engines, then the split with the upper engine, then the satellites.
        Assert.Equal(3, f.Built.StageCount);
        f.NextStage();
        for (int i = 0; i < 500; i++) f.Step();
        f.NextStage();
        while (f.Parting) f.Step();
        BuiltFlight booster = f.Pieces.Single();
        Assert.True(booster.JawsOpen);
        Assert.Contains(true, booster.State.Shells);
        Near(Start.Mass.Mass - Start.State.Propellant[0], booster.Mass.Mass - booster.State.Propellant[0], 1e-6);
        Assert.True(f.Burning);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void APlayerCanLandTheWideBoosterOnThePad(double letGoLate)
    {
        var f = new Flight(Start.Rocket, Start.Body, Start.State.Copy());
        var pilot = new BoosterHandPilot(GroundSite.LandingPad);
        var player = new PretendPlayer { LetGoLate = letGoLate };
        while (f.State.Phase == FlightPhase.Flying)
        {
            player.Press(f, pilot);
            f.Step(pilot);
        }
        BoosterTests.Landed(f);
        BoosterHandTests.Gentle(f);
        Assert.True(BoosterTests.FromPad(f) < 7, $"{BoosterTests.FromPad(f)} m from the pad");
    }
}
