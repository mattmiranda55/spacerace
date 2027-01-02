using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>A part of a station. It's launched packed, and some open once they have room.</summary>
    public sealed class StationPart
    {
        /// <summary>Seconds it takes to open.</summary>
        private const double OpensIn = 30;

        public readonly PartSpec Spec;
        /// <summary>In the station's axes.</summary>
        public readonly Pose Pose;
        public ModuleSpec Module => Spec.Module!;
        /// <summary>From 0 for packed to 1.</summary>
        public double Open { get; private set; }
        internal bool Opens;
        /// <summary>There's a room in it that's ready for people.</summary>
        public bool Livable => Module.Room != null && (Module.Opened == null || Open == 1);
        /// <summary>What lets people out into space. Null for every other part.</summary>
        public readonly StationAirlock? Airlock;
        /// <summary>It's launched with a robot arm.</summary>
        internal bool HasArm => Module.Arm;
        /// <summary>People can float in.</summary>
        internal bool HasAir => Livable && Airlock?.LetsIn != false;
        private readonly Vec3d _middle;
        private readonly double _reach;

        public StationPart(PartSpec spec, Pose pose, bool open)
        {
            (Spec, Pose, Opens, Open) = (spec, pose, open, open ? 1 : 0);
            Airlock = Module.Room?.Out is WayOutSpec out_ ? new StationAirlock(out_) : null;
            List<Vec3d> points = Module.Solids.Concat(Module.Opened ?? Enumerable.Empty<SolidSpec>()).SelectMany(solid => solid.Points()).ToList();
            var low = new Vec3d(points.Min(p => p.X), points.Min(p => p.Y), points.Min(p => p.Z));
            var high = new Vec3d(points.Max(p => p.X), points.Max(p => p.Y), points.Max(p => p.Z));
            _middle = (low + high) / 2;
            _reach = points.Max(p => (p - _middle).Length);
        }

        internal void Step(double dt) => Open = Opens ? Math.Min(Open + dt / OpensIn, 1) : Open;

        internal MassProperties Mass => MassProperties.Cylinder(Spec.Mass, Spec.Diameter / 2, Spec.Length, Spec.Length / 2).Placed(Pose);
        /// <summary>How far anything on it is from a place, at most.</summary>
        internal double Reach(Vec3d from) => (Pose.Point(_middle) - from).Length + _reach;

        /// <param name="within">It's enough to know that it's farther than this.</param>
        public (double distance, Vec3d way) Nearest(Vec3d place, double within)
        {
            Vec3d own = Pose.Own(place);
            var nearest = (distance: (own - _middle).Length - _reach, way: Vec3d.UnitY);
            if (nearest.distance > within) return nearest;
            nearest.distance = double.PositiveInfinity;
            foreach (SolidSpec solid in Open > 0 && Module.Opened != null ? Module.Opened : Module.Solids)
            {
                var one = solid.Nearest(own);
                if (one.distance < nearest.distance) nearest = one;
            }
            return (nearest.distance, Pose.Turn.Rotate(nearest.way));
        }
    }

    /// <summary>Someone who floats around in a station, or on the outside of it.</summary>
    public readonly struct Guest
    {
        /// <summary>Where they are, in the station's axes.</summary>
        public readonly Vec3d At;
        /// <summary>They're outside.</summary>
        public readonly bool Out;
        /// <summary>They wear a jet pack, so they don't fit through the ports.</summary>
        public readonly bool Bulky;
        public Guest(Vec3d at, bool out_ = false, bool bulky = false) => (At, Out, Bulky) = (at, out_, bulky);
    }

    /// <summary>
    /// A space station, made of parts that were launched and joined one by one. Gyros keep Y pointing the way it goes and Z up, so it turns over once every lap.
    /// Its first part is at 0, standing along Y. Whatever bumps into it moves it.
    /// </summary>
    public sealed class Station
    {
        /// <summary>How high the autopilot takes the first part, in meters above the ground.</summary>
        public const double Height = 110_000;
        /// <summary>The launch waits until the station is this far ahead of the pad along its orbit, in radians. Then a rocket that has just got to orbit is a few degrees behind it, and catches up within a lap.</summary>
        private const double AheadOfPad = -20 * Constants.Degree;
        /// <summary>How many days a launch can wait for that.</summary>
        private const int MostDays = 60;
        /// <summary>The hardest its gyros can turn it, in newton meters, and how quickly they bring it back, in radians a second.</summary>
        private const double Gyros = 600, BringsBack = 0.05;
        /// <summary>Two ports this close are joined, in meters.</summary>
        private const double Together = 0.05;
        /// <summary>Someone this close to a room's port is in it, and they have to be this much farther into another to be in that, in meters.</summary>
        private const double AtDoor = 0.05, Lingers = 0.15;
        /// <summary>A port has room in front of it when nothing else of the station is this near to the way in, for this far, in meters.</summary>
        private const double RoomWide = 2.3, RoomFrom = 3, RoomTo = 18;

        private readonly List<StationPart> _parts;
        private MassProperties _alone;

        public readonly CelestialBody Body;
        public IReadOnlyList<StationPart> Parts => _parts;
        /// <summary>The ports nothing is joined to, in the station's axes. Y points into the station.</summary>
        public IReadOnlyList<Pose> Ports { get; private set; } = Array.Empty<Pose>();
        /// <summary>What a robot arm can hold on to, in the station's axes. Y points away from the station.</summary>
        public IReadOnlyList<Pose> Posts { get; private set; } = Array.Empty<Pose>();
        /// <summary>How far anything on it is from its center of mass, at most.</summary>
        internal double Reach { get; private set; }
        /// <summary>With whatever is docked to it.</summary>
        public MassProperties Mass { get; private set; }
        public double Time { get; private set; }
        /// <summary>Center of mass, like a rocket's.</summary>
        public Vec3d Position { get; private set; }
        public Vec3d Velocity { get; private set; }
        public Quatd Attitude { get; private set; }
        /// <summary>Radians per second about its own axes.</summary>
        public Vec3d TurnRate { get; private set; }

        /// <summary>Every way out of every room.</summary>
        public IReadOnlyList<Doorway> Doorways { get; private set; } = Array.Empty<Doorway>();
        /// <summary>Its robot arms.</summary>
        public IReadOnlyList<RobotArm> Arms => _arms;
        private readonly List<RobotArm> _arms = new List<RobotArm>();
        /// <summary>What someone stands on to ride an arm. Null without an arm and an airlock.</summary>
        public FootPlate? Plate { get; private set; }
        /// <summary>Who floats around in it. Null for nobody.</summary>
        public Guest? Someone;

        internal Station(CelestialBody body, IEnumerable<StationPart> parts, Vec3d position, Vec3d velocity, double time)
        {
            (Body, _parts, Position, Velocity, Time) = (body, parts.ToList(), position, velocity, time);
            Attitude = Level(position, velocity);
            TurnRate = Attitude.InverseRotate(Turning(position, velocity));
            Count();
        }

        /// <summary>One that starts with parts that a rocket has just let go of.</summary>
        internal static Station From(BuiltFlight payload, Pose first, IEnumerable<StationPart> parts)
        {
            FlightState s = payload.State;
            return new Station(payload.Body, parts, s.Position, s.Velocity, s.Time) { Attitude = (s.Attitude * first.Turn).Normalized, TurnRate = first.Turn.InverseRotate(s.TurnRate) };
        }

        private void Count()
        {
            _alone = _parts.Aggregate(default(MassProperties), (sum, part) => sum.Plus(part.Mass));
            Mass = _alone;
            Reach = _parts.Max(part => part.Reach(_alone.Balance));
            List<Pose> all = _parts.SelectMany(part => Enumerable.Range(0, part.Module.Ports.Length).Select(port => part.Pose * part.Module.PortIn(port))).ToList();
            Ports = all.Where(port => !all.Any(other => Meet(port, other))).ToList();
            foreach (StationPart part in _parts)
                if (part.HasArm && _arms.All(arm => arm.Home != part)) _arms.Add(new RobotArm(this, part));
            if (Plate == null && _arms.Count > 0 && _parts.Find(part => part.Airlock != null) is StationPart airlock) Plate = new FootPlate(airlock, airlock.Module.Room!.Out!.Plate);
            Posts = _parts.SelectMany(part => Enumerable.Range(0, part.Module.Posts.Length).Select(post => part.Pose * part.Module.Post(post))).ToList();
            Doorways = _parts.Where(part => part.Module.Room != null).SelectMany(part => Enumerable.Range(0, part.Module.Ports.Length).Select(port => new Doorway(part, port))).ToList();
            foreach (Doorway one in Doorways) (one.Joined, one.Other) = (all.Any(port => Meet(one.Place, port)), Doorways.FirstOrDefault(other => Meet(one.Place, other.Place)));
        }

        /// <summary>Two ports are joined: they're in the same place and face each other.</summary>
        private static bool Meet(Pose a, Pose b) => (a.At - b.At).Length < Together && Vec3d.Dot(a.Turn.Rotate(Vec3d.UnitY), b.Turn.Rotate(Vec3d.UnitY)) < 0;

        /// <summary>The way in through one of its ports, or null if there's no room behind it.</summary>
        public Doorway? WayIn(Pose port) => Doorways.FirstOrDefault(one => (one.Place.At - port.At).Length < Together);

        /// <summary>The room that someone at a place on it is in, or null. They stay in the one they're in until they're well into another.</summary>
        public StationPart? RoomAt(Vec3d place, StationPart? now)
        {
            (StationPart? part, double distance) best = (null, AtDoor);
            foreach (StationPart part in _parts)
            {
                if (part.Module.Room == null) continue;
                double distance = part.Nearest(place, double.PositiveInfinity).distance - (part == now ? Lingers : 0);
                if (distance < best.distance) best = (part, distance);
            }
            return best.part;
        }

        /// <summary>Joins more parts to it, for good.</summary>
        internal void Add(IEnumerable<StationPart> parts)
        {
            Vec3d zero = PointAt(Vec3d.Zero), speed = VelocityAt(Vec3d.Zero);
            _parts.AddRange(parts);
            Count();
            Position = zero + Attitude.Rotate(Mass.Balance);
            Velocity = speed + Attitude.Rotate(Vec3d.Cross(TurnRate, Mass.Balance));
        }

        /// <summary>The lowest it gets above the ground.</summary>
        internal double Lowest => Orbit.FromState(Position, Velocity, Body.Mu).PeriapsisRadius - Body.Radius;
        internal double Lap => Orbit.FromState(Position, Velocity, Body.Mu).Period;

        /// <summary>How high to go first on the way to it. Lower down a lap is shorter, so whatever waits there catches up.</summary>
        internal double CatchUpHeight => Math.Clamp(Lowest - 10_000, 80_000, 100_000);

        /// <summary>Whatever brought its parts is out of the way, so they can open.</summary>
        internal void Open()
        {
            foreach (StationPart part in _parts) part.Opens = true;
        }

        /// <summary>
        /// The same station at the moment of a later launch from a pad, with the clock at 0. The launch is on the day that lines up best within <see cref="MostDays"/>,
        /// as the pad turns under the station's orbit.
        /// </summary>
        public Station ForLaunch(GroundSite pad)
        {
            // Rockets go up due east, so the best moment is when the way east from the pad runs along the orbit.
            Vec3d round = Vec3d.Cross(Position, Velocity).Normalized;
            double turns = Body.SpinRate, day = 2 * Math.PI / turns, first = (Math.Atan2(-round.Y, -round.X) - pad.Longitude) / turns;
            first += Math.Ceiling((Time - first) / day + 0.5) * day;
            double passes = 2 * Math.PI / Lap - turns * Math.Cos(pad.Latitude), best = double.PositiveInfinity, leaves = first;
            for (int i = 0; i < MostDays; i++)
            {
                double at = first + i * day, late = Behind(at) / passes;
                if (Math.Abs(late) >= Math.Abs(best)) continue;
                (best, leaves) = (late, at + late);
            }
            leaves += Behind(leaves) / passes;
            var (r, v) = Kepler.Propagate(Position, Velocity, Body.Mu, leaves - Time);
            Quatd back = Body.Turned(leaves).Inverse;
            var later = new Station(Body, _parts, back.Rotate(r), back.Rotate(v), 0);
            foreach (RobotArm arm in _arms) later.Put(arm.Home, arm.Foot, arm.Angles);
            return later;

            // How much farther along its orbit it should be by then.
            double Behind(double at)
            {
                Vec3d up = CelestialBody.Up(Body.PointAbove(pad, 0, at)).Without(round).Normalized, there = Kepler.Propagate(Position, Velocity, Body.Mu, at - Time).position;
                return Math.IEEERemainder(AheadOfPad - Math.Atan2(Vec3d.Dot(round, Vec3d.Cross(up, there)), Vec3d.Dot(up, there)), 2 * Math.PI);
            }
        }

        /// <summary>How it's held at a point of its orbit.</summary>
        public static Quatd Level(Vec3d position, Vec3d velocity)
        {
            Vec3d up = CelestialBody.Up(position), ahead = velocity.Without(up).Normalized;
            return Pose.Facing(ahead, Vec3d.Cross(ahead, up));
        }

        /// <summary>How fast something turns that stays level all the way round, in world axes.</summary>
        internal static Vec3d Turning(Vec3d position, Vec3d velocity) => Vec3d.Cross(position, velocity) / position.LengthSquared;

        /// <summary>A place on it, in the world.</summary>
        public Vec3d PointAt(Vec3d place) => Position + Attitude.Rotate(place - Mass.Balance);
        /// <summary>The other way.</summary>
        public Vec3d PlaceOf(Vec3d point) => Attitude.InverseRotate(point - Position) + Mass.Balance;
        /// <summary>How fast something at a point moves past it, along its own axes.</summary>
        internal Vec3d DriftOf(Vec3d point, Vec3d velocity) => Attitude.InverseRotate(velocity - Velocity) - Vec3d.Cross(TurnRate, Attitude.InverseRotate(point - Position));
        public Vec3d VelocityAt(Vec3d place) => Velocity + Attitude.Rotate(Vec3d.Cross(TurnRate, place - Mass.Balance));

        public void Step(double dt)
        {
            foreach (StationPart part in _parts) part.Step(dt);
            foreach (Doorway way in Doorways) way.Step(dt, Someone);
            foreach (StationPart part in _parts) part.Airlock?.Step(dt, Doorways.All(way => way.Part != part || way.Open == 0));
            Vec3d r = Position, v = Velocity;
            Vec3d a = Body.Gravity(r), v2 = v + a * (dt / 2), b = Body.Gravity(r + v * (dt / 2));
            Vec3d v3 = v + b * (dt / 2), c = Body.Gravity(r + v2 * (dt / 2)), v4 = v + c * dt, d = Body.Gravity(r + v3 * dt);
            Position = r + (v + 2 * v2 + 2 * v3 + v4) * (dt / 6);
            Velocity = v + (a + 2 * b + 2 * c + d) * (dt / 6);
            Time += dt;

            Quatd off = Attitude.Inverse * Level(Position, Velocity);
            Vec3d error = new Vec3d(off.X, off.Y, off.Z) * (off.W < 0 ? -2 : 2), wanted = Attitude.InverseRotate(Turning(Position, Velocity));
            Vec3d spin = Vec3d.Cross(TurnRate, Mass.Inertia.Times(TurnRate));
            Vec3d gyros = (Mass.Inertia.Times(error * (BringsBack * BringsBack) + (wanted - TurnRate) * (2 * BringsBack)) + spin).ClampedTo(Gyros);
            TurnRate += Mass.Inertia.Solve(gyros - spin) * dt;
            double turn = TurnRate.Length * dt;
            if (turn > 0) Attitude = (Attitude * Quatd.FromAxisAngle(TurnRate, turn)).Normalized;
        }

        /// <summary>Fills up the jet packs that hang in its airlocks.</summary>
        /// <param name="worn">The one that someone wears.</param>
        internal void FillPacks(double dt, JetPack? worn)
        {
            foreach (StationPart part in _parts)
                foreach (JetPack pack in part.Airlock?.Packs ?? Array.Empty<JetPack>())
                    if (pack != worn) pack.Refill(dt);
        }

        /// <summary>A short push at a place on it, in world axes and newton seconds.</summary>
        internal void Knock(Vec3d place, Vec3d push)
        {
            Velocity += push / Mass.Mass;
            TurnRate += Mass.Inertia.Solve(Vec3d.Cross(place - Mass.Balance, Attitude.InverseRotate(push)));
        }

        /// <summary>The same for a twist, in newton meter seconds.</summary>
        internal void Twist(Vec3d push) => TurnRate += Mass.Inertia.Solve(Attitude.InverseRotate(push));

        /// <summary>From here on something that's docked moves along as a part of it. Null lets it go.</summary>
        /// <param name="visitor">In the station's axes.</param>
        internal void Carry(MassProperties? visitor)
        {
            MassProperties now = visitor is MassProperties more ? _alone.Plus(more) : _alone;
            (Position, Velocity) = (PointAt(now.Balance), VelocityAt(now.Balance));
            Mass = now;
        }

        // --- What an arm carries ---

        /// <summary>Puts the arm that came with a part where it was left.</summary>
        internal void Put(StationPart home, Pose foot, double[] angles) => _arms[_arms.FindIndex(arm => arm.Home == home)] = new RobotArm(this, home, foot, angles);

        /// <summary>One step with nothing near it that wants to dock.</summary>
        public void StepAlone(double dt)
        {
            Step(dt);
            StepArms(dt, null);
        }

        internal void StepArms(double dt, Dock? dock)
        {
            foreach (RobotArm arm in _arms) arm.Step(dt, dock);
            Plate?.Step(dt);
        }

        /// <summary>How much the load turns and moves past the station, in the station's axes and newton meter seconds.</summary>
        private Vec3d _swings;

        /// <summary>An arm has caught something. From here on the two are one, and keep the speed and the turning they had together.</summary>
        internal void Takes(Flight ship, Pose sits)
        {
            MassProperties other = ship.Mass.Placed(sits), all = _alone.Plus(other);
            FlightState s = ship.State;
            Vec3d middle = PointAt(all.Balance), speed = (Velocity * _alone.Mass + s.Velocity * other.Mass) / all.Mass;
            Vec3d turning = Attitude.Rotate(_alone.Inertia.Times(TurnRate)) + s.Attitude.Rotate(ship.Mass.Inertia.Times(s.TurnRate))
                + Vec3d.Cross(Position - middle, Velocity * _alone.Mass) + Vec3d.Cross(s.Position - middle, s.Velocity * other.Mass);
            (Mass, Position, Velocity, TurnRate, _swings) = (all, middle, speed, all.Inertia.Solve(Attitude.InverseRotate(turning)), Vec3d.Zero);
            Dock.Hold(ship, this, sits);
        }

        /// <summary>An arm has moved what it carries. Nothing pushed on the two from outside, so the middle of both stays where it is, and the station swings the other way.</summary>
        internal void Brings(Flight ship, Pose sits, double dt)
        {
            FlightState s = ship.State;
            Vec3d from = _was ?? sits.Point(ship.Mass.Balance);
            MassProperties other = ship.Mass.Placed(sits), all = _alone.Plus(other);
            Vec3d drift = (other.Balance - from) / dt;
            _was = other.Balance;
            _drift = drift * (other.Mass / all.Mass);
            Quatd turned = (sits.Turn * (_turned ?? sits.Turn).Inverse).Normalized;
            _turned = sits.Turn;
            Vec3d spin = new Vec3d(turned.X, turned.Y, turned.Z) * ((turned.W < 0 ? -2 : 2) / dt);
            Vec3d swings = other.Inertia.Times(spin) + Vec3d.Cross(other.Balance - _alone.Balance, drift) * (_alone.Mass * other.Mass / all.Mass);
            Vec3d turning = Mass.Inertia.Times(TurnRate) + _swings - swings;
            (Mass, TurnRate, _swings) = (all, all.Inertia.Solve(turning), swings);
            Dock.Hold(ship, this, sits);
            // The middle of both keeps its speed, so each of them has its own.
            s.Velocity += Attitude.Rotate(drift * (_alone.Mass / all.Mass));
            s.TurnRate += sits.Turn.InverseRotate(spin);
        }

        private Vec3d? _was;
        /// <summary>How fast the station moves the other way, in its own axes.</summary>
        private Vec3d _drift;
        private Quatd? _turned;

        /// <summary>The arm has let go of it again.</summary>
        internal void Drops()
        {
            (Position, Velocity) = (PointAt(_alone.Balance), VelocityAt(_alone.Balance) - Attitude.Rotate(_drift));
            (Mass, _swings, _drift, _was, _turned) = (_alone, Vec3d.Zero, Vec3d.Zero, null, null);
        }

        /// <summary>The same as <see cref="Nearest"/>, with the robot arms.</summary>
        /// <param name="but">Leaves out this one.</param>
        public (double distance, Vec3d way) NearestWithArms(Vec3d place, double within = 0, RobotArm? but = null)
        {
            var nearest = Nearest(place, within);
            foreach (RobotArm arm in _arms)
            {
                if (arm == but) continue;
                var one = arm.Nearest(place);
                if (one.distance < nearest.distance) nearest = one;
            }
            return nearest;
        }

        /// <summary>How far a place is from the nearest piece of it, below 0 inside, and which way is out.</summary>
        /// <param name="within">It's enough to know that it's farther than this.</param>
        public (double distance, Vec3d way) Nearest(Vec3d place, double within = 0)
        {
            var nearest = (distance: double.PositiveInfinity, way: Vec3d.UnitY);
            foreach (StationPart part in _parts)
            {
                var one = part.Nearest(place, within);
                if (one.distance < nearest.distance) nearest = one;
            }
            return nearest;
        }

        /// <summary>Something can come straight in to a port without hitting the parts around it.</summary>
        internal bool HasRoom(Pose port)
        {
            for (double out_ = RoomFrom; out_ <= RoomTo; out_ += 1)
                if (Nearest(port.Point(new Vec3d(0, -out_, 0)), RoomWide).distance < RoomWide) return false;
            return true;
        }
    }
}
