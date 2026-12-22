using System;

namespace SpaceRace.Flight
{
    /// <summary>A 64-bit rotation. Turns body directions into world directions.</summary>
    public readonly struct Quatd : IEquatable<Quatd>
    {
        public readonly double W, X, Y, Z;

        public Quatd(double w, double x, double y, double z) { W = w; X = x; Y = y; Z = z; }

        public static readonly Quatd Identity = new Quatd(1, 0, 0, 0);

        public static Quatd FromAxisAngle(Vec3d axis, double angle)
        {
            Vec3d a = axis.Normalized * Math.Sin(angle / 2);
            return new Quatd(Math.Cos(angle / 2), a.X, a.Y, a.Z);
        }

        /// <summary>The shortest turn that takes one direction onto another.</summary>
        public static Quatd Between(Vec3d from, Vec3d to)
        {
            Vec3d a = from.Normalized, b = to.Normalized;
            double d = Vec3d.Dot(a, b);
            if (d < -1 + 1e-12)
            {
                Vec3d side = Math.Abs(a.X) < 0.9 ? Vec3d.UnitX : Vec3d.UnitY;
                return FromAxisAngle(Vec3d.Cross(a, side), Math.PI);
            }
            Vec3d c = Vec3d.Cross(a, b);
            return new Quatd(1 + d, c.X, c.Y, c.Z).Normalized;
        }

        /// <summary>Part of the way from one rotation to another, the short way round. 0 is the first, 1 the second.</summary>
        public static Quatd Blend(Quatd a, Quatd b, double part)
        {
            double same = a.W * b.W + a.X * b.X + a.Y * b.Y + a.Z * b.Z;
            double p = 1 - part, q = same < 0 ? -part : part;
            return new Quatd(a.W * p + b.W * q, a.X * p + b.X * q, a.Y * p + b.Y * q, a.Z * p + b.Z * q).Normalized;
        }

        public Quatd Normalized
        {
            get
            {
                double l = Math.Sqrt(W * W + X * X + Y * Y + Z * Z);
                return new Quatd(W / l, X / l, Y / l, Z / l);
            }
        }

        public Quatd Inverse => new Quatd(W, -X, -Y, -Z);

        public static Quatd operator *(Quatd a, Quatd b) => new Quatd(
            a.W * b.W - a.X * b.X - a.Y * b.Y - a.Z * b.Z,
            a.W * b.X + a.X * b.W + a.Y * b.Z - a.Z * b.Y,
            a.W * b.Y - a.X * b.Z + a.Y * b.W + a.Z * b.X,
            a.W * b.Z + a.X * b.Y - a.Y * b.X + a.Z * b.W);

        public Vec3d Rotate(Vec3d v)
        {
            var u = new Vec3d(X, Y, Z);
            Vec3d t = 2 * Vec3d.Cross(u, v);
            return v + W * t + Vec3d.Cross(u, t);
        }

        public Vec3d InverseRotate(Vec3d v) => Inverse.Rotate(v);

        public bool Equals(Quatd o) => W.Equals(o.W) && X.Equals(o.X) && Y.Equals(o.Y) && Z.Equals(o.Z);
        public override bool Equals(object? o) => o is Quatd q && Equals(q);
        public override int GetHashCode() => HashCode.Combine(W, X, Y, Z);
    }
}
