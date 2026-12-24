using Newtonsoft.Json;
using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>Contracts, changed rockets, money and saving.</summary>
public class CareerTests
{
    private static readonly IReadOnlyList<Contract> Contracts =
        Contract.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "contracts.json")));

    private static Contract Find(string id) => Contracts.Single(c => c.Id == id);

    private static Rocket Build(RocketPlan plan, Contract contract) => Stock.Build(plan.Design(Stock, contract));

    private static Mission Start(RocketPlan plan, Contract contract, bool autopilot) =>
        new(Build(plan, contract), CelestialBody.Earth, GroundSite.Homebase, GroundSite.LandingPad, contract.Orbit) { Autopilot = autopilot };

    [Fact]
    public void WithNothingChangedItsTheStockLauncher()
    {
        DesignSpec same = new RocketPlan().Design(Stock, Find("first_relay"));
        IEnumerable<string> Parts(DesignSpec d) => d.Stack.SelectMany(e => Enumerable.Repeat(e.Part, e.Count).Concat(e.Around.Select(a => a.Part + a.Count)));
        Assert.Equal(Parts(Stock.Design(RocketPlan.Stock)), Parts(same));
    }

    [Fact]
    public void ABoosterThatIsntComingBackHasNoLegsOrFins()
    {
        Rocket rocket = Build(new RocketPlan { ComesBack = false }, Find("first_relay"));
        Assert.DoesNotContain(rocket.Parts, p => p.Spec.Leg != null || p.Spec.GridFin != null);
        Assert.Contains(rocket.Parts, p => p.Spec.Kind == PartKind.Thrusters);
    }

    [Fact]
    public void TheCustomersSatelliteIsNotOnTheBill()
    {
        var plan = new RocketPlan();
        var small = new Bill(Build(plan, Find("first_relay")));
        var big = new Bill(Build(plan, Find("storm_radar")));
        Near(small.Total, big.Total, 1e-9);
        // Cluster, 4 legs, 2 long tanks, probe core, 4 thruster blocks, 4 grid fins, decoupler.
        Near(25_000 + 6_000 + 5_600 + 4_000 + 2_400 + 4_000 + 1_500, small.Booster, 1e-9);
        // Vacuum engine, short tank, guidance, fairing, release ring.
        Near(5_000 + 800 + 6_000 + 300 + 500, small.SecondStage, 1e-9);
        Near(4_720 + 590, small.Propellant, 1e-9);
    }

    [Theory]
    [InlineData("first_relay", "long_long", "short")]
    [InlineData("high_relay", "long_long", "short")]
    [InlineData("crop_camera", "long_long", "short")]
    [InlineData("storm_radar", "long_long_short", "medium")]
    [InlineData("high_radar", "long_long_short", "medium")]
    public void EveryContractCanBeDoneWithTheBoosterComingHome(string contract, string first, string second)
    {
        Contract c = Find(contract);
        DryRun run = DryRun.Fly(Build(new RocketPlan { FirstStage = first, SecondStage = second }, c), c, default);
        Assert.True(run.MeetsContract);
        Assert.True(run.BoosterLands);
    }

    [Fact]
    public void TheStockRocketIsTooSmallForARadar()
    {
        Contract c = Find("storm_radar");
        DryRun run = DryRun.Fly(Build(new RocketPlan(), c), c, default);
        Assert.False(run.ReachesOrbit);
    }

    [Theory]
    [InlineData("high_relay", "long_long", "short", true)]
    [InlineData("crop_camera", "long_long", "short", true)]
    [InlineData("storm_radar", "long_long_short", "medium", true)]
    [InlineData("high_radar", "long_long_short", "medium", true)]
    [InlineData("crop_camera", "long", "short", false)]
    [InlineData("high_radar", "long_medium", "medium", false)]
    public void APlayerCanFlyAChangedRocket(string contract, string first, string second, bool comesBack)
    {
        Contract c = Find(contract);
        Mission m = Start(new RocketPlan { FirstStage = first, SecondStage = second, ComesBack = comesBack }, c, autopilot: false);
        var player = new PretendPlayer();
        while (!m.Over && m.Time < 1_500) { player.Fly(m); m.Step(); }
        Assert.True(c.Met(m), $"stage {m.Upper.State.Stage}, {m.Upper.State.Phase}, {Ascent.Periapsis(m.Upper):F0} by {Ascent.Apoapsis(m.Upper):F0}");
        Assert.Equal(comesBack, m.BoosterLanded);
    }

    [Fact]
    public void AGoodFlightPaysOnceAndGivesTheBoosterBackOnce()
    {
        Contract c = Find("first_relay");
        var career = new Career();
        Mission m = Start(career.Plan, c, autopilot: true);
        var bill = new Bill(m.Upper.Rocket);
        career.Launch(c, career.Plan, m.Upper.Rocket);
        Near(Career.StartingMoney - bill.Total, career.Money, 1e-9);
        int changes = 0;
        while (!m.Over) { m.Step(); if (career.Settle(c, m)) changes++; }
        Assert.Equal(2, changes);
        Near(Career.StartingMoney - bill.Total + c.Pays + bill.Booster * Career.GivenBackForBooster, career.Money, 1e-9);
        Near(career.Money - Career.StartingMoney, career.Last!.Profit, 1e-9);
        Assert.False(career.Settle(c, m));
        Assert.DoesNotContain(c, career.Open(Contracts));
        Assert.Throws<InvalidOperationException>(() => career.Launch(c, career.Plan, m.Upper.Rocket));
    }

    [Fact]
    public void AnOrbitOfTheWrongHeightDoesntPay()
    {
        Contract low = Find("first_relay"), high = Find("high_relay");
        Mission m = Start(new RocketPlan(), low, autopilot: true);
        while (!m.SatelliteInOrbit) m.Step();
        Assert.True(low.Met(m));
        Assert.False(high.Met(m));
    }

    [Fact]
    public void CallingOffALaunchGivesEverythingBack()
    {
        var career = new Career();
        string before = career.ToJson();
        career.Launch(Find("first_relay"), career.Plan, Build(career.Plan, Find("first_relay")));
        career.CallOff();
        Assert.Equal(before, career.ToJson());
        Assert.Throws<InvalidOperationException>(career.CallOff);
    }

    [Fact]
    public void ManyFailuresLeaveADebtAndAnotherTry()
    {
        Contract c = Find("first_relay");
        var career = new Career();
        for (int i = 0; i < 10; i++) career.Launch(c, new RocketPlan(), Build(new RocketPlan(), c));
        Assert.True(career.Money < 0);
        Assert.Equal(10, career.Launches);
        Assert.Contains(c, career.Open(Contracts));
    }

    [Fact]
    public void ASaveComesBackTheSame()
    {
        Contract c = Find("first_relay");
        var career = new Career();
        var plan = new RocketPlan { FirstStage = "long_medium", SecondStage = "medium", ComesBack = false };
        career.Launch(c, plan, Build(plan, c));
        Mission m = Start(plan, c, autopilot: true);
        while (!m.SatelliteInOrbit) m.Step();
        career.Settle(c, m);
        Career back = Career.FromJson(career.ToJson());
        Assert.Equal(career.ToJson(), back.ToJson());
        Assert.Equal(new[] { "first_relay" }, back.Done);
        Assert.Equal("long_medium", back.Plan.FirstStage);
        Assert.False(back.Plan.ComesBack);
        Near(career.Money, back.Money, 0);
    }

    [Fact]
    public void ABrokenSaveIsAnError()
    {
        Assert.Throws<JsonSerializationException>(() => Career.FromJson("{ \"Format\": 1 }"));
        Assert.Throws<InvalidOperationException>(() => Career.FromJson(""));
        Assert.Throws<InvalidOperationException>(() => Career.FromJson(new Career().ToJson().Replace("\"Format\": 1", "\"Format\": 99")));
    }
}
