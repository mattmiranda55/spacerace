using Xunit;
using Xunit.Abstractions;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>A station made of parts that rockets bring up one by one.</summary>
public class StationTests(ITestOutputHelper says)
{
    /// <summary>The medium launcher with station parts on a stand in place of its satellites.</summary>
    internal static BuiltRocket With(params string[] parts)
    {
        Craft stock = CraftFile.FromDesign(Stock.Design("OR-2"), Stock, 3);
        CraftPart ring = stock.Parts.Single(part => part.Spec.Id == "release_ring_46");
        var craft = new Craft("Station launcher", stock.Parts.Except(stock.Branch(ring.Id)));
        int on = ring.On!.Value, id = craft.Parts.Max(part => part.Id);
        var all = craft.Parts.ToList();
        Vec3d at = ring.Pose.At;
        foreach (PartSpec spec in parts.Prepend("station_stand_46").Select(Stock.Part))
        {
            all.Add(new CraftPart(++id, spec, on, new Pose(at, Quatd.Identity), Quatd.Identity, 0));
            on = id;
            at += new Vec3d(0, spec.Length, 0);
        }
        return new BuiltRocket(new Craft("Station launcher", all));
    }

    internal static BuiltLaunch Up(Station? station, params string[] parts)
    {
        var launch = new BuiltLaunch(With(parts), CelestialBody.Earth, GroundSite.LandingPad, station: station);
        launch.FlyUp(0.2);
        launch.Rocket.NextStage();
        while (launch.Autopilot && launch.Time < 2_000) launch.Step();
        Assert.True(Ascent.InOrbit(launch.Rocket), $"{launch.Rocket.State.Phase} {launch.Rocket.Altitude}");
        return launch;
    }

    private static void For(BuiltLaunch launch, double seconds, Func<bool>? until = null)
    {
        for (double end = launch.Time + seconds; launch.Time < end && until?.Invoke() != true;) launch.Step();
    }

    private static Station Node(double time = 0)
    {
        const double radius = 747_100;
        double speed = CelestialBody.Earth.CircularSpeed(110_000);
        return StationSave.Read(FormattableString.Invariant($"{{\"Time\": {time}, \"Position\": [{radius}, 0, 0], \"Velocity\": [0, {speed * Math.Cos(0.63)}, {speed * Math.Sin(0.63)}], \"Parts\": [{{\"Id\": \"station_node\", \"At\": [0, 0, 0], \"Turn\": [1, 0, 0, 0]}}]}}"), Stock, CelestialBody.Earth);
    }

    /// <summary>A station with just a node, where it is when a rocket leaves for it.</summary>
    public static Station WithANode(GroundSite pad) => Node().ForLaunch(pad);

    [Fact]
    public void Every_port_points_out_of_something_solid()
    {
        foreach (PartSpec spec in Stock.Parts.Where(part => part.Module != null))
        {
            var part = new StationPart(spec, new Pose(Vec3d.Zero, Quatd.Identity), true);
            for (int i = 0; i < part.Module.Ports.Length; i++)
            {
                Pose port = part.Module.PortOut(i);
                Assert.True(part.Nearest(port.Point(new Vec3d(0, 0.2, 0)), 10).distance > 0.1, $"{spec.Id} {i} is blocked");
                Assert.True(part.Nearest(port.Point(new Vec3d(0, -0.2, 0)), 10).distance < 0, $"{spec.Id} {i} hangs loose");
                Near(1, (part.Module.PortIn(i).Turn.Rotate(Vec3d.UnitY) + port.Turn.Rotate(Vec3d.UnitY)).Length + 1, 1e-9);
            }
            // What docks goes in with a port on top.
            Assert.Contains(part.Module.Ports, port => port[4] == 1 && Math.Abs(port[1] - spec.Length) < 1e-9);
        }
    }

    private static Station Of(params (string id, Pose pose)[] parts)
    {
        string all = string.Join(", ", parts.Select(part => FormattableString.Invariant($"{{\"Id\": \"{part.id}\", \"At\": [{part.pose.At.X}, {part.pose.At.Y}, {part.pose.At.Z}], \"Turn\": [{part.pose.Turn.W}, {part.pose.Turn.X}, {part.pose.Turn.Y}, {part.pose.Turn.Z}]}}")));
        return StationSave.Read($"{{\"Time\": 0, \"Position\": [747100, 0, 0], \"Velocity\": [0, 2310, 0], \"Parts\": [{all}]}}", Stock, CelestialBody.Earth);
    }

    /// <summary>A part whose first port is joined to a port of another.</summary>
    private static Pose On(string id, Pose at, int port) => at * Stock.Part(id).Module!.PortOut(port);

    private static void Wait(Station station, double seconds) { for (double t = 0; t < seconds; t += Flight.StepLength) station.Step(Flight.StepLength); }

    [Fact]
    public void Every_hatch_is_inside_its_own_room()
    {
        foreach (PartSpec spec in Stock.Parts.Where(part => part.Module?.Room != null))
        {
            RoomSpec room = spec.Module!.Room!;
            Near(1, new Vec3d(room.Up[0], room.Up[1], room.Up[2]).Length, 1e-9);
            Near(0, room.Up[1], 1e-9);
            Assert.Equal(room.Hatches.Count, room.Hatches.Select(hatch => hatch.Port).Distinct().Count());
            foreach (HatchSpec hatch in room.Hatches)
            {
                Assert.InRange(hatch.Port, 0, spec.Module.Ports.Length - 1);
                Assert.InRange(hatch.In, 0.3, 1.5);
                Assert.True(hatch.Swings != (hatch.Slides != null));
                // It slides along the wall it's in.
                if (hatch.Slides is double[] way) Near(0, Vec3d.Dot(new Vec3d(way[0], way[1], way[2]), spec.Module.PortIn(hatch.Port).Turn.Rotate(Vec3d.UnitY)), 1e-9);
            }
        }
    }

    [Fact]
    public void Hatches_open_for_someone_close_only_where_theres_a_room_behind()
    {
        Pose node = Pose.Origin;
        Station station = Of(("station_node", node), ("station_lab_short", On("station_node", node, 1)), ("station_truss", On("station_node", node, 0)));
        Doorway In(string id, int port) => station.Doorways.Single(way => way.Part.Spec.Id == id && way.Port == port);
        Doorway toLab = In("station_node", 1), lab = In("station_lab_short", 0), toTruss = In("station_node", 0), free = In("station_node", 2);
        Assert.Same(lab, toLab.Other);
        Assert.Same(toLab, lab.Other);
        Assert.True(toTruss.Joined && toTruss.Other == null && !free.Joined);

        station.Someone = new Guest(new Vec3d(0, 2.5, 0));
        Wait(station, 3);
        Assert.Equal(0, toLab.Open);
        station.Someone = new Guest(new Vec3d(0, 3.5, 0));
        Wait(station, 3);
        Assert.True(toLab.Open == 1 && lab.Open == 0);
        station.Someone = new Guest(new Vec3d(0, 5.1, 0));
        Wait(station, 3);
        Assert.Equal(1, lab.Open);
        foreach (Vec3d at in new[] { new Vec3d(0, 1, 0), new Vec3d(1.4, 2.5, 0) })
        {
            station.Someone = new Guest(at);
            Wait(station, 3);
            Assert.True(toTruss.Open == 0 && free.Open == 0 && toLab.Open == 0);
        }
    }

    [Fact]
    public void The_airlock_keeps_the_rest_of_the_station_in_air()
    {
        Station station = Of(("station_node", Pose.Origin), ("station_side_room", On("station_node", Pose.Origin, 1)));
        StationPart part = station.Parts[1];
        StationAirlock room = part.Airlock!;
        Doorway toLock = station.Doorways.Single(way => way.Part == station.Parts[0] && way.Port == 1), fromLock = station.Doorways.Single(way => way.Part == part && way.Port == 0);
        Assert.Null(station.Parts[0].Airlock);
        void At(Vec3d own, bool out_ = false, bool bulky = false) => station.Someone = new Guest(part.Pose.Point(own), out_, bulky);

        // Air doesn't leave while a way into the station is still open.
        At(new Vec3d(0, 1.5, 0));
        Wait(station, 3);
        Assert.Equal(1, fromLock.Open);
        room.Empties = true;
        station.Step(Flight.StepLength);
        Assert.True(room.Flows == 0 && room.Air.Pressure == AirRoom.Full && !room.Breathes);

        // Then it takes about as long as the large ship's, and the hatch waits for it.
        At(new Vec3d(0, 2.05, 0));
        room.Near = true;
        double took = 0;
        for (; room.Open == 0 && took < 100; took += Flight.StepLength)
        {
            station.Step(Flight.StepLength);
            Assert.True(room.Open == 0 || room.Air.Pressure < 300 && fromLock.Open == 0);
        }
        says.WriteLine($"{took:F1} s to let the air out");
        Assert.InRange(took, 20, 32);
        Wait(station, StationAirlock.HatchTakes + 0.1);
        Assert.Equal(1, room.Open);

        // Nobody gets in from next door, or out to it.
        foreach (Vec3d own in new[] { new Vec3d(0, 0.9, 0), new Vec3d(0, -0.6, 0) })
        {
            At(own);
            Wait(station, 3);
            Assert.True(toLock.Open == 0 && fromLock.Open == 0);
        }

        // The hatch waits for whoever is in it, and the air waits for the hatch.
        At(new Vec3d(0, 2.05, -1.4));
        (room.Empties, room.Clear) = (false, false);
        Wait(station, 5);
        Assert.True(room.Open == 1 && room.Air.Pressure < 300, $"{room.Open} {room.Air.Pressure}");
        room.Clear = true;
        At(new Vec3d(0, 1.5, 0));
        for (took = 0; fromLock.Open == 0 && took < 100; took += Flight.StepLength) station.Step(Flight.StepLength);
        says.WriteLine($"{took:F1} s until the way in opens again");
        Assert.True(room.Breathes && took < 30);

        // Nobody gets through with a jet pack on.
        At(new Vec3d(0, 1.5, 0), bulky: true);
        Wait(station, 3);
        Assert.Equal(0, fromLock.Open);
    }

    [Fact]
    public void Someone_is_in_one_room_at_a_time()
    {
        Station station = Of(("station_node", Pose.Origin), ("station_lab_short", On("station_node", Pose.Origin, 1)));
        StationPart node = station.Parts[0], lab = station.Parts[1];
        Assert.Same(node, station.RoomAt(new Vec3d(0, 2.5, 0), null));
        Assert.Same(lab, station.RoomAt(new Vec3d(0, 8, 0), node));
        Assert.Same(node, station.RoomAt(new Vec3d(0, 5.01, 0), node));
        Assert.Same(lab, station.RoomAt(new Vec3d(0, 4.99, 0), lab));
        Assert.Null(station.RoomAt(new Vec3d(0, -1, 0), null));
    }

    [Theory]
    [InlineData("station_node")]
    [InlineData("station_lab_short")]
    [InlineData("station_lab_long")]
    [InlineData("station_side_room")]
    [InlineData("station_living_room")]
    [InlineData("station_window")]
    [InlineData("station_truss")]
    [InlineData("station_wing")]
    [InlineData("station_radiator")]
    [InlineData("station_arm")]
    public void The_medium_rocket_takes_a_part_to_orbit(string part)
    {
        BuiltLaunch launch = Up(null, part);
        Orbit orbit = launch.Rocket.Orbit;
        says.WriteLine($"{part}: {(orbit.PeriapsisRadius - 637_100) / 1000:F1} x {(orbit.ApoapsisRadius - 637_100) / 1000:F1} km, {launch.Rocket.JetPropellant:F0} kg left");
        Assert.InRange(orbit.PeriapsisRadius - 637_100, 100_000, 112_000);
        Assert.True(launch.Rocket.JetPropellant > 200);
    }

    [Fact]
    public void A_station_is_where_it_should_be_for_every_launch()
    {
        Station station = Node(1234);
        for (int i = 0; i < 5; i++)
        {
            station = station.ForLaunch(GroundSite.Homebase);
            Vec3d pad = CelestialBody.Earth.PointAbove(GroundSite.Homebase, 0, 0), round = Vec3d.Cross(station.Position, station.Velocity).Normalized;
            double off = Math.PI / 2 - Vec3d.Angle(round, pad);
            double ahead = Vec3d.Angle(station.Position, pad.Without(round)) * Math.Sign(Vec3d.Dot(round, Vec3d.Cross(pad, station.Position)));
            says.WriteLine($"{off / Deg:F2} deg off the orbit, station {ahead / Deg:F2} deg ahead");
            Near(0, off, 1.5 * Deg);
            Near(-20 * Deg, ahead, 0.5 * Deg);
            Near(747_100, station.Position.Length, 5);
            Assert.Equal(0, station.Time);
        }
    }

    /// <summary>The whole thing: a node goes up and is a station, and a lab docks to it, by itself this time.</summary>
    [Fact]
    public void The_first_part_is_the_station_and_the_next_one_joins_it()
    {
        BuiltLaunch first = Up(null, "station_node");
        Assert.Null(first.Station);
        first.NextStage();
        first.Step();
        Assert.True(first.Joined);
        Assert.Single(first.Station!.Parts);
        Assert.Equal(6, first.Station.Ports.Count);
        Near(first.Station.PointAt(first.Station.Mass.Balance), first.Rocket.State.Position, 1e-3);

        // The stage that brought it goes away and burns up, and never touches it.
        BuiltFlight carrier = first.Pieces[^1];
        double nearest = double.PositiveInfinity;
        For(first, 3_000, () =>
        {
            if (first.Time % 1 < 0.02) nearest = Math.Min(nearest, (carrier.State.Position - first.Station.Position).Length);
            return carrier.State.Phase != FlightPhase.Flying;
        });
        says.WriteLine($"last stage: {carrier.State.Phase} {carrier.Altitude / 1000:F0} km, {carrier.Events[^1].Kind} {carrier.Events[^1].Detail}, never nearer than {nearest:F1} m");
        Assert.NotEqual(FlightPhase.Flying, carrier.State.Phase);
        Assert.True(nearest > 4);

        Station kept = StationSave.Read(StationSave.Write(first.Station), Stock, CelestialBody.Earth);
        Near(first.Station.Position, kept.Position, 1e-6);
        BuiltLaunch second = Up(kept.ForLaunch(LaunchPad.For(With("station_lab_short")).Site), "station_lab_short");
        double fuel = second.Rocket.JetPropellant, start = second.Time;
        says.WriteLine($"second in orbit, {second.Dock!.Distance / 1000:F0} km off, {fuel:F0} kg");
        Assert.True(second.CanMeet);
        second.Meet(true);
        var leg = StationPilot.Leg.Plans;
        For(second, 20_000, () =>
        {
            if (second.Meeting != null && second.Meeting.Now != leg) says.WriteLine($"{second.Time - start:F0} s: {leg = second.Meeting.Now}, {second.Dock.Distance:F0} m, {second.Rocket.JetPropellant:F0} kg");
            return second.Dock.IsDocked || second.Meeting == null && second.Dock.Free;
        });
        says.WriteLine($"docked after {second.Time - start:F0} s with {fuel - second.Rocket.JetPropellant:F0} kg, {second.Dock.Step} {second.Dock.Place}");
        Assert.True(second.Dock.IsDocked);
        Assert.Equal(0, second.Dock.HardestHit);

        Vec3d Momentum() => second.Station!.Velocity * (6500 + 7500);
        double all = second.Station!.Mass.Mass;
        Vec3d before = second.Station.Velocity * all;
        second.NextStage();
        second.Step();
        Assert.True(second.Joined);
        Assert.Null(second.Dock);
        Assert.Equal(2, second.Station.Parts.Count);
        Assert.Equal(6, second.Station.Ports.Count);
        BuiltFlight empty = second.Pieces[^1];
        Near(before, Momentum() + empty.State.Velocity * empty.Mass.Mass, 20 * all * 0.02);
        For(second, 300);
        Assert.True((second.Rocket.State.Position - second.Station.Position).Length < 15);
        Assert.Equal(2, StationSave.Read(StationSave.Write(second.Station), Stock, CelestialBody.Earth).Parts.Count);
    }

    /// <summary>A launch that's already next to a node's port, so the last meters can be tried on their own.</summary>
    private static BuiltLaunch Beside(Vec3d place, string part, int port = 0)
    {
        BuiltLaunch launch = Up(WithANode(GroundSite.Homebase), part);
        FlightState s = launch.Rocket.State;
        Dock dock = launch.Dock!;
        (s.Position, s.Velocity) = (dock.Station.PointAt(new Vec3d(0, -200, 0)), dock.Station.Velocity);
        for (int i = 0; i < 3; i++)
        {
            launch.Step();
            while (dock.Number != port) dock.NextPort();
            (s.Attitude, s.TurnRate) = (dock.Held, Vec3d.Zero);
            launch.Step();
            s.Position += dock.Held.Rotate(place - dock.Place);
            s.Velocity -= dock.Held.Rotate(dock.Glide);
        }
        return launch;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(5)]
    public void A_part_goes_in_by_hand_at_any_port(int port)
    {
        BuiltLaunch launch = Beside(new Vec3d(0.5, -25, 0.4), "station_window", port);
        launch.TurnPart();
        Dock dock = launch.Dock!;
        For(launch, 60);
        Assert.True(launch.Moves);
        Near(new Vec3d(0.5, -25, 0.4), dock.Place, 0.3);
        // A quarter round from the port, and still straight.
        Near(0, dock.Rolled, Deg);
        double turned = Vec3d.Angle(dock.Held.Rotate(Vec3d.UnitX), launch.Rocket.State.Attitude.Rotate(launch.Rocket.Built.Parts[^1].Pose.Turn.Rotate(Vec3d.UnitX)));
        Near(90 * Deg, Math.Abs(turned), 1.5 * Deg);
        var hands = (BuiltHandPilot)launch.Hands;
        double Push(Vec3d way)
        {
            double off = Vec3d.Dot(dock.Held.Rotate(dock.Place.Without(Vec3d.UnitY)), launch.Rocket.State.Attitude.Rotate(way));
            return Math.Abs(off) > 0.05 ? -Math.Sign(off) : 0;
        }
        For(launch, 400, () =>
        {
            (hands.Forward, hands.Right, hands.Climb) = (1, Push(Vec3d.Cross(Vec3d.UnitY, hands.Upward)), Push(hands.Upward));
            return dock.IsDocked;
        });
        Assert.True(dock.IsDocked, $"{dock.Step} {dock.Place} {dock.Drift} {dock.Tilt / Deg} {dock.Rolled / Deg}");
        Assert.Equal(0, dock.HardestHit);
        launch.NextStage();
        For(launch, 60);
        Assert.Equal(2, launch.Station!.Parts.Count);
        Assert.Equal(5, launch.Station.Ports.Count);
    }

    [Fact]
    public void Parts_open_once_the_stage_is_out_of_the_way()
    {
        BuiltLaunch launch = Beside(new Vec3d(0, -3, 0), "station_wing", 2);
        launch.Meet(true);
        For(launch, 300, () => launch.Dock!.IsDocked);
        Assert.True(launch.Dock!.IsDocked);
        launch.NextStage();
        For(launch, 5);
        Assert.Equal(0, launch.Station!.Parts[1].Open);
        For(launch, 200);
        Assert.Equal(1, launch.Station.Parts[1].Open);
    }

    /// <summary>From behind the station, the autopilot finds its way round to a port on the other side.</summary>
    [Fact]
    public void It_stays_put_after_turning_to_another_port_and_back()
    {
        BuiltLaunch launch = Beside(new Vec3d(0, -50, 0), "station_wing");
        Dock dock = launch.Dock!;
        dock.NextPort();
        For(launch, 15);
        while (dock.Number != 0) dock.NextPort();
        launch.TurnPart();
        For(launch, 60);
        Vec3d at = dock.Place;
        For(launch, 5);
        Near(at, dock.Place, 0.05);
    }

    [Fact]
    public void The_autopilot_goes_round_the_station()
    {
        BuiltLaunch launch = Beside(new Vec3d(3, 45, 2), "station_node");
        launch.Dock!.NextPort();
        while (launch.Dock.Number != 0) launch.Dock.NextPort();
        launch.Meet(true);
        For(launch, 1_500, () => launch.Dock.IsDocked);
        Assert.True(launch.Dock.IsDocked, $"{launch.Dock.Step} {launch.Dock.Place} {launch.Meeting?.Now}");
        Assert.Equal(0, launch.Dock.HardestHit);
    }

    [Fact]
    public void Nothing_lets_go_while_the_station_pulls_it_in()
    {
        BuiltLaunch launch = Beside(new Vec3d(0, -1, 0), "station_side_room");
        launch.Meet(true);
        For(launch, 200, () => launch.Attached);
        Assert.False(launch.CanStage);
        int pieces = launch.Pieces.Count;
        launch.NextStage();
        Assert.Equal(pieces, launch.Pieces.Count);
    }
}
