using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

public class DrawingTests
{
    [Fact]
    public void UnevenFramesFlyTheSameFlight()
    {
        FlightClock slow = Launch(), fast = Launch();
        for (int i = 0; i < 40; i++) slow.Advance(0.25);
        for (int i = 0; i < 1280; i++) fast.Advance(0.0078125);
        // 10 s is exactly a step boundary, where rounding decides who has taken the step. Finish between steps.
        slow.Advance(0.01);
        fast.Advance(0.01);
        Assert.Equal(slow.Flight.State.Time, fast.Flight.State.Time);
        Assert.Equal(slow.Flight.State.Position, fast.Flight.State.Position);
        Assert.Equal(slow.Flight.State.Attitude, fast.Flight.State.Attitude);
    }

    [Fact]
    public void MotionIsSmoothBetweenSteps()
    {
        // Straight up at 100 m/s, drawn 8 times a step. Every frame should move the same distance.
        Flight flight = Hovering("OR-1", Bare, 100_000);
        flight.State.Velocity += new Vec3d(100, 0, 0);
        var clock = new FlightClock(flight);
        clock.Advance(0.02);
        const double frame = 0.0025;
        double last = clock.Now.Base.X;
        for (int i = 0; i < 200; i++)
        {
            clock.Advance(frame);
            double moved = clock.Now.Base.X - last;
            last = clock.Now.Base.X;
            Near(100 * frame, moved, 0.015);
        }
    }

    [Fact]
    public void ThePoseStaysPutWhenAStageLeaves()
    {
        Flight flight = Hovering("OR-1", Bare, 100_000);
        Vec3d before = Placement.Of(flight).Base;
        double center = flight.Mass.Center;
        flight.Separate();
        Assert.True(Math.Abs(flight.Mass.Center - center) > 1);
        Near(before, Placement.Of(flight).Base, 1e-6);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void BlendingTurnsTheShortWay(int sign)
    {
        Quatd a = Quatd.FromAxisAngle(Vec3d.UnitX, 0.2), b = Quatd.FromAxisAngle(Vec3d.UnitX, 0.6);
        b = new Quatd(sign * b.W, sign * b.X, sign * b.Y, sign * b.Z);
        Vec3d expected = Quatd.FromAxisAngle(Vec3d.UnitX, 0.4).Rotate(Vec3d.UnitY);
        Near(expected, Quatd.Blend(a, b, 0.5).Rotate(Vec3d.UnitY), 1e-12);
    }

    [Theory]
    [InlineData(35.25, -75.53)]
    [InlineData(-45, 170)]
    public void UprightHasYUpAndXEast(double latitude, double longitude)
    {
        Vec3d point = CelestialBody.Earth.PointAbove(GroundSite.FromDegrees(latitude, longitude), 0, 0);
        Quatd upright = CelestialBody.Upright(point);
        Near(CelestialBody.Up(point), upright.Rotate(Vec3d.UnitY), 1e-12);
        Near(CelestialBody.East(point), upright.Rotate(Vec3d.UnitX), 1e-12);
    }

    private static FlightClock Launch()
    {
        var flight = new Flight(Stock.Build("OR-1"), CelestialBody.Earth, GroundSite.Homebase);
        return new FlightClock(flight, new OrbitPilot(100_000, 0.2));
    }
}
