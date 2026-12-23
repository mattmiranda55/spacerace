using SpaceRace.Flight;
using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

public class SolidTests
{
    private static readonly PartSpec Long = Stock.Part("solid_long_16"), Coupler = Stock.Part("side_coupler_16");

    private static Outline Shape(PartSpec spec) => CraftPart.IsOnSide(spec)
        ? Outline.Box(new Vec3d(-0.3, 0, -spec.Diameter / 2), new Vec3d(0.3, spec.Length, spec.Diameter / 2))
        : Outline.Round((0, spec.Diameter / 2), (spec.Length, spec.Diameter / 2));

    private static CraftPart[] Hand(PartSpec spec) => [new(1, spec, null, Pose.Origin, Quatd.Identity, 0)];

    private static Craft Stack(params string[] parts)
    {
        var craft = new Craft("Test");
        double height = 0;
        foreach (string id in parts)
        {
            CraftPart[] hand = Hand(Stock.Part(id));
            if (craft.Parts.Count == 0) craft.Add(hand, Fit.Loose(Pose.Origin), 1);
            else craft.Add(hand, Fit.Ends(craft, hand, new Pose(new Vec3d(0, height, 0), Quatd.Identity)).Single(way => way.target.Way.Y > 0 && way.held.Way.Y < 0).fit, 1);
            height += hand[0].Spec.Length;
        }
        return craft;
    }

    /// <summary>A liquid rocket with a long solid booster on each side.</summary>
    private static Craft WithBoosters()
    {
        Craft craft = Stack("engine_sl_16", "tank_long_16", "tank_long_16", "guidance_16", "nose_ogive_16");
        CraftPart tank = craft.Parts[2];
        CraftPart coupler = craft.Add(Hand(Coupler), Fit.Surface(tank, tank.Pose.At + new Vec3d(0.8, 0.5, 0), Vec3d.UnitX, Coupler, Shape(Coupler), Quatd.Identity, false), 2)[0];
        craft.Add(Hand(Long), Fit.Surface(coupler, coupler.Split.At, coupler.Split.Way, Long, Shape(Long), Quatd.Identity, true), 1);
        return craft;
    }

    private static BuiltFlight OnPad(Craft craft) => new(new BuiltRocket(craft), CelestialBody.Earth, GroundSite.Homebase);

    /// <summary>With the middle engine moved up to light with the boosters.</summary>
    private static Craft Together(Craft craft)
    {
        var staging = new Staging(craft);
        craft.Arrange(staging.WithItemIn(staging.Stages[1].Single(item => item.Spec.Engine != null), 0));
        return craft;
    }

    [Fact]
    public void It_burns_flat_out_until_it_is_empty()
    {
        BuiltFlight f = OnPad(Stack("solid_long_16", "guidance_16", "nose_ogive_16"));
        double burn = Long.Propellant / Long.Engine!.MassFlow;
        Near(41.7, burn, 0.1);
        f.NextStage();
        Near(Long.Engine.Thrust, f.Read().Thrust, Long.Engine.Thrust * 0.01);
        f.CutOff();
        f.State.Throttle = 0;
        for (int i = 0; i < 50 * 20; i++) f.Step(Up);
        Assert.True(f.Burning);
        Near(Long.Propellant * (1 - 20 / burn), f.Supply.left, 1);
        for (int i = 0; i < 50 * 21; i++) f.Step(Up);
        Assert.True(f.Burning);
        for (int i = 0; i < 50; i++) f.Step(Up);
        Assert.False(f.Burning);
        Assert.Equal(0, f.Supply.left);
        Assert.Equal(1, f.Events.Count(e => e.Kind == FlightEventKind.OutOfPropellant));
    }

    [Fact]
    public void The_throttle_and_the_off_switch_only_work_on_the_other_engines()
    {
        BuiltFlight f = OnPad(Together(WithBoosters()));
        f.NextStage();
        Assert.Equal(3, f.EnginesLit);
        var hand = new BuiltHandPilot { Climb = -1 };
        for (int i = 0; i < 50 * 3; i++) f.Step(hand);
        Assert.False(f.State.EngineOn);
        Assert.Equal(2, f.EnginesLit);
        double tanks = f.State.Propellant[0];
        for (int i = 0; i < 50; i++) f.Step(hand);
        Assert.Equal(tanks, f.State.Propellant[0]);
        hand.Climb = 1;
        for (int i = 0; i < 50; i++) f.Step(hand);
        Assert.Equal(3, f.EnginesLit);
    }

    [Fact]
    public void Its_propellant_is_its_own()
    {
        // With no decoupler between them they're one section, and the engine still can't have it.
        BuiltFlight f = OnPad(Stack("solid_short_16", "tank_medium_16", "guidance_16"));
        f.NextStage();
        double all = f.Mass.Mass;
        for (int i = 0; i < 50 * 50; i++) f.Step(Up);
        Assert.False(f.Burning);
        Near(all - Stock.Part("solid_short_16").Propellant, f.Mass.Mass, 1e-3);
    }

    [Fact]
    public void It_balances_in_the_same_place_as_it_burns()
    {
        BuiltFlight f = OnPad(Stack("solid_long_16"));
        double grain = (Long.Skirt!.Top + Long.Length) / 2;
        Near((Long.Mass * Long.Length / 2 + Long.Propellant * grain) / (Long.Mass + Long.Propellant), f.Mass.Balance.Y, 1e-6);
        f.State.Propellant[1] /= 2;
        Near((Long.Mass * Long.Length / 2 + Long.Propellant / 2 * grain) / (Long.Mass + Long.Propellant / 2), f.Mass.Balance.Y, 1e-6);
    }

    [Fact]
    public void Dropped_early_it_flies_on_by_itself()
    {
        BuiltFlight f = OnPad(Together(WithBoosters()));
        f.NextStage();
        for (int i = 0; i < 50 * 10; i++) f.Step(Up);
        f.NextStage();
        Assert.Equal(1, f.EnginesLit);
        Assert.Equal(2, f.Pieces.Count);
        Assert.All(f.Pieces, piece => Assert.True(piece.Burning && !piece.State.EngineOn));
        double before = f.Pieces[0].Mass.Mass;
        for (int i = 0; i < 50; i++) f.Pieces[0].Step();
        Near(before - Long.Engine!.MassFlow, f.Pieces[0].Mass.Mass, 0.01);
    }

    [Fact]
    public void Two_of_them_lift_a_rocket_that_is_too_heavy_alone()
    {
        BuiltFlight alone = OnPad(Stack("engine_sl_16", "tank_long_16", "tank_long_16", "guidance_16", "nose_ogive_16")), helped = OnPad(Together(WithBoosters()));
        foreach (BuiltFlight f in new[] { alone, helped })
        {
            f.NextStage();
            for (int i = 0; i < 50 * 30; i++) f.Step(Up);
        }
        Assert.Equal(FlightPhase.Grounded, alone.State.Phase);
        Assert.True(helped.Altitude > 3_000, $"{helped.Altitude} m");
        Assert.True(Vec3d.Angle(helped.Nose, CelestialBody.Up(helped.State.Position)) < 1 * Deg);
    }

    [Fact]
    public void Nothing_burns_after_a_crash()
    {
        BuiltFlight f = OnPad(Stack("solid_long_16", "guidance_16"));
        f.NextStage();
        for (int i = 0; i < 50 * 40 && f.State.Phase != FlightPhase.Crashed; i++) f.Step(new Down());
        Assert.Equal(FlightPhase.Crashed, f.State.Phase);
        Assert.True(f.Supply.left > 0 || f.State.Propellant[1] > 0);
        Assert.False(f.Burning);
        Assert.Equal(0, f.EnginesLit);
    }

    [Fact]
    public void A_skirt_pushes_back_like_a_flared_cone()
    {
        SkirtSpec skirt = Long.Skirt!;
        double area = Math.PI * 0.8 * 0.8;
        Near(2 * (2.1 * 2.1 / (1.6 * 1.6) - 1), skirt.Slope(1.6) / area, 1e-9);
        // A skirt that hardly flares is pushed in its middle, and a full cone two thirds of the way down.
        var slight = new SkirtSpec { Diameter = 1.6001, Bottom = 0, Top = 3 };
        Near(1.5, slight.PushAt(1.6), 1e-3);
        Near(1, slight.PushAt(0), 1e-9);
    }

    [Fact]
    public void A_stock_design_cannot_have_one()
    {
        var design = new DesignSpec { Id = "test", Name = "Test", Stack = [new() { Part = "solid_long_16" }] };
        Assert.Throws<ArgumentException>(() => Stock.Build(design));
    }

    [Theory]
    [InlineData("nose_ogive_16", "nose_cone_16")]
    [InlineData("nose_cone_16", "nose_blunt_16")]
    public void A_longer_nose_goes_higher(string better, string worse)
    {
        double Top(string nose)
        {
            BuiltFlight f = OnPad(Stack("solid_short_16", "guidance_16", nose));
            f.NextStage();
            for (int i = 0; i < 50 * 30; i++) f.Step(Up);
            return f.Altitude;
        }
        Assert.True(Top(better) > Top(worse) + 20, $"{Top(better)} and {Top(worse)}");
    }

    private static readonly IPilot Up = new Upward();

    private sealed class Upward : IPilot { public void Fly(Flight f) => f.State.NoseTarget = CelestialBody.Up(f.State.Position); }

    /// <summary>Straight up for a few seconds, then over and back into the ground.</summary>
    private sealed class Down : IPilot
    {
        public void Fly(Flight f) => f.State.NoseTarget = CelestialBody.Up(f.State.Position) * (f.State.Time < 4 ? 1 : -1) + CelestialBody.East(f.State.Position) * 0.3;
    }
}
