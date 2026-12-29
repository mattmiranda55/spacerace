using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// A round, turning world. The world frame is centered on it and does not turn: Z is north,
    /// right-handed. Points on the ground move through that frame as the body turns.
    /// </summary>
    public sealed class CelestialBody
    {
        public readonly string Name;
        public readonly double Radius;
        /// <summary>Gravitational parameter, m^3/s^2.</summary>
        public readonly double Mu;
        /// <summary>Radians per second, eastward.</summary>
        public readonly double SpinRate;
        public readonly Atmosphere Air;

        public CelestialBody(string name, double radius, double surfaceGravity, double dayLength, Atmosphere air)
        {
            Name = name;
            Radius = radius;
            Mu = surfaceGravity * radius * radius;
            SpinRate = 2 * Math.PI / dayLength;
            Air = air;
        }

        /// <summary>Earth at 1/10 size with full gravity. It turns once in 8 hours.</summary>
        public static readonly CelestialBody Earth = new CelestialBody(
            "Earth", 637_100, Constants.StandardGravity, 8 * 3600, new Atmosphere(101_325, 1.225, 5_600, 70_000));

        public Vec3d Spin => new Vec3d(0, 0, SpinRate);

        public double Altitude(Vec3d position) => position.Length - Radius;

        public Vec3d Gravity(Vec3d position)
        {
            double r = position.Length;
            return position * (-Mu / (r * r * r));
        }

        /// <summary>From the frame that turns with the planet to the world.</summary>
        public Quatd Turned(double time) => Quatd.FromAxisAngle(Vec3d.UnitZ, SpinRate * time);

        /// <summary>How fast the ground, and the air with it, moves at a point.</summary>
        public Vec3d GroundVelocity(Vec3d position) => Vec3d.Cross(Spin, position);

        public Vec3d SurfaceVelocity(Vec3d position, Vec3d velocity) => velocity - GroundVelocity(position);

        /// <param name="altitude">Meters above the site, which can be raised itself.</param>
        public Vec3d PointAbove(GroundSite site, double altitude, double time)
        {
            double lon = site.Longitude + SpinRate * time;
            double c = Math.Cos(site.Latitude);
            return new Vec3d(c * Math.Cos(lon), c * Math.Sin(lon), Math.Sin(site.Latitude)) * (Radius + site.Height + altitude);
        }

        /// <summary>The spot on the ground under a point.</summary>
        public GroundSite SiteUnder(Vec3d position, double time)
        {
            double lon = Math.Atan2(position.Y, position.X) - SpinRate * time;
            return new GroundSite(Math.Asin(position.Z / position.Length), Math.IEEERemainder(lon, 2 * Math.PI));
        }

        public static Vec3d Up(Vec3d position) => position.Normalized;
        public static Vec3d East(Vec3d position) => Vec3d.Cross(Vec3d.UnitZ, position).Normalized;
        public static Vec3d North(Vec3d position) => Vec3d.Cross(Up(position), East(position));

        /// <summary>Standing upright at a point: Y up, X east.</summary>
        public static Quatd Upright(Vec3d position)
        {
            Quatd upright = Quatd.Between(Vec3d.UnitY, Up(position));
            Vec3d east = upright.InverseRotate(East(position));
            return (upright * Quatd.FromAxisAngle(Vec3d.UnitY, Math.Atan2(-east.Z, east.X))).Normalized;
        }

        /// <summary>Speed of a circular orbit at an altitude.</summary>
        public double CircularSpeed(double altitude) => Math.Sqrt(Mu / (Radius + altitude));
    }

    /// <summary>A fixed spot on a body, in radians.</summary>
    public readonly struct GroundSite
    {
        public readonly double Latitude, Longitude;
        /// <summary>Meters above the flat ground, for a raised pad.</summary>
        public readonly double Height;

        public GroundSite(double latitude, double longitude, double height = 0) { Latitude = latitude; Longitude = longitude; Height = height; }

        public static GroundSite FromDegrees(double latitude, double longitude) =>
            new GroundSite(latitude * Constants.Degree, longitude * Constants.Degree);

        /// <summary>East of the islands off the coast of the launch pad. The game's map has the rest of the coast, but nothing comes down there yet.</summary>
        public bool InSea => Longitude > Homebase.Longitude + 300 / (CelestialBody.Earth.Radius * Math.Cos(Homebase.Latitude));

        /// <summary>The launch pad on the Outer Banks.</summary>
        public static readonly GroundSite Homebase = FromDegrees(35.25, -75.53);
        /// <summary>The raised pad for the heavy lifter, 260 m south of the first. The height is where the mouths of its engines go.</summary>
        public static readonly GroundSite HeavyPad = new GroundSite(Homebase.Latitude - 260 / CelestialBody.Earth.Radius, Homebase.Longitude, 12.6);
        /// <summary>The second landing pad is this many meters north of the first.</summary>
        public const double LandingPadsApart = 115;
        /// <summary>Where boosters come back to, 150 m north of the launch pad.</summary>
        public static readonly GroundSite LandingPad = new GroundSite(Homebase.Latitude + 150 / CelestialBody.Earth.Radius, Homebase.Longitude);
        /// <summary>Where capsules come down: in the sea, 8 km east of the launch pad.</summary>
        public static readonly GroundSite Splashdown = new GroundSite(Homebase.Latitude, Homebase.Longitude + 8_000 / (CelestialBody.Earth.Radius * Math.Cos(Homebase.Latitude)));
    }

    public static class Constants
    {
        public const double StandardGravity = 9.80665;
        public const double Degree = Math.PI / 180;
    }
}
