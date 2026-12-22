using Xunit;
using static SpaceRace.Flight.Tests.BoosterTests;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The first stage flown home by a player.</summary>
public class BoosterHandTests
{
    /// <summary>
    /// Someone holding keys: decides four times a second, a quarter second behind, and every key is all or nothing.
    /// </summary>
    private static Flight ByHand(double letGoLate = 0.5, double burnAt = 1.1, bool steer = true)
    {
        Flight f = Again();
        var pilot = new BoosterHandPilot(Pad);
        var keys = new Queue<(double at, double right, double forward, double burn)>();
        double next = f.State.Time, letGo = double.PositiveInfinity;
        bool lit = false;
        while (f.State.Phase == FlightPhase.Flying && keys.Count < 100)
        {
            double t = f.State.Time;
            if (t >= next)
            {
                next += 0.25;
                Vec3d up = CelestialBody.Up(f.State.Position), miss = pilot.Miss(f);
                double right = 0, forward = 0, burn = 0;
                if (!pilot.ComingDown)
                {
                    if (miss.Length < 2_500) letGo = Math.Min(letGo, t + letGoLate);
                    burn = t < letGo ? 1 : 0;
                }
                else
                {
                    lit |= f.Altitude < 10_000 && f.FootAltitude < BoosterHandPilot.BurnHeight(f) * burnAt;
                    burn = lit ? 1 : 0;
                    Vec3d want = lit
                        ? f.Body.PointAbove(Pad, 0, t) - f.State.Position - f.SurfaceVelocity.Without(up) * 2 : miss;
                    if (steer && f.Altitude < 25_000)
                    {
                        right = Key(Vec3d.Dot(want, CelestialBody.East(f.State.Position)));
                        forward = Key(Vec3d.Dot(want, CelestialBody.North(f.State.Position)));
                    }
                    double Key(double meters) => Math.Abs(meters) > (lit ? 4 : 40) ? Math.Sign(meters) : 0;
                }
                keys.Enqueue((t + 0.25, right, forward, burn));
            }
            while (keys.Count > 0 && keys.Peek().at <= t) (_, pilot.Right, pilot.Forward, pilot.Climb) = keys.Dequeue();
            f.Step(pilot);
        }
        return f;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void ASlowHandedPlayerCanLandOnThePad(double letGoLate)
    {
        Flight f = ByHand(letGoLate);
        Landed(f);
        Assert.True(FromPad(f) < 7, $"{FromPad(f)} m from the pad");
    }

    [Fact]
    public void BurningTooLateIsACrash() => Assert.Equal(FlightPhase.Crashed, ByHand(burnAt: 0.8).State.Phase);

    [Fact]
    public void BurningEarlyOnlyCostsPropellant()
    {
        Flight early = ByHand(burnAt: 1.6), good = ByHand();
        Landed(early);
        Assert.True(early.State.Propellant[0] < good.State.Propellant[0] - 20);
    }

    [Fact]
    public void WithoutSteeringItMissesThePad() => Assert.True(FromPad(ByHand(steer: false)) > 100);

    [Fact]
    public void WithoutAssistTheNoseStaysWhereItsPut()
    {
        Flight f = Again();
        // Turned round by the assist, up where there's no air to speak of.
        var pilot = new BoosterHandPilot(Pad);
        for (int i = 0; i < 1500; i++) f.Step(pilot);
        pilot.LandingAssist = false;
        for (int i = 0; i < 250; i++) f.Step(pilot);
        Vec3d nose = f.Nose;
        for (int i = 0; i < 250; i++) f.Step(pilot);
        Near(0, Vec3d.Angle(nose, f.Nose) / Deg, 0.5);
        pilot.Right = 1;
        for (int i = 0; i < 150; i++) f.Step(pilot);
        pilot.Right = 0;
        for (int i = 0; i < 250; i++) f.Step(pilot);
        // 3 s at up to 10 degrees a second, toward the east.
        Assert.InRange(Vec3d.Angle(nose, f.Nose) / Deg, 10, 31);
        Assert.True(Vec3d.Dot(f.Nose - nose, CelestialBody.East(f.State.Position)) > 0);
        Assert.False(f.State.EngineOn);
        pilot.Climb = 1;
        for (int i = 0; i < 10; i++) f.Step(pilot);
        Assert.True(f.State.EngineOn);
    }
}
