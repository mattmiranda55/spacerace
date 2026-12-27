using SpaceRace.Flight;
using Xunit;
using Xunit.Abstractions;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

public class BuiltSwapTests
{
    private readonly ITestOutputHelper _out;
    public BuiltSwapTests(ITestOutputHelper output) => _out = output;

    private static BuiltLaunch OnPad(Craft craft) => new(new BuiltRocket(craft), CelestialBody.Earth, GroundSite.LandingPad);

    /// <summary>Flies up with a lean to the east and lets the first stage go once its path tops out high enough.</summary>
    private static BuiltLaunch Staged(string design, double top = 80_000, double lean = 12)
    {
        BuiltLaunch launch = OnPad(CraftFile.FromDesign(Stock.Design(design), Stock, 3));
        launch.Rocket.NextStage();
        while (launch.Rocket.State.EngineOn)
        {
            launch.Hands.Right = launch.Time > 5 && launch.Time < lean ? 1 : 0;
            launch.Hands.Climb = Ascent.Apoapsis(launch.Rocket) < top ? 0 : -1;
            launch.Step();
        }
        launch.Hands.Climb = 0;
        while (launch.Rocket.Read().DynamicPressure > 1_000) launch.Step();
        launch.Rocket.NextStage();
        // A nose that opens like jaws takes a moment before it lets go.
        do launch.Step(); while (launch.Pieces.Count == 0 && launch.Rocket.Parting);
        return launch;
    }

    /// <summary>Someone on the keys until whatever they fly is down.</summary>
    private static void Land(BuiltLaunch launch)
    {
        var player = new PretendPlayer();
        for (int i = 0; i < 50 * 700 && launch.Current.State.Phase == FlightPhase.Flying; i++)
        {
            player.Press(launch.Current, launch.Hands);
            launch.Step();
        }
    }

    private static double Off(BuiltLaunch l, int craft)
    {
        BuiltFlight b = l.Of(craft);
        Assert.Equal(FlightPhase.Grounded, b.State.Phase);
        return (b.Body.PointAbove(l.SpotOf(craft)!.Value, 0, b.State.Time) - b.State.Position).Without(CelestialBody.Up(b.State.Position)).Length;
    }

    /// <summary>From nearly a third of its propellant left, far more than it needs, to a fifth.</summary>
    [Theory]
    [InlineData("OR-1", 40_000, 7)]
    [InlineData("OR-1", 60_000, 9)]
    [InlineData("OR-1", 80_000, 12)]
    [InlineData("OR-2", 40_000, 7)]
    [InlineData("OR-2", 60_000, 9)]
    [InlineData("OR-2", 80_000, 12)]
    public void ADroppedBoosterLandsByItselfOrByHand(string design, double top, double lean)
    {
        BuiltLaunch auto = Staged(design, top, lean), hand = Staged(design, top, lean);
        for (int i = 0; i < 50 * 700 && auto.Pieces[0].State.Phase == FlightPhase.Flying; i++) auto.Step();
        Assert.True(Off(auto, 1) < 3, $"{Off(auto, 1)} m off by itself");
        hand.SwitchTo(1);
        Land(hand);
        Assert.True(Off(hand, 1) < 15, $"{Off(hand, 1)} m off by hand");
    }

    [Theory]
    [InlineData("OR-1")]
    [InlineData("OR-2")]
    public void TheRocketGoesOnToOrbitWhileThePlayerLandsTheBooster(string design)
    {
        BuiltLaunch launch = Staged(design);
        Assert.Equal(1, launch.Next);
        Assert.True(launch.SwitchTo(launch.Next));
        Assert.Same(launch.Pieces[0], launch.Current);
        Land(launch);
        for (int i = 0; i < 50 * 400; i++) launch.Step();
        Assert.True(Ascent.InOrbit(launch.Rocket), $"{Ascent.Periapsis(launch.Rocket)} by {Ascent.Apoapsis(launch.Rocket)}");
        // The satellite is still the player's to let go.
        Assert.Single(launch.Pieces);
        Assert.Equal(0, launch.Next);
        Assert.True(launch.SwitchTo(0));
        Assert.Same(launch.Rocket, launch.Current);
        Assert.False(launch.SwitchTo(0));
    }

    [Fact]
    public void GoingUpAndLandingEachKeepTheirAssist()
    {
        BuiltLaunch launch = Staged("OR-1");
        launch.Assist = false;
        launch.SwitchTo(1);
        Assert.True(launch.Assist && launch.Hands is BoosterHandPilot { LandingAssist: true });
        launch.Assist = false;
        launch.SwitchTo(0);
        Assert.False(launch.Assist);
        launch.Assist = true;
        launch.SwitchTo(1);
        Assert.False(launch.Assist);
    }

    [Fact]
    public void ThereIsNoSwappingToAPieceWithNothingToSteerIt()
    {
        BuiltLaunch launch = OnPad(BuiltAssistTests.Stack("engine_sl_16", "tank_medium_16", "decoupler_16", "engine_vac_16", "tank_short_16", "guidance_16", "nose_blunt_16"));
        launch.Rocket.NextStage();
        for (int i = 0; i < 500; i++) launch.Step();
        launch.Rocket.NextStage();
        launch.Step();
        Assert.Single(launch.Pieces);
        Assert.Equal(0, launch.Next);
        Assert.Null(launch.SpotOf(1));
    }

    [Fact]
    public void SideBoostersLandApart()
    {
        List<CraftPart> parts = BuiltAssistTests.Stack("cluster_sl_16", "tank_long_16", "tank_long_16", "guidance_16", "nose_ogive_16").Parts.ToList();
        double bell = Stock.Part("cluster_sl_16").Length, top = bell + Stock.Part("tank_long_16").Length;
        foreach (int side in new[] { 1, -1 })
        {
            Vec3d Beside(double height) => new(1.9 * side, height, 0);
            int coupler = Add("side_coupler_16", 2, new Vec3d(0.95 * side, 4, 0), Out(side * 90), 1);
            int tank = Add("tank_long_16", coupler, Beside(bell), Quatd.Identity, 2), engine = Add("cluster_sl_16", tank, Beside(0), Quatd.Identity, 3);
            int probe = Add("probe_core_16", tank, Beside(top), Quatd.Identity, 4);
            Add("nose_blunt_16", probe, Beside(top + Stock.Part("probe_core_16").Length), Quatd.Identity, 5);
            for (int around = 0; around < 360; around += 90)
            {
                Quatd turn = Out(around + 45);
                Add("folding_leg_16", engine, Beside(0.2) + turn.Rotate(Fit.Front) * 0.8, turn, 6);
                Add("grid_fin_16", probe, Beside(top) + turn.Rotate(Fit.Front) * 0.8, turn, 7);
                Add("thrusters_small", probe, Beside(top) + Out(around).Rotate(Fit.Front) * 0.8, Out(around), 8);
            }
        }
        BuiltLaunch launch = OnPad(new Craft("Two boosters", parts));
        launch.Rocket.NextStage();
        double full = launch.Rocket.State.Propellant.Min();
        while (launch.Rocket.State.Propellant.Min() > full * 0.25 && launch.Rocket.State.EngineOn) launch.Step();
        _out.WriteLine($"T {launch.Time} at {launch.Rocket.Altitude} m, {launch.Rocket.EnginesLit} lit, q {launch.Rocket.Read().DynamicPressure}, {string.Join(" ", launch.Rocket.State.Propellant)}");
        while (launch.Pieces.Count == 0) launch.Rocket.NextStage();
        launch.Step();
        Assert.Equal(2, launch.Pieces.Count);
        for (int i = 0; i < 50 * 700 && launch.Pieces.Any(piece => piece.State.Phase == FlightPhase.Flying); i++) launch.Step();
        foreach (BuiltFlight piece in launch.Pieces)
            _out.WriteLine($"{piece.State.Phase} at T {piece.State.Time}: {string.Join("; ", piece.Events.Select(e => $"{e.Time:F0} {e.Kind} {e.Detail}"))}");
        Assert.True(Off(launch, 1) < 3 && Off(launch, 2) < 3, $"{Off(launch, 1)} and {Off(launch, 2)} m off");
        // Each has a pad of its own.
        Assert.InRange((launch.Pieces[0].State.Position - launch.Pieces[1].State.Position).Length, GroundSite.LandingPadsApart - 6, GroundSite.LandingPadsApart + 6);

        int Add(string id, int on, Vec3d at, Quatd turn, int set)
        {
            parts.Add(new CraftPart(parts.Count + 1, Stock.Part(id), on, new Pose(at, turn), turn, set));
            return parts.Count;
        }
        static Quatd Out(double degrees) => Quatd.FromAxisAngle(Vec3d.UnitY, -degrees * Deg);
    }
}
