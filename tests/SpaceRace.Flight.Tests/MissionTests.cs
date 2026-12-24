using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>A whole launch: one half flown by a player, the other by the autopilot.</summary>
public class MissionTests
{
    private static Mission New(bool autopilot = false) =>
        new(Stock.Build("OR-1"), CelestialBody.Earth, GroundSite.Homebase, GroundSite.LandingPad) { Autopilot = autopilot };

    private static bool Over(Mission m) => m.Time > 700
        || (m.SatelliteInOrbit || m.Upper.State.Phase == FlightPhase.Crashed) && m.Booster?.State.Phase != FlightPhase.Flying;

    private static void WentWell(Mission m)
    {
        string upper = m.Upper.Events[^1].Kind + " " + m.Upper.State.Phase, booster = m.Booster?.Events[^1].Kind + " " + m.Booster?.Events[^1].Detail;
        Assert.True(m.SatelliteInOrbit, $"upper {upper}, top {Ascent.Apoapsis(m.Upper):F0}, bottom {Ascent.Periapsis(m.Upper):F0}");
        Assert.True(m.BoosterLanded, $"booster {booster}");
        BoosterHandTests.Gentle(m.Booster!);
        Assert.True(BoosterTests.FromPad(m.Booster!) < 7, $"{BoosterTests.FromPad(m.Booster!)} m from the pad");
    }

    private static Mission UntilTheBoosterGoes()
    {
        Mission m = New(autopilot: true);
        while (m.Booster == null) m.Step();
        return m;
    }

    [Fact]
    public void AutopilotsFlyBothHalves()
    {
        Mission m = New(autopilot: true);
        while (!Over(m))
        {
            m.Step();
            if (m.Booster != null) Near(m.Upper.State.Time, m.Booster.State.Time, 1e-9);
        }
        WentWell(m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    public void APlayerFliesToOrbitWhileTheBoosterComesHome(double late)
    {
        Mission m = New();
        var player = new PretendPlayer { LaunchLate = late };
        while (!Over(m)) { player.Fly(m); m.Step(); }
        WentWell(m);
        Near(100_000, Ascent.Apoapsis(m.Upper), 12_000);
        Assert.True(Ascent.Periapsis(m.Upper) > 85_000, $"bottom {Ascent.Periapsis(m.Upper):F0}");
    }

    [Fact]
    public void APlayerSwapsBetweenTheHalvesAndFliesEveryBurn()
    {
        Mission m = New();
        var player = new PretendPlayer();
        while (!Over(m))
        {
            // To the booster for its burn home, up for the burn that rounds out the orbit, and back down to land.
            bool upperDone = m.SatelliteInOrbit, boosterBusy = m.Booster is { } b && b.State.Time < 135;
            MissionHalf busy = m.Booster != null && (upperDone || boosterBusy) ? MissionHalf.Booster : MissionHalf.Upper;
            if (m.SwitchTo(busy)) player.HandsOff();
            player.Fly(m);
            m.Step();
        }
        WentWell(m);
    }

    [Theory]
    [InlineData(MissionHalf.Upper, 30)]
    [InlineData(MissionHalf.Upper, 74)]
    [InlineData(MissionHalf.Upper, 110)]
    [InlineData(MissionHalf.Upper, 200)]
    [InlineData(MissionHalf.Upper, 262)]
    [InlineData(MissionHalf.Upper, 275)]
    [InlineData(MissionHalf.Booster, 105)]
    [InlineData(MissionHalf.Booster, 160)]
    [InlineData(MissionHalf.Booster, 280)]
    public void TheAutopilotCanTakeOverAnywhere(MissionHalf half, double at)
    {
        // Five seconds with nobody touching the keys, then it's the autopilot's again.
        Mission m = New(autopilot: true);
        while (!Over(m))
        {
            m.SwitchTo(half);
            m.Autopilot = m.Time < at || m.Time > at + 5;
            m.Step();
        }
        WentWell(m);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(25)]
    [InlineData(70)]
    [InlineData(80)]
    public void WithTheAssistOnTheEngineStopsOnlyWhenItWontTumble(double at)
    {
        Mission m = New();
        while (m.Time < at) { m.Hands.Climb = m.Time > 1 && m.Time < 2 ? 1 : 0; m.Step(); }
        Assert.True(m.Upper.State.EngineOn);
        m.Hands.Climb = -1;
        double lean = 0, stopped = 0;
        while ((stopped == 0 || m.Time < stopped + 8) && m.Upper.State.Phase == FlightPhase.Flying)
        {
            m.Step();
            if (m.Upper.State.EngineOn) continue;
            if (stopped == 0) stopped = m.Time;
            lean = Math.Max(lean, m.Upper.Read().AngleOfAttack / Deg);
        }
        // At once when it's slow or high. In between, as soon as the air is thin enough.
        if (at is 5 or 80) Assert.InRange(stopped, at, at + 1);
        else Assert.InRange(stopped, 78, 84);
        // At 5 s it's barely moving and about to fall back, so there's no airflow to line up with.
        if (at != 5) Assert.True(lean < 5, $"leaned {lean:F1} degrees");
    }

    [Fact]
    public void WithoutTheAssistItStopsAtOnce()
    {
        Mission m = New();
        while (m.Time < 40) { m.Hands.Climb = m.Time > 1 && m.Time < 2 ? 1 : 0; m.Step(); }
        m.Hands.Climb = -1;
        m.Step();
        Assert.True(((LaunchHandPilot)m.Hands).Stopping);
        Assert.True(m.Upper.State.EngineOn);
        m.Assist = false;
        m.Step();
        Assert.False(m.Upper.State.EngineOn);
    }

    [Fact]
    public void AKeyHeldThroughASwapDoesntLightTheOtherHalf()
    {
        Mission m = UntilTheBoosterGoes();
        m.SwitchTo(MissionHalf.Booster);
        m.Autopilot = false;
        while (m.Time < 180) { m.Hands.Climb = m.Time < 115 ? 1 : 0; m.Step(); }
        Assert.False(m.Upper.State.EngineOn);
        m.SwitchTo(MissionHalf.Upper);
        for (int i = 0; i < 100; i++) { m.Hands.Climb = 1; m.Step(); }
        Assert.False(m.Upper.State.EngineOn);
        m.Hands.Climb = 0;
        m.Step();
        m.Hands.Climb = 1;
        m.Step();
        Assert.True(m.Upper.State.EngineOn);
    }

    [Fact]
    public void EachHalfRemembersItsAssist()
    {
        Mission m = UntilTheBoosterGoes();
        m.Assist = false;
        m.SwitchTo(MissionHalf.Booster);
        Assert.True(m.Assist);
        Assert.True(((BoosterHandPilot)m.Hands).LandingAssist);
        m.SwitchTo(MissionHalf.Upper);
        Assert.False(m.Assist);
        Assert.False(((LaunchHandPilot)m.Hands).AscentAssist);
    }

    [Fact]
    public void ThereIsNothingToSwapToBeforeTheBoosterGoes()
    {
        Mission m = New();
        Assert.False(m.SwitchTo(MissionHalf.Booster));
        Assert.False(m.Separate());
        Assert.Equal(MissionHalf.Upper, m.Flown);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BothHalvesAreDrawnFromWhereTheyParted(bool byAutopilot)
    {
        Mission m = New(autopilot: true);
        var clock = new MissionClock(m);
        while (m.Upper.State.EngineOn || m.Upper.State.Phase == FlightPhase.Grounded || m.Time < 90) clock.Advance(0.013);
        if (byAutopilot) while (m.Booster == null) clock.Advance(0.003);
        else
        {
            clock.Advance(0.005);
            Vec3d before = clock.Now.Base;
            Assert.True(m.Separate());
            // Drawn again without a step in between, neither half has moved.
            clock.Advance(0);
            Near(before, clock.Upper.Base, 1e-6);
            Near(before, clock.Booster.Base, 1e-6);
        }
        // Then they drift apart, and never jump.
        Vec3d gap = clock.Booster.Base - clock.Upper.Base;
        Assert.True(gap.Length < 0.01, $"{gap.Length} m apart");
        for (int i = 0; i < 100; i++)
        {
            clock.Advance(0.007);
            Vec3d now = clock.Booster.Base - clock.Upper.Base;
            Assert.True((now - gap).Length < 0.5, $"jumped {(now - gap).Length} m");
            gap = now;
        }
        Near(clock.Upper.Time, clock.Booster.Time, 1e-9);
    }

    [Fact]
    public void AWreckStaysWhereItFellWhileTheOtherHalfFliesOn()
    {
        Mission m = UntilTheBoosterGoes();
        m.SwitchTo(MissionHalf.Booster);
        m.Autopilot = false;
        var clock = new MissionClock(m);
        // Nobody flies the booster, so it comes down hard.
        while (m.Booster!.State.Phase == FlightPhase.Flying) clock.Advance(0.02);
        Assert.Equal(FlightPhase.Crashed, m.Booster.State.Phase);
        clock.Advance(0.02);
        GroundSite wreck = m.Upper.Body.SiteUnder(clock.Booster.Base, clock.Booster.Time);
        while (!m.SatelliteInOrbit && m.Time < 700) clock.Advance(0.02);
        for (int i = 0; i < 500; i++) clock.Advance(0.02);
        Assert.True(m.SatelliteInOrbit);
        Assert.True(m.Time > m.Booster.State.Time + 9);
        GroundSite later = m.Upper.Body.SiteUnder(clock.Booster.Base, clock.Booster.Time);
        Near(m.Upper.Body.PointAbove(wreck, 0, 0), m.Upper.Body.PointAbove(later, 0, 0), 0.01);
    }
}
