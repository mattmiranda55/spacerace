using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>One physical effect at a time, against its formula.</summary>
public class FlightTests
{
    [Fact]
    public void SteppedCoastMatchesKeplerForAWholeLap()
    {
        Flight f = Hovering("HP-1", CelestialBody.Earth, 150_000);
        f.State.Velocity = new Vec3d(100, 2200, 700);
        FlightState start = f.State.Copy();
        int steps = (int)(f.Orbit.Period / Flight.StepLength);
        for (int i = 0; i < steps; i++) f.Step();
        var (r, v) = Kepler.Propagate(start.Position, start.Velocity, CelestialBody.Earth.Mu, steps * Flight.StepLength);
        Near(r, f.State.Position, 0.001);
        Near(v, f.State.Velocity, 1e-5);
    }

    [Fact]
    public void BurningEverythingGivesTheRocketEquation()
    {
        // Far enough out that gravity is negligible.
        Flight f = Hovering("HP-1", Bare, 1e12);
        double full = f.Mass.Mass;
        f.Ignite();
        while (f.State.EngineOn) f.Step();
        Assert.Contains(f.Events, e => e.Kind == FlightEventKind.OutOfPropellant);
        Near(311 * 9.80665 * Math.Log(full / (full - 1180)), f.State.Velocity.Length, 0.01);
    }

    [Fact]
    public void AFreeFallLandsEastOfThePlumbLine()
    {
        // d = w g t^3 cos(lat) / 3, on the equator, without air.
        var spinning = new CelestialBody("Spinning", 637_100, Constants.StandardGravity, 8 * 3600, new Atmosphere(0, 0, 5_600, 0));
        Flight f = Hovering("HP-1", spinning, 500);
        double t = 8;
        for (int i = 0; i < 400; i++) f.Step();
        GroundSite under = spinning.SiteUnder(f.State.Position, t);
        double expected = spinning.SpinRate * Constants.StandardGravity * t * t * t / 3;
        Near(expected, under.Longitude * 637_100, expected * 0.01);
        // Seen from the ground, gravity is a little weaker: it's high up, and the spin pulls outward.
        // Early gravity counts most in a fall, so the height to use is 500 - (g t^2 / 2) / 6 = 448 m.
        double r = 637_548, felt = spinning.Mu / (r * r) - spinning.SpinRate * spinning.SpinRate * r;
        Near(500 - felt * t * t / 2, f.Altitude, 0.01);
    }

    [Fact]
    public void FallingSettlesAtTerminalSpeed()
    {
        // Falls engine first at a fixed thickness of air. Speed = sqrt(2 m g / (rho Cd A)).
        var thick = new CelestialBody("Thick", 637_100, Constants.StandardGravity, 1e18, new Atmosphere(101_325, 1.225, 1e12, 1e9));
        Flight f = Hovering("HP-1", thick, 10_000);
        // Without fins it would tip over, so it's told to stay upright.
        f.State.NoseTarget = f.Nose;
        for (int i = 0; i < 2500; i++) f.Step();
        double area = Math.PI * 0.8 * 0.8;
        double g = thick.Gravity(f.State.Position).Length;
        double expected = Math.Sqrt(2 * f.Mass.Mass * g / (1.225 * (0.9 * area + 4 * 0.12)));
        Near(expected, f.State.Velocity.Length, expected * 0.005);
    }

    [Fact]
    public void FullGimbalTurnsAtThrustTimesLeverOverInertia()
    {
        // Already spinning fast, so stopping takes everything the engine and thrusters have.
        Flight f = Hovering("HP-1", Bare, 1e12);
        MassProperties m = f.Mass;
        f.State.TurnRate = new Vec3d(1.5, 0, 0);
        f.State.NoseTarget = f.Nose;
        f.Ignite();
        f.Step();
        double torque = f.Engine!.FullThrust(0) * Math.Sin(6 * Deg) * (m.Center - 1.4) + 400;
        double expected = torque / m.PitchInertia * Flight.StepLength;
        Near(1.5 - expected, f.State.TurnRate.X, expected * 0.002);
    }

    [Fact]
    public void AFreeTumbleKeepsItsAngularMomentum()
    {
        Flight f = Hovering("HP-1", Bare, 1e12);
        f.State.TurnRate = new Vec3d(0.4, 1.5, -0.2);
        MassProperties m = f.Mass;
        Vec3d Momentum()
        {
            Vec3d w = f.State.TurnRate;
            return f.State.Attitude.Rotate(new Vec3d(w.X * m.PitchInertia, w.Y * m.RollInertia, w.Z * m.PitchInertia));
        }
        Vec3d before = Momentum();
        for (int i = 0; i < 5000; i++) f.Step();
        Near(before, Momentum(), before.Length * 1e-6);
        // It must really be wobbling, or this proves nothing.
        Assert.True(Vec3d.Angle(new Vec3d(0.4, 0, -0.2), f.State.TurnRate.Without(Vec3d.UnitY)) > 0.01);
    }

    [Fact]
    public void ASymmetricRocketFeelsNoSidewaysForceFlyingStraight()
    {
        AeroShape shape = Stock.Build("OR-1").Shape(0, true);
        var (force, torque) = shape.Push(new Vec3d(0, 300, 0), Vec3d.Zero, 1.225, 340, 5);
        Assert.True(force.Y < 0);
        Near(0, force.X, 1e-9);
        Near(Vec3d.Zero, torque, 1e-9);
    }

    [Fact]
    public void ANoseAloneHasBarrowmansSlopeOfTwo() => Near(2, Stock.Build("OR-1").Shape(0, true).NormalSlope, 1e-12);

    [Fact]
    public void AirPushesAFinlessNoseAwayFromTheFlow()
    {
        // Moving mostly forward, drifting toward +X: the push is toward -X at the nose, which turns the nose to -X.
        AeroShape shape = Stock.Build("OR-1").Shape(0, true);
        var (force, torque) = shape.Push(new Vec3d(5, 300, 0), Vec3d.Zero, 1.225, 340, 5);
        Assert.True(force.X < 0);
        Assert.True(torque.Z > 0);
        // Turning by +Z moves the nose (+Y) toward -X, further from the flow: unstable, as it should be.
        Assert.True(Vec3d.Cross(Vec3d.UnitZ, Vec3d.UnitY).X < 0);
    }

    [Fact]
    public void AThrownStackKeepsItsPlaceWhenAStageLeaves()
    {
        Flight f = Hovering("OR-1", CelestialBody.Earth, 90_000);
        f.State.TurnRate = new Vec3d(0.1, 0, 0);
        double noseBase = 20;
        Vec3d place = f.PointAt(noseBase);
        f.Separate();
        Near(place, f.PointAt(noseBase), 1e-6);
        Assert.Equal(1, f.State.Stage);
    }
}
