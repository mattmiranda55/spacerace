namespace SpaceRace.Flight
{
    /// <summary>What's underfoot.</summary>
    public enum Footing { Sand, Stone, Metal }

    /// <summary>Where a moving person first touches something.</summary>
    public readonly struct Touch
    {
        /// <summary>How far they get, in meters.</summary>
        public readonly double Distance;
        /// <summary>Straight out of what they touch.</summary>
        public readonly Vec3d Normal;
        public readonly Footing Footing;

        public Touch(double distance, Vec3d normal, Footing footing = Footing.Stone) { Distance = distance; Normal = normal; Footing = footing; }
    }

    /// <summary>
    /// Everything a person can stand on or bump into, seen from one fixed place on the ground: X east, Y up and Z north, in meters.
    /// A person is an upright capsule, and is where their feet are.
    /// </summary>
    public interface ISolids
    {
        /// <summary>What a person touches first on the way somewhere, or null. The direction is one long.</summary>
        Touch? Sweep(Vec3d feet, Vec3d direction, double distance);
        /// <summary>What's straight under a point, or null.</summary>
        Touch? Under(Vec3d point, double reach);
        /// <summary>The way out for a person who's inside something. Zero for anyone who isn't.</summary>
        Vec3d WayOut(Vec3d feet);
        /// <summary>False out at sea and past the edge of the land.</summary>
        bool Allows(Vec3d feet);
    }
}
