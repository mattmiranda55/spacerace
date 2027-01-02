using System.Diagnostics;
using Xunit;
using Xunit.Abstractions;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>The station's robot arm.</summary>
public class ArmTests(ITestOutputHelper says)
{
    private static readonly double[] Some = { 0.3, -0.5, 0.8, 1.9, -0.7, 0.4, 1.1 };
    private static readonly Pose Foot = new(new Vec3d(1, 2, 3), Quatd.FromAxisAngle(new Vec3d(1, 2, -1).Normalized, 0.9));

    [Fact]
    public void Folded_its_hands_are_side_by_side()
    {
        Pose hand = ArmJoints.At(Pose.Origin, ArmJoints.Folded).Hand;
        Near(new Vec3d(2 * ArmJoints.Beside + ArmJoints.Across, 0, 0), hand.At, 1e-9);
        Near(-Vec3d.UnitY, hand.Turn.Rotate(Vec3d.UnitY), 1e-9);
        Near(ArmJoints.Longest, ArmJoints.At(Pose.Origin, new double[7]).Hand.At.Y, 1e-9);
    }

    [Fact]
    public void Either_hand_can_be_the_one_that_holds_on()
    {
        ArmJoints.Shape one = ArmJoints.At(Foot, Some);
        var (foot, angles) = ArmJoints.Swapped(Foot, Some);
        ArmJoints.Shape other = ArmJoints.At(foot, angles);
        Near(one.LowerTo, other.UpperFrom, 1e-9);
        Near(one.UpperTo, other.LowerFrom, 1e-9);
        Near(ArmJoints.Holding(Foot).At, other.Hand.At, 1e-9);
        Near(-Foot.Turn.Rotate(Vec3d.UnitY), other.Hand.Turn.Rotate(Vec3d.UnitY), 1e-9);
        var (again, back) = ArmJoints.Swapped(foot, angles);
        Near(Foot.At, again.At, 1e-9);
        for (int i = 0; i < 7; i++) Near(Some[i], back[i], 1e-9);
    }

    [Fact]
    public void It_finds_the_angles_for_a_place()
    {
        Pose goal = ArmJoints.At(Foot, Some).Hand;
        double[] near = Some.Select((angle, i) => angle + 0.3 * Math.Cos(5 * i)).ToArray();
        foreach (bool anyRoll in new[] { false, true })
        {
            Pose got = ArmJoints.At(Foot, ArmJoints.Reach(Foot, near, goal, anyRoll)!).Hand;
            Near(goal.At, got.At, 2e-4);
            Near(goal.Turn.Rotate(Vec3d.UnitY), got.Turn.Rotate(Vec3d.UnitY), 2e-4);
            if (!anyRoll) Near(goal.Turn.Rotate(Vec3d.UnitX), got.Turn.Rotate(Vec3d.UnitX), 2e-4);
        }
        Assert.Null(ArmJoints.Reach(Foot, Some, new Pose(Foot.At + new Vec3d(20, 0, 0), Foot.Turn), true));
    }

    [Fact]
    public void Every_station_part_has_a_post_on_its_skin()
    {
        foreach (PartSpec spec in Stock.Parts.Where(part => part.Module != null))
        {
            var part = new StationPart(spec, Pose.Origin, false);
            Assert.NotEmpty(part.Module.Posts);
            for (int i = 0; i < part.Module.Posts.Length; i++)
            {
                Pose post = part.Module.Post(i);
                if (spec.Id != "station_arm" || i == 2) Assert.InRange(part.Nearest(post.At, 1).distance, -0.16, 0.06);
                double room = part.Nearest(post.Point(new Vec3d(0, ArmJoints.Wrist, 0)), 2).distance;
                says.WriteLine($"{spec.Id} {i}: {part.Nearest(post.At, 1).distance:F3}, room {room:F2}");
            }
        }
    }

    private static Pose On(string id, Pose at, int port, int by = 0, double turn = 0) =>
        at * Stock.Part(id).Module!.PortOut(port) * new Pose(Vec3d.Zero, Quatd.FromAxisAngle(Vec3d.UnitY, turn));

    /// <summary>A part that hangs from its only port, or goes in by its top one.</summary>
    private static Pose Under(string id, Pose out_, double turn = 0) =>
        out_ * new Pose(Vec3d.Zero, Quatd.FromAxisAngle(Vec3d.UnitY, turn)) * new Pose(Vec3d.Zero, Quatd.FromAxisAngle(Vec3d.UnitX, Math.PI)) * Stock.Part(id).Module!.PortOut(Top(id)).Inverse;
    private static int Top(string id) { double[][] ports = Stock.Part(id).Module!.Ports; return Enumerable.Range(0, ports.Length).First(i => ports[i][4] == 1); }

    private static Station Of(params (string id, Pose pose)[] parts)
    {
        string all = string.Join(", ", parts.Select(part => FormattableString.Invariant($"{{\"Id\": \"{part.id}\", \"At\": [{part.pose.At.X}, {part.pose.At.Y}, {part.pose.At.Z}], \"Turn\": [{part.pose.Turn.W}, {part.pose.Turn.X}, {part.pose.Turn.Y}, {part.pose.Turn.Z}]}}")));
        return StationSave.Read($"{{\"Time\": 0, \"Position\": [747100, 0, 0], \"Velocity\": [0, 2310, 0], \"Parts\": [{all}]}}", Stock, CelestialBody.Earth);
    }

    private static Station Example()
    {
        Pose node = Pose.Origin, lab = On("station_node", node, 1);
        return Of(("station_node", node), ("station_lab_long", lab), ("station_side_room", On("station_node", node, 2)), ("station_arm", Under("station_arm", On("station_node", node, 3))),
            ("station_truss", On("station_node", node, 5)), ("station_lab_short", On("station_lab_long", lab, 1)));
    }

    [Fact]
    public void It_can_walk_all_over_a_station()
    {
        Station station = Example();
        StationPart arm = station.Parts.Single(part => part.Spec.Id == "station_arm");
        Pose start = arm.Pose * arm.Module.Post(0);
        int first = Enumerable.Range(0, station.Posts.Count).First(i => (station.Posts[i].At - start.At).Length < 1e-6);
        var been = new Dictionary<int, int> { [first] = 0 };
        var next = new Queue<int>(new[] { first });
        while (next.Count > 0)
        {
            int from = next.Dequeue();
            var room = new ArmRoom(station, station.Arms[0], station.Posts[from]);
            for (int to = 0; to < station.Posts.Count; to++)
            {
                if (been.ContainsKey(to)) continue;
                var clock = Stopwatch.StartNew();
                Pose goal = ArmJoints.Holding(station.Posts[to]);
                int found = 0;
                var ends = new List<double[]>();
                for (int i = 1; i <= 200 && found < 4; i++)
                    if (ArmJoints.Reach(station.Posts[from], ArmPlan.Try(i), goal, true) is double[] angles && room.Left(angles) >= 0) { found++; ends.Add(angles); }
                long looked = clock.ElapsedMilliseconds;
                string way = "";
                if (found > 0)
                {
                    clock.Restart();
                    double[] begin = Enumerable.Range(1, 400).Select(ArmPlan.Try).First(angles => room.Left(angles) >= 0);
                    var plan = new ArmPlan(begin, ends, angles => room.Left(angles) >= 0);
                    while (!plan.Done) plan.Look(50);
                    way = plan.Way == null ? "no way" : $"{plan.Way.Count} turns, {plan.Way.Zip(plan.Way.Skip(1), ArmPlan.Apart).Sum():F1} rad, {clock.ElapsedMilliseconds} ms";
                }
                says.WriteLine($"{from} to {to}, {(station.Posts[to].At - station.Posts[from].At).Length:F1} m: {(found > 0 ? "yes" : "no")} in {looked} ms, {way}");
                if (found == 0) continue;
                been[to] = been[from] + 1;
                next.Enqueue(to);
            }
        }
        Assert.Equal(station.Posts.Count, been.Count);
    }

    /// <summary>A launch that waits in front of a port of a station with an arm.</summary>
    private static BuiltLaunch Waiting(string part, int port, double away)
    {
        BuiltLaunch launch = StationTests.Up(Example().ForLaunch(GroundSite.Homebase), part);
        FlightState s = launch.Rocket.State;
        Dock dock = launch.Dock!;
        (s.Position, s.Velocity) = (dock.Station.PointAt(new Vec3d(0, -200, 0)), dock.Station.Velocity);
        for (int i = 0; i < 3; i++)
        {
            launch.Step();
            while (dock.Number != port) dock.NextPort();
            (s.Attitude, s.TurnRate) = (dock.Held, Vec3d.Zero);
            launch.Step();
            s.Position += dock.Held.Rotate(new Vec3d(0, -away, 0) - dock.Place);
            s.Velocity -= dock.Held.Rotate(dock.Glide);
        }
        return launch;
    }

    [Theory]
    [InlineData("station_window", 0, 6)]
    [InlineData("station_wing", 1, 6)]
    [InlineData("station_lab_short", 0, 5)]
    [InlineData("station_lab_long", 0, 5)]
    public void It_catches_a_part_and_puts_it_on_its_port(string part, int port, double away)
    {
        BuiltLaunch launch = Waiting(part, port, away);
        Dock dock = launch.Dock!;
        Station station = dock.Station;
        RobotArm arm = station.Arms[0];
        for (int i = 0; i < 1500; i++) launch.Step();
        says.WriteLine($"port {port} at {dock.Port.At}, out {dock.Port.Turn.Rotate(-Vec3d.UnitY)}, ship {dock.Distance:F2} m off; in reach {arm.InReach(dock.Visitor)}");
        launch.SwitchToArm(true);
        Assert.True(launch.AtArm && launch.Arm == arm);
        double start = launch.Time, before = launch.Rocket.JetPropellant, tilt = 0;
        arm.Place(dock);
        var clock = Stopwatch.StartNew();
        string last = "";
        Vec3d foot = arm.Foot.At;
        while (launch.Time - start < 4_000 && arm.Busy)
        {
            launch.Step();
            tilt = Math.Max(tilt, Vec3d.Angle(station.Attitude.Rotate(Vec3d.UnitY), station.Velocity));
            string now = $"{(arm.Load != null ? "carries" : "empty")} {dock.Step} {((foot - arm.Foot.At).Length > .1 ? "moved" : "")}";
            foot = arm.Foot.At;
            if (now != last) says.WriteLine($"{launch.Time - start:F0} s: {last = now}, {arm.Speed:F3} m/s, ship at {dock.Place}, foot {arm.Foot.At}");
        }
        says.WriteLine($"{launch.Time - start:F0} s, took {clock.ElapsedMilliseconds} ms, stuck {arm.Stuck}, {dock.Step}, station off by {tilt / Deg:F2} deg, {before - launch.Rocket.JetPropellant:F1} kg of gas, hit {dock.HardestHit}");
        Assert.False(arm.Stuck);
        Assert.True(dock.IsDocked && arm.Load == null);
        Assert.Equal(0, dock.HardestHit);
    }

    private static void Wait(Station station, RobotArm arm, double seconds = 2_000)
    {
        for (double t = 0; t < seconds && arm.Busy; t += Flight.StepLength) station.StepAlone(Flight.StepLength);
    }

    [Fact]
    public void It_walks_away_from_its_part_and_is_still_there_next_time()
    {
        Station station = Example();
        RobotArm arm = station.Arms[0];
        Pose far = station.Posts.OrderByDescending(post => (post.At - arm.Foot.At).Length).First();
        arm.WalkTo(far);
        Wait(station, arm);
        Assert.False(arm.Stuck || arm.Busy);
        Near(far.At, arm.Foot.At, 0.05);
        Near(far.Turn.Rotate(Vec3d.UnitY), arm.Foot.Turn.Rotate(Vec3d.UnitY), 0.05);
        foreach (Station again in new[] { StationSave.Read(StationSave.Write(station), Stock, CelestialBody.Earth), station.ForLaunch(GroundSite.Homebase) })
        {
            Near(arm.Foot.At, again.Arms[0].Foot.At, 1e-9);
            Near(arm.Shape.Hand.At, again.Arms[0].Shape.Hand.At, 1e-9);
        }
    }

    [Fact]
    public void By_hand_it_goes_where_its_told_and_stops_before_the_station()
    {
        Station station = Example();
        RobotArm arm = station.Arms[0];
        arm.WalkTo(station.Posts[0]);
        Wait(station, arm);
        Vec3d out_ = station.Posts[0].Turn.Rotate(Vec3d.UnitY);
        foreach (Vec3d way in new[] { out_, -out_, Vec3d.UnitY, -Vec3d.UnitY, Vec3d.UnitZ, -Vec3d.UnitZ })
        {
            Vec3d from = arm.Shape.Hand.At;
            double fastest = 0, nearest = 9;
            arm.Move(way);
            for (int i = 0; i < 60 * 50; i++)
            {
                station.StepAlone(Flight.StepLength);
                fastest = Math.Max(fastest, arm.Speed);
                foreach (Vec3d at in new[] { arm.Shape.LowerTo, arm.Shape.UpperFrom, arm.Shape.UpperTo, (arm.Shape.UpperFrom + arm.Shape.UpperTo) / 2 }) nearest = Math.Min(nearest, station.Nearest(at, 9).distance);
            }
            arm.Move(Vec3d.Zero);
            for (int i = 0; i < 10 * 50; i++) station.StepAlone(Flight.StepLength);
            Vec3d moved = arm.Shape.Hand.At - from;
            says.WriteLine($"{way}: {moved.Length:F2} m, {Vec3d.Dot(moved, way):F2} that way, {fastest:F2} m/s at most, never nearer than {nearest:F2} m");
            Assert.True(nearest > ArmJoints.Thick);
            Near(0, arm.Speed, 1e-3);
        }
    }

    /// <summary>Nothing outside pushes on a station and what its arm carries, so together they keep their speed and their turning. Only the gyros take some of that away.</summary>
    [Fact]
    public void Catching_a_part_keeps_the_momentum_of_both()
    {
        BuiltLaunch launch = Waiting("station_lab_short", 0, 5);
        Dock dock = launch.Dock!;
        Station station = dock.Station;
        launch.SwitchToArm(true);
        station.Arms[0].Place(dock);
        double alone = station.Mass.Mass;
        Vec3d Both() => (station.Mass.Mass > alone + 1 ? station.Velocity * station.Mass.Mass : station.Velocity * alone + launch.Rocket.State.Velocity * launch.Rocket.Mass.Mass) / (alone + launch.Rocket.Mass.Mass);
        Vec3d before = Both();
        for (int i = 0; i < 400 * 50 && !dock.Carried; i++) { before = Both(); launch.Step(); }
        Assert.True(dock.Carried);
        // Gravity does a fiftieth of a second of work in between.
        Near(before, Both(), 10 * Flight.StepLength);
        Assert.False(launch.CanStage || launch.CanMeet || launch.Moves);
        for (int i = 0; i < 100 * 50; i++) launch.Step();
        // What it carries sits right where the hand has it.
        double speed = (launch.Rocket.State.Velocity - station.VelocityAt(station.PlaceOf(launch.Rocket.State.Position))).Length;
        says.WriteLine($"{speed:F3} m/s past the station, hand {station.Arms[0].Speed:F3} m/s");
        Assert.InRange(speed, 0, 0.3);
    }
}
