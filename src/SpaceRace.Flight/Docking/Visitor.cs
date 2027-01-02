using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>Something that can dock: where its ring is, what it can bump into things with, and how it has to be turned.</summary>
    public abstract class Visitor
    {
        private const int Round = 12;

        public readonly Flight Ship;
        /// <summary>The middle of its docking ring, in its own axes. Y points ahead through it.</summary>
        internal readonly Pose Ring;
        /// <summary>It can go in turned round by this much, and by any number of times as much, in radians.</summary>
        internal abstract double Fits { get; }
        /// <summary>How far round from the port it wants to be.</summary>
        internal virtual double Turned => 0;
        /// <summary>Nothing covers the ring.</summary>
        internal virtual bool Ready => true;
        /// <summary>What sticks out of it, in its own axes.</summary>
        internal abstract IEnumerable<Vec3d> Hull { get; }
        /// <summary>What a robot arm can take hold of, in its own axes. Empty for something that flies itself in.</summary>
        internal virtual IEnumerable<Pose> Posts => Enumerable.Empty<Pose>();
        /// <summary>Rough shapes of everything on it, in its own axes, for a robot arm to keep away from.</summary>
        internal virtual IEnumerable<(Pose at, SolidSpec solid)> Solids => Enumerable.Empty<(Pose, SolidSpec)>();
        /// <summary>How far any of that is from the ring, at most.</summary>
        internal abstract double Reach { get; }
        /// <summary>Nobody is on their way through the hatches, so it can go.</summary>
        internal virtual bool MayLeave => true;
        /// <summary>There are people in it who can float over.</summary>
        internal virtual bool Crewed => false;
        /// <summary>The air between the hatches once it's docked, and null again after that.</summary>
        internal virtual AirRoom? Beyond { set { } }

        private protected Visitor(Flight ship, Pose ring) { (Ship, Ring) = (ship, ring); }

        internal static IEnumerable<Vec3d> Around(double radius, double up) =>
            Enumerable.Range(0, Round).Select(i => new Vec3d(Math.Cos(i * 2 * Math.PI / Round) * radius, up, Math.Sin(i * 2 * Math.PI / Round) * radius));
    }

    /// <summary>The small crew capsule. Three petals guide its ring in, so there are three ways it fits.</summary>
    public sealed class CapsuleVisitor : Visitor
    {
        /// <summary>The capsule's ring above the bottom of its own part, and how big around it is, from art/crew-cabin.</summary>
        private const double RingUp = 4.22, RingRadius = 0.7;
        /// <summary>The way that's up for someone in the capsule's seats, along the rocket's axes.</summary>
        public static readonly Vec3d SeatUp = new Vec3d(Math.Sin(155 * Constants.Degree), 0, -Math.Cos(155 * Constants.Degree));

        private readonly NoseHatch _nose;
        private readonly Vec3d[] _body, _trunk, _shutNose, _openNose;

        public CapsuleVisitor(Flight ship, NoseHatch nose) : this(ship, nose, ship.Rocket.Parts.First(p => p.Spec.Seats > 0)) { }

        private CapsuleVisitor(Flight ship, NoseHatch nose, Rocket.PlacedPart capsule)
            // Turned this way, the seats have the same way up as the port.
            : base(ship, new Pose(new Vec3d(0, capsule.Bottom + RingUp, 0), Quatd.FromAxisAngle(Vec3d.UnitY, Math.Atan2(SeatUp.X, SeatUp.Z))))
        {
            _nose = nose;
            Rocket.PlacedPart below = ship.Rocket.Parts.Last(p => p.Bottom < capsule.Bottom && p.Offset == 0);
            _body = new[] { 0, 1.65, 2.85 }.SelectMany(up => Around(capsule.Spec.WidthAt(up) / 2, capsule.Bottom + up)).ToArray();
            _trunk = Around(below.Spec.Diameter / 2, below.Bottom).ToArray();
            _shutNose = Around(0.85, capsule.Bottom + 4.5).Append(new Vec3d(0, capsule.Bottom + capsule.Spec.Length, 0)).ToArray();
            // The cap is folded back beside the ring.
            _openNose = Around(RingRadius, Ring.At.Y).Concat(new[] { (2.2, 4.62), (3.2, 5.19), (2.95, 3.4) }.Select(cap => SeatUp * cap.Item1 + Vec3d.UnitY * (capsule.Bottom + cap.Item2))).ToArray();
            Reach = _body.Concat(_trunk).Concat(_openNose).Max(point => (point - Ring.At).Length);
        }

        internal override double Fits => 2 * Math.PI / 3;
        internal override bool Ready => _nose.Cap == 1;
        internal override bool MayLeave => !_nose.Opens && _nose.Hatch == 0;
        internal override bool Crewed => true;
        internal override AirRoom? Beyond { set => _nose.Beyond = value; }
        internal override double Reach { get; }
        internal override IEnumerable<Vec3d> Hull
        {
            get
            {
                IEnumerable<Vec3d> points = _body.Concat(_nose.Cap > 0.5 ? _openNose : _shutNose);
                return Ship.HasShield ? points : points.Concat(_trunk);
            }
        }
    }

    /// <summary>Station parts on the last stage of a rocket from the VAB. They go in at any quarter turn.</summary>
    public sealed class PartVisitor : Visitor
    {
        private const double Quarter = Math.PI / 2;
        /// <summary>Two ports this close are joined, in meters.</summary>
        private const double Together = 0.02;

        private readonly BuiltFlight _ship;
        private readonly IReadOnlyList<CraftPart> _payload;
        private Vec3d[] _hull = { };
        private bool[] _attached = { };
        private double _reach;

        /// <summary>How many quarters the player has turned it.</summary>
        public int Quarters { get; private set; }
        internal void Turn() => Quarters = (Quarters + 1) % 4;

        private PartVisitor(BuiltFlight ship, IReadOnlyList<CraftPart> payload, Pose ring) : base(ship, ring) { (_ship, _payload) = (ship, payload); }

        /// <summary>The station parts on top of a rocket, with the port that goes in first. Null if that isn't all there is on top, or they don't hold together by their ports.</summary>
        internal static PartVisitor? Of(BuiltFlight ship)
        {
            BuiltRocket rocket = ship.Built;
            List<CraftPart> top = rocket.Parts.Where(part => rocket.Sections.Of(part) == rocket.Last).ToList();
            if (rocket.Sections.Count < 2 || top.Any(part => part.Spec.Module == null)) return null;
            var ports = top.SelectMany(part => Enumerable.Range(0, part.Spec.Module!.Ports.Length).Select(port => part.Pose * part.Spec.Module.PortOut(port))).ToList();
            bool Joined(Pose port) => ports.Any(other => (other.At - port.At).Length < Together && Vec3d.Dot(Way(other), Way(port)) < -0.999);
            if (ports.Count(Joined) != 2 * (top.Count - 1)) return null;
            List<Pose> ahead = ports.Where(port => !Joined(port) && Way(port).Y > 0.999).OrderByDescending(port => port.At.Y).ToList();
            return ahead.Count == 0 ? null : new PartVisitor(ship, top, ahead[0]);
        }

        private static Vec3d Way(Pose port) => port.Turn.Rotate(Vec3d.UnitY);

        internal override double Fits => Quarter;
        internal override double Turned => Quarters * Quarter;
        /// <summary>Everything else has been let go.</summary>
        internal bool Alone => _ship.State.Attached.Count(on => on) == 1 && _ship.State.Attached[_ship.Built.Last];

        /// <summary>Where its parts are in a station, seen from somewhere on the rocket.</summary>
        /// <param name="from">The rocket's own axes, in the station's.</param>
        internal IEnumerable<StationPart> Parts(Pose from) => _payload.Select(part => new StationPart(part.Spec, from * part.Pose, false));
        internal Pose First => _payload[0].Pose;

        internal override IEnumerable<Pose> Posts => _payload.SelectMany(part => Enumerable.Range(0, part.Spec.Module!.Posts.Length).Select(post => part.Pose * part.Spec.Module.Post(post)));
        internal override IEnumerable<(Pose at, SolidSpec solid)> Solids => _ship.Built.Parts.Where((part, i) => _ship.Has(i)).SelectMany(part =>
            (part.Spec.Module?.Solids ?? (IEnumerable<SolidSpec>)new[] { new SolidSpec { From = new[] { 0, 0.0, 0 }, To = new[] { 0, part.Spec.Length, 0 }, Radius = part.Spec.Diameter / 2 } }).Select(solid => (part.Pose, solid)));
        internal override IEnumerable<Vec3d> Hull { get { Look(); return _hull; } }
        internal override double Reach { get { Look(); return _reach; } }

        private void Look()
        {
            if (_attached.SequenceEqual(_ship.State.Attached)) return;
            _attached = (bool[])_ship.State.Attached.Clone();
            _hull = _ship.Built.Parts.Where((part, i) => _ship.Has(i)).SelectMany(part => (part.Spec.Module != null ? part.Spec.Module.Solids.SelectMany(solid => solid.Points())
                : Around(part.Spec.Diameter / 2, 0).Concat(Around(part.Spec.WidthAt(part.Spec.Length) / 2, part.Spec.Length))).Select(part.Pose.Point)).ToArray();
            _reach = _hull.Max(point => (point - Ring.At).Length);
        }
    }
}
