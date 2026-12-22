using System;

namespace SpaceRace.Flight
{
    /// <summary>A 64-bit vector. Everything in the simulation uses this; 32-bit only exists at the drawing boundary.</summary>
    public readonly struct Vec3d : IEquatable<Vec3d>
    {
        public readonly double X, Y, Z;

        public Vec3d(double x, double y, double z) { X = x; Y = y; Z = z; }

        public static readonly Vec3d Zero = new Vec3d(0, 0, 0);
        public static readonly Vec3d UnitX = new Vec3d(1, 0, 0);
        public static readonly Vec3d UnitY = new Vec3d(0, 1, 0);
        public static readonly Vec3d UnitZ = new Vec3d(0, 0, 1);

        public double LengthSquared => X * X + Y * Y + Z * Z;
        public double Length => Math.Sqrt(LengthSquared);

        /// <summary>The unit vector, or zero for a zero vector.</summary>
        public Vec3d Normalized
        {
            get { double l = Length; return l > 0 ? this / l : Zero; }
        }

        public static Vec3d operator +(Vec3d a, Vec3d b) => new Vec3d(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3d operator -(Vec3d a, Vec3d b) => new Vec3d(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3d operator -(Vec3d a) => new Vec3d(-a.X, -a.Y, -a.Z);
        public static Vec3d operator *(Vec3d a, double s) => new Vec3d(a.X * s, a.Y * s, a.Z * s);
        public static Vec3d operator *(double s, Vec3d a) => a * s;
        public static Vec3d operator /(Vec3d a, double s) => new Vec3d(a.X / s, a.Y / s, a.Z / s);

        public static double Dot(Vec3d a, Vec3d b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public static Vec3d Cross(Vec3d a, Vec3d b) =>
            new Vec3d(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

        /// <summary>The angle between two vectors in radians, accurate near 0 and 180 degrees.</summary>
        public static double Angle(Vec3d a, Vec3d b) => Math.Atan2(Cross(a, b).Length, Dot(a, b));

        /// <summary>The part of this vector at right angles to a unit vector.</summary>
        public Vec3d Without(Vec3d unit) => this - unit * Dot(this, unit);

        public Vec3d ClampedTo(double maxLength)
        {
            double l = Length;
            return l > maxLength ? this * (maxLength / l) : this;
        }

        public bool Equals(Vec3d o) => X.Equals(o.X) && Y.Equals(o.Y) && Z.Equals(o.Z);
        public override bool Equals(object? o) => o is Vec3d v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(X, Y, Z);
        public override string ToString() => $"({X:G9}, {Y:G9}, {Z:G9})";
    }
}
