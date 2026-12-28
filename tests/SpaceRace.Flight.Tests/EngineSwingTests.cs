using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>What shows of the engines swinging.</summary>
public class EngineSwingTests
{
    private const double Most = 6 * Deg, Frame = 1 / 60.0;

    [Fact]
    public void ABellGoesStraightThereAndStopsWithoutGoingPast()
    {
        var swing = new EngineSwing();
        var goal = new Vec3d(Math.Sin(Most), 0, 0);
        double before = 0, time = 0;
        while (swing.Angle.X < Most)
        {
            swing.Follow(goal, Frame);
            Assert.InRange(swing.Angle.X, before, Most + 1e-9);
            Assert.InRange(swing.Speed.Length, 0, EngineSwing.Fastest + 1e-9);
            before = swing.Angle.X;
            Assert.True((time += Frame) < 0.5, "It takes too long.");
        }
        Assert.True(time > 0.25);
        swing.Follow(goal, 1);
        Assert.Equal(0, swing.Speed.Length);
        Assert.Equal(Math.Sin(Most), swing.Push.X, 9);
    }

    [Theory]
    [InlineData(1 / 30.0)]
    [InlineData(1 / 120.0)]
    public void FramesDontChangeHowItMoves(double frame)
    {
        EngineSwing one = new(), other = new();
        var goal = new Vec3d(0.06, 0, -0.08);
        for (double t = 0; t < 0.2 - 1e-9; t += Frame) one.Follow(goal, Frame);
        for (double t = 0; t < 0.2 - 1e-9; t += frame) other.Follow(goal, frame);
        Assert.InRange((one.Angle - other.Angle).Length, 0, 0.3 * Deg);
    }

    [Fact]
    public void TheCheckReachesEverySideAndIsOverBeforeTheWater()
    {
        var swing = new EngineSwing();
        double right = 0, left = 0, front = 0, back = 0;
        for (double toGo = new Countdown().Length; toGo > Countdown.Final; toGo -= Frame)
        {
            swing.Follow(SteeringCheck.At(toGo) * Math.Sin(Most), Frame);
            (right, left) = (Math.Max(right, swing.Angle.X), Math.Min(left, swing.Angle.X));
            (front, back) = (Math.Max(front, swing.Angle.Z), Math.Min(back, swing.Angle.Z));
        }
        foreach (double side in new[] { right, -left, front, -back }) Assert.InRange(side, Most * 0.98, Most * 1.001);
        Assert.InRange(swing.Angle.Length, 0, 0.01 * Deg);
    }

    [Fact]
    public void TheBellsShowWhatTurnsTheRocket()
    {
        var launch = new BuiltLaunch(new BuiltRocket(CraftFile.FromDesign(Stock.Design(RocketPlan.Heavy), Stock, 3)), CelestialBody.Earth, GroundSite.LandingPad);
        BuiltFlight rocket = launch.Rocket;
        int engines = Enumerable.Range(0, rocket.Built.Parts.Count).First(part => rocket.Built.Parts[part].Spec.Id == "cluster_sl_96");
        rocket.NextStage();
        while (launch.Time < 25) launch.Step();
        Assert.InRange(rocket.SwingOf(engines).Length, 0, 0.5 * Deg);
        launch.Hands.Right = 1;
        Vec3d turning = rocket.State.TurnRate;
        launch.Step();
        launch.Step();
        Vec3d swing = rocket.SwingOf(engines), turned = rocket.State.TurnRate - turning;
        Assert.InRange(swing.Length, 1 * Deg, Math.Sin(Most) + 1e-9);
        // The engines are below the middle, so a push to one side leans the nose to the other.
        Assert.True(Vec3d.Dot(Vec3d.Cross(-Vec3d.UnitY, swing), turned) > 0);
        // Smoke starts where the tilted exhaust ends.
        Vec3d down = rocket.State.Attitude.InverseRotate(Exhaust.Of(rocket, Placement.Of(rocket)).Down);
        Assert.InRange((down.Without(Vec3d.UnitY) + swing).Length, 0, 1e-9);
        rocket.CutOff();
        Assert.Equal(0, rocket.SwingOf(engines).Length);
    }

    [Fact]
    public void AStockRocketShowsItToo()
    {
        Flight flight = Hovering("OR-1", Bare, 300);
        flight.Ignite();
        flight.State.NoseTarget = flight.State.Attitude.Rotate(new Vec3d(0.2, 1, 0));
        flight.Step();
        Assert.InRange(flight.SwingOf(0).Length, 1 * Deg, Math.Sin(Most) + 1e-9);
    }
}
