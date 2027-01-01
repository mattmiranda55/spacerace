using System.Diagnostics;
using SpaceRace.Flight;
using Xunit;
using Xunit.Abstractions;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The autopilot for rockets from the VAB, and what it says about the ones it can't fly.</summary>
public class ClimbTests
{
    private readonly ITestOutputHelper _out;
    public ClimbTests(ITestOutputHelper output) => _out = output;

    private ClimbPlan Plan(Craft craft)
    {
        var clock = Stopwatch.StartNew();
        ClimbPlan plan = ClimbPlan.For(new BuiltRocket(craft), CelestialBody.Earth, GroundSite.LandingPad, default);
        _out.WriteLine($"{craft.Name}: {plan.Problem ?? "orbit"}, keeps {plan.Reserve}, lands {plan.BoostersLand}, {clock.Elapsed.TotalSeconds:F1} s");
        return plan;
    }

    [Theory]
    [InlineData("OR-1")]
    [InlineData("OR-2")]
    [InlineData("OR-3")]
    [InlineData("OR-4")]
    public void TakesEveryStockRocketToOrbitAndBringsItsBoosterHome(string design)
    {
        ClimbPlan plan = Plan(CraftFile.FromDesign(Stock.Design(design), Stock, 3));
        Assert.Null(plan.Problem);
        Assert.True(plan.BoostersLand);
    }

    /// <summary>Someone flies it for a while, then lets the autopilot do the rest.</summary>
    [Theory]
    [InlineData(20)]
    [InlineData(70)]
    public void TakesOverOnTheWayUp(double at)
    {
        var launch = new BuiltLaunch(new BuiltRocket(CraftFile.FromDesign(Stock.Design("OR-1"), Stock, 3)), CelestialBody.Earth, GroundSite.LandingPad);
        launch.Rocket.NextStage();
        while (launch.Time < at)
        {
            launch.Hands.Right = launch.Time > 5 && launch.Time < 9 ? 1 : 0;
            launch.Step();
        }
        Assert.Null(ClimbPlan.From(launch.Rocket, launch.OrbitAltitude, 0.25, default).Problem);
        launch.FlyUp(0.25);
        while (launch.Autopilot && launch.Time < 1_500) launch.Step();
        Assert.True(Ascent.InOrbit(launch.Rocket));
        // The satellite is still the player's to let go.
        Assert.Single(launch.Pieces);
        Assert.IsType<BuiltHandPilot>(launch.Hands);
    }

    [Fact]
    public void SetsOffEveryStageOfAThreeStageRocket()
    {
        ClimbPlan plan = Plan(BuiltAssistTests.Stack("cluster_sl_16", "tank_long_16", "tank_long_16", "decoupler_16", "engine_vac_16", "tank_medium_16", "decoupler_16", "engine_vac_16", "tank_short_16", "guidance_16", "nose_blunt_16"));
        Assert.Null(plan.Problem);
    }

    /// <summary>A narrow stage on top of a wide one.</summary>
    [Fact]
    public void FliesARocketThatGetsNarrower() => Assert.Null(Plan(BuiltAssistTests.Stack("cluster_sl_46", "tank_medium_46", "decoupler_46", "adapter_46_16", "decoupler_16", "engine_vac_16", "tank_medium_16", "guidance_16", "nose_ogive_16")).Problem);

    [Theory]
    [InlineData("too heavy", "engine_sl_16", "tank_long_16", "tank_long_16", "tank_long_16", "tank_long_16", "tank_long_16", "guidance_16", "nose_blunt_16")]
    [InlineData("steer", "cluster_sl_16", "tank_long_16", "tank_long_16", "nose_blunt_16")]
    [InlineData("run out", "engine_sl_16", "tank_medium_16", "guidance_16", "nose_ogive_16")]
    [InlineData("no engine", "tank_medium_16", "guidance_16", "nose_ogive_16")]
    public void SaysWhatIsWrong(string says, params string[] parts) => Assert.Contains(says, Plan(BuiltAssistTests.Stack(parts)).Problem);
}
