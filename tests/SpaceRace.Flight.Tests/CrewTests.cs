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
        Near(CrewTower.Floor - CrewTower.StepDown, capsule.Bottom + 4.55, 0.001);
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
        var tower = new CrewTower();
        Assert.True(tower.Docked);
        double seconds = 0;
        while (tower.Away < 1)
        {
            tower.MoveArm(0.05, true);
            seconds += 0.05;
            if (tower.Away > 0) Near(1, tower.Folded, 1e-9);
        }
        Assert.True(seconds < CrewTower.CountFrom - 1);
        while (!tower.Docked) tower.MoveArm(0.05, false);
        Near(0, tower.Away, 1e-9);
    }

    [Fact]
    public void KnowsWhereSomeoneOnTheTowerStands()
    {
        var tower = new CrewTower();
        var (along, up, aside) = CrewTower.Seen(CrewTower.OnSite(12, 3, -2));
        Near(12, along, 1e-9);
        Near(3, up, 1e-9);
        Near(-2, aside, 1e-9);
        // North and a little west of the rocket.
        Vec3d foot = CrewTower.OnSite(20, 0, 0);
        Assert.True(foot.Z > 15 && foot.X < 0);

        Vec3d cab = CrewTower.OnSite(CrewTower.LiftAt, 0, 0);
        Assert.True(tower.InCab(cab));
        Assert.False(tower.InCab(cab + Vec3d.UnitY * CrewTower.Floor));
        Assert.False(CrewTower.AtDoors(CrewTower.OnSite(17.8, 0, 0)));
        Assert.True(CrewTower.AtDoors(CrewTower.OnSite(17.8, CrewTower.Floor, 0)));
        Assert.Null(CrewTower.AtDoors(CrewTower.OnSite(12, CrewTower.Floor, 0)));
        Assert.True(tower.AtHatch(CrewTower.OnSite(3, CrewTower.Floor, 0)));
        Assert.False(tower.AtHatch(CrewTower.OnSite(8, CrewTower.Floor, 0)));
        tower.Put(true);
        Assert.False(tower.AtHatch(CrewTower.OnSite(3, CrewTower.Floor, 0)));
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
}
