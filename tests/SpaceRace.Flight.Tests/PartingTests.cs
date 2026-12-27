using SpaceRace.Flight;
using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>Ordinary staging: engines off, a push apart, and a wait before the upper engine lights. The same from the VAB and for the stock rockets.</summary>
public class PartingTests
{
    private static int Steps(double seconds) => (int)Math.Round(seconds / Flight.StepLength);

    /// <summary>In space with the first stage burning.</summary>
    private static BuiltFlight Climbing(params string[] parts)
    {
        Craft craft = parts.Length == 0 ? CraftFile.FromDesign(Stock.Design("OR-1"), Stock, 3) : BuiltAssistTests.Stack(parts);
        var f = new BuiltFlight(new BuiltRocket(craft), Bare, GroundSite.Homebase);
        f.State.Phase = FlightPhase.Flying;
        f.State.Position *= (Bare.Radius + 200_000) / f.State.Position.Length;
        f.State.TurnRate = Vec3d.Zero;
        f.NextStage();
        for (int i = 0; i < 50; i++) f.Step();
        return f;
    }

    /// <summary>A stock rocket in space with its first stage burning.</summary>
    private static Flight Stocked(string design)
    {
        Flight f = Hovering(design, Bare, 200_000);
        f.Ignite();
        return f;
    }

    [Fact]
    public void TheUpperEngineLightsOnceTheBoosterIsClear()
    {
        BuiltFlight f = Climbing();
        f.NextStage();
        double parted = f.State.Time;
        BuiltFlight booster = f.Pieces.Single();
        Assert.False(f.Burning || booster.Burning);
        Near(Flight.StagingSpeed, Vec3d.Dot(f.State.Velocity - booster.State.Velocity, f.Nose), 1e-6);
        Vec3d apart = f.State.Position - booster.State.Position;
        while (!f.Burning)
        {
            f.Step();
            booster.Step();
        }
        Near(Flight.LightsAfter, f.State.Time - parted, 0.03);
        Near(Flight.StagingSpeed * Flight.LightsAfter, (f.State.Position - booster.State.Position).Length - apart.Length, 0.3);
        Near(1, f.State.Throttle, 0);
        Assert.Equal(1, f.EnginesLit);
        Assert.False(booster.Burning);
        Assert.Equal(new[] { FlightEventKind.EngineCutoff, FlightEventKind.StageSeparation, FlightEventKind.Ignition }, f.Events.Select(e => e.Kind).TakeLast(3));
    }

    [Fact]
    public void NothingThePlayerDoesLightsItSooner()
    {
        BuiltFlight f = Climbing();
        f.NextStage();
        int next = f.State.NextStage;
        for (int i = 0; i < Steps(Flight.LightsAfter) - 2; i++)
        {
            f.Ignite();
            f.NextStage();
            f.Step();
            Assert.False(f.Burning);
            Assert.Equal(next, f.State.NextStage);
        }
    }

    [Fact]
    public void ASolidUpperStageWaitsToo()
    {
        BuiltFlight f = Climbing("engine_sl_16", "tank_medium_16", "decoupler_16", "solid_short_16", "guidance_16");
        f.NextStage();
        for (int i = 0; i < Steps(Flight.LightsAfter) - 2; i++) f.Step();
        Assert.False(f.Burning);
        for (int i = 0; i < 5; i++) f.Step();
        Assert.True(f.Burning);
    }

    [Fact]
    public void ItCarriesOnFromASavedMomentInTheMiddle()
    {
        BuiltFlight f = Climbing();
        f.NextStage();
        for (int i = 0; i < 70; i++) f.Step();
        var again = new BuiltFlight(f.Built, f.Body, f.State);
        for (int i = 0; i < 200; i++)
        {
            f.Step();
            again.Step();
        }
        Assert.True(again.Burning);
        Assert.Equal(f.State.Position, again.State.Position);
    }

    [Fact]
    public void AStockRocketPartsTheSameWay()
    {
        Flight f = Stocked("OR-1");
        for (int i = 0; i < 50; i++) f.Step();
        Flight booster = f.Separate()!;
        double parted = f.State.Time;
        Near(Flight.StagingSpeed, Vec3d.Dot(f.State.Velocity - booster.State.Velocity, f.Nose), 1e-6);
        Assert.Null(f.Separate());
        while (!f.Burning)
        {
            f.Ignite();
            f.Step();
            booster.Step();
        }
        Near(Flight.LightsAfter, f.State.Time - parted, 0.03);
        Assert.False(booster.Burning || booster.Parting);
        // The satellite is only let go. It has no engine to wait for.
        Flight upper = f.Separate()!;
        Assert.False(f.Parting);
        Near(f.State.Velocity, upper.State.Velocity, 1e-6);
    }

    [Fact]
    public void AStockNoseOpensBeforeTheStageGoes()
    {
        Flight f = Stocked("OR-2");
        for (int i = 0; i < 50; i++) f.Step();
        double pressed = f.State.Time;
        Assert.Null(f.Separate());
        Assert.True(f.Parting);
        Assert.False(f.Burning);
        for (int i = 0; i < Steps(JawsSpec.Opens) - 2; i++) f.Step();
        Assert.Null(f.Dropped);
        while (f.Dropped == null) f.Step();
        Flight booster = f.Dropped;
        booster.Step();
        Near(1, JawsSpec.Openness(booster.State.Time - booster.State.JawsOpenedAt), 0.03);
        for (; !f.Burning; f.Step(), booster.Step()) if (booster.State.Time > pressed + 2) Near(6, Vec3d.Dot(f.State.Velocity - booster.State.Velocity, booster.Nose), 0.02);
        Near(JawsSpec.Opens + Stock.Part("jaws_46").Shell!.Jaws!.ClearAfter, f.State.Time - pressed, 0.04);
        Assert.False(booster.Parting);
    }

    [Theory]
    [InlineData("OR-1", false)]
    [InlineData("OR-2", false)]
    [InlineData("OR-1", true)]
    [InlineData("OR-2", true)]
    public void AMissionHandsTheBoosterOverOnceItsGone(string design, bool swaps)
    {
        var m = new Mission(Stock.Build(design), CelestialBody.Earth, GroundSite.Homebase, GroundSite.LandingPad) { Autopilot = true };
        while (m.Upper.State.EngineOn || m.Upper.State.Phase == FlightPhase.Grounded || m.Upper.Read().DynamicPressure > Ascent.ThinAir) { if (m.Upper.State.Phase == FlightPhase.Grounded) m.Upper.Ignite(); m.Step(); }
        m.Autopilot = false;
        Assert.True(m.Separate());
        while (m.Booster == null) m.Step();
        if (swaps) Assert.True(m.SwitchTo(MissionHalf.Booster));
        m.Step();
        Assert.False(m.Upper.Burning);
        for (int i = 0; i < Steps(4); i++) m.Step();
        Assert.True(m.Upper.Burning);
        Assert.Equal(1, m.Upper.State.Stage);
    }

    [Theory]
    [InlineData(20_000, false)]
    [InlineData(5_000, false)]
    [InlineData(400, true)]
    public void ItOnlyWaitsWhereTheAirCannotTurnItOver(double pressure, bool waits)
    {
        var launch = new BuiltLaunch(new BuiltRocket(CraftFile.FromDesign(Stock.Design("OR-1"), Stock, 3)), CelestialBody.Earth, GroundSite.Homebase, GroundSite.LandingPad);
        BuiltFlight f = launch.Rocket;
        f.NextStage();
        while (f.State.Time < 30 || f.Read().DynamicPressure > pressure) launch.Step();
        double parted = f.State.Time;
        f.NextStage();
        while (!f.Burning) launch.Step();
        Near(waits ? Flight.LightsAfter : 0, f.State.Time - parted, 0.03);
        for (int i = 0; i < Steps(10); i++)
        {
            launch.Step();
            Assert.True(Vec3d.Angle(f.Nose, f.SurfaceVelocity) < 5 * Deg, $"{Vec3d.Angle(f.Nose, f.SurfaceVelocity) / Deg:F0} degrees over");
        }
    }
}
