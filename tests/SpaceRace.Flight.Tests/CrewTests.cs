using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The crew launcher, and the tower its crew goes up.</summary>
public class CrewTests
{
    [Fact]
    public void TheWalkwayIsAStepAboveTheCapsulesFloor()
    {
        Rocket rocket = Stock.Build(RocketPlan.Crew);
        Rocket.PlacedPart capsule = rocket.Parts.Single(p => p.Spec.Seats > 0);
        // The cabin's floor is this far up the part in art/crew-cabin.
        Near(CrewTower.Small().Floor - CrewTower.StepDown, capsule.Bottom + 0.45, 0.001);
        Assert.True(rocket.Crewed);
        Assert.False(Stock.Build(RocketPlan.Medium).Crewed);
    }

    [Fact]
    public void TheCapsuleGetsToOrbitAndTheBoosterComesHome()
    {
        var m = new Mission(Stock.Build(RocketPlan.Crew), CelestialBody.Earth, GroundSite.Homebase, GroundSite.LandingPad) { Autopilot = true };
        double hardest = 0;
        while (m.Time < 900 && !(m.SatelliteInOrbit && m.BoosterLanded) && m.Upper.State.Phase != FlightPhase.Crashed)
        {
            m.Step();
            if (m.Upper.State.EngineOn) hardest = Math.Max(hardest, m.Upper.Read().ThrustAcceleration.Length / Constants.StandardGravity);
        }
        Assert.True(m.SatelliteInOrbit, $"{m.Upper.Events[^1].Kind}, top {Ascent.Apoapsis(m.Upper):F0}, bottom {Ascent.Periapsis(m.Upper):F0}");
        Assert.True(m.BoosterLanded, $"{m.Booster?.Events[^1].Kind} {m.Booster?.Events[^1].Detail}");
        BoosterHandTests.Gentle(m.Booster!);
        Assert.True(BoosterTests.FromPad(m.Booster!) < 7);
        Assert.InRange(hardest, 2, 6);
    }

    [Fact]
    public void TheLiftShutsItsDoorsRidesUpAndOpensThem()
    {
        var lift = new Lift(59.6);
        Assert.True(lift.Waiting);
        lift.Send(true);
        double seconds = 0, fastest = 0, before = 0;
        while (!lift.Waiting)
        {
            double open = lift.Open, went = lift.Advance(0.02);
            if (went != 0) Near(0, open, 0.02);
            Near(lift.Height - before, went, 1e-9);
            before = lift.Height;
            fastest = Math.Max(fastest, lift.Speed);
            // It can't be sent back halfway.
            if (lift.Moving) lift.Send(false);
            Assert.True((seconds += 0.02) < 30);
        }
        Near(59.6, lift.Height, 1e-9);
        Near(Lift.TopSpeed, fastest, 0.01);
        Assert.InRange(seconds, 15, 19);
    }

    [Fact]
    public void TheDoorsOpenAgainForSomeoneBetweenThem()
    {
        var lift = new Lift(59.6);
        lift.Send(true);
        lift.Advance(0.5);
        lift.Reopen();
        lift.Advance(1);
        Assert.True(lift.Waiting);
        Near(0, lift.Height, 0);
        // On its way it's too late.
        lift.Send(true);
        lift.Advance(Lift.DoorTime + 1);
        lift.Reopen();
        Assert.True(lift.Up);
    }

    [Fact]
    public void TheLiftStopsGentlyAtAnyFrameRate()
    {
        foreach (double frame in new[] { 1 / 240.0, 1 / 60.0, 1 / 13.0 })
        {
            var lift = new Lift(59.6);
            lift.Put(true);
            lift.Send(false);
            double last = 0;
            while (lift.Moving)
            {
                last = lift.Speed;
                lift.Advance(frame);
                Assert.InRange(lift.Height, 0, 59.6);
            }
            Assert.InRange(last, -0.5, 0);
        }
    }

    [Fact]
    public void TheHoodFoldsBeforeTheArmMovesAndBothAreDoneBeforeLiftoff()
    {
        var tower = CrewTower.Small();
        Assert.True(tower.Docked);
        double seconds = 0;
        while (tower.Away < 1)
        {
            tower.MoveArm(0.05, true);
            seconds += 0.05;
            if (tower.Away > 0) Near(1, tower.Folded, 1e-9);
        }
        Assert.True(seconds < tower.CountFrom - 1);
        while (!tower.Docked) tower.MoveArm(0.05, false);
        Near(0, tower.Away, 1e-9);
    }

    [Fact]
    public void KnowsWhereSomeoneOnTheTowerStands()
    {
        var tower = CrewTower.Small();
        var (along, up, aside) = tower.Seen(tower.OnSite(12, 3, -2));
        Near(12, along, 1e-9);
        Near(3, up, 1e-9);
        Near(-2, aside, 1e-9);
        // North and a little west of the rocket.
        Vec3d foot = tower.OnSite(20, 0, 0);
        Assert.True(foot.Z > 15 && foot.X < 0);

        Vec3d cab = tower.OnSite(tower.LiftAlong, 0, 0);
        Assert.True(tower.InCab(cab));
        Assert.False(tower.InCab(cab + Vec3d.UnitY * tower.Floor));
        Assert.False(tower.AtDoors(tower.OnSite(17.8, 0, 0)));
        Assert.True(tower.AtDoors(tower.OnSite(17.8, tower.Floor, 0)));
        Assert.Null(tower.AtDoors(tower.OnSite(12, tower.Floor, 0)));
        Assert.True(tower.AtHatch(tower.OnSite(3, tower.Floor, 0)));
        Assert.False(tower.AtHatch(tower.OnSite(8, tower.Floor, 0)));
        tower.Put(true);
        Assert.False(tower.AtHatch(tower.OnSite(3, tower.Floor, 0)));
    }

    [Fact]
    public void TheHeavyPadsWalkwayEndsAtTheLargeShipsDoor()
    {
        var tower = CrewTower.Heavy();
        var rocket = new BuiltRocket(CraftFile.FromDesign(Stock.Design(RocketPlan.Heavy), Stock, 3));
        Assert.True(tower.Reaches(rocket));
        Assert.False(CrewTower.Small().Reaches(rocket));
        // The door is this way in the part's model, and the end of the walkway is this way from the rocket.
        double door = -24.375 * Constants.Degree, way = tower.DoorTurn * Constants.Degree;
        var flight = new BuiltFlight(rocket, CelestialBody.Earth, LaunchPad.Raised.Site);
        Vec3d faces = flight.State.Attitude.Rotate(new Vec3d(-Math.Cos(door), 0, Math.Sin(door)));
        Vec3d end = tower.OnSite(Math.Cos(way), 0, Math.Sin(way)), at = flight.State.Position;
        Near(end.X, Vec3d.Dot(faces, CelestialBody.East(at)), 0.001);
        Near(end.Z, Vec3d.Dot(faces, CelestialBody.North(at)), 0.001);
    }

    [Fact]
    public void TheHeavyPadsLiftOpensToOneSide()
    {
        var tower = CrewTower.Heavy();
        Assert.True(tower.InCab(tower.OnSite(tower.LiftAlong, tower.LowStop, tower.LiftAside)));
        Assert.False(tower.AtDoors(tower.OnSite(tower.LiftAlong, tower.LowStop, -2.9)));
        Assert.True(tower.AtDoors(tower.OnSite(tower.LiftAlong, tower.Floor, -2.9)));
        Assert.Null(tower.AtDoors(tower.OnSite(tower.LiftAlong, tower.Floor, 2.9)));
        Vec3d ahead = new Vec3d(Math.Sin(tower.IntoLift), 0, Math.Cos(tower.IntoLift));
        Assert.True(Vec3d.Dot(ahead, tower.AtLift(1, 0, 0) - tower.AtLift(0, 0, 0)) > 0.99);
    }

    [Fact]
    public void SomeoneInTheLiftRidesAlongWithItsFloor()
    {
        var lift = new Lift(59.6);
        var floor = new Floor(() => lift.Height);
        var walker = new Walker(floor, new Vec3d(0, 0.01, 0), 0);
        for (int i = 0; i < 30; i++) walker.Advance(1 / 60.0, 0, 0, false, false);
        lift.Send(true);
        while (!lift.Waiting)
        {
            walker.Carry(Vec3d.UnitY * lift.Advance(1 / 60.0));
            walker.Advance(1 / 60.0, 0, 0, false, false);
            Assert.True(walker.OnGround);
            Near(lift.Height, walker.Feet.Y, 0.03);
            Near(0, walker.Smoothing, 0.02);
        }
    }

    /// <summary>A flat floor that goes up and down.</summary>
    private sealed class Floor : ISolids
    {
        private readonly Func<double> _height;
        public Floor(Func<double> height) { _height = height; }
        public Touch? Sweep(Vec3d feet, Vec3d direction, double distance)
        {
            if (direction.Y >= 0) return null;
            double far = (feet.Y - _height()) / -direction.Y;
            return far >= -0.01 && far <= distance ? new Touch(Math.Max(far, 0), Vec3d.UnitY) : null;
        }
        public Touch? Under(Vec3d point, double reach) => point.Y >= _height() && point.Y - _height() <= reach ? new Touch(point.Y - _height(), Vec3d.UnitY) : null;
        public Vec3d WayOut(Vec3d feet) => feet.Y < _height() ? Vec3d.UnitY * (_height() - feet.Y) : Vec3d.Zero;
        public bool Allows(Vec3d feet) => true;
    }

    private static Mission InOrbit()
    {
        var m = new Mission(Stock.Build(RocketPlan.Crew), CelestialBody.Earth, GroundSite.Homebase, GroundSite.LandingPad) { Autopilot = true };
        while (!m.SatelliteInOrbit && m.Time < 900) m.Step();
        Assert.True(m.CanComeHome);
        return m;
    }

    private static Mission Falling(double altitude)
    {
        Mission m = InOrbit();
        m.ComeHome(true);
        while (m.Upper.State.Phase == FlightPhase.Flying && m.Upper.Altitude > altitude) Skip(m);
        return m;
    }

    private static void Skip(Mission m)
    {
        if (m.Home is { Now: WayHome.Step.Wait, BurnsAt: double at } && m.Time < at - 120 && m.Upper.CanCoast(10)) m.Upper.Coast(10);
        m.Upper.Step(m.Home ?? (IPilot)m.Hands);
    }

    [Fact]
    public void TheCapsuleDropsItsTrunkAndComesDownInTheSeaNearHome()
    {
        Mission m = InOrbit();
        m.ComeHome(true);
        Flight capsule = m.Upper;
        double from = m.Time, load = 0;
        while (capsule.State.Phase == FlightPhase.Flying)
        {
            Skip(m);
            Assert.True(capsule.State.Time < from + 3_600, "It takes more than an hour.");
            if (m.Home!.Now != WayHome.Step.Fall || capsule.UnderParachutes) continue;
            load = Math.Max(load, capsule.Read().AirAcceleration.Length / Constants.StandardGravity);
            if (capsule.Altitude < 60_000) Assert.InRange(Vec3d.Angle(-capsule.Nose, capsule.SurfaceVelocity) / Deg, 5, 30);
        }
        Assert.Equal(capsule.Rocket.Stages.Count - 1, capsule.State.Stage);
        Assert.InRange((CelestialBody.Earth.PointAbove(GroundSite.Splashdown, 0, capsule.State.Time) - capsule.State.Position).Length, 0, 2_000);
        Assert.InRange(load, 1, 5);
        Assert.Equal(FlightPhase.Grounded, capsule.State.Phase);
        Assert.InRange(capsule.Touch.down, 6, 10);
        Assert.InRange(capsule.State.DroguesOutAt, 0, capsule.State.MainsOutAt - 10);
        Assert.Contains(new Timeline(Array.Empty<Milestone>()).Happened(capsule, null), m => m.Name == Timeline.Splashdown);
        // It goes under and comes back up, and nothing lights its engines.
        double lowest = 0, highest = -9;
        for (int i = 0; i < 1_500; i++)
        {
            m.Step();
            double bottom = capsule.Body.Altitude(capsule.PointAt(capsule.Rocket.Stages[^1].Bottom));
            lowest = Math.Min(lowest, bottom);
            if (i > 1_000) highest = Math.Max(highest, bottom);
        }
        Assert.InRange(lowest, -4, -1);
        Assert.InRange(highest, -0.6, 0.1);
        Assert.False(capsule.State.EngineOn);
    }

    /// <summary>What the screens say has to be what happens.</summary>
    [Fact]
    public void TheScreensFollowTheFlightUpAndHome()
    {
        var m = new Mission(Stock.Build(RocketPlan.Crew), CelestialBody.Earth, GroundSite.Homebase, GroundSite.LandingPad) { Autopilot = true };
        var screens = new CrewReadout(m.Upper);
        void Watch() => screens.Watch(new Aboard { Home = m.Home, Seated = true, Stowed = true });
        Watch();
        Assert.Equal("On the pad", screens.Phase);
        Assert.Equal(1, screens.Felt);
        Assert.Equal(new[] { true, true, true, false }, screens.Checklist.Take(4).Select(step => step.Done));
        double most = 0;
        while (!m.SatelliteInOrbit && m.Time < 900) { m.Step(); Watch(); most = Math.Max(most, screens.Felt); }
        Assert.InRange(most, 3, 5);
        Assert.Equal(("Orbit", "Going home"), (screens.Phase, screens.ListTitle));
        Assert.InRange(screens.Felt, 0, 0.01);
        Assert.Equal(3, screens.Checklist.Count(step => step.Done));

        m.ComeHome(true);
        Skip(m); Watch();
        NextBurn burn = screens.Burn!.Value;
        double? enters = new Route(m.Upper, burn).EntersAt;
        Assert.NotNull(enters);
        Assert.True(burn.Home && burn.At < enters);
        int done = 0;
        double entered = 0, lit = 0;
        while (m.Upper.State.Phase == FlightPhase.Flying)
        {
            Skip(m); Watch();
            if (lit == 0 && m.Upper.State.EngineOn) lit = m.Upper.State.Time;
            if (entered == 0 && m.Upper.Altitude < m.Upper.Body.Air.Top) entered = m.Upper.State.Time;
            var steps = screens.Checklist;
            // They're ticked off from top to bottom.
            Assert.Equal(steps.TakeWhile(step => step.Done).Count(), steps.Count(step => step.Done));
            Assert.True(steps.Count(step => step.Done) >= done);
            done = steps.Count(step => step.Done);
        }
        Watch();
        Assert.InRange(lit, burn.At, burn.At + 3);
        Assert.InRange(entered, enters.Value - 10, enters.Value + 10);
        Assert.All(screens.Checklist, step => Assert.True(step.Done, step.Name));
        Assert.Equal("Splashdown", screens.Phase);
    }

    /// <summary>A pilot who sits with their head to the west and flies east, level, and then rolls and climbs.</summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(20, 0)]
    [InlineData(-35, 60)]
    [InlineData(10, -120)]
    public void TheHorizonIsWhereItIs(double up, double roll)
    {
        var flight = new Flight(Stock.Build(RocketPlan.Crew), CelestialBody.Earth, GroundSite.Homebase);
        FlightState s = flight.State;
        Vec3d east = CelestialBody.East(s.Position), zenith = CelestialBody.Up(s.Position), north = CelestialBody.North(s.Position), head = new Vec3d(0.6, 0.3, -0.8);
        Vec3d nose = east * Math.Cos(up * Deg) + zenith * Math.Sin(up * Deg), top = zenith * Math.Cos(up * Deg) - east * Math.Sin(up * Deg);
        // Rolled to the right, the head leans toward the south.
        top = top * Math.Cos(roll * Deg) - north * Math.Sin(roll * Deg);
        Quatd first = Quatd.Between(Vec3d.UnitY, nose);
        Vec3d leans = first.Rotate(head.Without(Vec3d.UnitY).Normalized);
        s.Attitude = Quatd.FromAxisAngle(nose, Math.Atan2(Vec3d.Dot(Vec3d.Cross(leans, top), nose), Vec3d.Dot(leans, top))) * first;
        s.NoseTarget = nose * Math.Cos(5 * Deg) + top * Math.Sin(5 * Deg);
        var seen = new Bearing(flight, head);
        Assert.Equal(up, seen.Pitch / Deg, 6);
        Assert.Equal(90, seen.Heading / Deg, 6);
        Assert.Equal(roll, seen.Roll / Deg, 6);
        Assert.Equal(5, seen.Off!.Value.X / Deg, 6);
        Assert.Equal(0, seen.Off.Value.Y / Deg, 6);
        s.TurnRate = s.Attitude.InverseRotate(Vec3d.Cross(nose, top));
        // A turn about the way to the right brings the nose up.
        Assert.Equal(1, new Bearing(flight, head).Turns.X, 6);
    }

    /// <summary>The covers stay shut in wind that would tear the cloth, and where there's no air to fill it.</summary>
    [Fact]
    public void ParachutesOnlyOpenWhereTheyWork()
    {
        Mission m = InOrbit();
        m.Separate();
        Assert.False(m.Upper.OpenParachutes());
        Flight capsule = Falling(20_000).Upper;
        Assert.False(capsule.OpenParachutes());
        while (capsule.Altitude > 5_000) capsule.Step();
        Assert.True(capsule.OpenParachutes());
        // The big ones have to wait for the small ones.
        Assert.False(capsule.OpenParachutes());
        double load = 0;
        while (!capsule.OpenParachutes()) capsule.Step();
        for (int i = 0; i < 1_500; i++)
        {
            capsule.Step();
            load = Math.Max(load, capsule.Read().AirAcceleration.Length / Constants.StandardGravity);
        }
        Assert.InRange(load, 1.5, 6);
        // Up here the air is thinner, so it falls faster than it would by the sea.
        double thin = Math.Sqrt(capsule.Body.Air.Density(capsule.Altitude) / capsule.Body.Air.Density(0));
        Assert.InRange(capsule.SurfaceVelocity.Length * thin, 7.5, 9);
        Assert.InRange(Vec3d.Angle(capsule.Nose, CelestialBody.Up(capsule.State.Position)) / Deg, 4, 15);
    }

    [Fact]
    public void OnlyDroguesArentEnough()
    {
        Flight capsule = Falling(5_000).Upper;
        while (capsule.State.Phase == FlightPhase.Flying) capsule.Step();
        Assert.True(capsule.UnderParachutes);
        Assert.Equal(FlightPhase.Crashed, capsule.State.Phase);
    }

    /// <summary>Nothing steers it, and it starts well off the way it hangs.</summary>
    [Fact]
    public void TheAirAloneHoldsTheCapsuleShieldFirst()
    {
        Flight capsule = Falling(40_000).Upper;
        FlightState s = capsule.State;
        s.NoseTarget = Vec3d.Zero;
        s.TurnRate = Vec3d.Zero;
        double hangs = capsule.Shape.Hangs(capsule.Mass.Center).lean / Deg, total = 0;
        int count = 0;
        while (capsule.Altitude > 25_000)
        {
            capsule.Step();
            double lean = Vec3d.Angle(-capsule.Nose, capsule.SurfaceVelocity) / Deg;
            Assert.InRange(lean, 0, 45);
            total += lean;
            count++;
        }
        Assert.InRange(hangs, 14, 22);
        Assert.InRange(total / count, hangs - 6, hangs + 6);
    }

    [Fact]
    public void TheStickPullsTheCapsuleToASide()
    {
        double left = Aside(-1), right = Aside(1);
        Assert.True(right > left + 3_000, $"{left:F0} and {right:F0} m to the right.");

        static double Aside(double stick)
        {
            Mission m = Falling(50_000);
            m.ComeHome(false);
            var hands = Assert.IsType<CapsuleHandPilot>(m.Hands);
            Flight capsule = m.Upper;
            Vec3d up = CelestialBody.Up(capsule.State.Position), ahead = capsule.SurfaceVelocity.Without(up).Normalized, right = Vec3d.Cross(ahead, up), from = capsule.State.Position;
            hands.Yaw = Math.Atan2(-Vec3d.Dot(ahead, CelestialBody.East(from)), Vec3d.Dot(ahead, CelestialBody.North(from)));
            hands.Right = stick;
            while (capsule.Altitude > 15_000) capsule.Step(hands);
            return Vec3d.Dot(capsule.State.Position - from, right);
        }
    }

    [Fact]
    public void TheTrunkDriftsOffAndTheEnginesWait()
    {
        Mission m = InOrbit();
        Assert.True(m.Separate());
        Assert.NotNull(m.Trunk);
        for (int i = 0; i < 500; i++) m.Step();
        Assert.False(m.Upper.State.EngineOn);
        Assert.InRange((m.Upper.State.Position - m.Trunk!.State.Position).Length, 10, 40);
        Assert.True(m.SatelliteInOrbit);
    }
}
