using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The hopper flown by hand, by someone holding keys down.</summary>
public class HandPilotTests
{
    private readonly Flight _flight = new(Stock.Build("HP-1"), CelestialBody.Earth, GroundSite.Homebase);
    private readonly HandPilot _pilot = new();

    private void Hold(double seconds, double climb = 0, double right = 0, double forward = 0)
    {
        (_pilot.Climb, _pilot.Right, _pilot.Forward) = (climb, right, forward);
        for (int i = 0; i < seconds / Flight.StepLength; i++) _flight.Step(_pilot);
    }

    private double Up => Vec3d.Dot(_flight.SurfaceVelocity, CelestialBody.Up(_flight.State.Position));
    private double East => Vec3d.Dot(_flight.SurfaceVelocity, CelestialBody.East(_flight.State.Position));
    private double North => Vec3d.Dot(_flight.SurfaceVelocity, CelestialBody.North(_flight.State.Position));
    private double Lean => Vec3d.Angle(_flight.Nose, CelestialBody.Up(_flight.State.Position)) / Deg;

    private void DownUntilLanded(double right = 0)
    {
        for (int i = 0; i < 120 && _flight.State.Phase == FlightPhase.Flying; i++) Hold(1, climb: -1, right: right);
        Assert.True(_flight.State.Phase == FlightPhase.Grounded, _flight.Events[^1].Kind + " " + _flight.Events[^1].Detail);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void HandsOffItStaysOnThePad(bool assist)
    {
        _pilot.HoverAssist = assist;
        Hold(5);
        Hold(5, climb: -1, right: 1);
        Assert.Empty(_flight.Events);
    }

    [Fact]
    public void LettingGoStopsAndHovers()
    {
        Hold(8, climb: 1, right: 1);
        Assert.True(Up > 10 && East > 10, $"{Up} up, {East} east");
        Hold(12);
        double height = _flight.FootAltitude;
        Hold(20);
        Near(height, _flight.FootAltitude, 0.5);
        Near(0, _flight.SurfaceVelocity.Length, 0.1);
        Near(0, Lean, 0.5);
    }

    [Theory]
    [InlineData(0, 1, 0, 1, 0)]     // looking north: forward is north
    [InlineData(0, 0, 1, 0, 1)]     // and right is east
    [InlineData(90, 1, 0, 0, -1)]   // looking west: forward is west
    [InlineData(90, 0, 1, 1, 0)]    // and right is north
    public void SticksFollowTheCamera(double yaw, double forward, double right, double north, double east)
    {
        _pilot.Yaw = yaw * Deg;
        Hold(6, climb: 1);
        Hold(20, forward: forward, right: right);
        // It asks for 15 m/s, and the air on its side holds it a little under.
        Assert.InRange(North * north + East * east, 13, 15);
        Near(0, North * east - East * north, 0.1);
    }

    [Theory]
    [InlineData(5)]    // nearly full
    [InlineData(110)]  // too light to sink with the engine on
    [InlineData(230)]  // little left
    public void HoldingDownLandsSoftlyHoweverMuchIsLeft(double hover)
    {
        Hold(10, climb: 1);
        Hold(hover);
        Assert.True(Math.Abs(Up) < 2, $"{Up} m/s up while hovering");
        DownUntilLanded();
        FlightEvent landed = _flight.Events.Last(e => e.Kind == FlightEventKind.Landed);
        double down = double.Parse(landed.Detail.Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(down < 4, landed.Detail);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(120)]
    public void LandingWithTheStickHeldOverIsStillSafe(double hover)
    {
        Hold(10, climb: 1);
        Hold(hover);
        DownUntilLanded(right: 1);
    }

    [Fact]
    public void ItCanFlyAgainAfterLanding()
    {
        Hold(5, climb: 1);
        DownUntilLanded();
        Hold(2);
        Assert.False(_flight.State.EngineOn);
        Hold(5, climb: 1);
        Assert.True(_flight.FootAltitude > 20);
        Assert.Equal(2, _flight.Events.Count(e => e.Kind == FlightEventKind.Liftoff));
    }

    [Fact]
    public void WithoutAssistTheThrottleStaysWhereItsLeft()
    {
        _pilot.HoverAssist = false;
        Hold(1, climb: 1);
        double set = _flight.State.Throttle;
        Assert.InRange(set, 0.7, 0.9);
        Hold(3, right: 1);
        Near(set, _flight.State.Throttle, 1e-12);
        Near(20, Lean, 1);
        Assert.True(East > 1);
        Hold(3);
        Near(0, Lean, 1);
        // All the way down is off.
        Hold(2, climb: -1);
        Assert.False(_flight.State.EngineOn);
    }

    [Fact]
    public void SwitchingTheAssistOffDoesNotJolt()
    {
        Hold(6, climb: 1);
        Hold(10);
        double before = _flight.Read().Thrust;
        _pilot.HoverAssist = false;
        Hold(Flight.StepLength);
        Near(before, _flight.Read().Thrust, 200);
    }

    [Fact]
    public void WithoutAssistCuttingTheEngineUpHighIsACrash()
    {
        Hold(10, climb: 1);
        _pilot.HoverAssist = false;
        Hold(2, climb: -1);
        Hold(30);
        Assert.Equal(FlightPhase.Crashed, _flight.State.Phase);
    }
}
