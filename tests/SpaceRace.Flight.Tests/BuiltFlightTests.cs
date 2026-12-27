using SpaceRace.Flight;
using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

public class BuiltFlightTests
{
    private static BuiltRocket FromStock(string id) => new(CraftFile.FromDesign(Stock.Design(id), Stock, 3));

    /// <summary>Parts from the bottom up, on the center line.</summary>
    private static Craft Stack(params string[] parts)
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

    /// <summary>The same with more parts on the sides: what holds each, and where its bottom goes.</summary>
    private static Craft With(Craft craft, params (string part, int on, Vec3d at)[] more)
    {
        var parts = craft.Parts.ToList();
        foreach (var (part, on, at) in more) parts.Add(new CraftPart(parts.Count + 1, Stock.Part(part), on, new Pose(at, Quatd.Identity), Quatd.Identity, 0));
        return new Craft(craft.Name, parts);
    }

    private static Craft WithBoosters(bool both = true)
    {
        Craft core = Stack("engine_sl_16", "tank_medium_16", "guidance_16", "nose_blunt_16");
        (string, int, Vec3d)[] one = { ("tank_short_16", 2, new Vec3d(1.6, 1.4, 0)), ("engine_sl_16", 5, new Vec3d(1.6, 0, 0)) };
        (string, int, Vec3d)[] other = { ("tank_short_16", 2, new Vec3d(-1.6, 1.4, 0)), ("engine_sl_16", 7, new Vec3d(-1.6, 0, 0)) };
        return With(core, both ? one.Concat(other).ToArray() : one);
    }

    private static BuiltFlight OnPad(Craft craft, CelestialBody? body = null) => new(new BuiltRocket(craft), body ?? CelestialBody.Earth, GroundSite.Homebase);

    /// <summary>Already in the air, high enough that nothing hits the ground.</summary>
    private static BuiltFlight InAir(Craft craft, CelestialBody body, double altitude = 200_000)
    {
        BuiltFlight standing = OnPad(craft, body);
        FlightState s = standing.State.Copy();
        s.Phase = FlightPhase.Flying;
        s.Position *= (body.Radius + altitude) / s.Position.Length;
        s.TurnRate = Vec3d.Zero;
        return new BuiltFlight(standing.Built, body, s);
    }

    private static Vec3d Spin(Flight f) => f.State.Attitude.Rotate(f.Mass.Inertia.Times(f.State.TurnRate));

    private static double Tilt(Flight f) => Vec3d.Angle(f.Nose, CelestialBody.Up(f.State.Position)) / Deg;

    private sealed class Pointing : IPilot
    {
        private readonly Func<Flight, Vec3d> _way;
        public Pointing(Func<Flight, Vec3d> way) => _way = way;
        public void Fly(Flight f) => f.State.NoseTarget = _way(f);
    }

    private static readonly IPilot StraightUp = new Pointing(f => CelestialBody.Up(f.State.Position));

    [Theory]
    [InlineData("OR-1")]
    [InlineData("HP-1")]
    public void AStockDesignWeighsTheSameBuiltFromParts(string id)
    {
        Rocket stock = Stock.Build(id);
        MassProperties a = stock.Mass(0, stock.HasFairing, stock.FullTanks()), b = OnPad(CraftFile.FromDesign(Stock.Design(id), Stock, 3)).Mass;
        Near(a.Mass, b.Mass, 1e-9);
        // The built one counts from its lowest point, and the stock one from the bottom of its engine.
        Near(a.Center - stock.Foot(0, stock.Legs(0)!.UnfoldTime == 0), b.Center, 1e-9);
        Near(0, b.Balance.X, 1e-9);
        Near(0, b.Balance.Z, 1e-9);
        // The stock one takes legs as a thin ring, without their own length.
        Assert.InRange(b.PitchInertia / a.PitchInertia, 0.999, 1.015);
        Assert.InRange(b.RollInertia / a.RollInertia, 0.99, 1.03);
    }

    [Fact]
    public void AStockDesignFliesTheSameBuiltFromParts()
    {
        var stock = new Flight(Stock.Build("OR-1"), CelestialBody.Earth, GroundSite.Homebase);
        var built = new BuiltFlight(FromStock("OR-1"), CelestialBody.Earth, GroundSite.Homebase);
        var pilot = new Pointing(f =>
        {
            Vec3d up = CelestialBody.Up(f.State.Position);
            return up + CelestialBody.East(f.State.Position) * Math.Clamp((f.State.Time - 10) / 60, 0, 1);
        });
        stock.Ignite();
        built.Ignite();
        for (int i = 0; i < 50 * 45; i++)
        {
            stock.Step(pilot);
            built.Step(pilot);
        }
        Assert.True(stock.Altitude > 8_000, $"only {stock.Altitude:F0} m up");
        Near(stock.State.Velocity, built.State.Velocity, 0.5);
        Near(stock.PointAt(0), built.PointAt(0), 5);
        stock.CutOff();
        built.CutOff();
        stock.Separate();
        built.NextStage();
        Near(stock.Mass.Mass, built.Mass.Mass, 1);
        Near(stock.Dropped!.Mass.Mass, built.Pieces.Single().Mass.Mass, 1);
    }

    [Fact]
    public void ThreeEnginesPushThreeTimesAsHardAndShareOneSupply()
    {
        BuiltFlight f = OnPad(WithBoosters());
        f.NextStage();
        Near(90_000, f.RatedPush, 1e-6);
        Assert.Equal(3, f.EnginesLit);
        double before = f.State.Propellant.Sum();
        for (int i = 0; i < 500; i++) f.Step(StraightUp);
        Near(3 * Stock.Part("engine_sl_16").Engine!.MassFlow * 10, before - f.State.Propellant.Sum(), 0.01);
        Near(0, f.Mass.Balance.X, 1e-9);
        Assert.True(Tilt(f) < 0.5, $"{Tilt(f)} degrees over");
        Assert.True(f.Altitude > 200);
    }

    [Fact]
    public void ALopsidedRocketFallsOverWithoutSteering()
    {
        BuiltFlight f = OnPad(With(Stack("engine_sl_16", "tank_medium_16", "nose_blunt_16"), ("tank_short_16", 2, new Vec3d(1.6, 2, 0))));
        Assert.True(f.Mass.Balance.X > 0.3);
        Assert.False(f.Guided);
        f.NextStage();
        for (int i = 0; i < 25; i++) f.Step(StraightUp);
        // The push is left of the weight, so the nose goes right.
        Vec3d nose = f.State.Attitude.Rotate(Vec3d.UnitY), right = CelestialBody.East(f.State.Position);
        Assert.True(Vec3d.Dot(nose, right) > 0.1, $"{Vec3d.Dot(nose, right)}");
    }

    [Fact]
    public void ALittleOffBalanceTheEngineHoldsItUp()
    {
        BuiltFlight f = OnPad(With(Stack("engine_sl_16", "tank_medium_16", "guidance_16", "nose_blunt_16"), ("lander_leg_16", 2, new Vec3d(0.95, 1.6, 0))));
        f.NextStage();
        for (int i = 0; i < 1000; i++) f.Step(StraightUp);
        Assert.True(Tilt(f) < 3, $"{Tilt(f)} degrees over");
        Assert.True(f.Altitude > 500);
    }

    [Fact]
    public void SpinStaysTheSameForAnyShape()
    {
        BuiltFlight f = InAir(WithBoosters(false), Bare);
        f.State.TurnRate = new Vec3d(0.4, 0.7, -0.3);
        Assert.True(Math.Abs(f.Mass.Inertia.XY) > 100);
        Vec3d before = Spin(f);
        for (int i = 0; i < 3000; i++) f.Step();
        Near(before, Spin(f), before.Length * 1e-6);
    }

    [Fact]
    public void PartingKeepsMomentumAndSpin()
    {
        BuiltFlight f = InAir(Stack("engine_sl_16", "tank_medium_16", "decoupler_16", "engine_vac_16", "tank_short_16", "guidance_16"), Bare);
        f.State.TurnRate = new Vec3d(0.1, 0.05, -0.2);
        f.NextStage();
        f.CutOff();
        MassProperties whole = f.Mass;
        Vec3d moving = f.State.Velocity * whole.Mass, at = f.State.Position, spin = Spin(f), speed = f.State.Velocity;
        f.NextStage();
        BuiltFlight gone = f.Pieces.Single();
        Near(whole.Mass, f.Mass.Mass + gone.Mass.Mass, 1e-9);
        Near(moving, f.State.Velocity * f.Mass.Mass + gone.State.Velocity * gone.Mass.Mass, 1e-3);
        Near(at, (f.State.Position * f.Mass.Mass + gone.State.Position * gone.Mass.Mass) / whole.Mass, 1e-6);
        Vec3d after = new[] { f, gone }.Aggregate(Vec3d.Zero, (sum, piece) => sum + Spin(piece)
            + Vec3d.Cross(piece.State.Position - at, piece.State.Velocity - speed) * piece.Mass.Mass);
        Near(spin, after, spin.Length * 1e-6);
        Assert.True(Vec3d.Dot(f.State.Velocity - gone.State.Velocity, f.Nose) > 0.9);
    }

    [Fact]
    public void StagesGoInThePlayersOrder()
    {
        BuiltFlight f = InAir(CraftFile.FromDesign(Stock.Design("OR-1"), Stock, 3), Bare);
        f.NextStage();
        Assert.Equal(9, f.EnginesLit);
        Assert.Empty(f.Pieces);
        f.NextStage();
        Assert.Single(f.Pieces);
        while (f.Parting) f.Step();
        Assert.Equal(1, f.EnginesLit);
        double heavy = f.Mass.Mass;
        f.NextStage();
        Near(260, heavy - f.Mass.Mass, 1e-9);
        f.NextStage();
        Assert.Equal(2, f.Pieces.Count);
        Near(130, f.Mass.Mass, 1e-9);
        Assert.False(f.State.EngineOn);
        f.NextStage();
        Assert.Equal(4, f.State.NextStage);
    }

    [Fact]
    public void AnEngineUnderADecouplerWaitsForIt()
    {
        Craft craft = Stack("engine_sl_16", "tank_medium_16", "decoupler_16", "engine_vac_16", "tank_short_16", "guidance_16");
        var staging = new Staging(craft);
        StageItem upper = staging.Stages[1].Single(item => item.Spec.Engine != null);
        craft.Arrange(staging.WithItemAlone(upper, 1));
        BuiltFlight f = InAir(craft, Bare);
        f.NextStage();
        f.NextStage();
        Assert.Equal(1, f.EnginesLit);
        Assert.True(f.Burns(0));
        f.NextStage();
        Assert.False(f.Burns(3));
        while (f.Parting) f.Step();
        Assert.True(f.Burns(3));
        Assert.False(f.Pieces.Single().State.EngineOn);
    }

    [Fact]
    public void EachSectionBurnsOnlyItsOwnPropellant()
    {
        BuiltFlight f = InAir(Stack("engine_sl_16", "tank_short_16", "decoupler_16", "engine_vac_16", "tank_short_16", "guidance_16"), Bare);
        f.NextStage();
        for (int i = 0; i < 50 * 80; i++) f.Step(StraightUp);
        Assert.False(f.State.EngineOn);
        Assert.Contains(f.Events, e => e.Kind == FlightEventKind.OutOfPropellant);
        Near(590, f.State.Propellant.Sum(), 1e-9);
        f.NextStage();
        while (f.Parting) f.Step();
        Assert.True(f.State.EngineOn);
        Near(1, f.State.Throttle, 0);
    }

    [Fact]
    public void ADroppedBoosterFallsAndCrashesWhileTheRestFliesOn()
    {
        var launch = new BuiltLaunch(new BuiltRocket(Stack("engine_sl_16", "tank_short_16", "decoupler_16", "engine_vac_16", "tank_short_16", "guidance_16", "nose_blunt_16")), CelestialBody.Earth, GroundSite.Homebase, GroundSite.LandingPad);
        launch.Rocket.NextStage();
        for (int i = 0; i < 50 * 10; i++) launch.Step();
        launch.Rocket.NextStage();
        for (int i = 0; i < 50 * 60; i++) launch.Step();
        Assert.Equal(FlightPhase.Crashed, launch.Pieces.Single().State.Phase);
        Assert.Equal(FlightPhase.Flying, launch.Rocket.State.Phase);
        Near(launch.Time, launch.Rocket.State.Time, 1e-6);
    }

    [Fact]
    public void TooHeavyItStaysOnThePad()
    {
        BuiltFlight f = OnPad(Stack("engine_sl_16", "tank_long_16", "tank_long_16", "guidance_16"));
        f.NextStage();
        for (int i = 0; i < 500; i++) f.Step(StraightUp);
        Assert.Equal(FlightPhase.Grounded, f.State.Phase);
        Near(0, f.FootAltitude, 1e-6);
        Assert.True(f.State.EngineOn);
    }

    [Fact]
    public void ItCarriesOnFromASavedMoment()
    {
        BuiltFlight one = OnPad(WithBoosters());
        one.NextStage();
        for (int i = 0; i < 300; i++) one.Step(StraightUp);
        var other = new BuiltFlight(one.Built, one.Body, one.State);
        for (int i = 0; i < 300; i++)
        {
            one.Step(StraightUp);
            other.Step(StraightUp);
        }
        Assert.Equal(one.State.Position, other.State.Position);
        Assert.Equal(one.State.Attitude, other.State.Attitude);
    }

    [Fact]
    public void TheAirPushesOnEachColumnWhereItIs()
    {
        BuiltFlight f = InAir(WithBoosters(false), CelestialBody.Earth, 2_000);
        f.State.Velocity = CelestialBody.Earth.GroundVelocity(f.State.Position) + f.Nose * 200;
        for (int i = 0; i < 25; i++) f.Step();
        // The side tank's blunt top drags its side back, so the nose turns that way.
        Assert.True(f.State.TurnRate.Z < -0.001, $"{f.State.TurnRate}");
    }

    [Fact]
    public void ItLandsOnItsLegs()
    {
        BuiltFlight f = OnPad(CraftFile.FromDesign(Stock.Design("HP-1"), Stock, 3));
        FlightState s = f.State.Copy();
        s.Phase = FlightPhase.Flying;
        s.Position += CelestialBody.Up(s.Position) * 2;
        var falling = new BuiltFlight(f.Built, f.Body, s);
        for (int i = 0; i < 100; i++) falling.Step(StraightUp);
        Assert.Equal(FlightPhase.Grounded, falling.State.Phase);
        Assert.Contains(falling.Events, e => e.Kind == FlightEventKind.Landed);
        Near(0, falling.FootAltitude, 1e-6);
    }

    [Fact]
    public void EnginesOnTheSidesStopARoll()
    {
        BuiltFlight f = InAir(WithBoosters(), Bare);
        f.NextStage();
        f.State.TurnRate = new Vec3d(0, 0.5, 0);
        for (int i = 0; i < 100; i++) f.Step(StraightUp);
        Near(0, f.State.TurnRate.Y, 0.01);
        Assert.True(Tilt(f) < 1, $"{Tilt(f)} degrees over");
    }

    [Fact]
    public void BoostersOnSidewaysDecouplersGoOutToTheirSides()
    {
        Craft core = Stack("engine_sl_16", "tank_long_16", "guidance_16", "nose_blunt_16");
        var parts = core.Parts.ToList();
        foreach (int side in new[] { 1, -1 })
        {
            Quatd turn = Quatd.FromAxisAngle(Vec3d.UnitZ, -side * Math.PI / 2);
            int id = parts.Count + 1;
            parts.Add(new CraftPart(id, Stock.Part("decoupler_16"), 2, new Pose(new Vec3d(0.8 * side, 3, 0), turn), turn, 1));
            parts.Add(new CraftPart(id + 1, Stock.Part("tank_short_16"), id, new Pose(new Vec3d(2.1 * side, 2.2, 0), Quatd.Identity), Quatd.Identity, 2));
            parts.Add(new CraftPart(id + 2, Stock.Part("engine_sl_16"), id + 1, new Pose(new Vec3d(2.1 * side, 0.8, 0), Quatd.Identity), Quatd.Identity, 3));
        }
        BuiltFlight f = InAir(new Craft("Boosters", parts), Bare);
        Assert.Equal(3, f.Built.Sections.Count);
        while (f.Pieces.Count == 0) f.NextStage();
        Assert.Equal(2, f.Pieces.Count);
        Vec3d right = f.State.Attitude.Rotate(Vec3d.UnitX);
        double[] ways = f.Pieces.Select(piece => Vec3d.Dot(piece.State.Velocity - f.State.Velocity, right)).OrderBy(way => way).ToArray();
        Assert.True(ways[0] < -0.8 && ways[1] > 0.8, $"{ways[0]}, {ways[1]}");
        Assert.True(f.Has(0) && !f.Pieces[0].Has(0));
    }

    [Fact]
    public void WhatHoldsItUpStaysOnThePad()
    {
        BuiltFlight f = OnPad(Stack("tank_short_16", "decoupler_16", "engine_sl_16", "tank_short_16", "guidance_16"));
        while (f.Pieces.Count == 0) f.NextStage();
        for (int i = 0; i < 200; i++)
        {
            f.Step(StraightUp);
            f.Pieces[0].Step();
        }
        Assert.Equal(FlightPhase.Flying, f.State.Phase);
        Assert.True(f.FootAltitude > 20);
        Assert.Equal(FlightPhase.Grounded, f.Pieces[0].State.Phase);
        Near(0, f.Pieces[0].FootAltitude, 1e-6);
    }

    [Fact]
    public void ThePiecesAreDrawnWhereTheyWereBeforeTheyParted()
    {
        var clock = new BuiltClock(new BuiltLaunch(FromStock("OR-1"), CelestialBody.Earth, GroundSite.Homebase, GroundSite.LandingPad));
        clock.Launch.Rocket.NextStage();
        clock.Advance(10.013);
        Placement before = clock.Of(0);
        clock.Launch.Rocket.NextStage();
        Near(before.Base, clock.Of(1).Base, 0);
        clock.Advance(0.01);
        Near(clock.Of(0).Base, clock.Of(1).Base, 0.1);
    }
}
