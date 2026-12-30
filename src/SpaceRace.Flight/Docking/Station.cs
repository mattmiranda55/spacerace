using System;
using System.Collections.Generic;

namespace SpaceRace.Flight
{
    /// <summary>
    /// A space station on its own orbit. Y runs along it, and its docking port is at 0 and faces the other way. Gyros keep Y pointing the way it goes and Z up,
    /// so it turns over once every lap. Whatever bumps into it moves it.
    /// </summary>
    public sealed class Station
    {
        /// <summary>A round piece along Y from one height to another, or a box.</summary>
        public readonly struct Piece
        {
            public readonly bool Round;
            public readonly Vec3d Middle;
            /// <summary>For a round one X is its radius and Y half its length.</summary>
            public readonly Vec3d Half;
            private Piece(bool round, Vec3d middle, Vec3d half) { Round = round; Middle = middle; Half = half; }
            internal static Piece Cylinder(double radius, double from, double to) => new Piece(true, new Vec3d(0, (from + to) / 2, 0), new Vec3d(radius, (to - from) / 2, radius));
            internal static Piece Box(Vec3d middle, Vec3d half) => new Piece(false, middle, half);

            /// <summary>How far a point is from it, below 0 inside, and which way is out.</summary>
            internal (double distance, Vec3d way) From(Vec3d p)
            {
                Vec3d d = p - Middle;
                if (Round)
                {
                    double out_ = Math.Sqrt(d.X * d.X + d.Z * d.Z);
                    Vec3d side = out_ > 1e-9 ? new Vec3d(d.X / out_, 0, d.Z / out_) : Vec3d.UnitX;
                    double a = out_ - Half.X, b = Math.Abs(d.Y) - Half.Y;
                    Vec3d end = Vec3d.UnitY * (d.Y < 0 ? -1 : 1);
                    if (a > 0 && b > 0) return (Math.Sqrt(a * a + b * b), (side * a + end * b).Normalized);
                    return a > b ? (a, side) : (b, end);
                }
                Vec3d over = new Vec3d(Math.Abs(d.X) - Half.X, Math.Abs(d.Y) - Half.Y, Math.Abs(d.Z) - Half.Z), sign = new Vec3d(d.X < 0 ? -1 : 1, d.Y < 0 ? -1 : 1, d.Z < 0 ? -1 : 1);
                if (over.X > 0 || over.Y > 0 || over.Z > 0)
                {
                    Vec3d gap = new Vec3d(Math.Max(over.X, 0) * sign.X, Math.Max(over.Y, 0) * sign.Y, Math.Max(over.Z, 0) * sign.Z);
                    return (gap.Length, gap.Normalized);
                }
                if (over.X >= over.Y && over.X >= over.Z) return (over.X, Vec3d.UnitX * sign.X);
                return over.Y >= over.Z ? (over.Y, Vec3d.UnitY * sign.Y) : (over.Z, Vec3d.UnitZ * sign.Z);
            }
        }

        /// <summary>In meters above the ground.</summary>
        public const double Height = 110_000;
        /// <summary>The launch waits until the station is this far ahead of the pad along its orbit, in radians. Then a rocket that has just got to orbit is a few degrees behind it, and catches up within a lap.</summary>
        public const double AheadOfPad = -20 * Constants.Degree;
        /// <summary>How long and wide the neck with the port is, and the room behind it, in meters.</summary>
        public const double NeckRadius = 0.85, Neck = 3, RoomRadius = 2.1, Length = 13;
        /// <summary>A plain stand-in until there's a real one, so its size and weight are guesses.</summary>
        public static readonly IReadOnlyList<Piece> Pieces = new[]
        {
            Piece.Cylinder(NeckRadius, 0, Neck), Piece.Cylinder(RoomRadius, Neck, Length),
            Piece.Box(new Vec3d(3, 9, 0), new Vec3d(1, 0.1, 0.1)), Piece.Box(new Vec3d(-3, 9, 0), new Vec3d(1, 0.1, 0.1)),
            Piece.Box(new Vec3d(9, 9, 0), new Vec3d(5, 1.6, 0.05)), Piece.Box(new Vec3d(-9, 9, 0), new Vec3d(5, 1.6, 0.05)),
        };

        private static readonly MassProperties Alone = MassProperties.Tube(2_000, NeckRadius, Neck, Neck / 2)
            .Plus(MassProperties.Tube(17_000, RoomRadius, Length - Neck, (Neck + Length) / 2)).Plus(MassProperties.Cylinder(20_000, RoomRadius, Length - Neck, (Neck + Length) / 2))
            .Plus(MassProperties.Cylinder(1_000, 1, 10, new Vec3d(9, 9, 0), Vec3d.UnitX)).Plus(MassProperties.Cylinder(1_000, 1, 10, new Vec3d(-9, 9, 0), Vec3d.UnitX));

        /// <summary>The hardest its gyros can turn it, in newton meters, and how quickly they bring it back, in radians a second.</summary>
        private const double Gyros = 600, BringsBack = 0.05;

        public readonly CelestialBody Body;
        /// <summary>With whatever is docked to it.</summary>
        public MassProperties Mass { get; private set; } = Alone;
        public double Time { get; private set; }
        /// <summary>Center of mass, like a rocket's.</summary>
        public Vec3d Position { get; private set; }
        public Vec3d Velocity { get; private set; }
        public Quatd Attitude { get; private set; }
        /// <summary>Radians per second about its own axes.</summary>
        public Vec3d TurnRate { get; private set; }

        public Station(CelestialBody body, Vec3d position, Vec3d velocity, double time = 0)
        {
            (Body, Position, Velocity, Time) = (body, position, velocity, time);
            Attitude = Level(position, velocity);
            TurnRate = Attitude.InverseRotate(Turning(position, velocity));
        }

        /// <summary>One whose orbit passes right over a pad, eastward, at the moment of a launch.</summary>
        public static Station Over(CelestialBody body, GroundSite pad, double time = 0)
        {
            Vec3d up = CelestialBody.Up(body.PointAbove(pad, 0, time)), east = CelestialBody.East(up);
            double c = Math.Cos(AheadOfPad), s = Math.Sin(AheadOfPad);
            return new Station(body, (up * c + east * s) * (body.Radius + Height), (east * c - up * s) * body.CircularSpeed(Height), time);
        }

        /// <summary>How it's held at a point of its orbit.</summary>
        public static Quatd Level(Vec3d position, Vec3d velocity)
        {
            Vec3d up = CelestialBody.Up(position), ahead = velocity.Without(up).Normalized;
            Quatd turned = Quatd.Between(Vec3d.UnitY, ahead);
            Vec3d z = turned.InverseRotate(up);
            return (turned * Quatd.FromAxisAngle(Vec3d.UnitY, Math.Atan2(z.X, z.Z))).Normalized;
        }

        /// <summary>How fast something turns that stays level all the way round, in world axes.</summary>
        internal static Vec3d Turning(Vec3d position, Vec3d velocity) => Vec3d.Cross(position, velocity) / position.LengthSquared;

        /// <summary>A place on it, in the world.</summary>
        public Vec3d PointAt(Vec3d place) => Position + Attitude.Rotate(place - Mass.Balance);
        /// <summary>The other way.</summary>
        public Vec3d PlaceOf(Vec3d point) => Attitude.InverseRotate(point - Position) + Mass.Balance;
        /// <summary>How fast something at a point moves past it, along its own axes.</summary>
        public Vec3d DriftOf(Vec3d point, Vec3d velocity) => Attitude.InverseRotate(velocity - Velocity) - Vec3d.Cross(TurnRate, Attitude.InverseRotate(point - Position));
        internal Vec3d VelocityAt(Vec3d place) => Velocity + Attitude.Rotate(Vec3d.Cross(TurnRate, place - Mass.Balance));

        internal void Step(double dt)
        {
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
            MassProperties now = visitor is MassProperties more ? Alone.Plus(more) : Alone;
            (Position, Velocity) = (PointAt(now.Balance), VelocityAt(now.Balance));
            Mass = now;
        }

        /// <summary>How far a place is from the nearest piece of it, below 0 inside, and which way is out.</summary>
        internal static (double distance, Vec3d way) Nearest(Vec3d place)
        {
            var nearest = (distance: double.PositiveInfinity, way: Vec3d.UnitY);
            foreach (Piece piece in Pieces)
            {
                var one = piece.From(place);
                if (one.distance < nearest.distance) nearest = one;
            }
            return nearest;
        }
    }
}
