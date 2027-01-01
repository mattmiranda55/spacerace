using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The heavy lifter, whose ship lights its engines inside a ring before it lets go of the booster.</summary>
public class HeavyTests
{
    private static Craft Standing => CraftFile.FromDesign(Stock.Design(RocketPlan.Heavy), Stock, 3);
    private static BuiltFlight OnThePad => new(new BuiltRocket(Standing), CelestialBody.Earth, LaunchPad.Raised.Site);

    [Fact]
    public void Is_over_a_hundred_meters_tall_and_can_lift_itself()
    {
        var sums = new CraftSums(Standing);
        Assert.InRange(sums.Height, 101, 102);
        Assert.InRange(sums.Mass, 560_000, 600_000);
        Assert.InRange(sums.Thrust / (sums.Mass * Constants.StandardGravity), 1.4, 1.7);
    }

    [Theory]
    [InlineData("cluster_sl_96", 16)]
    [InlineData("cluster_sl_46", 9)]
    [InlineData("cluster_sl_16", 9)]
    public void Engines_fit_inside_the_skirt_without_touching(string id, int count)
    {
        PartSpec cluster = Stock.Part(id);
        var places = Bell.Places(cluster.Engine!).ToList();
        Assert.Equal(count, places.Count);
        Assert.Equal(cluster.Engine!.Engines, places.Count);
        double mouth = cluster.Engine.Mouth;
        foreach (var (x, z) in places) Assert.True(Math.Sqrt(x * x + z * z) + mouth < cluster.WidthAt(0) / 2);
        for (int i = 0; i < places.Count; i++)
            for (int j = 0; j < i; j++)
                Assert.True(Math.Sqrt(Math.Pow(places[i].x - places[j].x, 2) + Math.Pow(places[i].z - places[j].z, 2)) > mouth * 2);
    }

    [Fact]
    public void Its_parts_are_as_wide_as_each_other_where_they_meet()
    {
        var stack = Standing.Parts.Where(part => part.Spec.Fin == null).OrderBy(part => part.Pose.At.Y).ToList();
        for (int i = 1; i < stack.Count; i++)
            Assert.Equal(stack[i - 1].Spec.WidthAt(stack[i - 1].Spec.Length), stack[i].Spec.WidthAt(0), 2);
    }

    [Fact]
    public void Wings_and_nose_fins_line_up_with_two_of_the_booster_fins()
    {
        var fins = Standing.Parts.Where(part => part.Spec.Fin != null).ToList();
        Assert.Equal(8, fins.Count);
        foreach (CraftPart fin in fins.Where(part => part.Spec.Id != "fin_96")) Assert.Equal(0, fin.Pose.At.Z, 3);
        Assert.Equal(2, fins.Count(part => part.Spec.Id == "fin_96" && Math.Abs(part.Pose.At.Z) < 0.001));
    }

    /// <summary>The booster still has a quarter of its propellant when it lets go, so its engines are burning.</summary>
    [Fact]
    public void Stages_while_its_engines_burn_and_reaches_orbit()
    {
        BuiltFlight flight = OnThePad;
        var pilot = new OrbitPilot(100_000, 0);
        double full = flight.State.Propellant[0], tipped = 0;
        flight.NextStage();
        Assert.Equal(16, flight.EnginesLit);
        bool asked = false, inRing = false;
        for (int i = 0; i < 50 * 900 && pilot.Now != OrbitPilot.Step.Done && flight.State.Phase != FlightPhase.Crashed; i++)
        {
            flight.Step(pilot);
            if (!asked && flight.State.Propellant[0] < full * 0.25)
            {
                asked = true;
                flight.NextStage();
                Assert.True(flight.State.EngineOn);
                Assert.True(flight.HotStaging);
            }
            if (flight.HotStaging) inRing |= flight.EnginesLit == 4 + Stock.Part("cluster_sl_96").Engine!.LandingEngines;
            if (asked && flight.State.Time < 200) tipped = Math.Max(tipped, flight.Read().AngleOfAttack / Deg);
        }
        Assert.True(asked && inRing);
        Assert.Equal(OrbitPilot.Step.Done, pilot.Now);
        Assert.True(Ascent.Periapsis(flight) > 90_000, $"The low point is {Ascent.Periapsis(flight) / 1000:F0} km.");
        Assert.True(tipped < 30, $"It tipped {tipped:F0} degrees from the airflow while staging.");
    }

    [Fact]
    public void Dropped_booster_falls_engines_first_with_its_brake_panels_open()
    {
        BuiltFlight flight = OnThePad;
        var pilot = new OrbitPilot(100_000, 0);
        double full = flight.State.Propellant[0];
        flight.NextStage();
        while (flight.State.Propellant[0] > full * 0.17) flight.Step(pilot);
        flight.NextStage();
        while (flight.Pieces.Count == 0) flight.Step(pilot);
        BuiltFlight booster = flight.Pieces[0];
        booster.PutGridFinsOut();
        bool fell = false;
        for (int i = 0; i < 50 * 600 && booster.State.Phase == FlightPhase.Flying; i++)
        {
            booster.Step(null);
            if (!(booster.Altitude < 15_000) || booster.SurfaceVelocity.Length > 700) continue;
            fell = true;
            Assert.True(booster.Read().AngleOfAttack / Deg > 170, $"{booster.Read().AngleOfAttack / Deg:F0} degrees at {booster.Altitude / 1000:F1} km.");
        }
        Assert.True(fell);
    }
}
