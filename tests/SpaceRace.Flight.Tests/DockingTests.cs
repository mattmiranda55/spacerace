using Xunit;
using Xunit.Abstractions;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

/// <summary>Meeting up with the station, docking, and leaving again.</summary>
public class DockingTests(ITestOutputHelper says)
{
    private static Mission InOrbit()
    {
        var m = new Mission(Stock.Build(RocketPlan.Crew), CelestialBody.Earth, GroundSite.Homebase, GroundSite.LandingPad, station: StationTests.WithANode(GroundSite.Homebase)) { Autopilot = true };
        while (!m.SatelliteInOrbit && m.Time < 900) m.Step();
        Assert.True(m.SatelliteInOrbit);
        return m;
    }

    /// <summary>Puts the capsule somewhere near the port, held straight.</summary>
    private static Mission Beside(Vec3d place, Vec3d drift = default)
    {
        Mission m = InOrbit();
        FlightState s = m.Upper.State;
        Station station = m.Dock!.Station;
        (s.Position, s.Velocity) = (station.PointAt(new Vec3d(0, -200, 0)), station.Velocity);
        for (int i = 0; i < 3; i++)
        {
            (s.Attitude, s.TurnRate) = (m.Dock.Held * Quatd.FromAxisAngle(Vec3d.UnitY, -Math.Atan2(CapsuleVisitor.SeatUp.X, CapsuleVisitor.SeatUp.Z)), Vec3d.Zero);
            m.Step();
            s.Position += m.Dock.Held.Rotate(place - m.Dock.Place);
            s.Velocity += m.Dock.Held.Rotate(drift - m.Dock.Glide);
        }
        return m;
    }

    private static double Until(Mission m, Func<bool> done, double most)
    {
        double start = m.Time;
        while (!done() && m.Time - start < most) m.Step();
        return m.Time - start;
    }

    [Fact]
    public void The_autopilot_gets_from_the_pad_to_the_station_and_home_again()
    {
        Mission m = InOrbit();
        double fuel = m.Upper.State.Propellant[^1], behind = (m.Dock!.Station.Position - m.Upper.State.Position).Length, start = m.Time;
        m.Meet(true);
        var leg = StationPilot.Leg.Plans;
        double fastest = 0;
        while (!m.Dock.IsDocked && m.Time - start < 8000 && m.Meeting != null)
        {
            m.Step();
            if (m.Dock.Distance < 1) fastest = Math.Max(fastest, m.Dock.Drift.Length);
            if (m.Meeting != null && m.Meeting.Now != leg) says.WriteLine($"{m.Time - start:F0} s: {leg = m.Meeting.Now}, {m.Dock.Distance:F0} m, {m.Upper.State.Propellant[^1]:F0} kg");
        }
        says.WriteLine($"in orbit at {start:F0}, station {behind / 1000:F1} km off, docked after {m.Time - start:F0} s, {fuel - m.Upper.State.Propellant[^1]:F0} kg, {m.Dock.Step}, {m.Dock.Place}, {fastest:F2} m/s");
        Assert.True(m.Dock.IsDocked);
        Assert.InRange(fastest, 0.05, 0.25);
        Assert.Equal(0, m.Dock.HardestHit);

        // They stay together, and the station stays level.
        Until(m, () => false, 300);
        Near(Vec3d.Zero, m.Dock.Place, 1e-6);
        Assert.True(m.Undock());
        Until(m, () => m.Dock.Free && m.Meeting == null, 120);
        Assert.InRange(m.Dock.Distance, 7, 12);
        m.ComeHome(true);
        double home = Until(m, () => m.CapsuleHome || m.Upper.State.Phase == FlightPhase.Crashed, 40_000);
        Assert.True(m.CapsuleHome, $"{m.Upper.Events[^1].Kind} {m.Upper.Events[^1].Detail} after {home:F0} s");
        Assert.Equal(0, m.Dock.HardestHit);
    }

    [Fact]
    public void Held_ahead_by_hand_the_assist_docks_gently()
    {
        Mission m = Beside(new Vec3d(0, -40, 0));
        Until(m, () => false, 60);
        Vec3d settled = m.Dock!.Place;
        Until(m, () => m.Dock.IsDocked, 300);
        Assert.False(m.Dock.IsDocked);
        Near(settled, m.Dock.Place, 0.2);
        double Push(double off) => Math.Abs(off) > 0.05 ? -Math.Sign(off) : 0;
        Vec3d right = Vec3d.Cross(Vec3d.UnitY, Vec3d.UnitZ);
        for (double t = 0; t < 400 && !m.Dock.IsDocked; t += Flight.StepLength) 
        {
            // What a player does: ahead, and the ring back to the middle whenever it's off.
            (m.Hands.Forward, m.Hands.Right, m.Hands.Climb) = (1, Push(Vec3d.Dot(m.Dock.Place, right)), Push(m.Dock.Place.Z));
            m.Step();
        }
        Assert.True(m.Dock.IsDocked, $"{m.Dock.Step} {m.Dock.Place} {m.Dock.Drift}");
    }

    [Theory]
    [InlineData(0.3, 0.1, false)]
    [InlineData(0, 0.8, false)]
    [InlineData(0.05, 0.1, true)]
    public void The_ring_only_catches_what_comes_slowly_and_straight(double aside, double speed, bool caught)
    {
        Mission m = Beside(new Vec3d(aside, -1.5, 0), new Vec3d(0, speed, 0));
        m.Assist = false;
        // The cap has to be out of the way first.
        while (m.Nose!.Cap < 1) m.Nose.Step(0.02);
        bool was = false;
        Until(m, () => { was |= !m.Dock!.Free; return m.Dock!.IsDocked; }, 60);
        Assert.Equal(caught, was);
        if (!caught) Assert.True(m.Dock!.HardestHit > 0.05 && m.Dock.Drift.Y < 0);
    }

    [Fact]
    public void Both_together_keep_their_momentum_through_a_bump()
    {
        Mission m = Beside(new Vec3d(0.5, -1.2, 0), new Vec3d(0, 1, 0));
        m.Assist = false;
        while (m.Nose!.Cap < 1) m.Nose.Step(0.02);
        Station station = m.Dock!.Station;
        Vec3d Both() => (m.Upper.State.Velocity * m.Upper.Mass.Mass + station.Velocity * station.Mass.Mass) / (m.Upper.Mass.Mass + station.Mass.Mass);
        Vec3d before = Both(), pull = m.Upper.Body.Gravity(station.Position);
        double start = m.Time;
        Until(m, () => m.Dock.HardestHit > 0, 10);
        Vec3d fell = (pull + m.Upper.Body.Gravity(station.Position)) * ((m.Time - start) / 2);
        Near(before + fell, Both(), 0.01);
    }

    [Fact]
    public void Ramming_the_station_wrecks_the_capsule()
    {
        Mission m = Beside(new Vec3d(1.5, -30, 0), new Vec3d(0, 9, 0));
        m.Assist = false;
        Until(m, () => m.Upper.State.Phase == FlightPhase.Crashed, 20);
        Assert.Contains("station", m.Upper.Events.Last(e => e.Kind == FlightEventKind.Crashed).Detail);
    }

    [Fact]
    public void The_docked_hatch_opens_without_letting_the_air_out()
    {
        Mission m = Beside(new Vec3d(0, -3, 0));
        m.Meet(true);
        Until(m, () => m.Dock!.IsDocked, 300);
        Assert.True(m.Dock!.IsDocked && m.CanOpenNose);
        m.Nose!.Opens = true;
        Until(m, () => m.Nose.IsOpen, 30);
        Assert.True(m.Nose.IsOpen && m.Nose.Breathes);
        // The station's own hatch opens for whoever floats up to it.
        Doorway way = m.Dock.WayIn!;
        Assert.True(way.Visited && way.Open == 0);
        m.Dock.Station.Someone = new Guest(m.Dock.Port.At);
        Until(m, () => way.Open == 1, 5);
        Assert.Equal(1, way.Open);
        m.Dock.Station.Someone = null;
        Assert.False(m.Undock());
        m.Nose.Opens = false;
        Until(m, () => m.Nose.Hatch == 0, 30);
        Assert.True(m.Undock());
    }

    [Fact]
    public void Someone_outside_the_station_flies_next_to_it()
    {
        Mission m = Beside(new Vec3d(0, -3, 0));
        m.Meet(true);
        Until(m, () => m.Dock!.IsDocked, 300);
        m.Nose!.Opens = true;
        Until(m, () => m.Nose.IsOpen, 30);
        Assert.False(m.Undock());
        var me = new Spacewalker(m.Upper, new CargoTests.Space(), new Vec3d(4, 12, 3), default, m.SuitJets);
        (m.Outside, m.Away) = (me, true);
        Until(m, () => false, 60);
        // The assist holds them against the little that the orbit pulls on them, with gas that nobody fills up.
        Assert.True((me.Place - new Vec3d(4, 12, 3)).Length < 0.1, $"{me.Place}");
        Assert.InRange(m.SuitJets.Left, 0.8, 0.9999);
        (m.Outside, m.Away) = (null, true);
        double left = m.SuitJets.Gas;
        Until(m, () => false, 1);
        Assert.Equal(left, m.SuitJets.Gas);
        m.Away = false;
        Until(m, () => false, 3);
        Assert.Equal(1, m.SuitJets.Left);
    }
}
