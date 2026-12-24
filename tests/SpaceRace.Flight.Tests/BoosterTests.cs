using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>A first stage on its own, from being let go to standing on the pad.</summary>
public class BoosterTests
{
    internal static readonly Flight Start = Practice.BoosterReturn(Stock);
    internal static readonly GroundSite Pad = GroundSite.LandingPad;

    internal static Flight Again(FlightState? state = null) => new(Start.Rocket, Start.Body, state ?? Start.State);

    internal static double FromPad(Flight f) =>
        (f.Body.PointAbove(Pad, 0, f.State.Time) - f.State.Position).Without(CelestialBody.Up(f.State.Position)).Length;

    private static void FlyDown(Flight f, IPilot pilot, Action? watch = null)
    {
        double end = f.State.Time + 600;
        while (f.State.Phase == FlightPhase.Flying && f.State.Time < end) { f.Step(pilot); watch?.Invoke(); }
    }

    internal static void Landed(Flight f) =>
        Assert.True(f.State.Phase == FlightPhase.Grounded, f.Events[^1].Kind + " " + f.Events[^1].Detail);

    [Fact]
    public void LettingGoLosesNothing()
    {
        Flight whole = Hovering("OR-1", Bare, 90_000);
        whole.State.TurnRate = new Vec3d(0.05, 0, 0.02);
        MassProperties before = whole.Mass;
        Vec3d momentum = whole.State.Velocity * before.Mass, middle = whole.State.Position * before.Mass;
        Flight booster = whole.Separate()!;
        double a = whole.Mass.Mass, b = booster.Mass.Mass;
        Near(before.Mass, a + b, 1e-9);
        Near(middle, whole.State.Position * a + booster.State.Position * b, 1e-3);
        Near(momentum, whole.State.Velocity * a + booster.State.Velocity * b, 1e-6);
        Assert.Single(booster.Rocket.Stages);
    }

    [Fact]
    public void LandingEnginesGiveTheirShareAndBurnTheirShare()
    {
        Flight f = Hovering("OR-1", Bare, 1e12);
        f.State.LandingEngines = true;
        f.Ignite();
        Near(270_000.0 / 9 * 311 / 285, f.Read().Thrust, 1e-6);
        double before = f.State.Propellant[0];
        for (int i = 0; i < 50; i++) f.Step();
        Near(30_000 / (285 * 9.80665), before - f.State.Propellant[0], 1e-6);
    }

    [Fact]
    public void ItLandsOnlyWithItsLegsDown()
    {
        foreach (bool unfold in new[] { true, false })
        {
            FlightState s = Start.State.Copy();
            s.Position = s.Position.Normalized * (637_100 + 10);
            s.Velocity = Start.Body.GroundVelocity(s.Position) - s.Position.Normalized;
            s.Attitude = CelestialBody.Upright(s.Position);
            s.TurnRate = Vec3d.Zero;
            // Hover down at about 2 m/s.
            Flight f = Again(s);
            if (unfold) f.UnfoldLegs();
            f.State.LandingEngines = true;
            f.Ignite();
            while (f.State.Phase == FlightPhase.Flying)
            {
                Vec3d up = CelestialBody.Up(f.State.Position);
                f.State.NoseTarget = up;
                f.State.Throttle = f.Mass.Mass * (9.8 + (-2 - Vec3d.Dot(f.SurfaceVelocity, up))) / f.FullThrust;
                f.Step();
            }
            Assert.Equal(unfold ? FlightPhase.Grounded : FlightPhase.Crashed, f.State.Phase);
            if (!unfold) Assert.StartsWith("legs not down", f.Events[^1].Detail);
        }
    }

    [Fact]
    public void FinsKeepAFallingStageEnginesFirst()
    {
        // Dropped tail down and leaning 10 degrees, with nobody steering.
        double Lean(bool fins)
        {
            FlightState s = Start.State.Copy();
            s.Position = s.Position.Normalized * (637_100 + 15_000);
            Vec3d up = s.Position.Normalized;
            s.Velocity = Start.Body.GroundVelocity(s.Position) - up * 300;
            s.Attitude = Quatd.FromAxisAngle(CelestialBody.North(s.Position), 10 * Deg) * CelestialBody.Upright(s.Position);
            s.TurnRate = Vec3d.Zero;
            s.GridFinsOut = fins;
            Flight f = Again(s);
            for (int i = 0; i < 1000; i++) f.Step();
            return 180 - f.Read().AngleOfAttack / Deg;
        }
        Assert.True(Lean(true) < 15, $"{Lean(true)} with fins");
        Assert.True(Lean(false) > Lean(true), "the fins made no difference");
    }

    [Fact]
    public void TheLandingSpotIsPredictedWell()
    {
        // From the top of its path with the engine off, held straight into the airflow.
        Flight f = Again();
        var pilot = new BoosterPilot(Pad);
        while (pilot.Now != BoosterPilot.Step.Fall || Vec3d.Dot(f.SurfaceVelocity, f.State.Position) > 0) f.Step(pilot);
        Touchdown guess = Touchdown.Predict(f);
        GroundSite spot = f.Body.SiteUnder(guess.Position, guess.Time);
        while (f.State.Phase == FlightPhase.Flying)
        {
            f.State.NoseTarget = -f.SurfaceVelocity;
            f.Step();
        }
        GroundSite hit = f.Body.SiteUnder(f.State.Position, f.State.Time);
        double off = (f.Body.PointAbove(spot, 0, 0) - f.Body.PointAbove(hit, 0, 0)).Length;
        // The prediction itself is good to a meter. The rest is the rocket trailing a fraction of a degree off the airflow.
        Assert.True(off < 100, $"{off:F0} m off");
        Near(guess.Time, f.State.Time, 1);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void AutopilotLandsOnThePadFromMessyStarts(int seed)
    {
        var random = new Random(seed);
        double Up(double most) => (random.NextDouble() * 2 - 1) * most;
        FlightState s = Start.State.Copy();
        s.Velocity += new Vec3d(Up(30), Up(30), Up(30));
        s.TurnRate = new Vec3d(Up(0.3), Up(0.1), Up(0.3));
        s.Propellant[0] *= 0.9 + 0.2 * random.NextDouble();
        Flight f = Again(s);
        FlyDown(f, new BoosterPilot(Pad));
        Landed(f);
        Assert.True(FromPad(f) < 7, $"{FromPad(f)} m from the pad");
    }
}
