using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.JitterTest
{
    /// <summary>
    /// The old game's mistake, on purpose: round to 32-bit first, then subtract. If the test can't see this shake,
    /// a good score means nothing.
    /// </summary>
    public static class OldWay
    {
        public static Vector3 Placed(Vec3d point, Vec3d camera)
        {
            float x = (float)point.X - (float)camera.X;
            float y = (float)point.Y - (float)camera.Y;
            float z = (float)point.Z - (float)camera.Z;
            return new Vector3(x, y, -z);
        }
    }
}
