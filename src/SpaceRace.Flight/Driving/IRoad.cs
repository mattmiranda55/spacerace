namespace SpaceRace.Flight
{
    /// <summary>Everything a truck can drive on or bump into, seen from one fixed place on the ground: X east, Y up and Z north, in meters.</summary>
    public interface IRoad
    {
        /// <summary>What a line touches first, or null. The direction is one long.</summary>
        Touch? Along(Vec3d from, Vec3d way, double reach);
        /// <summary>Whether nothing is inside a box.</summary>
        /// <param name="half">Half its size each way.</param>
        bool Clear(Vec3d middle, Vec3d half, Quatd turn);
        /// <summary>The way out for a ball that's inside something. Zero for one that isn't.</summary>
        Vec3d WayOut(Vec3d middle, double radius);
        /// <summary>False out at sea and past the edge of the land.</summary>
        bool Allows(Vec3d place);
    }
}
