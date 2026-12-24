using SpaceRace.Flight;
using Xunit;

namespace SpaceRace.Flight.Tests;

public class TimelineTests
{
    private static readonly Lazy<IReadOnlyList<Milestone>> Plan = new(() => Timeline.PlanFor(Help.Stock.Build("OR-1"), 100_000, default));

    private static Mission Launch() => new(Help.Stock.Build("OR-1"), CelestialBody.Earth, GroundSite.Homebase, GroundSite.LandingPad);

    private static double TimeOf(IEnumerable<Milestone> all, string name) => all.Single(m => m.Name == name).Time;

    [Fact]
    public void ThePlanHasEveryStepInOrder()
    {
        string[] Of(MissionHalf half) => Plan.Value.Where(m => m.Half == half).Select(m => m.Name).ToArray();
        Assert.Equal(new[] { "LIFTOFF", "MAX-Q", "MECO", "STAGE SEP", "SES-1", "SECO-1", "FAIRING", "SES-2", "SECO-2", "DEPLOY" }, Of(MissionHalf.Upper));
        Assert.Equal(new[] { "BOOSTBACK", "LANDING BURN", "LANDING" }, Of(MissionHalf.Booster));
    }

    [Fact]
    public void OnThePadEverythingIsStillToCome()
    {
        Mission mission = Launch();
        List<Milestone> all = new Timeline(Plan.Value).Read(mission.Upper, null, 0);
        Assert.Equal(Plan.Value.Count, all.Count);
        Assert.All(all, m => Assert.True(!m.Done && m.Time > 0));
    }

    [Fact]
    public void ALaunchOnTimeKeepsToThePlan()
    {
        Mission mission = Launch();
        mission.Autopilot = true;
        var timeline = new Timeline(Plan.Value);
        while (mission.Time < 200)
        {
            mission.Step();
            timeline.Watch(mission.Upper, mission.Booster);
        }
        List<Milestone> all = timeline.Read(mission.Upper, mission.Booster, 200);
        Assert.Equal(Plan.Value.Count, all.Count);
        foreach (Milestone planned in Plan.Value)
        {
            Milestone now = all.Single(m => m.Name == planned.Name && m.Half == planned.Half);
            Assert.Equal(planned.Time < 200, now.Done);
            Help.Near(planned.Time, now.Time, 0.1);
        }
    }

    [Fact]
    public void SomethingLateMovesEverythingAfterItBack()
    {
        Mission mission = Launch();
        mission.Upper.Ignite();
        // Nothing steers it off the pad here, so it keeps burning past the time the engine should have stopped.
        while (mission.Upper.State.Phase != FlightPhase.Flying) mission.Upper.Step();
        double meco = TimeOf(Plan.Value, "MECO"), now = meco + 20;
        List<Milestone> all = new Timeline(Plan.Value).Read(mission.Upper, null, now);
        Assert.True(TimeOf(all, "MECO") > now);
        double late = TimeOf(all, "MECO") - meco;
        foreach (string name in new[] { "STAGE SEP", "SES-2", "BOOSTBACK", "LANDING" }) Help.Near(TimeOf(Plan.Value, name) + late, TimeOf(all, name), 0.01);
    }

    [Fact]
    public void TheSecondBurnGoesByTheOrbitOnceThatsKnown()
    {
        Mission mission = Launch();
        mission.Autopilot = true;
        while (mission.Time < 200) mission.Step();
        List<Milestone> all = new Timeline(Plan.Value).Read(mission.Upper, mission.Booster, 200, 70);
        Help.Near(270, TimeOf(all, "SES-2"), 0.01);
        Help.Near(TimeOf(Plan.Value, "DEPLOY") - TimeOf(Plan.Value, "SES-2"), TimeOf(all, "DEPLOY") - 270, 0.01);
    }

    [Fact]
    public void ACrashLeavesNothingToCome()
    {
        Mission mission = Launch();
        mission.Upper.Ignite();
        for (int i = 0; i < 1_000; i++) mission.Upper.Step();
        mission.Upper.CutOff();
        while (mission.Upper.State.Phase == FlightPhase.Flying) mission.Upper.Step();
        List<Milestone> all = new Timeline(Plan.Value).Read(mission.Upper, null, mission.Upper.State.Time);
        Assert.All(all, m => Assert.True(m.Done));
        Assert.Equal("CRASHED", all[^1].Name);
    }

    [Fact]
    public void ABoosterOnItsOwnHasAPlanHome()
    {
        IReadOnlyList<Milestone> plan = Timeline.PlanHome(Practice.BoosterReturn(Help.Stock), default);
        Assert.Equal(new[] { "BOOSTBACK", "LANDING BURN", "LANDING" }, plan.Select(m => m.Name));
        Help.Near(TimeOf(Plan.Value, "LANDING"), TimeOf(plan, "LANDING"), 5);
    }

    [Fact]
    public void TheEnginesAreWhereTheyShouldBe()
    {
        Mission mission = Launch();
        Flight rocket = mission.Upper;
        Assert.Equal(9, rocket.Bells.Count);
        Assert.All(rocket.Bells, b => Assert.True(!b.Lit && b.Ready));
        rocket.Ignite();
        Assert.All(rocket.Bells, b => Assert.True(b.Lit));
        rocket.State.LandingEngines = true;
        Assert.Equal(1, rocket.Bells.Count(b => b.Lit));
        Assert.Equal(rocket.EnginesLit, rocket.Bells.Count(b => b.Lit));
    }

    [Fact]
    public void ARocketFromTheVabShowsItsStages()
    {
        var rocket = new BuiltFlight(new BuiltRocket(CraftFile.FromDesign(Help.Stock.Design("OR-1"), Help.Stock, 0)), CelestialBody.Earth, GroundSite.Homebase);
        var timeline = new Timeline(Array.Empty<Milestone>());
        List<Milestone> before = timeline.Read(rocket, 0);
        Assert.Equal(rocket.Built.StageCount, before.Count);
        Assert.All(before, m => Assert.False(m.Done));
        rocket.NextStage();
        for (int i = 0; i < 100; i++) rocket.Step();
        List<Milestone> after = timeline.Read(rocket, rocket.State.Time);
        Assert.Equal(new[] { "LIFTOFF", "STAGE 1" }, after.Where(m => m.Done).Select(m => m.Name).OrderBy(n => n));
        Assert.Equal(rocket.Built.StageCount - 1, after.Count(m => !m.Done));
        Assert.Equal(rocket.EnginesLit, rocket.Bells.Count(b => b.Lit));
    }
}
