using Xunit;
using static SpaceRace.Flight.Tests.BoosterTests;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The first stage flown home by a player.</summary>
public class BoosterHandTests
{
    private static Flight ByHand(double letGoLate = 0.5, double burnAt = 1.1, bool steer = true)
    {
        Flight f = Again();
        var pilot = new BoosterHandPilot(Pad);
        var player = new PretendPlayer { LetGoLate = letGoLate, BurnAt = burnAt, Steers = steer };
        while (f.State.Phase == FlightPhase.Flying)
        {
            player.Press(f, pilot);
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
        Gentle(f);
        Assert.True(FromPad(f) < 7, $"{FromPad(f)} m from the pad");
    }

    /// <summary>Well inside what the legs take. The event says "2.0 m/s down, 0.3 m/s sideways, 1.2 deg tilt".</summary>
    internal static void Gentle(Flight f)
    {
        string[] words = f.Events[^1].Detail.Split(' ');
        Assert.True(double.Parse(words[3]) < 2 && double.Parse(words[6]) < 5, f.Events[^1].Detail);
    }

    [Fact]
    public void SteeringBadlyRightToTheGroundStillLandsUpright()
    {
        // Two km up and falling engines first, as fast as it gets there.
        FlightState s = Start.State.Copy();
        s.Position = s.Position.Normalized * (637_100 + 2_000);
        s.Velocity = Start.Body.GroundVelocity(s.Position) - s.Position.Normalized * 150;
        s.Attitude = CelestialBody.Upright(s.Position);
        s.TurnRate = Vec3d.Zero;
        s.Propellant[0] = 400;
        s.GridFinsOut = true;
        for (int seed = 0; seed < 40; seed++)
        {
            var random = new Random(seed);
            // New keys every 0.2 to 1.2 s, whatever they do.
            double every = 0.2 + random.NextDouble(), next = 0;
            Flight f = Again(s);
            var pilot = new BoosterHandPilot(Pad) { Climb = 0 };
            while (f.State.Phase == FlightPhase.Flying)
            {
                if (f.FootAltitude < BoosterHandPilot.BurnHeight(f) * 1.1) pilot.Climb = 1;
                if (f.State.Time >= next)
                {
                    next = f.State.Time + every;
                    (pilot.Right, pilot.Forward) = (random.Next(-1, 2), random.Next(-1, 2));
                }
                f.Step(pilot);
            }
            Landed(f);
            Gentle(f);
        }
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
    public void TheAssistCanBeSwitchedOnLowDown()
    {
        FlightState s = Start.State.Copy();
        s.Position = s.Position.Normalized * (637_100 + 5_000);
        s.Velocity = Start.Body.GroundVelocity(s.Position) - s.Position.Normalized * 180;
        s.Attitude = CelestialBody.Upright(s.Position);
        s.TurnRate = Vec3d.Zero;
        s.Propellant[0] = 400;
        s.GridFinsOut = true;
        Flight f = Again(s);
        var pilot = new BoosterHandPilot(Pad) { LandingAssist = false };
        for (int i = 0; i < 100; i++) f.Step(pilot);
        pilot.LandingAssist = true;
        while (f.State.Phase == FlightPhase.Flying)
        {
            if (f.FootAltitude < BoosterHandPilot.BurnHeight(f) * 1.1) pilot.Climb = 1;
            f.Step(pilot);
        }
        Landed(f);
    }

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
