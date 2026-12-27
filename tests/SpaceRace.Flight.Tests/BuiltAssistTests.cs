using SpaceRace.Flight;
using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

public class BuiltAssistTests
{

    private static readonly Dictionary<string, Func<Craft>> Rockets = new()
    {
        ["satellite launcher"] = () => CraftFile.FromDesign(Stock.Design("OR-1"), Stock, 3),
        ["medium launcher"] = () => CraftFile.FromDesign(Stock.Design("OR-2"), Stock, 3),
        ["one engine"] = () => Stack("engine_sl_16", "tank_medium_16", "guidance_16", "nose_ogive_16"),
        ["probe core only"] = () => Stack("cluster_sl_16", "tank_long_16", "tank_long_16", "probe_core_16", "nose_blunt_16"),
        ["tall and thin"] = () => Stack("cluster_sl_16", "tank_long_16", "tank_long_16", "tank_long_16", "guidance_16", "nose_ogive_16"),
        ["heavy nose"] = () => Stack("cluster_sl_16", "tank_long_16", "guidance_16", "radar_bus_16", "radar_bus_16", "nose_cone_16"),
    };

    internal static Craft Stack(params string[] parts)
    {
        var made = new List<CraftPart>();
        double height = 0;
        foreach (string id in parts)
        {
            PartSpec spec = Stock.Part(id);
            made.Add(new CraftPart(made.Count + 1, spec, made.Count == 0 ? null : made.Count, new Pose(new Vec3d(0, height, 0), Quatd.Identity), Quatd.Identity, 0));
            height += spec.Length;
        }
        return new Craft("Test", made);
    }

    private static double Lean(Flight f) => Vec3d.Angle(f.Nose, f.SurfaceVelocity) / Deg;

    /// <summary>The furthest it gets from the airflow in air that matters, with someone on the stick until its first stage is empty.</summary>
    private static double Worst(Craft craft, bool assist, Action<BuiltHandPilot, double> stick, double until = 200)
    {
        var f = new BuiltFlight(new BuiltRocket(craft), CelestialBody.Earth, GroundSite.Homebase);
        var hands = new BuiltHandPilot { Assist = assist };
        f.NextStage();
        double worst = 0;
        while (f.State.Time < until && f.State.EngineOn && f.State.Phase != FlightPhase.Crashed)
        {
            stick(hands, f.State.Time);
            f.Step(hands);
            if (f.Read().DynamicPressure > 1_000) worst = Math.Max(worst, Lean(f));
        }
        return worst;
    }

    private static void FullRight(BuiltHandPilot hands, double time) => hands.Right = time > 2 ? 1 : 0;

    private static Action<BuiltHandPilot, double> Random(int seed)
    {
        var random = new Random(seed);
        double next = 1;
        return (hands, time) =>
        {
            if (time < next) return;
            next = time + 0.3 + random.NextDouble() * 4;
            hands.Right = random.Next(3) - 1;
            hands.Forward = random.Next(3) - 1;
        };
    }

    public static TheoryData<string> Names => new(Rockets.Keys);

    [Theory, MemberData(nameof(Names))]
    public void WithTheAssistNoStickTurnsItOver(string name)
    {
        Craft craft = Rockets[name]();
        Assert.True(Worst(craft, true, FullRight) < 45, "holding right");
        for (int seed = 0; seed < 8; seed++) Assert.True(Worst(craft, true, Random(seed)) < 45, $"random stick {seed}");
    }

    [Theory, MemberData(nameof(Names))]
    public void WithoutTheAssistItCanTurnOver(string name) => Assert.True(Worst(Rockets[name](), false, FullRight) > 90);

    /// <summary>Climbs for a while, then holds the throttle down until the engine stops. Returns how far it leaned in the 10 s after.</summary>
    private static (double worst, BuiltFlight flight) StopAfter(string name, double seconds, bool assist)
    {
        var f = new BuiltFlight(new BuiltRocket(Rockets[name]()), CelestialBody.Earth, GroundSite.Homebase);
        var hands = new BuiltHandPilot { Assist = assist };
        f.NextStage();
        while (f.State.Time < seconds)
        {
            // A lean early on, so gravity bends the path and the airflow keeps moving.
            hands.Right = f.State.Time > 3 && f.State.Time < 5 ? 1 : 0;
            f.Step(hands);
        }
        hands.Climb = -1;
        while (f.State.EngineOn && f.State.Throttle > f.Engine!.MinThrottle + 0.01) f.Step(hands);
        double from = f.State.Time, worst = 0;
        while (f.State.EngineOn && f.State.Time < from + 200) f.Step(hands);
        for (int i = 0; i < 500; i++)
        {
            f.Step(hands);
            if (f.Read().DynamicPressure > 1_000) worst = Math.Max(worst, Lean(f));
        }
        return (worst, f);
    }

    [Fact]
    public void AStopIsForgottenWhenTheNextStageGoes()
    {
        var f = new BuiltFlight(new BuiltRocket(Rockets["satellite launcher"]()), CelestialBody.Earth, GroundSite.Homebase);
        var hands = new BuiltHandPilot();
        f.NextStage();
        while (f.State.Time < 25) f.Step(hands);
        hands.Climb = -1;
        while (!hands.Stopping) f.Step(hands);
        hands.Climb = 0;
        f.NextStage();
        while (f.State.Time < 80 && f.Supply.left > 0) f.Step(hands);
        Assert.False(hands.Stopping);
        Assert.True(f.State.EngineOn || f.Supply.left == 0);
    }

    [Theory, MemberData(nameof(Names))]
    public void StoppingTheEngineWaitsUntilItCanStayStraight(string name)
    {
        foreach (double seconds in new[] { 20.0, 45 })
        {
            var (worst, f) = StopAfter(name, seconds, true);
            Assert.True(!f.State.EngineOn && worst < 45, $"{worst} degrees over after {seconds} s");
        }
    }
}
