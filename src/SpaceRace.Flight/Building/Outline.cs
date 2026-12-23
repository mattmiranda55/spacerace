using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>The smooth shape of a part that the mouse and other parts touch. Its bottom is at 0 and +Y is up.</summary>
    public abstract class Outline
    {
        public readonly struct Hit
        {
            public readonly double Distance;
            public readonly Vec3d Point, Normal;

            public Hit(double distance, Vec3d point, Vec3d normal) { Distance = distance; Point = point; Normal = normal; }
        }

        public double Bottom { get; protected set; }
        public double Top { get; protected set; }

        /// <summary>The first place a ray goes in, or null when it misses.</summary>
        public abstract Hit? Cast(Vec3d from, Vec3d way);

        /// <summary>How far the shape goes from a point of its own, in a direction.</summary>
        public abstract double Reach(Vec3d from, Vec3d way);

        /// <summary>A round shape, from its radius at each height.</summary>
        public static Outline Round(params (double height, double radius)[] rings) => new Turned(rings);

        public static Outline Box(Vec3d low, Vec3d high) => new Boxed(low, high);

        private sealed class Turned : Outline
        {
            private readonly IReadOnlyList<(double height, double radius)> _rings;

            public Turned(IReadOnlyList<(double height, double radius)> rings)
            {
                if (rings.Count < 2) throw new ArgumentException("A round shape needs at least two rings.");
                var closed = rings.ToList();
                // A ring of no width closes each end.
                closed.Insert(0, (rings[0].height, 0));
                closed.Add((rings[rings.Count - 1].height, 0));
                _rings = closed;
                Bottom = rings[0].height;
                Top = rings[rings.Count - 1].height;
            }

            public override Hit? Cast(Vec3d from, Vec3d way)
            {
                Hit? first = null;
                void Keep(double t, double slope, double flat)
                {
                    if (t <= 1e-9 || first is Hit nearer && nearer.Distance <= t) return;
                    Vec3d at = from + way * t;
                    double round = Math.Sqrt(at.X * at.X + at.Z * at.Z);
                    Vec3d normal = flat != 0 || round < 1e-9 ? new Vec3d(0, flat != 0 ? flat : -Math.Sign(way.Y), 0) : new Vec3d(at.X / round, -slope, at.Z / round).Normalized;
                    if (Vec3d.Dot(normal, way) < 0) first = new Hit(t, at, normal);
                }
                for (int i = 1; i < _rings.Count; i++)
                {
                    var (h0, r0) = _rings[i - 1];
                    var (h1, r1) = _rings[i];
                    if (h1 - h0 < 1e-9)
                    {
                        if (Math.Abs(way.Y) < 1e-12) continue;
                        double t = (h0 - from.Y) / way.Y;
                        Vec3d at = from + way * t;
                        double round = Math.Sqrt(at.X * at.X + at.Z * at.Z);
                        if (round >= Math.Min(r0, r1) && round <= Math.Max(r0, r1)) Keep(t, 0, r1 > r0 ? -1 : 1);
                        continue;
                    }
                    double slope = (r1 - r0) / (h1 - h0), start = r0 + slope * (from.Y - h0), grow = slope * way.Y;
                    double a = way.X * way.X + way.Z * way.Z - grow * grow;
                    double b = from.X * way.X + from.Z * way.Z - start * grow;
                    double c = from.X * from.X + from.Z * from.Z - start * start;
                    foreach (double t in Roots(a, b, c))
                    {
                        double height = from.Y + way.Y * t;
                        if (height >= h0 && height <= h1) Keep(t, slope, 0);
                    }
                }
                return first;
            }

            /// <summary>Where a*t*t + 2*b*t + c is 0.</summary>
            private static IEnumerable<double> Roots(double a, double b, double c)
            {
                if (Math.Abs(a) < 1e-12)
                {
                    if (Math.Abs(b) > 1e-12) yield return -c / (2 * b);
                    yield break;
                }
                double inside = b * b - a * c;
                if (inside < 0) yield break;
                double root = Math.Sqrt(inside);
                yield return (-b - root) / a;
                yield return (-b + root) / a;
            }

            public override double Reach(Vec3d from, Vec3d way)
            {
                double flat = Math.Sqrt(way.X * way.X + way.Z * way.Z);
                return _rings.Max(ring => way.Y * ring.height + flat * ring.radius) - Vec3d.Dot(from, way);
            }
        }

        private sealed class Boxed : Outline
        {
            private readonly Vec3d _low, _high;

            public Boxed(Vec3d low, Vec3d high)
            {
                _low = low; _high = high;
                Bottom = low.Y; Top = high.Y;
            }

            public override Hit? Cast(Vec3d from, Vec3d way)
            {
                double enter = double.NegativeInfinity, leave = double.PositiveInfinity;
                Vec3d normal = Vec3d.Zero;
                foreach (Vec3d axis in new[] { Vec3d.UnitX, Vec3d.UnitY, Vec3d.UnitZ })
                {
                    double at = Vec3d.Dot(from, axis), speed = Vec3d.Dot(way, axis), low = Vec3d.Dot(_low, axis), high = Vec3d.Dot(_high, axis);
                    if (Math.Abs(speed) < 1e-12)
                    {
                        if (at < low || at > high) return null;
                        continue;
                    }
                    double a = (low - at) / speed, b = (high - at) / speed;
                    if (Math.Min(a, b) > enter)
                    {
                        enter = Math.Min(a, b);
                        normal = axis * -Math.Sign(speed);
                    }
                    leave = Math.Min(leave, Math.Max(a, b));
                }
                return enter > leave || enter <= 1e-9 ? (Hit?)null : new Hit(enter, from + way * enter, normal);
            }

            public override double Reach(Vec3d from, Vec3d way) =>
                Math.Max(_low.X * way.X, _high.X * way.X) + Math.Max(_low.Y * way.Y, _high.Y * way.Y) + Math.Max(_low.Z * way.Z, _high.Z * way.Z) - Vec3d.Dot(from, way);
        }
    }
}
