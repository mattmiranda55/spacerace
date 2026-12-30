using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    public enum DockStep
    {
        Free,
        /// <summary>The station's soft ring has hold of the capsule, and its springs take the last bit of speed out.</summary>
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
    /// A capsule and a station: where they are from each other, what happens when they touch, and being docked. The station's port has a soft ring on springs that sticks out.
    /// It catches the capsule's ring if that comes slowly and straight enough. Everything else bounces off, or breaks.
    /// </summary>
    public sealed class Dock
    {
        /// <summary>How far the soft ring sticks out, in meters.</summary>
        public const double SticksOut = 0.3;
        /// <summary>The petals steer the capsule's ring in from this far off, in meters, and from these angles. The real standard for docking ports (IDSS) has 0.1 m and 4 degrees.</summary>
        public const double MostOff = 0.12, MostTilt = 5 * Constants.Degree;
        /// <summary>What the springs can take without hitting the end, in joules, and what breaks the port or the capsule. These are guesses.</summary>
        private const double SpringsTake = 400, BreaksPort = 5_000, BreaksHull = 60_000;
        /// <summary>The springs and their dampers, along and round.</summary>
        private const double Stiff = 15_000, Damps = 14_000, TurnStiff = 300_000, TurnDamps = 260_000;
        private const double PullsFor = 10, HooksFor = 6, Still = 0.004;
        /// <summary>How big the gap between the hatches is, in cubic meters, how quickly air goes in, in kg/s, and how wide the valve is that lets it out, in meters.</summary>
        private const double Gap = 3.2, Fills = 0.4, Valve = 0.08;
        /// <summary>How hard the springs push it off again, in newton seconds. It leaves at about 0.1 m/s.</summary>
        private const double PushesOff = 700;
        /// <summary>The share of their speed into each other that they part with, and how much they rub.</summary>
        private const double Bounce = 0.2, Rubs = 0.2;
        /// <summary>The ring is ready to catch something again once that has been this far away.</summary>
        private const double ReadyFrom = 1;
        /// <summary>The capsule's ring above the bottom of its own part, and how big around it is, from art/crew-cabin.</summary>
        private const double RingUp = 4.22, RingRadius = 0.7;
        /// <summary>The way that's up for someone in the capsule's seats, along the rocket's axes.</summary>
        public static readonly Vec3d SeatUp = new Vec3d(Math.Sin(155 * Constants.Degree), 0, -Math.Cos(155 * Constants.Degree));

        public readonly Station Station;
        private readonly Flight _ship;
        private readonly NoseHatch _nose;
        private readonly double _ring;
        private readonly List<Vec3d> _body = new List<Vec3d>(), _trunk = new List<Vec3d>(), _shutNose = new List<Vec3d>(), _openNose = new List<Vec3d>();
        private double _since;
        private bool _ready = true;
        /// <summary>How far the capsule is turned round from the station when it's in.</summary>
        private double _turned;

        public Dock(Station station, Flight ship, NoseHatch nose)
        {
            (Station, _ship, _nose) = (station, ship, nose);
            Rocket.PlacedPart capsule = ship.Rocket.Parts.First(p => p.Spec.Seats > 0), below = ship.Rocket.Parts.Last(p => p.Bottom < capsule.Bottom && p.Offset == 0);
            _ring = capsule.Bottom + RingUp;
            foreach (double up in new[] { 0, 1.65, 2.85 }) Around(_body, capsule.Spec.WidthAt(up) / 2, capsule.Bottom + up);
            Around(_trunk, below.Spec.Diameter / 2, below.Bottom);
            Around(_shutNose, 0.85, capsule.Bottom + 4.5);
            _shutNose.Add(new Vec3d(0, capsule.Bottom + capsule.Spec.Length, 0));
            Around(_openNose, RingRadius, _ring);
            // The cap stands up beside the ring.
            foreach (var (out_, up) in new[] { (1.5, 6.2), (2.4, 5.2) }) _openNose.Add(SeatUp * out_ + Vec3d.UnitY * (capsule.Bottom + up));
        }

        private static void Around(List<Vec3d> points, double radius, double up)
        {
            const int count = 12;
            for (int i = 0; i < count; i++) points.Add(new Vec3d(Math.Cos(i * 2 * Math.PI / count) * radius, up, Math.Sin(i * 2 * Math.PI / count) * radius));
        }

        public DockStep Step { get; private set; }
        public bool Free => Step == DockStep.Free;
        /// <summary>The hooks are shut and there's air between the hatches.</summary>
        public bool IsDocked => Step == DockStep.Docked;
        /// <summary>It came in too hard once, so nothing can dock any more.</summary>
        public bool Broken { get; private set; }
        /// <summary>Between the capsule's hatch and the station's.</summary>
        public AirRoom Between { get; private set; } = new AirRoom(Gap, 0);

        /// <summary>Where the capsule's ring is from the port, and how it moves, along the station's axes. On its way in Y is below 0.</summary>
        public Vec3d Place { get; private set; }
        public Vec3d Drift { get; private set; }
        /// <summary>How the whole capsule moves past the station, without its own turning.</summary>
        public Vec3d Glide { get; private set; }
        /// <summary>How far off straight it points, and is rolled, in radians.</summary>
        public double Tilt { get; private set; }
        public double Rolled { get; private set; }
        public double Distance => Place.Length;
        /// <summary>How far the soft ring sticks out now, and how the capsule's ring sits on it.</summary>
        public double RingOut { get; private set; } = SticksOut;

        /// <summary>The way to hold the capsule so it goes in straight: its nose and its own x, in the world.</summary>
        internal (Vec3d nose, Vec3d side) Straight
        {
            get
            {
                Quatd held = Station.Attitude * Quatd.FromAxisAngle(Vec3d.UnitY, Seat);
                return (held.Rotate(Vec3d.UnitY), held.Rotate(Vec3d.UnitX));
            }
        }

        /// <summary>Turned round this far, the seats have the same way up as the station.</summary>
        private static readonly double Seat = -Math.Atan2(SeatUp.X, SeatUp.Z);
        /// <summary>The three petals fit in three ways.</summary>
        private const double Third = 2 * Math.PI / 3;

        private double Turned()
        {
            Vec3d x = Station.Attitude.InverseRotate(_ship.State.Attitude.Rotate(Vec3d.UnitX));
            return Math.Atan2(-x.Z, x.X);
        }

        private void Look()
        {
            FlightState s = _ship.State;
            Vec3d ring = _ship.PointAt(_ring), arm = _ship.State.Attitude.InverseRotate(ring - s.Position);
            Place = Station.PlaceOf(ring);
            Drift = Station.DriftOf(ring, s.Velocity + s.Attitude.Rotate(Vec3d.Cross(s.TurnRate, arm)));
            Glide = Station.DriftOf(s.Position, s.Velocity);
            Tilt = Vec3d.Angle(_ship.Nose, Station.Attitude.Rotate(Vec3d.UnitY));
            Rolled = Math.IEEERemainder(Turned() - Seat, Third);
        }

        /// <summary>Lets the capsule go. Both hatches have to be shut.</summary>
        public bool LetGo()
        {
            if (!IsDocked || _nose.Opens || _nose.Hatch > 0) return false;
            Go(DockStep.LettingGo);
            return true;
        }

        private void Go(DockStep step) => (Step, _since) = (step, 0);

        /// <summary>One step for the station, after the capsule has taken its own.</summary>
        internal void Advance(double dt)
        {
            Station.Step(dt);
            _since += dt;
            if (_ship.State.Phase != FlightPhase.Flying)
            {
                if (!Free) (Step, RingOut) = (DockStep.Free, SticksOut);
                return;
            }
            if (Step >= DockStep.Hooks) HoldOn();
            Look();
            switch (Step)
            {
                case DockStep.Free:
                    _ready |= Distance > ReadyFrom;
                    if (Distance > 40) return;
                    if (_ready && !Catches()) Touch();
                    else if (!_ready) Touch();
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
                    // Seen from the station, the capsule is on the same line and the same way up along it.
                    MassProperties its = _ship.Mass;
                    Station.Carry(new MassProperties(its.Mass, its.Center - _ring, its.RollInertia, its.PitchInertia));
                    Between = new AirRoom(Gap, 0);
                    Go(DockStep.Hooks);
                    HoldOn();
                    break;
                case DockStep.Hooks:
                    if (_since < HooksFor) break;
                    Between.Fill(Fills, dt);
                    if (Between.Pressure < AirRoom.Full) break;
                    _nose.Beyond = Between;
                    Go(DockStep.Docked);
                    break;
                case DockStep.LettingGo:
                    _nose.Beyond = null;
                    Between.Through(AirRoom.Holes(1, Valve), 0, dt);
                    if (Between.Pressure > 1_000 || _since < HooksFor) break;
                    Station.Carry(null);
                    _ready = false;
                    RingOut = 0;
                    Go(DockStep.Free);
                    Push(_ship.PointAt(_ring), Station.Attitude.Rotate(Vec3d.UnitY) * -PushesOff);
                    break;
            }
            if (Free && _ready) RingOut = Math.Min(RingOut + SticksOut / PullsFor * dt, SticksOut);
        }

        /// <summary>The capsule is one thing with the station.</summary>
        private void HoldOn()
        {
            FlightState s = _ship.State;
            s.Attitude = (Station.Attitude * Quatd.FromAxisAngle(Vec3d.UnitY, _turned)).Normalized;
            Vec3d arm = s.Attitude.Rotate(_ship.Mass.Balance - new Vec3d(0, _ring, 0));
            s.Position = Station.PointAt(Vec3d.Zero) + arm;
            s.Velocity = Station.VelocityAt(Station.PlaceOf(s.Position));
            s.TurnRate = s.Attitude.InverseRotate(Station.Attitude.Rotate(Station.TurnRate));
            s.NoseTarget = s.SideTarget = Vec3d.Zero;
        }

        /// <summary>How much of a push it would take to stop the capsule here, as the mass it feels like, in kg.</summary>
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
            if (Broken || RingOut < SticksOut || _nose.Cap < 1 || Place.Y < -SticksOut || Place.Y > -SticksOut + 0.1 || closing <= 0) return false;
            if (Math.Sqrt(Place.X * Place.X + Place.Z * Place.Z) > MostOff || Tilt > MostTilt || Math.Abs(Rolled) > MostTilt) return false;
            if (Heft(_ship.PointAt(_ring), _ship.Nose) * Drift.LengthSquared / 2 > SpringsTake) return false;
            _ship.State.NoseTarget = _ship.State.SideTarget = Vec3d.Zero;
            Go(DockStep.Caught);
            return true;
        }

        /// <summary>The ring's springs pull the two together and straight, and its dampers stop them.</summary>
        private void Springs(double dt)
        {
            FlightState s = _ship.State;
            Vec3d off = Place - new Vec3d(0, -RingOut, 0);
            Push(_ship.PointAt(_ring), Station.Attitude.Rotate(off * -Stiff - Drift * Damps) * dt);
            Quatd here = Station.Attitude;
            Vec3d nose = here.InverseRotate(_ship.Nose), turns = here.InverseRotate(s.Attitude.Rotate(s.TurnRate)) - Station.TurnRate;
            Vec3d twist = here.Rotate((Vec3d.Cross(nose, Vec3d.UnitY) - Vec3d.UnitY * Rolled) * TurnStiff - turns * TurnDamps) * dt;
            _ship.Twist(twist);
            Station.Twist(-twist);
        }

        /// <summary>Where the capsule runs into the station, they push each other away.</summary>
        private void Touch()
        {
            for (int i = 0; i < 4; i++)
            {
                double deepest = 0;
                Vec3d where = default, way = default;
                IEnumerable<Vec3d> points = _body.Concat(_nose.Cap > 0.5 ? _openNose : _shutNose);
                if (!_ship.HasShield) points = points.Concat(_trunk);
                Quatd turned = Station.Attitude.Inverse * _ship.State.Attitude;
                Vec3d from = Station.PlaceOf(_ship.State.Position), balance = _ship.Mass.Balance;
                foreach (Vec3d point in points)
                {
                    Vec3d at = from + turned.Rotate(point - balance);
                    var (distance, out_) = Station.Nearest(at);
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
                if (hits > BreaksPort && where.Y < 0.5) Broken = true;
                double push = heft * into * (1 + Bounce);
                Vec3d along = past + way * into;
                Push(spot, way * push - along.Normalized * Math.Min(Rubs * push, Heft(spot, along.Normalized) * along.Length));
            }
        }

        /// <summary>The fastest it has run into the station, in m/s.</summary>
        public double HardestHit { get; private set; }
    }
}
