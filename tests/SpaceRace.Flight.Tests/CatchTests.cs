using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The heavy lifter's booster coming home to the tower's arms.</summary>
public class CatchTests
{
    /// <summary>Flown up by hand with the assist, and parted with a share of the booster's propellant left.</summary>
    internal static BuiltLaunch Parted(double left)
    {
        var launch = new BuiltLaunch(new BuiltRocket(CraftFile.FromDesign(Stock.Design(RocketPlan.Heavy), Stock, 3)), CelestialBody.Earth, GroundSite.LandingPad);
        double full = launch.Rocket.State.Propellant[0];
        launch.Rocket.NextStage();
        while (launch.Rocket.State.Propellant[0] > full * left)
        {
            launch.Hands.Right = launch.Time > 25 && launch.Time < 45 ? 0.6 : 0;
            launch.Step();
        }
        launch.Hands.Right = 0;
        launch.Rocket.NextStage();
        while (launch.Pieces.Count == 0) launch.Step();
        return launch;
    }

    private static Vec3d FromPad(BuiltFlight booster)
    {
        Vec3d pad = CelestialBody.Earth.PointAbove(LaunchPad.Raised.Site, 0, booster.State.Time);
        return booster.PointAt(0) - pad;
    }

    private static double Aside(BuiltFlight booster) => FromPad(booster).Without(CelestialBody.Up(booster.State.Position)).Length;

    private static void FlyDown(BuiltLaunch launch, Action? before = null)
    {
        for (int i = 0; i < 50 * 700 && launch.Pieces[0].State.Phase == FlightPhase.Flying; i++)
        {
            before?.Invoke();
            launch.Step();
        }
    }

    [Theory]
    [InlineData(0.45)]
    [InlineData(0.35)]
    [InlineData(0.3)]
    [InlineData(0.25)]
    public void Booster_flies_home_and_the_arms_catch_it(double left)
    {
        BuiltLaunch launch = Parted(left);
        BuiltFlight booster = launch.Pieces[0];
        Assert.False(booster.CanLand);
        Assert.NotNull(launch.SpotOf(1));
        int engines = Enumerable.Range(0, booster.Built.Parts.Count).First(part => booster.Built.Parts[part].Spec.Id == "cluster_sl_96");
        double swung = 0;
        FlyDown(launch, () => swung = booster.HeightLeft < 15 && booster.State.EngineOn ? Math.Max(swung, booster.SwingOf(engines).Length) : swung);
        // It's lined up by then. They used to circle at their limit all the way into the arms.
        Assert.InRange(swung, 0, 1.5 * Deg);
        Assert.True(booster.State.Caught, $"{booster.Events.Last().Kind}: {booster.Events.Last().Detail}, {Aside(booster):F1} m off with {booster.Supply.left / 1000:F0} t left");
        Assert.True(Aside(booster) < 2.5);
        Assert.False(booster.State.GridFinsOut);
        Assert.InRange(booster.FootAltitude, CatchTower.Hold - 1, CatchTower.Hold + 1);
    }

    [Fact]
    public void Caught_booster_hangs_still_then_stands_in_the_middle_of_the_pad()
    {
        BuiltLaunch launch = Parted(0.3);
        BuiltFlight booster = launch.Pieces[0];
        // Nothing may jump, from the last meters of the fall until it stands.
        Vec3d before = Vec3d.Zero;
        double nose = 0, moved = 0, turned = 0;
        Vec3d pointed = Vec3d.Zero;
        void Watch()
        {
            if (booster.HeightLeft > 5 && !booster.State.Caught) return;
            Vec3d now = CelestialBody.Upright(booster.State.Position).InverseRotate(FromPad(booster)), way = CelestialBody.Upright(booster.State.Position).InverseRotate(booster.Nose);
            if (before.LengthSquared > 0)
            {
                moved = Math.Max(moved, (now - before).Length);
                turned = Math.Max(turned, Vec3d.Angle(way, pointed) / Deg);
            }
            (before, pointed) = (now, way);
            nose = Vec3d.Angle(booster.Nose, CelestialBody.Up(booster.State.Position)) / Deg;
        }
        FlyDown(launch, Watch);
        for (int i = 0; i < 50 * 60; i++)
        {
            Watch();
            launch.Step();
        }
        Assert.True(launch.Tower.SetDown);
        Assert.Equal(FlightPhase.Grounded, booster.State.Phase);
        Assert.Equal(0, booster.FootAltitude, 2);
        Assert.True(Aside(booster) < 0.01 && nose < 0.01, $"{Aside(booster)} m, {nose} degrees");
        Assert.True(moved < 0.12, $"It jumped {moved} m in one step.");
        Assert.True(turned < 0.2, $"It turned {turned} degrees in one step.");
    }

    [Fact]
    public void Arms_wait_open_until_it_comes_and_close_just_before_it_arrives()
    {
        BuiltLaunch launch = Parted(0.3);
        BuiltFlight booster = launch.Pieces[0];
        double closedFrom = 0;
        FlyDown(launch, () =>
        {
            CatchTower.Pose arms = launch.Tower.Now;
            if (arms.East > 60 && arms.West > 60) closedFrom = booster.HeightLeft;
        });
        Assert.InRange(closedFrom, 3, 15);
        Assert.InRange(launch.Tower.Now.East, -10, 10);
        Assert.Equal(launch.Tower.Now.East, -launch.Tower.Now.West, 6);
    }

    /// <summary>What a player does with the landing assist: burn until the forecast reaches the pad, steer onto it, and burn again.</summary>
    [Theory]
    [InlineData(0.45)]
    [InlineData(0.4)]
    [InlineData(0.35)]
    [InlineData(0.3)]
    [InlineData(0.27)]
    public void Player_can_bring_it_to_the_arms(double left)
    {
        BuiltLaunch launch = Parted(left);
        BuiltFlight booster = launch.Pieces[0];
        Assert.True(launch.SwitchTo(1));
        var hands = (BoosterHandPilot)launch.Hands;
        bool landing = false;
        FlyDown(launch, () =>
        {
            Vec3d want = hands.Miss(booster);
            double close = 30;
            if (!hands.ComingDown) hands.Climb = Vec3d.Dot(want, CelestialBody.East(booster.State.Position)) < -500 ? 1 : 0;
            else
            {
                landing |= booster.HeightLeft < hands.BurnHeight(booster) * 1.1;
                hands.Climb = landing ? 1 : 0;
                if (landing) (want, close) = (-FromPad(booster).Without(CelestialBody.Up(booster.State.Position)), 30);
            }
            Vec3d seen = CelestialBody.Upright(booster.State.Position).InverseRotate(want);
            bool steers = hands.ComingDown && booster.Altitude < 25_000;
            hands.Right = steers && Math.Abs(seen.X) > close ? Math.Sign(seen.X) : 0;
            hands.Forward = steers && Math.Abs(seen.Z) > close ? -Math.Sign(seen.Z) : 0;
        });
        Assert.True(booster.State.Caught, $"{booster.Events.Last().Detail}, {Aside(booster):F1} m off with {booster.Supply.left / 1000:F0} t left");
    }

    [Fact]
    public void Arms_miss_one_that_comes_down_beside_them()
    {
        BuiltLaunch launch = Parted(0.35);
        BuiltFlight booster = launch.Pieces[0];
        launch.SwitchTo(1);
        var hands = (BoosterHandPilot)launch.Hands;
        // Straight down wherever it is.
        FlyDown(launch, () => hands.Climb = hands.ComingDown && booster.HeightLeft < hands.BurnHeight(booster) * 1.1 ? 1 : 0);
        Assert.False(booster.State.Caught);
        Assert.Equal(FlightPhase.Crashed, booster.State.Phase);
        Assert.Null(launch.Tower.Holds);
        Assert.InRange(launch.Tower.Now.East, 60, 70);
    }
}
