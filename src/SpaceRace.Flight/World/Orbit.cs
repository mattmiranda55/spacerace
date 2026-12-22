using System;

namespace SpaceRace.Flight
{
    /// <summary>The shape and tilt of a two-body path, from a position and velocity (Curtis, algorithm 4.2).</summary>
    public readonly struct Orbit
    {
        public readonly double Mu;
        public readonly double AngularMomentum;
        public readonly double Eccentricity;
        /// <summary>Negative on an escape path.</summary>
        public readonly double SemiMajorAxis;
        public readonly double Inclination;
        public readonly double AscendingNode;
        public readonly double ArgumentOfPeriapsis;
        public readonly double TrueAnomaly;

        private Orbit(double mu, double h, double e, double a, double i, double node, double arg, double anomaly)
        {
            Mu = mu; AngularMomentum = h; Eccentricity = e; SemiMajorAxis = a;
            Inclination = i; AscendingNode = node; ArgumentOfPeriapsis = arg; TrueAnomaly = anomaly;
        }

        public bool IsClosed => Eccentricity < 1;
        /// <summary>Distances from the body's center. Apoapsis is infinite on an escape path.</summary>
        public double PeriapsisRadius => AngularMomentum * AngularMomentum / Mu / (1 + Eccentricity);
        public double ApoapsisRadius => IsClosed
            ? AngularMomentum * AngularMomentum / Mu / (1 - Eccentricity) : double.PositiveInfinity;
        public double Period => IsClosed
            ? 2 * Math.PI * Math.Sqrt(SemiMajorAxis * SemiMajorAxis * SemiMajorAxis / Mu) : double.PositiveInfinity;

        public static Orbit FromState(Vec3d position, Vec3d velocity, double mu)
        {
            const double tiny = 1e-11;
            double r = position.Length;
            Vec3d h = Vec3d.Cross(position, velocity);
            Vec3d e = Vec3d.Cross(velocity, h) / mu - position / r;
            double ecc = e.Length;
            double energy = velocity.LengthSquared / 2 - mu / r;
            Vec3d pole = h.Normalized;
            Vec3d node = Vec3d.Cross(Vec3d.UnitZ, h);
            bool flat = node.Length < tiny * h.Length;
            Vec3d nodeLine = flat ? Vec3d.UnitX : node.Normalized;
            // A circular orbit has no periapsis, so angles count from the node instead.
            Vec3d apse = ecc < tiny ? nodeLine : e / ecc;

            return new Orbit(mu, h.Length, ecc, -mu / (2 * energy),
                Vec3d.Angle(h, Vec3d.UnitZ),
                flat ? 0 : Turn(Vec3d.UnitX, nodeLine, Vec3d.UnitZ),
                Turn(nodeLine, apse, pole),
                Turn(apse, position / r, pole));
        }

        /// <summary>The angle from a to b about an axis, 0 to 2 pi.</summary>
        private static double Turn(Vec3d a, Vec3d b, Vec3d axis)
        {
            double angle = Math.Atan2(Vec3d.Dot(Vec3d.Cross(a, b), axis), Vec3d.Dot(a, b));
            return angle < 0 ? angle + 2 * Math.PI : angle;
        }

        public (Vec3d position, Vec3d velocity) ToState()
        {
            double p = AngularMomentum * AngularMomentum / Mu;
            double c = Math.Cos(TrueAnomaly), s = Math.Sin(TrueAnomaly);
            Vec3d r = new Vec3d(c, s, 0) * (p / (1 + Eccentricity * c));
            Vec3d v = new Vec3d(-s, Eccentricity + c, 0) * (Mu / AngularMomentum);
            Quatd turn = Quatd.FromAxisAngle(Vec3d.UnitZ, AscendingNode)
                * Quatd.FromAxisAngle(Vec3d.UnitX, Inclination)
                * Quatd.FromAxisAngle(Vec3d.UnitZ, ArgumentOfPeriapsis);
            return (turn.Rotate(r), turn.Rotate(v));
        }

        /// <summary>Seconds until the next apoapsis. Closed orbits only.</summary>
        public double TimeToApoapsis => TimeTo(Math.PI);

        /// <summary>
        /// Seconds until the path next falls through a radius: 0 if it's below it already, infinite if it never does.
        /// </summary>
        public double TimeToFallBelow(double radius)
        {
            if (PeriapsisRadius >= radius) return double.PositiveInfinity;
            double p = AngularMomentum * AngularMomentum / Mu;
            if (p / (1 + Eccentricity * Math.Cos(TrueAnomaly)) < radius || ApoapsisRadius < radius) return 0;
            double anomaly = 2 * Math.PI - Math.Acos(Math.Clamp((p / radius - 1) / Eccentricity, -1, 1));
            return IsClosed || TrueAnomaly > Math.PI ? TimeTo(anomaly) : double.PositiveInfinity;
        }

        private double TimeTo(double anomaly)
        {
            if (IsClosed)
            {
                double turn = MeanAnomaly(anomaly) - MeanAnomaly(TrueAnomaly);
                if (turn < 0) turn += 2 * Math.PI;
                return turn / (2 * Math.PI) * Period;
            }
            // Escape paths, by time since periapsis (hyperbolic Kepler equation).
            double rate = Math.Sqrt(Mu / Math.Pow(-SemiMajorAxis, 3));
            return (Hyperbolic(anomaly) - Hyperbolic(TrueAnomaly)) / rate;
        }

        private double MeanAnomaly(double anomaly)
        {
            double half = Math.Sqrt(1 - Eccentricity) * Math.Sin(anomaly / 2);
            double e = 2 * Math.Atan2(half, Math.Sqrt(1 + Eccentricity) * Math.Cos(anomaly / 2));
            return e - Eccentricity * Math.Sin(e);
        }

        private double Hyperbolic(double anomaly)
        {
            if (anomaly > Math.PI) anomaly -= 2 * Math.PI;
            double f = 2 * Math.Atanh(Math.Sqrt((Eccentricity - 1) / (Eccentricity + 1)) * Math.Tan(anomaly / 2));
            return Eccentricity * Math.Sinh(f) - f;
        }
    }
}
