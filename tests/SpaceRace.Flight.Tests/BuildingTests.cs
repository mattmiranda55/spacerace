using SpaceRace.Flight;
using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

public class BuildingTests
{
    private static readonly PartSpec Tank = Stock.Part("tank_medium_16"), Engine = Stock.Part("engine_sl_16"), Leg = Stock.Part("folding_leg_16");

    private static Outline Shape(PartSpec spec) => Outline.Round((0, spec.Diameter / 2), (spec.Length, spec.Diameter / 2));
    private static CraftPart New(PartSpec spec) => new(1, spec, null, Pose.Origin, Quatd.Identity, 0);
    private static CraftPart[] Hand(PartSpec spec) => [New(spec)];

    private static Craft OneTank()
    {
        var craft = new Craft("Test");
        craft.Add(Hand(Tank), Fit.Loose(new Pose(new Vec3d(0, 10, 0), Quatd.Identity)), 1);
        return craft;
    }

    /// <summary>Points at a craft's part from the side, as the mouse does, and sticks something there.</summary>
    private static IReadOnlyList<CraftPart> Stick(Craft craft, CraftPart target, PartSpec spec, Vec3d from, Vec3d way, int copies, bool snap = false)
    {
        Outline.Hit hit = Shape(target.Spec).Cast(target.Pose.Own(from), target.Pose.Turn.Inverse.Rotate(way))!.Value;
        Fit fit = Fit.Surface(target, target.Pose.Point(hit.Point), target.Pose.Turn.Rotate(hit.Normal), spec, Shape(spec), Quatd.Identity, snap);
        return craft.Add(Hand(spec), fit, copies);
    }

    [Fact]
    public void A_ray_hits_the_side_the_end_and_a_slope()
    {
        Outline tank = Shape(Tank);
        Outline.Hit side = tank.Cast(new Vec3d(5, 1, 0), -Vec3d.UnitX)!.Value;
        Near(new Vec3d(0.8, 1, 0), side.Point, 1e-9);
        Near(Vec3d.UnitX, side.Normal, 1e-9);
        Outline.Hit top = tank.Cast(new Vec3d(0.3, 9, 0.2), -Vec3d.UnitY)!.Value;
        Near(new Vec3d(0.3, 3.2, 0.2), top.Point, 1e-9);
        Near(Vec3d.UnitY, top.Normal, 1e-9);
        Near(-Vec3d.UnitY, tank.Cast(new Vec3d(0.3, -4, 0), Vec3d.UnitY)!.Value.Normal, 1e-9);
        Assert.Null(tank.Cast(new Vec3d(5, 1, 0.9), -Vec3d.UnitX));
        Assert.Null(tank.Cast(new Vec3d(5, 1, 0), Vec3d.UnitX));

        Outline cone = Outline.Round((0, 1), (1, 0));
        Outline.Hit slope = cone.Cast(new Vec3d(5, 0.5, 0), -Vec3d.UnitX)!.Value;
        Near(new Vec3d(0.5, 0.5, 0), slope.Point, 1e-9);
        Near(new Vec3d(1, 1, 0).Normalized, slope.Normal, 1e-9);
    }

    [Fact]
    public void A_ray_hits_a_box()
    {
        Outline box = Outline.Box(new Vec3d(-1, 0, -1), new Vec3d(1, 2, 1));
        Outline.Hit hit = box.Cast(new Vec3d(0.5, 1, 9), -Vec3d.UnitZ)!.Value;
        Near(new Vec3d(0.5, 1, 1), hit.Point, 1e-9);
        Near(Vec3d.UnitZ, hit.Normal, 1e-9);
        Assert.Null(box.Cast(new Vec3d(3, 1, 9), -Vec3d.UnitZ));
    }

    [Fact]
    public void An_engine_joins_under_a_tank_and_a_tank_on_top()
    {
        Craft craft = OneTank();
        CraftPart[] engine = Hand(Engine);
        var (_, _, below) = Fit.Ends(craft, engine, new Pose(new Vec3d(1, 7, 0), Quatd.Identity)).Single(way => way.target.Way.Y < 0);
        craft.Add(engine, below, 1);
        Near(new Vec3d(0, 10 - Engine.Length, 0), craft.Parts[1].Pose.At, 1e-9);
        Assert.Equal(craft.Parts[0].Id, craft.Parts[1].On);

        var ways = Fit.Ends(craft, Hand(Tank), Pose.Origin).ToList();
        Assert.Equal(2, ways.Count);
        Near(new Vec3d(0, 10 + Tank.Length, 0), ways.Single(way => way.target.Way.Y > 0).fit.Pose.At, 1e-9);
    }

    [Fact]
    public void A_tank_sticks_to_the_side_of_a_tank_at_any_height_and_angle()
    {
        Craft craft = OneTank();
        Vec3d way = new Vec3d(-1, 0, -0.37).Normalized;
        CraftPart side = Stick(craft, craft.Parts[0], Tank, new Vec3d(0, 12.34, 0) - way * 9, way, 1)[0];
        Near(new Vec3d(0, 12.34, 0) - way * 1.6, side.Middle, 1e-9);
        Near(Vec3d.UnitY, side.Up, 1e-9);
        Near(-way, side.Pose.Turn.Rotate(Fit.Front), 1e-9);
    }

    [Fact]
    public void An_engine_sticks_off_center_under_a_tank()
    {
        Craft craft = OneTank();
        CraftPart engine = Stick(craft, craft.Parts[0], Engine, new Vec3d(0.5, 0, 0.2), Vec3d.UnitY, 3)[0];
        Near(new Vec3d(0.5, 10 - Engine.Length, 0.2), engine.Pose.At, 1e-9);
        Near(Vec3d.UnitY, engine.Up, 1e-9);
        Assert.Equal(4, craft.Parts.Count);
    }

    [Fact]
    public void Symmetry_spaces_copies_evenly_and_snapping_rounds_the_angle()
    {
        Craft craft = OneTank();
        Vec3d way = Quatd.FromAxisAngle(Vec3d.UnitY, 4 * Deg).Rotate(Vec3d.UnitZ);
        IReadOnlyList<CraftPart> legs = Stick(craft, craft.Parts[0], Leg, new Vec3d(0, 11.5, 0) - way * 9, way, 4, snap: true);
        Assert.Equal(4, legs.Count);
        Near(new Vec3d(0, 11.5, -0.8 - Leg.Diameter / 2), legs[0].Middle, 1e-9);
        for (int i = 0; i < 4; i++)
            Near(90 * Deg, Vec3d.Angle(legs[i].Pose.Turn.Rotate(Fit.Front), legs[(i + 1) % 4].Pose.Turn.Rotate(Fit.Front)), 1e-9);
        Assert.Single(legs.Select(leg => leg.Set).Distinct());
    }

    [Fact]
    public void What_goes_on_one_side_booster_goes_on_the_other()
    {
        Craft craft = OneTank();
        IReadOnlyList<CraftPart> boosters = Stick(craft, craft.Parts[0], Tank, new Vec3d(9, 11, 0), -Vec3d.UnitX, 2);
        CraftPart[] engine = Hand(Engine);
        Fit fit = Fit.Ends(craft, engine, Pose.Origin).First(way => way.target.Part == boosters[1].Id && way.target.Way.Y < 0).fit;
        IReadOnlyList<CraftPart> engines = craft.Add(engine, fit, 6);
        Assert.Equal(boosters.Select(part => (int?)part.Id), engines.Select(part => part.On));
        Near(-engines[0].Pose.At.X, engines[1].Pose.At.X, 1e-9);

        IReadOnlyList<CraftPart> picked = craft.TakeOff(boosters[0].Id);
        Assert.Equal(2, picked.Count);
        Assert.Single(craft.Parts);

        IReadOnlyList<CraftPart> back = craft.Add(picked, Fit.Loose(picked[0].Pose), 1);
        Assert.Equal(2, back.Count);
        Assert.Equal(back[0].Id, back[1].On);
    }

    [Fact]
    public void Moving_a_part_takes_what_it_holds_and_moves_its_copies()
    {
        Craft craft = OneTank();
        CraftPart booster = Stick(craft, craft.Parts[0], Tank, new Vec3d(9, 11, 0), -Vec3d.UnitX, 2)[0];
        CraftPart leg = Stick(craft, booster, Leg, new Vec3d(9, 11, 0), -Vec3d.UnitX, 1)[0];
        craft.Move(booster.Id, new Pose(booster.Pose.At + new Vec3d(0.5, 1, 0), booster.Pose.Turn));
        Near(leg.Pose.At + new Vec3d(0.5, 1, 0), craft.Find(leg.Id).Pose.At, 1e-9);
        CraftPart other = craft.Together(craft.Find(booster.Id)).Single(part => part.Id != booster.Id);
        Near(new Vec3d(-2.1, booster.Pose.At.Y + 1, 0), other.Pose.At, 1e-9);
    }

    [Theory]
    [InlineData("HP-1")]
    [InlineData("OR-1")]
    public void A_stock_rocket_opens_saves_and_weighs_the_same(string id)
    {
        Rocket rocket = Stock.Build(id);
        Craft craft = CraftFile.FromDesign(Stock.Design(id), Stock, 0);
        Craft read = CraftFile.FromJson(CraftFile.ToJson(craft), Stock);
        Assert.Equal(craft.Parts.Count, read.Parts.Count);
        Assert.Equal(craft.Parts.Count, read.Rocket.Count);
        var sums = new CraftSums(read);
        double full = rocket.Parts.Sum(part => part.Count * (part.Spec.Mass + part.Spec.Propellant + (part.Spec.Shell?.Mass ?? 0)));
        Near(full, sums.Mass, 1e-6);
        Near(new Vec3d(0, sums.Balance.Y, 0), sums.Balance, 1e-9);
        Near(rocket.Stages[0].Engine!.FullThrust(101_325), sums.Thrust, 1e-6);
        Near(Vec3d.UnitY, sums.PushedTo, 1e-9);
        Near(rocket.Shape(0, rocket.HasFairing).CenterOfPressure, sums.AirAt.Y - read.Rocket[0].Pose.At.Y, 0.02);
    }

    [Theory]
    [InlineData("adapter_46_16", "tank_short_46", "tank_short_16")]
    [InlineData("adapter_96_46", "tank_short_96", "tank_short_46")]
    public void AdaptersAreAsWideAsWhatTheyJoin(string adapter, string below, string above)
    {
        PartSpec spec = Stock.Part(adapter);
        Assert.Equal(Stock.Part(below).Diameter, spec.WidthAt(0), 6);
        Assert.Equal(Stock.Part(above).Diameter, spec.WidthAt(spec.Length), 6);
    }

    /// <summary>Getting wider toward the bottom pulls the air's push down there. Getting narrower does the opposite, so that rocket turns over sooner.</summary>
    [Fact]
    public void AnAdapterMovesWhereTheAirPushes()
    {
        Craft Built(params (string id, bool flipped)[] parts)
        {
            var made = new List<CraftPart>();
            double at = 0;
            foreach (var (id, flipped) in parts)
            {
                PartSpec spec = Stock.Part(id);
                Pose pose = flipped ? new Pose(new Vec3d(0, at + spec.Length, 0), Quatd.FromAxisAngle(Vec3d.UnitX, Math.PI)) : new Pose(new Vec3d(0, at, 0), Quatd.Identity);
                made.Add(new CraftPart(made.Count + 1, spec, made.Count == 0 ? null : made.Count, pose, Quatd.Identity, 0));
                at += spec.Length;
            }
            return new Craft("Test", made);
        }
        var wideBelow = new CraftSums(Built(("tank_short_46", false), ("adapter_46_16", false), ("tank_short_16", false), ("nose_ogive_16", false)));
        var wideAbove = new CraftSums(Built(("tank_short_16", false), ("adapter_46_16", true), ("tank_short_46", false)));
        Assert.InRange(wideBelow.AirAt.Y, 5.8, 5.8 + 3.4);
        Assert.True(wideAbove.AirAt.Y > wideAbove.Height, $"{wideAbove.AirAt.Y} of {wideAbove.Height}");
    }
}
