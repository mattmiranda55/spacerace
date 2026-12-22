using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Moves a coasting craft along its orbit in one step of any length, on any kind of path.
    /// Universal variables (Curtis, algorithms 3.3 and 3.4). This is what time warp runs on.
    /// </summary>
    public static class Kepler
    {
        public static (Vec3d position, Vec3d velocity) Propagate(Vec3d r0, Vec3d v0, double mu, double dt)
        {
            if (dt == 0) return (r0, v0);
            double r = r0.Length;
            double radial = Vec3d.Dot(r0, v0) / r;
            double alpha = 2 / r - v0.LengthSquared / mu;
            double root = Math.Sqrt(mu);

            if (alpha > 0)
            {
                // Whole laps change nothing, and dropping them keeps the numbers small.
                double period = 2 * Math.PI / (root * Math.Pow(alpha, 1.5));
                dt = Math.IEEERemainder(dt, period);
                if (dt == 0) return (r0, v0);
            }

            double x = FirstGuess(r, radial, alpha, root, mu, dt);
            double a = r * radial / root, b = 1 - alpha * r;
            // The time a given x takes always grows with x, so the answer stays bracketed if Newton overshoots.
            double low = double.NegativeInfinity, high = double.PositiveInfinity;
            bool done = false;
            for (int i = 0; i < 200 && !done; i++)
            {
                double z = alpha * x * x;
                double c = StumpffC(z), s = StumpffS(z);
                double f = a * x * x * c + b * x * x * x * s + r * x - root * dt;
                double slope = a * x * (1 - z * s) + b * x * x * c + r;
                if (f > 0) high = Math.Min(high, x); else low = Math.Max(low, x);
                double next = x - f / slope;
                if (!(next > low && next < high) && !double.IsInfinity(low) && !double.IsInfinity(high))
                    next = (low + high) / 2;
                done = Math.Abs(next - x) <= 1e-13 * Math.Max(1, Math.Abs(next));
                x = next;
            }
            if (double.IsNaN(x) || double.IsInfinity(x))
                throw new ArithmeticException($"Kepler step did not settle: r0 {r0}, v0 {v0}, dt {dt}");

            double zz = alpha * x * x;
            double cc = StumpffC(zz), ss = StumpffS(zz);
            double fl = 1 - x * x / r * cc;
            double g = dt - x * x * x / root * ss;
            Vec3d position = fl * r0 + g * v0;
            double rNew = position.Length;
            double fdot = root / (rNew * r) * (zz * ss - 1) * x;
            double gdot = 1 - x * x / rNew * cc;
            return (position, fdot * r0 + gdot * v0);
        }

        private static double FirstGuess(double r, double radial, double alpha, double root, double mu, double dt)
        {
            if (alpha > 1e-12 / r) return root * alpha * dt;
            if (alpha < -1e-12 / r)
            {
                // Hyperbola (Vallado, algorithm 8).
                double a = 1 / alpha, sign = Math.Sign(dt);
                double top = -2 * mu * alpha * dt;
                double bottom = r * radial + sign * Math.Sqrt(-mu * a) * (1 - r * alpha);
                double ratio = top / bottom;
                if (ratio > 0 && !double.IsInfinity(ratio)) return sign * Math.Sqrt(-a) * Math.Log(ratio);
            }
            return root * dt / r;
        }

        private static double StumpffC(double z)
        {
            if (z > 1e-2) return (1 - Math.Cos(Math.Sqrt(z))) / z;
            if (z < -1e-2) return (Math.Cosh(Math.Sqrt(-z)) - 1) / -z;
            return 1.0 / 2 - z / 24 * (1 - z / 30 * (1 - z / 56 * (1 - z / 90)));
        }

        private static double StumpffS(double z)
        {
            if (z > 1e-2) { double q = Math.Sqrt(z); return (q - Math.Sin(q)) / (q * q * q); }
            if (z < -1e-2) { double q = Math.Sqrt(-z); return (Math.Sinh(q) - q) / (q * q * q); }
            return 1.0 / 6 - z / 120 * (1 - z / 42 * (1 - z / 72 * (1 - z / 110)));
        }
    }
}
