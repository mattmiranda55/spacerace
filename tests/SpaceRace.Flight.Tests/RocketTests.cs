using Newtonsoft.Json;
using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

public class RocketTests
{
    [Fact]
    public void BalanceOfTwoWeightsMatchesTheParallelAxisTheorem()
    {
        var two = MassProperties.Cylinder(10, 1, 2, 0).Plus(MassProperties.Cylinder(30, 1, 2, 4));
        Near(3, two.Center, 1e-12);
        // Each alone: m (3 r^2 + l^2) / 12 = 7/12 m. Plus 10 * 3^2 + 30 * 1^2.
        Near(40 * 7.0 / 12 + 120, two.PitchInertia, 1e-9);
        Near(20, two.RollInertia, 1e-12);
    }

    [Fact]
    public void HopperWeighsTheSumOfItsParts()
    {
        Rocket r = Stock.Build("HP-1");
        Near(40 + 4 * 42 + 131 + 1180 + 150 + 30, r.Mass(0, false, r.FullTanks()).Mass, 1e-9);
    }

    [Fact]
    public void LauncherSplitsAboveItsDecouplers()
    {
        Rocket r = Stock.Build("OR-1");
        Assert.Equal(3, r.Stages.Count);
        Near(4720, r.Stages[0].Propellant, 0);
        Near(590, r.Stages[1].Propellant, 0);
        Assert.Null(r.Stages[2].Engine);
        // A decoupler falls with what's below it, so the satellite is only its own parts.
        Near(130, r.Mass(2, false, r.FullTanks()).Mass, 1e-9);
    }

    [Fact]
    public void DrainingMovesTheBalancePoint()
    {
        Rocket r = Stock.Build("OR-1");
        double full = r.Mass(0, true, r.FullTanks()).Center;
        double empty = r.Mass(0, true, new double[] { 0, 590, 0 }).Center;
        Assert.True(empty > full + 1);
    }

    [Fact]
    public void ThrustFollowsTheAirPressure()
    {
        EngineSpec e = Stock.Part("engine_sl_16").Engine!;
        Near(30_000, e.FullThrust(101_325), 1e-6);
        Near(30_000 * 311.0 / 285, e.FullThrust(0), 1e-6);
        EngineSpec v = Stock.Part("engine_vac_16").Engine!;
        Near(30_000, v.FullThrust(0), 1e-6);
        Near(30_000 * 192.0 / 320, v.FullThrust(101_325), 1e-6);
    }

    [Fact]
    public void AMisspelledFieldIsAnError() => Assert.ThrowsAny<JsonException>(() => Catalog.FromJson(
        """{"parts":[{"id":"x","name":"x","kind":"tank","diameter":1,"length":1,"mass":1,"propelant":5}]}""", """{"designs":[]}"""));
}
