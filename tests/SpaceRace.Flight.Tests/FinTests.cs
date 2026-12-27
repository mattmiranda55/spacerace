using SpaceRace.Flight;
using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

public class FinTests
{
    private static readonly PartSpec Fin = Stock.Part("fin_16"), Coupler = Stock.Part("side_coupler_16"), Tank = Stock.Part("tank_medium_16");

    private static Outline Shape(PartSpec spec) => CraftPart.IsOnSide(spec)
        ? Outline.Box(new Vec3d(-0.3, 0, -spec.Diameter / 2), new Vec3d(0.3, spec.Length, spec.Diameter / 2))
        : Outline.Round((0, spec.Diameter / 2), (spec.Length, spec.Diameter / 2));

    private static CraftPart[] Hand(PartSpec spec) => [new(1, spec, null, Pose.Origin, Quatd.Identity, 0)];

    /// <summary>Parts from the bottom up. With guidance nothing tips it, so tests of the air alone leave that out.</summary>
    private static Craft Stack(params string[] parts)
    {
        var craft = new Craft("Test");
        double height = 0;
        foreach (string id in parts)
        {
            PartSpec spec = Stock.Part(id);
            if (craft.Parts.Count == 0) craft.Add(Hand(spec), Fit.Loose(Pose.Origin), 1);
            else craft.Add(Hand(spec), Fit.Ends(craft, Hand(spec), new Pose(new Vec3d(0, height, 0), Quatd.Identity)).Single(way => way.target.Way.Y > 0 && way.held.Way.Y < 0).fit, 1);
            height += spec.Length;
        }
        return craft;
    }

    /// <summary>Points at the side of a part from one way round, the way the mouse does.</summary>
    private static IReadOnlyList<CraftPart> Stick(Craft craft, CraftPart target, PartSpec spec, double height, Vec3d from, int copies, Quatd? twist = null, bool snap = false)
    {
        Outline.Hit hit = Shape(target.Spec).Cast(target.Pose.Own(target.Pose.At + new Vec3d(0, height, 0) + from * 9), target.Pose.Turn.Inverse.Rotate(-from))!.Value;
        return craft.Add(Hand(spec), Fit.Surface(target, target.Pose.Point(hit.Point), target.Pose.Turn.Rotate(hit.Normal), spec, Shape(spec), twist ?? Quatd.Identity, snap), copies);
    }

    private static Craft Dart(int fins, double cant = 0)
    {
        Craft craft = Stack("engine_sl_16", "tank_medium_16", "nose_blunt_16");
        if (fins > 0) Stick(craft, craft.Parts[1], Fin, 0.05, Vec3d.UnitX, fins, Quatd.FromAxisAngle(Vec3d.UnitZ, cant));
        return craft;
    }

    /// <summary>Coasting straight up at 2 km with the engine off, leaning a little to one side of the wind.</summary>
    private static BuiltFlight Coasting(Craft craft, double lean, double speed = 200)
    {
        var standing = new BuiltFlight(new BuiltRocket(craft), CelestialBody.Earth, GroundSite.Homebase);
        FlightState s = standing.State.Copy();
        s.Phase = FlightPhase.Flying;
        s.Position *= (CelestialBody.Earth.Radius + 2_000) / s.Position.Length;
        s.TurnRate = Vec3d.Zero;
        s.Velocity = CelestialBody.Earth.GroundVelocity(s.Position) + CelestialBody.Up(s.Position) * speed;
        s.Attitude = (s.Attitude * Quatd.FromAxisAngle(Vec3d.UnitX, lean)).Normalized;
        return new BuiltFlight(standing.Built, CelestialBody.Earth, s);
    }

    private static double Lean(Flight f) => Vec3d.Angle(f.Nose, f.SurfaceVelocity) / Deg;

    [Fact]
    public void A_long_fin_pushes_like_a_thin_wing_and_a_short_one_like_a_slender_one()
    {
        var wing = new FinSpec { Span = 1000, RootChord = 1, TipChord = 1, Sweep = 0 };
        Near(2 * Math.PI, wing.Slope(0) / wing.Area, 0.01);
        var strip = new FinSpec { Span = 0.001, RootChord = 1, TipChord = 1, Sweep = 0 };
        Near(Math.PI, strip.Slope(0) / (strip.Span * strip.Span), 0.01);
        // A plain rectangle is pushed a quarter of the way back and halfway out.
        Near(0.25, wing.PushBehindFront, 1e-12);
        Near(500, wing.PushOut, 1e-9);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void Fins_one_by_one_push_like_a_set(int count)
    {
        var design = new DesignSpec
        {
            Id = "test", Name = "Test",
            Stack = [new() { Part = "engine_sl_16" }, new() { Part = "tank_medium_16", Around = [new() { Part = "fin_16", Count = count }] }, new() { Part = "nose_blunt_16" }],
        };
        AeroShape set = Stock.Build(design).Shape(0, false), bare = Stock.Build(new DesignSpec { Id = "bare", Name = "Bare", Stack = [design.Stack[0], new() { Part = "tank_medium_16" }, design.Stack[2]] }).Shape(0, false);
        double one = Fin.Fin!.Slope(0.8) * count / 2 / set.Area;
        Near(one, set.NormalSlope - bare.NormalSlope, 1e-9);

        // One step is too short for it to have turned much, so the turn rate gives the turning force.
        BuiltFlight with = Coasting(CraftFile.FromDesign(design, Stock, 0), 0.1 * Deg), without = Coasting(CraftFile.FromDesign(design, Stock, 0), 0);
        with.Step();
        without.Step();
        double turned = (with.State.TurnRate.X - without.State.TurnRate.X) * with.Mass.PitchInertia / 0.02;
        double pressure = CelestialBody.Earth.Air.Density(2_000) * 200 * 200 / 2;
        double expected = pressure * set.Area * set.NormalSlope * 0.1 * Deg * (set.CenterOfPressure - with.Mass.Center);
        Near(1, Math.Abs(turned / expected), 0.02);
    }

    [Fact]
    public void Without_fins_it_tips_over_and_with_them_it_flies_straight()
    {
        BuiltFlight bare = Coasting(Dart(0), 2 * Deg), finned = Coasting(Dart(4), 2 * Deg);
        double worst = 0;
        for (int i = 0; i < 50 * 5; i++)
        {
            bare.Step();
            finned.Step();
            worst = Math.Max(worst, Lean(finned));
        }
        Assert.True(Lean(bare) > 20, $"{Lean(bare)} degrees over");
        Assert.True(worst < 2.5 && Lean(finned) < 1, $"{worst}, then {Lean(finned)}");
    }

    [Fact]
    public void The_air_marker_is_under_the_balance_point_once_there_are_enough_fins()
    {
        CraftSums bare = new(Dart(0)), finned = new(Dart(4));
        Assert.True(bare.AirAt.Y > bare.Balance.Y, $"{bare.AirAt.Y} above {bare.Balance.Y}");
        Assert.True(finned.AirAt.Y < finned.Balance.Y, $"{finned.AirAt.Y} below {finned.Balance.Y}");
        // It stays with the rocket when that moves.
        Craft moved = Dart(4);
        moved.Shift(new Vec3d(3, 5, 0));
        Near(finned.AirAt + new Vec3d(3, 5, 0), new CraftSums(moved).AirAt, 1e-9);
    }

    [Fact]
    public void It_climbs_off_the_pad_with_nothing_steering()
    {
        // Four aren't enough to the end: the balance point sinks below them as the tank drains.
        Craft craft = Dart(6);
        var f = new BuiltFlight(new BuiltRocket(craft), CelestialBody.Earth, GroundSite.Homebase);
        Assert.False(f.Guided);
        f.NextStage();
        for (int i = 0; i < 50 * 40; i++) f.Step();
        Assert.True(f.Altitude > 5_000, $"{f.Altitude} m");
        Assert.True(Lean(f) < 1 && Vec3d.Angle(f.Nose, CelestialBody.Up(f.State.Position)) < 8 * Deg, $"{Lean(f)} degrees off the wind");
    }

    [Fact]
    public void Fins_stop_a_roll_and_crooked_ones_start_one()
    {
        BuiltFlight rolling = Coasting(Dart(4), 0), crooked = Coasting(Dart(4, 3 * Deg), 0), straight = Coasting(Dart(4), 0);
        rolling.State.TurnRate = new Vec3d(0, 2, 0);
        for (int i = 0; i < 100; i++)
        {
            rolling.Step();
            crooked.Step();
            straight.Step();
        }
        Assert.True(Math.Abs(rolling.State.TurnRate.Y) < 0.5, $"{rolling.State.TurnRate.Y}");
        Assert.True(Math.Abs(crooked.State.TurnRate.Y) > 1, $"{crooked.State.TurnRate.Y}");
        Near(0, straight.State.TurnRate.Y, 1e-3);
    }

    [Fact]
    public void Fins_let_a_tall_rocket_turn_hard_while_it_climbs()
    {
        double Off(int fins)
        {
            var f = new BuiltFlight(new BuiltRocket(Launcher(fins)), CelestialBody.Earth, GroundSite.Homebase);
            f.NextStage();
            for (int i = 0; i < 50 * 20; i++) f.Step(Up);
            for (int i = 0; i < 50 * 20; i++) f.Step(new Leaning(40 * Deg));
            return Vec3d.Angle(f.Nose, f.State.NoseTarget) / Deg;
        }
        Assert.True(Off(0) > 10, $"{Off(0)} degrees off");
        Assert.True(Off(4) < 1, $"{Off(4)} degrees off");
    }

    private static Craft WithBoosters(int copies = 2)
    {
        Craft craft = Stack("engine_sl_16", "tank_long_16", "guidance_16", "nose_blunt_16");
        CraftPart coupler = Stick(craft, craft.Parts[1], Coupler, 2, Vec3d.UnitX, copies)[0];
        CraftPart booster = Stick(craft, coupler, Tank, 0.4, Vec3d.UnitX, 1, snap: true)[0];
        CraftPart[] engine = Hand(Stock.Part("engine_sl_16"));
        craft.Add(engine, Fit.Ends(craft, engine, Pose.Origin).Single(way => way.target.Part == booster.Id && way.target.Way.Y < 0 && way.held.Way.Y > 0).fit, 1);
        return craft;
    }

    [Fact]
    public void A_booster_stands_upright_on_a_side_coupler()
    {
        Craft craft = WithBoosters();
        CraftPart booster = craft.Parts.First(part => part.Spec == Tank);
        Near(0.8 + Coupler.Diameter + 0.8, booster.Middle.X, 1e-9);
        Near(0, booster.Middle.Z, 1e-9);
        Near(Vec3d.UnitY, booster.Up, 1e-9);
        Assert.Equal(2, craft.Parts.Count(part => part.Spec == Tank));
    }

    [Fact]
    public void Snapping_puts_a_booster_straight_out_from_its_coupler()
    {
        Craft craft = Stack("tank_long_16");
        CraftPart coupler = Stick(craft, craft.Parts[0], Coupler, 2, Vec3d.UnitX, 1)[0];
        // The model's edges wrap round the booster, so the mouse lands a little past where the two meet.
        var face = new Vec3d(coupler.Split.At.X + 0.03, 2.2, 0.17);
        Fit loose = Fit.Surface(coupler, face, coupler.Split.Way, Tank, Shape(Tank), Quatd.Identity, false), snapped = Fit.Surface(coupler, face, coupler.Split.Way, Tank, Shape(Tank), Quatd.Identity, true);
        Near(0.17, loose.Pose.At.Z, 1e-9);
        Near(0, snapped.Pose.At.Z, 1e-9);
        Near(coupler.Split.At.X + 0.8, snapped.Pose.At.X, 1e-9);
        Near(loose.Pose.At.Y, snapped.Pose.At.Y, 1e-9);
    }

    [Fact]
    public void Side_couplers_stage_after_their_boosters_with_the_middle_engine()
    {
        var staging = new Staging(WithBoosters());
        Assert.Equal(3, staging.Sections.Count);
        Assert.Equal(2, staging.Stages.Count);
        Assert.Equal("engine_sl_16", Assert.Single(staging.Stages[0]).Spec.Id);
        Assert.Equal(new[] { "engine_sl_16", "side_coupler_16" }, staging.Stages[1].Select(item => item.Spec.Id).OrderBy(id => id));
        Assert.All(staging.Stages.SelectMany(stage => stage).Where(item => item.Spec == Coupler), item => Assert.Equal(2, item.Parts.Count));
    }

    [Fact]
    public void Boosters_go_out_to_their_sides_and_leave_the_couplers_behind()
    {
        var f = new BuiltFlight(new BuiltRocket(WithBoosters()), CelestialBody.Earth, GroundSite.Homebase);
        f.NextStage();
        Assert.Equal(2, f.EnginesLit);
        for (int i = 0; i < 50 * 10; i++) f.Step(Up);
        Assert.Empty(f.Pieces);
        f.NextStage();
        Assert.Equal(1, f.EnginesLit);
        Assert.Equal(2, f.Pieces.Count);
        for (int i = 0; i < f.Built.Parts.Count; i++)
            if (f.Built.Parts[i].Spec == Coupler) Assert.True(f.Has(i) && !f.Pieces.Any(piece => piece.Has(i)));
        Vec3d right = f.State.Attitude.Rotate(Vec3d.UnitX);
        double[] ways = f.Pieces.Select(piece => Vec3d.Dot(piece.State.Velocity - f.State.Velocity, right)).OrderBy(way => way).ToArray();
        Assert.True(ways[0] < -0.6 && ways[1] > 0.6, $"{ways[0]}, {ways[1]}");
        for (int i = 0; i < 50 * 3; i++) f.Step(Up);
        Assert.True(Vec3d.Angle(f.Nose, CelestialBody.Up(f.State.Position)) < 2 * Deg);
    }

    [Fact]
    public void A_fin_on_a_side_coupler_stays_with_it()
    {
        Craft craft = Stack("tank_long_16");
        CraftPart coupler = Stick(craft, craft.Parts[0], Coupler, 2, Vec3d.UnitX, 1)[0];
        craft.Add(Hand(Fin), Fit.Surface(coupler, coupler.Split.At, coupler.Split.Way, Fin, Shape(Fin), Quatd.Identity, false), 1);
        Assert.Equal(1, new Sections(craft.Rocket).Count);
    }

    [Fact]
    public void Fins_and_couplers_are_saved()
    {
        Craft craft = WithBoosters();
        Stick(craft, craft.Parts.First(part => part.Spec == Tank), Fin, 1, Vec3d.UnitX, 3);
        Craft read = CraftFile.FromJson(CraftFile.ToJson(craft), Stock);
        Assert.Equal(craft.Parts.Select(part => (part.Spec.Id, part.On)), read.Parts.Select(part => (part.Spec.Id, part.On)));
        Assert.Equal(6, read.Parts.Count(part => part.Spec == Fin));
    }

    private static Craft Launcher(int fins)
    {
        Craft craft = CraftFile.FromDesign(Stock.Design("OR-1"), Stock, 0);
        if (fins > 0) Stick(craft, craft.Parts.Where(part => part.Spec.Kind == PartKind.Tank).OrderBy(part => part.Pose.At.Y).First(), Fin, 0.05, new Vec3d(1, 0, 1).Normalized, fins);
        return craft;
    }

    private static readonly IPilot Up = new Leaning(0);

    private sealed class Leaning : IPilot
    {
        private readonly double _angle;
        public Leaning(double angle) => _angle = angle;
        public void Fly(Flight f) => f.State.NoseTarget = CelestialBody.Up(f.State.Position) * Math.Cos(_angle) + CelestialBody.East(f.State.Position) * Math.Sin(_angle);
    }
}
