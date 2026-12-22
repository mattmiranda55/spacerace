namespace SpaceRace.Flight
{
    /// <summary>
    /// The only place a 64-bit position becomes 32-bit. The camera is always the zero point, so rounding
    /// grows with distance from the camera and never with distance from the launch site.
    /// The subtraction happens in 64-bit; doing it after the cast is what made the old game shake.
    /// </summary>
    public static class CameraRelative
    {
        public static (float x, float y, float z) From(Vec3d point, Vec3d camera)
        {
            Vec3d d = point - camera;
            return ((float)d.X, (float)d.Y, (float)d.Z);
        }
    }
}
