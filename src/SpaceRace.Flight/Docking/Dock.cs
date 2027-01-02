using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    public enum DockStep
    {
        Free,
        /// <summary>The station's soft ring has hold of the visitor, and its springs take the last bit of speed out.</summary>
        Caught,
        /// <summary>The ring pulls it in.</summary>
        PullsIn,
        /// <summary>The hooks shut, and air goes in between the hatches.</summary>
        Hooks,
        Docked,
        /// <summary>The air between the hatches goes out before the hooks open.</summary>
        LettingGo,
    }

    /// <summary>
    /// A station and something that comes to dock: where they are from each other, what happens when they touch, and being docked. The port has a soft ring on springs that
    /// sticks out. It catches the other ring if that comes slowly and straight enough. Everything else bounces off, or breaks.
    /// </summary>
    public sealed class Dock
    {
        /// <summary>How far the soft ring sticks out, in meters.</summary>
        public const double SticksOut = 0.3;
        /// <summary>The petals steer the other ring in from this far off, in meters, and from these angles. The real standard for docking ports (IDSS) has 0.1 m and 4 degrees.</summary>
        public const double MostOff = 0.12, MostTilt = 5 * Constants.Degree;
        /// <summary>What the springs can take without hitting the end, in joules, and what breaks the port or the visitor. These are guesses.</summary>
        private const double SpringsTake = 400, BreaksPort = 5_000, BreaksHull = 60_000;
        /// <summary>The springs and their dampers, along and round.</summary>
        private const double Stiff = 15_000, Damps = 14_000, TurnStiff = 300_000, TurnDamps = 260_000;
        /// <summary>A hit this close to the middle of a port is on the port, in meters.</summary>
        private const double NearPort = 1.1;
        private const double PullsFor = 10, HooksFor = 6, Still = 0.004;
        /// <summary>How big the gap between the hatches is, in cubic meters, how quickly air goes in, in kg/s, and how wide the valve is that lets it out, in meters.</summary>
        private const double Gap = 3.2, Fills = 0.4, Valve = 0.08;
        /// <summary>How hard the springs push it off again, in newton seconds. It leaves at about 0.1 m/s.</summary>
        private const double PushesOff = 700;
        /// <summary>The share of their speed into each other that they part with, and how much they rub.</summary>
        private const double Bounce = 0.2, Rubs = 0.2;
        /// <summary>The ring is ready to catch something again once that has been this far away.</summary>
        private const double ReadyFrom = 1;
        /// <summary>The port it aims for stays the same from this close on, in meters, until someone picks another.</summary>
        private const double Settles = 1_000;

        public readonly Station Station;
        public readonly Visitor Visitor;
        private readonly Flight _ship;
        private double _since;
        private bool _ready = true, _settled;
        /// <summary>How far the visitor is turned round from the port when it's in.</summary>
        private double _turned;
        private readonly HashSet<int> _broken = new HashSet<int>();

        /// <summary>Null without a station that has a port left.</summary>
        public static Dock? With(Station? station, Visitor? visitor) => station?.Ports.Count > 0 && visitor != null ? new Dock(station, visitor) : null;

        private Dock(Station station, Visitor visitor)
        {
            (Station, Visitor, _ship) = (station, visitor, visitor.Ship);
            Aim();
            Look();
        }

        /// <summary>The port it's going for, by its number in <see cref="Station.Ports"/>.</summary>
        public int Number { get; private set; }
        /// <summary>The same in the station's axes, and how it's held in the world. Y points into the station.</summary>
        public Pose Port => Station.Ports[Number];
        public Quatd Held => Station.Attitude * Port.Turn;

        /// <summary>Goes for the nearest port that has room in front of it.</summary>
        private void Aim()
        {
            Vec3d from = Station.PlaceOf(_ship.State.Position);
            Number = Enumerable.Range(0, Station.Ports.Count).OrderBy(port => _broken.Contains(port)).ThenBy(port => !Station.HasRoom(Station.Ports[port])).ThenBy(port => (Station.Ports[port].At - from).LengthSquared).First();
        }

        /// <summary>Keeps to the port it's going for now.</summary>
        internal void Settle() => _settled = true;

        /// <summary>Goes for the next free port instead.</summary>
        public void NextPort()
        {
            if (!Free) return;
            _settled = true;
            for (int i = 0; i < Station.Ports.Count; i++)
            {
                Number = (Number + 1) % Station.Ports.Count;
                if (!Broken) break;
            }
            Look();
        }

        public DockStep Step { get; private set; }
        public bool Free => Step == DockStep.Free;
        /// <summary>The hooks are shut and there's air between the hatches.</summary>
        public bool IsDocked => Step == DockStep.Docked;
        /// <summary>Into the room behind this port. Null if there's none.</summary>
        public Doorway? WayIn => Station.WayIn(Port);
        /// <summary>Something came into this port too hard once, so nothing can dock there any more.</summary>
        public bool Broken => _broken.Contains(Number);
        /// <summary>Between the two hatches.</summary>
        public AirRoom Between { get; private set; } = new AirRoom(Gap, 0);

        /// <summary>Where the visitor's ring is from the port, and how it moves, along the port's axes. On its way in Y is below 0.</summary>
        public Vec3d Place { get; private set; }
        public Vec3d Drift { get; private set; }
        /// <summary>How the whole visitor moves past the station, without its own turning.</summary>
        public Vec3d Glide { get; private set; }
        /// <summary>How far off straight it points, and how far it's rolled from the nearest way it fits, in radians.</summary>
        public double Tilt { get; private set; }
        public double Rolled { get; private set; }
        /// <summary>How far it still has to roll to be turned the way it's wanted.</summary>
        internal double RollsOn { get; private set; }
        public double Distance => Place.Length;
        /// <summary>How far the soft ring sticks out now.</summary>
        public double RingOut { get; private set; } = SticksOut;

        /// <summary>The way to hold the visitor so it goes in straight: its nose and its own x, in the world.</summary>
        internal (Vec3d nose, Vec3d side) Straight
        {
            get
            {
                Quatd held = Station.Attitude * Within(Visitor.Turned).Turn;
                return (held.Rotate(Vec3d.UnitY), held.Rotate(Vec3d.UnitX));
            }
        }

        /// <summary>The visitor's own axes in the station's, when it's in the port and turned round this far.</summary>
        private Pose Within(double turned) => Port * new Pose(Vec3d.Zero, Quatd.FromAxisAngle(Vec3d.UnitY, turned)) * Visitor.Ring.Inverse;
        /// <summary>The same for the way it's meant to go in.</summary>
        internal Pose Sitting => Within(Visitor.Turned);
        /// <summary>The same for how it sits there now that it's docked.</summary>
        internal Pose Sits => Within(_turned);

        private double Turned()
        {
            Vec3d x = Held.InverseRotate(_ship.State.Attitude.Rotate(Visitor.Ring.Turn.Rotate(Vec3d.UnitX)));
            return Math.Atan2(-x.Z, x.X);
        }

        private Vec3d RingAt => _ship.State.Position + _ship.State.Attitude.Rotate(Visitor.Ring.At - _ship.Mass.Balance);

        private void Look()
        {
            FlightState s = _ship.State;
            Vec3d ring = RingAt, arm = s.Attitude.InverseRotate(ring - s.Position);
            Pose port = Port;
            Place = port.Own(Station.PlaceOf(ring));
            Drift = port.Turn.InverseRotate(Station.DriftOf(ring, s.Velocity + s.Attitude.Rotate(Vec3d.Cross(s.TurnRate, arm))));
            Glide = port.Turn.InverseRotate(Station.DriftOf(s.Position, s.Velocity));
            Tilt = Vec3d.Angle(s.Attitude.Rotate(Visitor.Ring.Turn.Rotate(Vec3d.UnitY)), Held.Rotate(Vec3d.UnitY));
            double off = Turned() - Visitor.Turned;
            Rolled = Math.IEEERemainder(off, Visitor.Fits);
            RollsOn = Math.IEEERemainder(off, 2 * Math.PI);
        }

        /// <summary>Lets the visitor go. Its hatch has to be shut.</summary>
        public bool LetGo()
        {
            if (!IsDocked || !Visitor.MayLeave) return false;
            Go(DockStep.LettingGo);
            return true;
        }

        private void Go(DockStep step) => (Step, _since) = (step, 0);

        /// <summary>One step for the station, after the visitor has taken its own.</summary>
        internal void Advance(double dt)
        {
            Station.Step(dt);
            Station.StepArms(dt, this);
            _since += dt;
            if (_ship.State.Phase != FlightPhase.Flying)
            {
                if (!Free) (Step, RingOut) = (DockStep.Free, SticksOut);
                return;
            }
            if (Step >= DockStep.Hooks) HoldOn();
            if (Free && !_settled)
            {
                Aim();
                _settled = (_ship.State.Position - Station.Position).Length < Settles;
            }
            Look();
            switch (Step)
            {
                case DockStep.Free:
                    _ready |= Distance > ReadyFrom;
                    if ((_ship.State.Position - Station.Position).Length > Station.Reach + 2 * Visitor.Reach) return;
                    // An arm keeps what it carries away from everything by itself.
                    if (!(_ready && Catches()) && !Carried) Touch();
                    break;
                case DockStep.Caught:
                    Springs(dt);
                    if (_since > 2 && Drift.Length < Still && Tilt < 0.3 * Constants.Degree) Go(DockStep.PullsIn);
                    break;
                case DockStep.PullsIn:
                    RingOut = Math.Max(RingOut - SticksOut / PullsFor * dt, 0);
                    Springs(dt);
                    if (RingOut > 0 || Drift.Length > Still) break;
                    _turned = Turned() - Rolled;
                    Station.Carry(_ship.Mass.Placed(Sits));
                    Between = new AirRoom(Gap, 0);
                    Go(DockStep.Hooks);
                    HoldOn();
                    break;
                case DockStep.Hooks:
                    if (_since < HooksFor) break;
                    Between.Fill(Fills, dt);
                    if (Between.Pressure < AirRoom.Full) break;
                    Visitor.Beyond = Between;
                    if (Visitor.Crewed && WayIn != null) WayIn.Visited = true;
                    Go(DockStep.Docked);
                    break;
                case DockStep.LettingGo:
                    Visitor.Beyond = null;
                    if (WayIn != null) WayIn.Visited = false;
                    Between.Through(AirRoom.Holes(1, Valve), 0, dt);
                    if (Between.Pressure > 1_000 || _since < HooksFor) break;
                    Station.Carry(null);
                    _ready = false;
                    RingOut = 0;
                    Go(DockStep.Free);
                    Push(RingAt, Held.Rotate(Vec3d.UnitY) * -PushesOff);
                    break;
            }
            if (Free && _ready) RingOut = Math.Min(RingOut + SticksOut / PullsFor * dt, SticksOut);
        }

        /// <summary>A robot arm has it.</summary>
        public bool Carried => Station.Arms.Any(arm => arm.Load == Visitor);

        /// <summary>The visitor is one thing with the station.</summary>
        private void HoldOn() => Hold(_ship, Station, Sits);

        /// <summary>Puts something where it is as a part of a station.</summary>
        /// <param name="sits">Its own axes in the station's.</param>
        internal static void Hold(Flight ship, Station station, Pose sits)
        {
            FlightState s = ship.State;
            Vec3d place = sits.Point(ship.Mass.Balance);
            s.Attitude = (station.Attitude * sits.Turn).Normalized;
            s.Position = station.PointAt(place);
            s.Velocity = station.VelocityAt(place);
            s.TurnRate = sits.Turn.InverseRotate(station.TurnRate);
            s.NoseTarget = s.SideTarget = Vec3d.Zero;
        }

        /// <summary>How much of a push it would take to stop the visitor here, as the mass it feels like, in kg.</summary>
        private double Heft(Vec3d point, Vec3d way)
        {
            MassProperties ship = _ship.Mass, station = Station.Mass;
            return 1 / (One(ship, _ship.State.Attitude, point - _ship.State.Position) + One(station, Station.Attitude, point - Station.Position));

            double One(MassProperties m, Quatd held, Vec3d arm)
            {
                Vec3d across = held.InverseRotate(Vec3d.Cross(arm, way));
                return 1 / m.Mass + Vec3d.Dot(across, m.Inertia.Solve(across));
            }
        }

        private void Push(Vec3d point, Vec3d push)
        {
            _ship.Bump(point, push);
            Station.Knock(Station.PlaceOf(point), -push);
        }

        private bool Catches()
        {
            double closing = Drift.Y;
            if (Broken || RingOut < SticksOut || !Visitor.Ready || Place.Y < -SticksOut || Place.Y > -SticksOut + 0.1 || closing <= 0) return false;
            if (Math.Sqrt(Place.X * Place.X + Place.Z * Place.Z) > MostOff || Tilt > MostTilt || Math.Abs(Rolled) > MostTilt) return false;
            if (Heft(RingAt, _ship.Nose) * Drift.LengthSquared / 2 > SpringsTake) return false;
            _ship.State.NoseTarget = _ship.State.SideTarget = Vec3d.Zero;
            Go(DockStep.Caught);
            return true;
        }

        /// <summary>The ring's springs pull the two together and straight, and its dampers stop them.</summary>
        private void Springs(double dt)
        {
            FlightState s = _ship.State;
            Vec3d off = Place - new Vec3d(0, -RingOut, 0);
            Push(RingAt, Held.Rotate(off * -Stiff - Drift * Damps) * dt);
            Quatd here = Held;
            Vec3d nose = here.InverseRotate(_ship.Nose), turns = here.InverseRotate(s.Attitude.Rotate(s.TurnRate)) - Port.Turn.InverseRotate(Station.TurnRate);
            Vec3d twist = here.Rotate((Vec3d.Cross(nose, Vec3d.UnitY) - Vec3d.UnitY * Rolled) * TurnStiff - turns * TurnDamps) * dt;
            _ship.Twist(twist);
            Station.Twist(-twist);
        }

        /// <summary>Where the visitor runs into the station, they push each other away.</summary>
        private void Touch()
        {
            for (int i = 0; i < 4; i++)
            {
                double deepest = 0;
                Vec3d where = default, way = default;
                Quatd turned = Station.Attitude.Inverse * _ship.State.Attitude;
                Vec3d from = Station.PlaceOf(_ship.State.Position), balance = _ship.Mass.Balance;
                foreach (Vec3d point in Visitor.Hull)
                {
                    Vec3d at = from + turned.Rotate(point - balance);
                    var (distance, out_) = Station.NearestWithArms(at);
                    if (distance >= deepest) continue;
                    (deepest, where, way) = (distance, at, Station.Attitude.Rotate(out_));
                }
                if (deepest >= 0) return;
                FlightState s = _ship.State;
                Vec3d spot = Station.PointAt(where), past = s.Velocity + Vec3d.Cross(s.Attitude.Rotate(s.TurnRate), spot - s.Position) - Station.VelocityAt(where);
                double into = -Vec3d.Dot(past, way);
                s.Position -= way * deepest;
                if (into <= 0) continue;
                double heft = Heft(spot, way), hits = heft * into * into / 2;
                HardestHit = Math.Max(HardestHit, into);
                if (hits > BreaksHull)
                {
                    _ship.Wreck(FormattableString.Invariant($"hit the station at {into * 3.6:F0} km/h"));
                    return;
                }
                if (hits > BreaksPort && (where - Port.At).Length < NearPort) _broken.Add(Number);
                double push = heft * into * (1 + Bounce);
                Vec3d along = past + way * into;
                Push(spot, way * push - along.Normalized * Math.Min(Rubs * push, Heft(spot, along.Normalized) * along.Length));
            }
        }

        /// <summary>The fastest it has run into the station, in m/s.</summary>
        public double HardestHit { get; private set; }
    }
}
